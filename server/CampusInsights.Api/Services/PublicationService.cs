using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>What was shared outside, read only.</summary>
public interface IPublicationReader
{
    Task<PublicationTargetsData> TargetsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
}

public interface IPublicationService : IPublicationReader
{
    Task<ExchangeData> ExchangeAsync(UserRecord user, IReadOnlySet<string> have, string? kind, Guid targetId, CancellationToken ct);
    Task<PublicationPreview> PreviewAsync(UserRecord user, IReadOnlySet<string> have, PublishRequest request, CancellationToken ct);
    Task<ExchangeData> PublishAsync(UserRecord user, IReadOnlySet<string> have, PublishRequest request, CancellationToken ct);
    Task<ExchangeData> WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid publicationId, CancellationToken ct);
    Task<ExchangeData> AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid publicationId, PublicationNoteRequest request, CancellationToken ct);
    Task<OwnerPublicationsData> OwnerAsync(UserRecord user, CancellationToken ct);
    Task<OwnerPublicationsData> AcknowledgeAsync(UserRecord user, Guid publicationId, CancellationToken ct);
    Task<OwnerPublicationsData> AskAsync(UserRecord user, Guid publicationId, PublicationNoteRequest request, CancellationToken ct);
}

/// <summary>
/// Publishing outward (collaboration C9). Staff see only the vendor jobs, packages and vehicles in their own scope and permission; anything else is "not found". Nothing is published
/// by default: the text is written for the other side, shown as they will see it, then published. An owner sees only the publications of the vehicles they hold.
/// </summary>
public sealed class PublicationService(IPublicationStore store, IFollowThroughService snapshots, IAuditLog audit, IClock clock, Slack.ISlackConnectService connect) : IPublicationService
{
    private const string Note = "Nothing is shared until you publish it. A publication can be withdrawn, and both are recorded. Nothing is sent by email or text: people read it in their own app.";
    private const string Approved = "APPROVED";

    private sealed record Frozen(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;

    private static string PermissionFor(string kind) => kind switch
    {
        PublicationRules.CrewJob => PermissionCodes.OperationsRead,
        PublicationRules.ConnectPackage => PermissionCodes.PartnerRead,
        _ => PermissionCodes.InvestorRead,
    };

    private PublicationTarget Target(PublicationTargetRow r)
    {
        var today = clock.Today;
        var closed = r.Kind switch
        {
            PublicationRules.CrewJob => PublicationRules.CrewClosed(CrewJobRules.State(r.StatusCode, DateOnly.FromDateTime(r.OfferedUntil!.Value), today), r.CompanyActive),
            PublicationRules.ConnectPackage => PublicationRules.ConnectClosed(
                ConnectRules.State(r.AgreementStatus!, Day(r.EntitlementEndDate), Day(r.AgreementEndDate), DateOnly.FromDateTime(r.NextReviewDate!.Value), today), r.StatusCode),
            _ => null,
        };
        DateTime? since = r.WaitingSinceUtc is { } w ? Utc(w) : null;
        DateTime? due = since is { } s ? PublicationRules.ReplyDue(s) : null;
        return new PublicationTarget(r.Id, r.Kind, r.Title, r.AudienceName, closed, since, due, due < clock.UtcNow);
    }

    private async Task<IReadOnlyList<PublicationTarget>> MineAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        // Publishing is staff work: an owner holds INVESTOR.READ too, and only reads.
        if (user.AccessDomainCode != AccessRules.Employee) throw ApiException.Forbidden();
        return (await store.TargetsAsync(user.Id, clock.UtcNow, ct)).Where(r => have.Contains(PermissionFor(r.Kind))).Select(Target).ToList();
    }

    private async Task<PublicationTarget> FindAsync(UserRecord user, IReadOnlySet<string> have, string? kind, Guid targetId, CancellationToken ct) =>
        (await MineAsync(user, have, ct)).FirstOrDefault(t => t.Kind == kind && t.Id == targetId) ?? throw ApiException.NotFound();

