using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IConnectRoomService
{
    Task<ConnectRoomData> RoomAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct);
    Task<ConnectRoomData> CommentAsync(UserRecord user, Guid agreementId, Guid? relationshipId, Guid packageId, AddConnectCommentRequest? request, CancellationToken ct);
    Task<ConnectAuditData> AuditAsync(UserRecord user, CancellationToken ct);
    Task<ConnectAuditData> ReplyAsync(UserRecord user, Guid commentId, ReplyConnectCommentRequest? request, CancellationToken ct);
}

/// <summary>
/// CON6. A partner person opens the evidence room of their own organization's agreement while access is in force and the agreement permits it for their role: approved packages with
/// their comments, and the evidence Campus staff accepted. They may comment where the agreement also permits commenting. Opening the room and commenting are recorded by role and time.
/// Campus staff, through the agreement grant, answer a comment once and see the publication and access trail and the review standing. Every change is audited with codes only.
/// </summary>
public sealed class ConnectRoomService(IConnectStore connect, IConnectPackageStore packages, IConnectObligationStore obligations, IConnectRoomStore room, IAuditLog audit, IClock clock) : IConnectRoomService
{
    private const string PartnerNote = "Packages are frozen copies of the scorecard that Campus staff made and a second person approved. Evidence is listed by title and reference code only. Comments are short notes: leave out names, addresses and links. Opening this room and commenting are recorded by role and time.";
    private const string StaffNote = "The trail records which partner role opened the room or commented and when, never what was read. A comment is answered once. The access review is recorded on the Access screen by the platform administrator.";

    /// <summary>A partner comment waits until it has a reply or Campus publishes something later on the same package.</summary>
    private static bool IsWaiting(ConnectCommentRow c, IReadOnlyList<ConnectCommentRow> all) =>
        c.Side == ConnectRoomRules.SidePartner
        && !all.Any(r => r.ReplyToId == c.Id || (r.Published && !r.Withdrawn && r.PackageId == c.PackageId && r.CreatedAtUtc > c.CreatedAtUtc));

    private static DateOnly Day(DateTime d) => DateOnly.FromDateTime(d);
    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private static string StateOf(ConnectAgreementRow a, DateOnly today) =>
        ConnectRules.State(a.StatusCode, Day(a.EntitlementEndDate), Day(a.AgreementEndDate), DateOnly.FromDateTime(a.NextReviewDate), today);

    private async Task<(ConnectAgreementRow Agreement, string Role, string State)> OwnAsync(UserRecord user, Guid agreementId, Guid? relationshipId, string action, CancellationToken ct)
    {
        var rows = await connect.LoadOwnAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var a = rows.Agreements.FirstOrDefault(x => x.PublicId == agreementId) ?? throw ApiException.NotFound();
        var state = StateOf(a, clock.Today);
        if (!ConnectRules.InForce(state)) throw ApiException.Forbidden(ConnectRules.Reason(state) ?? "Access under this agreement is not in force.");
        if (!ConnectRules.RoleCanSee(rows.RelationshipRoleCode, ConnectRules.EvidenceRoom) || !ConnectRules.Permits(state, a.Entitlements, ConnectRules.EvidenceRoom, action))
            throw ApiException.Forbidden("This agreement does not permit that in the evidence room for your role.");
        return (a, rows.RelationshipRoleCode, state);
    }

    private async Task<ConnectRoomData> BuildAsync(ConnectAgreementRow a, string role, string state, CancellationToken ct)
    {
        var showPackages = ConnectRules.RoleCanSee(role, ConnectRules.ReportPackage) && ConnectRules.Permits(state, a.Entitlements, ConnectRules.ReportPackage, ConnectRules.View);
        var mayComment = ConnectRules.Permits(state, a.Entitlements, ConnectRules.EvidenceRoom, ConnectRules.Comment);
        var list = new List<ConnectRoomPackageData>();
        if (showPackages)
        {
            var pkgs = (await packages.ApprovedAsync(a.PublicId, ct)).Where(p => ConnectPackageRules.PartnerMaySee(p.StatusCode)).ToList();
            var comments = await room.CommentsAsync([a.PublicId], ct);
            foreach (var p in pkgs)
            {
                var mine = comments.Where(c => c.PackageId == p.PackageId).ToList();
                var unanswered = mine.Where(c => IsWaiting(c, mine)).ToList();
                var waiting = unanswered.Count;
                var blocked = mayComment ? ConnectRoomRules.CommentProblem(waiting) : "This agreement does not permit comments in the evidence room.";
                list.Add(new ConnectRoomPackageData(p.PackageId, p.Title, Day(p.AsOfDate), Day(p.DecidedAtUtc),
                    mine.Select(c => new ConnectCommentData(c.Id, c.Side, c.Side == ConnectRoomRules.SidePartner ? "Your organization" : "Campus", c.Note, Day(c.CreatedAtUtc), c.ReplyToId)).ToList(),
                    blocked is null, blocked,
                    PublicationRules.ReplyNote(unanswered.Count == 0 ? null : DateTime.SpecifyKind(unanswered.Min(c => c.CreatedAtUtc), DateTimeKind.Utc), clock.UtcNow)));
            }
        }
        var bundle = (await obligations.LoadAsync([a.PublicId], ct)).GetValueOrDefault(a.PublicId);
        IReadOnlyList<ConnectRoomEvidenceData> evidence = bundle is null ? new List<ConnectRoomEvidenceData>() : bundle.Evidence.Where(e => e.Status == ConnectObligationRules.EvidenceAccepted && e.ReviewedAtUtc is not null)
            .Select(e => new ConnectRoomEvidenceData(e.ObligationCode, bundle.Obligations.FirstOrDefault(o => o.Code == e.ObligationCode)?.Name ?? e.ObligationCode, e.Title, e.ReferenceCode, Day(e.ReviewedAtUtc!.Value)))
            .OrderByDescending(e => e.ReviewedOn).ThenBy(e => e.ObligationCode, StringComparer.Ordinal).ToList();
        return new ConnectRoomData(a.PublicId, a.AgreementCode, clock.Today, list, evidence, showPackages, PartnerNote);
    }

