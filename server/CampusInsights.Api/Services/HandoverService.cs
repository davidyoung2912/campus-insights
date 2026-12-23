using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Handovers, read only.</summary>
public interface IHandoverReader
{
    Task<IReadOnlyList<HandoverSummary>> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<HandoverDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
}

public interface IHandoverService : IHandoverReader
{
    Task<HandoverOptions> OptionsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<IReadOnlyList<HandoverItem>> PreviewAsync(UserRecord user, IReadOnlySet<string> have, Guid propertyId, string? dutyCode, Guid? fromUserId, CancellationToken ct);
    Task<HandoverDetail> OfferAsync(UserRecord user, IReadOnlySet<string> have, HandoverCreateRequest request, CancellationToken ct);
    Task<HandoverDetail> AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid id, HandoverAnswerRequest request, CancellationToken ct);
    Task<HandoverDetail> WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
}

/// <summary>Handover of a property or a duty (collaboration C10, MEM-01). A person offers their own work; offering someone else's needs RESPONSIBILITY.MANAGE. Nothing moves until it is accepted.</summary>
public sealed class HandoverService(IHandoverStore store, IAuditLog audit, IClock clock) : IHandoverService
{
    private static bool Manages(IReadOnlySet<string> have) => have.Contains(PermissionCodes.ResponsibilityManage);

    public async Task<HandoverOptions> OptionsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct) =>
        new(user.PublicId, Manages(have), await store.PropertiesAsync(user.Id, clock.UtcNow, ct));

    public async Task<IReadOnlyList<HandoverSummary>> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct) =>
        (await store.ListAsync(user.Id, clock.UtcNow, Manages(have), ct)).Select(r => Summary(user, have, r)).ToList();

    public async Task<IReadOnlyList<HandoverItem>> PreviewAsync(UserRecord user, IReadOnlySet<string> have, Guid propertyId, string? dutyCode, Guid? fromUserId, CancellationToken ct)
    {
        var from = From(user, have, fromUserId);
        return await store.ItemsAsync(user.Id, clock.UtcNow, propertyId, dutyCode, from, ct) ?? throw ApiException.NotFound();
    }

    public async Task<HandoverDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var row = await RowAsync(user, have, id, ct);
        // What is in an open pack is read now; a settled one says only how much moved.
        var items = row.StatusCode == HandoverRules.Offered
            ? await store.ItemsAsync(user.Id, clock.UtcNow, row.PropertyId, row.DutyCode, row.FromId, ct) ?? []
            : [];
        return new HandoverDetail(Summary(user, have, row), items, row.MovedDutyCount, row.MovedExceptionCount, row.MovedCaseCount, row.MovedChannelCount, row.MovedNoteCount);
    }

    public async Task<HandoverDetail> OfferAsync(UserRecord user, IReadOnlySet<string> have, HandoverCreateRequest r, CancellationToken ct)
    {
        var from = From(user, have, r.FromUserId);
        if (HandoverRules.OfferProblem(from, r.ToUserId, r.DutyCode, r.Note) is { } problem) throw Invalid("toUserId", problem);
        var (result, id) = await store.OfferAsync(user.Id, clock.UtcNow, r, from, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "HANDOVER_OFFERED", "HANDOVER", id, AuditOutcome.Success, new { duty = r.DutyCode }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<HandoverDetail> AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid id, HandoverAnswerRequest r, CancellationToken ct)
    {
        var row = await RowAsync(user, have, id, ct);
        if (row.ToUserKey != user.Id) throw ApiException.Forbidden("Only the person it is offered to can answer.");
        if (HandoverRules.AnswerProblem(r.Accept, r.Reason) is { } problem) throw Invalid("reason", problem);
        Check(r.Accept
            ? await store.AcceptAsync(user.Id, clock.UtcNow, row, ct)
            : await store.CloseAsync(user.Id, clock.UtcNow, row, HandoverRules.Returned, r.Reason!.Trim(), ct));
        await audit.WriteAsync(user.ExternalSubject, r.Accept ? "HANDOVER_ACCEPTED" : "HANDOVER_RETURNED", "HANDOVER", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<HandoverDetail> WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var row = await RowAsync(user, have, id, ct);
        if (!CanWithdraw(user, have, row)) throw ApiException.Forbidden("This handover cannot be withdrawn by you.");
        Check(await store.CloseAsync(user.Id, clock.UtcNow, row, HandoverRules.Withdrawn, null, ct));
        await audit.WriteAsync(user.ExternalSubject, "HANDOVER_WITHDRAWN", "HANDOVER", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    private static Guid From(UserRecord user, IReadOnlySet<string> have, Guid? fromUserId) =>
        fromUserId is not { } from || from == user.PublicId ? user.PublicId
        : Manages(have) ? from
        : throw ApiException.Forbidden("Only someone who manages responsibility can hand over another person's work.");

    private static bool CanWithdraw(UserRecord user, IReadOnlySet<string> have, HandoverRow row) =>
        row.StatusCode == HandoverRules.Offered && (row.FromUserKey == user.Id || row.CreatedByUserKey == user.Id || Manages(have));

    private static HandoverSummary Summary(UserRecord user, IReadOnlySet<string> have, HandoverRow r) =>
        new(r.Id, r.PropertyId, r.PropertyName, r.DutyCode, r.FromId, r.FromName, r.ToId, r.ToName, r.StatusCode, r.NoteText, r.ReasonText, r.CreatedAtUtc, r.AnsweredAtUtc,
            r.StatusCode == HandoverRules.Offered && r.ToUserKey == user.Id, CanWithdraw(user, have, r));

    private async Task<HandoverRow> RowAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct) =>
        await store.FindAsync(user.Id, clock.UtcNow, id, Manages(have), ct) ?? throw ApiException.NotFound();

    private static void Check(HandoverWrite result)
    {
        if (result == HandoverWrite.NoPerson) throw Invalid("toUserId", "Choose someone who can see this property and change work there.");
        if (result == HandoverWrite.NothingToMove) throw Invalid("propertyId", "There is nothing to hand over there.");
        if (result == HandoverWrite.AlreadyOffered) throw ApiException.Conflict("That work is already offered to someone.");
        if (result == HandoverWrite.NotOpen) throw ApiException.Conflict("This handover has already been answered or withdrawn.");
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