    public async Task<PublicationTargetsData> TargetsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        var targets = await MineAsync(user, have, ct);
        // Waiting first, the longest wait at the top.
        var ordered = targets.OrderBy(t => t.WaitingSinceUtc ?? DateTime.MaxValue).ThenBy(t => t.Kind, StringComparer.Ordinal).ThenBy(t => t.Title, StringComparer.Ordinal).ToList();
        IReadOnlyList<PublicationSnapshotChoice> choices = [];
        if (targets.Any(t => t.Kind == PublicationRules.Owner) && have.Contains(PermissionCodes.ReportsExport))
            choices = (await snapshots.SnapshotsAsync(user, ct)).Items.Where(s => s.StatusCode == Approved).Select(s => new PublicationSnapshotChoice(s.SnapshotId, s.Title, s.AsOfDate)).ToList();
        return new PublicationTargetsData(ordered, choices, PublicationRules.MaxText, Note);
    }

    private static PublicationData Data(PublicationRow r, IEnumerable<PublicationNoteRow> notes, bool canWithdraw)
    {
        var withdrawn = r.WithdrawnAtUtc is not null;
        var frozen = withdrawn || r.ContentJson is null ? null : JsonSerializer.Deserialize<Frozen>(r.ContentJson);
        var replyBy = Day(r.ReplyByDate);
        // A vendor's own message carries a topic code; a publication may carry a title.
        var title = withdrawn ? null : r.Id is null && r.Title is { } code ? CrewJobRules.QuestionTitle(code) : r.Title;
        return new PublicationData(r.Id, r.FromName, r.FromStaff, title, withdrawn ? PublicationRules.Withdrawn : r.Text, Utc(r.AtUtc), withdrawn, withdrawn ? null : replyBy,
            withdrawn ? null : Day(r.AsOfDate), frozen?.Columns, frozen?.Rows, r.AcknowledgedAtUtc is { } a ? Utc(a) : null, r.AcknowledgedByName,
            notes.Select(n => new PublicationNoteData(n.FromName, n.SideCode == "CAMPUS", n.Text, Utc(n.AtUtc))).ToList(), canWithdraw && r.Id is not null && !withdrawn);
    }

    public async Task<ExchangeData> ExchangeAsync(UserRecord user, IReadOnlySet<string> have, string? kind, Guid targetId, CancellationToken ct)
    {
        var target = await FindAsync(user, have, kind, targetId, ct);
        var rows = await store.ItemsAsync(target.Kind, target.Id, PublicationRules.ListLimit, ct);
        var notes = (await store.NotesAsync(rows.Where(r => r.Id is not null).Select(r => r.Id!.Value).ToList(), ct)).ToLookup(n => n.PublicationId);
        return new ExchangeData(target, rows.Select(r => Data(r, r.Id is { } id ? notes[id] : [], true)).ToList());
    }

    private async Task<(PublicationTarget Target, NewPublication Publication, Frozen? Content)> CheckAsync(UserRecord user, IReadOnlySet<string> have, PublishRequest r, CancellationToken ct)
    {
        var errors = PublicationRules.Problems(r.Kind, r.Title, r.Text, r.ReplyBy, r.SnapshotId is not null, clock.Today);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var target = await FindAsync(user, have, r.Kind, r.TargetId, ct);
        if (target.ClosedReason is { } closed) throw ApiException.Conflict(closed);
        Frozen? content = null;
        DateOnly? asOf = null;
        if (r.SnapshotId is { } snapshotId)
        {
            if (!have.Contains(PermissionCodes.ReportsExport)) throw ApiException.Forbidden();
            // The snapshot service refuses one this person may not read.
            var s = await snapshots.SnapshotAsync(user, snapshotId, ct);
            if (s.Summary.StatusCode != Approved) throw Bad("snapshotId", "Only an approved snapshot can be shared.");
            content = new Frozen(s.Columns, s.Rows);
            asOf = s.Summary.AsOfDate;
        }
        var title = string.IsNullOrWhiteSpace(r.Title) ? null : r.Title.Trim();
        return (target, new NewPublication(target.Kind, target.Id, title, r.Text!.Trim(), r.ReplyBy, content is null ? null : JsonSerializer.Serialize(content), asOf), content);
    }

    public async Task<PublicationPreview> PreviewAsync(UserRecord user, IReadOnlySet<string> have, PublishRequest request, CancellationToken ct)
    {
        var (target, p, content) = await CheckAsync(user, have, request, ct);
        return new PublicationPreview(target.AudienceName, new PublicationData(null, "Campus staff", true, p.Title, p.Text, clock.UtcNow, false, p.ReplyBy, p.AsOfDate,
            content?.Columns, content?.Rows, null, null, [], false), await connect.PreviewAsync(p.Kind, p.TargetId, ct));
    }

    public async Task<ExchangeData> PublishAsync(UserRecord user, IReadOnlySet<string> have, PublishRequest request, CancellationToken ct)
    {
        var (target, publication, _) = await CheckAsync(user, have, request, ct);
        var id = await store.InsertAsync(user.Id, clock.UtcNow, publication, ct);
        // The text is not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "PUBLICATION_PUBLISHED", target.Kind, target.Id, AuditOutcome.Success, new { publicationId = id }, ct);
        await connect.PublishedAsync(id, publication.Kind, publication.TargetId, publication.Text, publication.ReplyBy, ct);
        return await ExchangeAsync(user, have, target.Kind, target.Id, ct);
    }

    private async Task<(string Kind, Guid TargetId, bool Withdrawn)> InScopeAsync(UserRecord user, IReadOnlySet<string> have, Guid publicationId, CancellationToken ct)
    {
        var p = await store.FindAsync(publicationId, ct) ?? throw ApiException.NotFound();
        await FindAsync(user, have, p.Kind, p.TargetId, ct);
        return p;
    }

    public async Task<ExchangeData> WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid publicationId, CancellationToken ct)
    {
        var p = await InScopeAsync(user, have, publicationId, ct);
        if (!await store.WithdrawAsync(user.Id, clock.UtcNow, publicationId, ct)) throw ApiException.Conflict("This was already withdrawn.");
        await connect.WithdrawnAsync(publicationId, ct);
        await audit.WriteAsync(user.ExternalSubject, "PUBLICATION_WITHDRAWN", p.Kind, p.TargetId, AuditOutcome.Success, new { publicationId }, ct);
        return await ExchangeAsync(user, have, p.Kind, p.TargetId, ct);
    }

    public async Task<ExchangeData> AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid publicationId, PublicationNoteRequest request, CancellationToken ct)
    {
        if (PublicationRules.NoteProblem(request.Text) is { } problem) throw Bad("text", problem);
        var p = await InScopeAsync(user, have, publicationId, ct);
        if (p.Kind != PublicationRules.Owner) throw ApiException.Conflict("Publish a new message instead.");
        if (p.Withdrawn) throw ApiException.Conflict("That publication was withdrawn.");
        await store.AddNoteAsync(user.Id, clock.UtcNow, publicationId, "CAMPUS", request.Text!.Trim(), ct);
        await audit.WriteAsync(user.ExternalSubject, "PUBLICATION_ANSWERED", p.Kind, p.TargetId, AuditOutcome.Success, new { publicationId }, ct);
        return await ExchangeAsync(user, have, p.Kind, p.TargetId, ct);
    }

    public async Task<OwnerPublicationsData> OwnerAsync(UserRecord user, CancellationToken ct)
    {
        // Staff with INVESTOR.READ read the exchange through their own screen.
        if (user.AccessDomainCode != AccessRules.Investor) return new OwnerPublicationsData([]);
        var rows = await store.OwnerItemsAsync(user.Id, clock.UtcNow, PublicationRules.ListLimit, ct);
        var notes = (await store.NotesAsync(rows.Select(r => r.Id!.Value).ToList(), ct)).ToLookup(n => n.PublicationId);
        return new OwnerPublicationsData(rows.Select(r =>
        {
            var mine = notes[r.Id!.Value].ToList();
            var waiting = PublicationRules.OldestWaiting(mine.Select(n => (n.SideCode == "CAMPUS", Utc(n.AtUtc))));
            return new OwnerPublication(r.VehicleName, Data(r, mine, false), r.WithdrawnAtUtc is null && r.AcknowledgedAtUtc is null,
                r.WithdrawnAtUtc is null ? PublicationRules.ReplyNote(waiting, clock.UtcNow) : null);
        }).ToList());
    }

    /// <summary>A publication of a vehicle this owner holds, or "not found".</summary>
    private async Task<OwnerPublication> OwnAsync(UserRecord user, Guid publicationId, CancellationToken ct) =>
        (await OwnerAsync(user, ct)).Items.FirstOrDefault(x => x.Item.Id == publicationId) ?? throw ApiException.NotFound();

    public async Task<OwnerPublicationsData> AcknowledgeAsync(UserRecord user, Guid publicationId, CancellationToken ct)
    {
        await OwnAsync(user, publicationId, ct);
        if (!await store.AcknowledgeAsync(user.Id, clock.UtcNow, publicationId, ct)) throw ApiException.Conflict("This was already acknowledged or withdrawn.");
        await audit.WriteAsync(user.ExternalSubject, "PUBLICATION_ACKNOWLEDGED", "Publication", publicationId, AuditOutcome.Success, null, ct);
        return await OwnerAsync(user, ct);
    }

    public async Task<OwnerPublicationsData> AskAsync(UserRecord user, Guid publicationId, PublicationNoteRequest request, CancellationToken ct)
    {
        if (PublicationRules.NoteProblem(request.Text) is { } problem) throw Bad("text", problem);
        var own = await OwnAsync(user, publicationId, ct);
        if (own.Item.Withdrawn) throw ApiException.Conflict("That publication was withdrawn.");
        var unanswered = own.Item.Notes.Reverse().TakeWhile(n => !n.FromStaff).Count();
        if (unanswered >= PublicationRules.MaxVendorWaiting) throw ApiException.Conflict($"{PublicationRules.MaxVendorWaiting} of your questions are still waiting for a reply.");
        await store.AddNoteAsync(user.Id, clock.UtcNow, publicationId, "OWNER", request.Text!.Trim(), ct);
        await audit.WriteAsync(user.ExternalSubject, "PUBLICATION_ASKED", "Publication", publicationId, AuditOutcome.Success, null, ct);
        return await OwnerAsync(user, ct);
    }
}
