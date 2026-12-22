using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>An action or a case, as one person may see it.</summary>
public sealed class BlockedItem
{
    public string ItemType { get; set; } = "";
    public Guid ItemId { get; set; }
    public long PropertyKey { get; set; }
    public string Title { get; set; } = "";
    public long? OwnerKey { get; set; }
    public string StatusCode { get; set; } = "";
    public bool Closed => StatusCode is Lifecycle.Completed or Lifecycle.Cancelled or CaseRules.Closed;
}

public sealed class BlockerRow
{
    public long Key { get; set; }
    public Guid Id { get; set; }
    public string ItemType { get; set; } = "";
    public Guid ItemId { get; set; }
    public string ItemTitle { get; set; } = "";
    public long? ItemOwnerKey { get; set; }
    public long PropertyKey { get; set; }
    public string Kind { get; set; } = "";
    public Guid? OnId { get; set; }
    public string? OnTitle { get; set; }
    public long? OnUserKey { get; set; }
    public string? OnName { get; set; }
    public string? Note { get; set; }
    public long CreatedByKey { get; set; }
    public string ByName { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}

public sealed record NewBlocker(string Kind, Guid? OnActionId, Guid? OnUserId, string? Note);
public enum BlockerWrite { Ok, NoPerson, NoAction }

public interface IBlockerStore
{
    Task<BlockedItem?> ItemAsync(long userKey, DateTime now, string itemType, Guid itemId, CancellationToken ct);
    /// <summary>Every open blocker at the property; the chains are worked out from these.</summary>
    Task<IReadOnlyList<BlockerRow>> OpenAsync(long propertyKey, CancellationToken ct);
    /// <summary>The actions linked to a case.</summary>
    Task<IReadOnlyList<Guid>> CaseActionsAsync(Guid caseId, CancellationToken ct);
    Task<IReadOnlyList<BlockerAction>> ActionsAsync(long propertyKey, Guid except, CancellationToken ct);
    Task<bool> HasOpenAsync(string itemType, Guid itemId, CancellationToken ct);
    Task<BlockerWrite> AddAsync(long userKey, DateTime now, BlockedItem item, NewBlocker blocker, CancellationToken ct);
    Task<BlockerRow?> FindAsync(long userKey, DateTime now, Guid blockerId, CancellationToken ct);
    Task<bool> ClearAsync(long userKey, DateTime now, BlockerRow blocker, CancellationToken ct);
}

public sealed class DapperBlockerStore(IDbConnectionFactory db, ICommHub hub) : IBlockerStore
{
    private const string Select = """
        SELECT b.BlockerKey AS [Key], b.PublicId AS Id, b.ItemTypeCode AS ItemType, b.ItemPublicId AS ItemId, COALESCE(a.Title, k.Title) AS ItemTitle,
          COALESCE(a.AssignedToUserKey, k.LeadUserKey) AS ItemOwnerKey, b.PropertyKey, b.KindCode AS Kind, b.OnPublicId AS OnId, w.Title AS OnTitle, b.OnUserKey, o.DisplayName AS OnName,
          b.NoteText AS Note, b.CreatedByUserKey AS CreatedByKey, c.DisplayName AS ByName, b.CreatedAtUtc
        FROM app.Blocker b
        JOIN app.AppUser c ON c.AppUserKey = b.CreatedByUserKey
        LEFT JOIN app.AppUser o ON o.AppUserKey = b.OnUserKey
        LEFT JOIN app.ActionItem a ON b.ItemTypeCode = N'ACTION' AND a.PublicId = b.ItemPublicId
        LEFT JOIN app.CaseFile k ON b.ItemTypeCode = N'CASE' AND k.PublicId = b.ItemPublicId
        LEFT JOIN app.ActionItem w ON b.OnTypeCode = N'ACTION' AND w.PublicId = b.OnPublicId
        """;

    private static BlockerRow Fix(BlockerRow r)
    {
        r.CreatedAtUtc = DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc);
        return r;
    }

