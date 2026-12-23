using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>An item's open blockers, for callers that must not be able to change anything.</summary>
public interface IBlockerReader
{
    Task<BlockerList> ListAsync(UserRecord user, IReadOnlySet<string> have, string? itemType, Guid itemId, CancellationToken ct);
}

public interface IBlockerService : IBlockerReader
{
    Task<BlockerList> AddAsync(UserRecord user, IReadOnlySet<string> have, BlockerAddRequest request, CancellationToken ct);
    Task ClearAsync(UserRecord user, IReadOnlySet<string> have, Guid blockerId, CancellationToken ct);
}

/// <summary>Blockers (collaboration C3c, BLK-01..04).</summary>
public sealed class BlockerService(IBlockerStore store, ICaseStore cases, IClock clock, IAuditLog audit) : IBlockerService
{
    public async Task<BlockerList> ListAsync(UserRecord user, IReadOnlySet<string> have, string? itemType, Guid itemId, CancellationToken ct)
    {
        var item = await ItemAsync(user, itemType, itemId, ct);
        var all = await store.OpenAsync(item.PropertyKey, ct);
        var byItem = all.ToLookup(b => b.ItemId);
        var under = item.ItemType == BlockerRules.ItemCase ? await store.CaseActionsAsync(itemId, ct) : [];
        // A linked action that another one is already waiting on is reached through the chain, not listed twice.
        var waitedOn = all.Where(b => b.OnId is not null && (b.ItemId == itemId || under.Contains(b.ItemId))).Select(b => b.OnId!.Value).ToHashSet();
        IEnumerable<BlockerRow> OpenOn(Guid id) => id == itemId
            ? byItem[id].Concat(under.Where(a => !waitedOn.Contains(a)).SelectMany(a => byItem[a]))
            : byItem[id];

        var write = have.Contains(PermissionCodes.ActionsWrite);
        var shown = BlockerRules.Chain(itemId, OpenOn, b => b.OnId).Select(x => new BlockerData(x.Blocker.Id, x.Blocker.ItemType, x.Blocker.ItemId, x.Blocker.ItemTitle, x.Blocker.Kind,
            x.Blocker.OnId, x.Blocker.OnTitle, x.Blocker.OnName, x.Blocker.Note, x.Blocker.ByName, x.Blocker.CreatedAtUtc, x.Depth, x.First, write || x.Blocker.OnUserKey == user.Id)).ToList();
        var canAdd = write && !item.Closed;
        return new BlockerList(shown, canAdd,
            canAdd ? await cases.PeopleAsync(item.PropertyKey, clock.UtcNow, PermissionCodes.PortfolioRead, ct) : [],
            canAdd ? await store.ActionsAsync(item.PropertyKey, itemId, ct) : []);
    }

    public async Task<BlockerList> AddAsync(UserRecord user, IReadOnlySet<string> have, BlockerAddRequest r, CancellationToken ct)
    {
        var note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim();
        if (BlockerRules.Problem(r.ItemType, r.Kind, r.OnActionId is null ? null : BlockerRules.ItemAction, r.OnActionId is not null, r.OnUserId is not null, note) is { } problem)
            throw Invalid("kind", problem);
        var item = await ItemAsync(user, r.ItemType, r.ItemId, ct);
        if (item.Closed) throw ApiException.Conflict("Closed work cannot be blocked. Reopen it first.");
        var result = await store.AddAsync(user.Id, clock.UtcNow, item, new NewBlocker(r.Kind!, r.OnActionId, r.OnActionId is null ? r.OnUserId : null, note), ct);
        if (result == BlockerWrite.NoAction) throw Invalid("onActionId", "Choose an open action at the same property.");
        if (result == BlockerWrite.NoPerson) throw Invalid("onUserId", "Choose someone who can see this property.");
        // The note is not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "BLOCKER_ADDED", item.ItemType, item.ItemId, AuditOutcome.Success, new { r.Kind }, ct);
        return await ListAsync(user, have, r.ItemType, r.ItemId, ct);
    }

    public async Task ClearAsync(UserRecord user, IReadOnlySet<string> have, Guid blockerId, CancellationToken ct)
    {
        var blocker = await store.FindAsync(user.Id, clock.UtcNow, blockerId, ct) ?? throw ApiException.NotFound();
        if (!have.Contains(PermissionCodes.ActionsWrite) && blocker.OnUserKey != user.Id) throw ApiException.Forbidden();
        if (!await store.ClearAsync(user.Id, clock.UtcNow, blocker, ct)) throw ApiException.Conflict("That blocker was already cleared.");
        await audit.WriteAsync(user.ExternalSubject, "BLOCKER_CLEARED", blocker.ItemType, blocker.ItemId, AuditOutcome.Success, null, ct);
    }

    private async Task<BlockedItem> ItemAsync(UserRecord user, string? itemType, Guid itemId, CancellationToken ct)
    {
        if (itemType is null || !BlockerRules.Items.Contains(itemType)) throw Invalid("itemType", "Only an action or a case can be blocked.");
        return await store.ItemAsync(user.Id, clock.UtcNow, itemType, itemId, ct) ?? throw ApiException.NotFound();
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