    public async Task<ConnectRoomData> RoomAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct)
    {
        var (a, role, state) = await OwnAsync(user, agreementId, relationshipId, ConnectRules.View, ct);
        await room.RecordAccessAsync(user.Id, clock.UtcNow, a.PublicId, role, ConnectRoomRules.RoomOpened, ct);
        return await BuildAsync(a, role, state, ct);
    }

    public async Task<ConnectRoomData> CommentAsync(UserRecord user, Guid agreementId, Guid? relationshipId, Guid packageId, AddConnectCommentRequest? request, CancellationToken ct)
    {
        var (a, role, state) = await OwnAsync(user, agreementId, relationshipId, ConnectRules.Comment, ct);
        if (ConnectRoomRules.NoteProblem(request?.Note) is { } np) throw Bad("note", np);
        var r = await room.AddCommentAsync(user.Id, clock.UtcNow, agreementId, packageId, role, request!.Note!.Trim(), ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict(ConnectRoomRules.CommentProblem(ConnectRoomRules.MaxWaitingPerPackage) ?? "Too many comments are waiting for a reply.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_COMMENT_ADDED", "ConnectPackage", packageId, AuditOutcome.Success, new { agreement = a.AgreementCode }, ct);
        return await BuildAsync(a, role, state, ct);
    }

    public async Task<ConnectAuditData> AuditAsync(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var agreements = await connect.ListScopedAsync(user.Id, clock.UtcNow, ct);
        var ids = agreements.Select(a => a.PublicId).ToList();
        var pkgs = (await packages.ScopedAsync(user.Id, clock.UtcNow, ct)).Where(p => p.StatusCode == ReportApproval.Approved).ToList();
        var comments = await room.CommentsAsync(ids, ct);
        var (recent, counts) = await room.EventsAsync(ids, clock.UtcNow.AddDays(-ConnectRoomRules.AuditWindowDays), ConnectRoomRules.RecentEventLimit * Math.Max(1, ids.Count), ct);
        var data = agreements.Select(a =>
        {
            var state = StateOf(a, today);
            var next = DateOnly.FromDateTime(a.NextReviewDate);
            var mine = comments.Where(c => c.AgreementId == a.PublicId).ToList();
            var titles = pkgs.Where(p => p.AgreementId == a.PublicId).ToDictionary(p => p.PackageId, p => p.Title);
            var waiting = mine.Where(c => IsWaiting(c, mine) && titles.ContainsKey(c.PackageId))
                .Select(c => new ConnectWaitingCommentData(c.Id, c.PackageId, titles[c.PackageId], c.Note, Day(c.CreatedAtUtc))).ToList();
            var pubs = pkgs.Where(p => p.AgreementId == a.PublicId)
                .Select(p => new ConnectPublicationData(p.PackageId, p.Title, Day(p.DecidedAtUtc), p.DecidedByName, mine.Count(c => c.PackageId == p.PackageId && c.Side == ConnectRoomRules.SidePartner))).ToList();
            int Count(string kind) => counts.Where(c => c.AgreementId == a.PublicId && c.Kind == kind).Sum(c => c.Count);
            var events = recent.Where(e => e.AgreementId == a.PublicId).Take(ConnectRoomRules.RecentEventLimit)
                .Select(e => new ConnectAccessEventData(ConnectRoomRules.RoleLabel(e.RoleCode), ConnectRoomRules.KindLabel(e.KindCode), DateTime.SpecifyKind(e.OccurredAtUtc, DateTimeKind.Utc))).ToList();
            return new ConnectAuditAgreementData(a.PublicId, a.OrganizationName, a.AgreementCode, a.PropertyName, state, ConnectRules.StateLabel(state), next, Day(a.LastReviewedAtUtc),
                ConnectRoomRules.ReviewStanding(state, next, today), Count(ConnectRoomRules.RoomOpened), Count(ConnectRoomRules.CommentAdded), waiting, pubs, events);
        }).ToList();
        return new ConnectAuditData(today, ConnectRoomRules.AuditWindowDays, data, StaffNote);
    }

    public async Task<ConnectAuditData> ReplyAsync(UserRecord user, Guid commentId, ReplyConnectCommentRequest? request, CancellationToken ct)
    {
        if (ConnectRoomRules.NoteProblem(request?.Note) is { } np) throw Bad("note", np);
        var r = await room.ReplyAsync(user.Id, clock.UtcNow, commentId, request!.Note!.Trim(), ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("This comment already has a reply, or it is not a partner comment.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_COMMENT_ANSWERED", "ConnectComment", commentId, AuditOutcome.Success, new { }, ct);
        return await AuditAsync(user, ct);
    }
}