    public async Task<BlockedItem?> ItemAsync(long userKey, DateTime now, string itemType, Guid itemId, CancellationToken ct)
    {
        var sql = itemType == BlockerRules.ItemAction
            ? "SELECT x.PropertyKey, x.Title, x.AssignedToUserKey AS OwnerKey, x.StatusCode FROM app.ActionItem x JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = x.PropertyKey WHERE x.PublicId = @itemId"
            : "SELECT x.PropertyKey, x.Title, x.LeadUserKey AS OwnerKey, x.StageCode AS StatusCode FROM app.CaseFile x JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = x.PropertyKey WHERE x.PublicId = @itemId";
        await using var c = await db.OpenAsync(ct);
        var item = await c.QuerySingleOrDefaultAsync<BlockedItem>(new CommandDefinition(sql, new { userKey, now, itemId }, cancellationToken: ct));
        if (item is null) return null;
        item.ItemType = itemType;
        item.ItemId = itemId;
        return item;
    }

    public async Task<IReadOnlyList<BlockerRow>> OpenAsync(long propertyKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<BlockerRow>(new CommandDefinition(Select + " WHERE b.PropertyKey = @propertyKey AND b.ClearedAtUtc IS NULL ORDER BY b.BlockerKey",
            new { propertyKey }, cancellationToken: ct))).Select(Fix).ToList();
    }

    public async Task<IReadOnlyList<Guid>> CaseActionsAsync(Guid caseId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<Guid>(new CommandDefinition("""
            SELECT l.SubjectPublicId FROM app.CaseLink l JOIN app.CaseFile k ON k.CaseFileKey = l.CaseFileKey
            WHERE k.PublicId = @caseId AND l.SubjectTypeCode = N'ACTION' AND l.RemovedAtUtc IS NULL
            """, new { caseId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<BlockerAction>> ActionsAsync(long propertyKey, Guid except, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(Guid Id, string Title)>(new CommandDefinition("""
            SELECT TOP (100) PublicId, Title FROM app.ActionItem WHERE PropertyKey = @propertyKey AND StatusCode IN(N'OPEN', N'IN_PROGRESS', N'BLOCKED') AND PublicId <> @except ORDER BY ActionItemKey DESC
            """, new { propertyKey, except }, cancellationToken: ct))).Select(x => new BlockerAction(x.Id, x.Title)).ToList();
    }

    public async Task<bool> HasOpenAsync(string itemType, Guid itemId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.Blocker WHERE ItemTypeCode = @itemType AND ItemPublicId = @itemId AND ClearedAtUtc IS NULL", new { itemType, itemId }, cancellationToken: ct)) > 0;
    }

    private static string Route(string itemType, Guid itemId) => itemType == BlockerRules.ItemAction ? $"/work/actions/{itemId:D}" : $"/work/cases/{itemId:D}";

    public async Task<BlockerWrite> AddAsync(long userKey, DateTime now, BlockedItem item, NewBlocker n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        long? onUser = null;
        if (n.OnActionId is { } actionId)
        {
            var on = (await c.QueryAsync<(long Key, long? Assignee)>(new CommandDefinition(
                "SELECT ActionItemKey, AssignedToUserKey FROM app.ActionItem WHERE PublicId = @actionId AND PropertyKey = @PropertyKey AND StatusCode IN(N'OPEN', N'IN_PROGRESS', N'BLOCKED') AND PublicId <> @ItemId",
                new { actionId, item.PropertyKey, item.ItemId }, tx, cancellationToken: ct))).ToList();
            if (on.Count == 0) return BlockerWrite.NoAction;
            onUser = on[0].Assignee;
        }
        else if (n.OnUserId is { } personId)
        {
            onUser = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @personId AND {DapperCaseStore.Staff}",
                new { personId, propertyKey = item.PropertyKey, now, permission = Auth.PermissionCodes.PortfolioRead }, tx, cancellationToken: ct));
            if (onUser is null) return BlockerWrite.NoPerson;
        }

        var id = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("""
            INSERT app.Blocker(ItemTypeCode, ItemPublicId, PropertyKey, KindCode, OnTypeCode, OnPublicId, OnUserKey, NoteText, CreatedByUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId
            VALUES(@ItemType, @ItemId, @PropertyKey, @Kind, @onType, @OnActionId, @onUser, @Note, @userKey, @now)
            """, new { item.ItemType, item.ItemId, item.PropertyKey, n.Kind, onType = n.OnActionId is null ? null : BlockerRules.ItemAction, n.OnActionId, onUser, n.Note, userKey, now }, tx, cancellationToken: ct));

        if (item.ItemType == BlockerRules.ItemAction)
        {
            // The action shows as blocked the moment it has a reason.
            await c.ExecuteAsync(new CommandDefinition("""
                UPDATE app.ActionItem SET StatusCode = N'BLOCKED' WHERE PublicId = @ItemId AND StatusCode IN(N'OPEN', N'IN_PROGRESS');
                IF @@ROWCOUNT = 1 INSERT app.ActionActivity(ActionItemKey, AppUserKey, ActivityCode, Detail, CreatedAtUtc)
                  SELECT ActionItemKey, @userKey, N'STATUS', N'BLOCKED', @now FROM app.ActionItem WHERE PublicId = @ItemId;
                """, new { item.ItemId, userKey, now }, tx, cancellationToken: ct));
        }
        else
        {
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT app.CaseEvent(CaseFileKey, KindCode, DetailText, ByUserKey, AtUtc) SELECT CaseFileKey, N'BLOCKER', N'Blocker recorded', @userKey, @now FROM app.CaseFile WHERE PublicId = @ItemId
                """, new { item.ItemId, userKey, now }, tx, cancellationToken: ct));
        }

        if (onUser is { } who && who != userKey)
            await hub.PublishAsync(c, tx, new CommMessage("BLOCKER_WAITING", [who], "Someone is waiting on you", item.Title, now)
            {
                SubjectId = id, PropertyKey = item.PropertyKey, Route = Route(item.ItemType, item.ItemId), ActorUserKey = userKey,
            }, ct);
        await tx.CommitAsync(ct);
        return BlockerWrite.Ok;
    }

    public async Task<BlockerRow?> FindAsync(long userKey, DateTime now, Guid blockerId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<BlockerRow>(new CommandDefinition(
            Select + " JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = b.PropertyKey WHERE b.PublicId = @blockerId AND b.ClearedAtUtc IS NULL",
            new { userKey, now, blockerId }, cancellationToken: ct));
        return row is null ? null : Fix(row);
    }

    public async Task<bool> ClearAsync(long userKey, DateTime now, BlockerRow b, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var n = await c.ExecuteAsync(new CommandDefinition("UPDATE app.Blocker SET ClearedByUserKey = @userKey, ClearedAtUtc = @now WHERE BlockerKey = @Key AND ClearedAtUtc IS NULL",
            new { userKey, now, b.Key }, tx, cancellationToken: ct));
        if (n != 1) return false;
        if (b.ItemType == BlockerRules.ItemCase)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT app.CaseEvent(CaseFileKey, KindCode, DetailText, ByUserKey, AtUtc) SELECT CaseFileKey, N'BLOCKER', N'Blocker cleared', @userKey, @now FROM app.CaseFile WHERE PublicId = @ItemId
                """, new { b.ItemId, userKey, now }, tx, cancellationToken: ct));
        // The status of the blocked work changes only when its owner says so (BLK-03).
        var told = new[] { b.ItemOwnerKey, b.CreatedByKey }.OfType<long>().Where(k => k != userKey).Distinct().ToArray();
        if (told.Length > 0)
            await hub.PublishAsync(c, tx, new CommMessage("BLOCKER_CLEARED", told, "What you were waiting on is cleared", b.ItemTitle, now)
            {
                SubjectId = b.Id, PropertyKey = b.PropertyKey, Route = Route(b.ItemType, b.ItemId), ActorUserKey = userKey,
            }, ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
