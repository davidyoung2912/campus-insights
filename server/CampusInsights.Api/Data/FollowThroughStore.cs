using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public enum FollowResult { Ok, NotFound, InvalidPerson, Conflict, Forbidden }

public sealed class ActionState
{
    public long ActionItemKey { get; set; }
    public long PropertyKey { get; set; }
    public string Title { get; set; } = "";
    public long? AssigneeKey { get; set; }
    public long CreatorKey { get; set; }
    public string StatusCode { get; set; } = "";
}

public sealed class MeasureRow
{
    public string MeasureCode { get; set; } = "";
    public DateOnly BaselineDate { get; set; }
    public decimal? BaselineValue { get; set; }
}

public sealed record FollowSheet(ActionState Action, MeasureRow? Measure, IReadOnlyList<HandoffData> Handoffs, IReadOnlyList<InfoRequestData> Requests, string? TeamRoleCode, bool CanClaim);

public sealed class SnapshotRow
{
    public Guid SnapshotId { get; set; }
    public string Title { get; set; } = "";
    public string Dashboard { get; set; } = "";
    public DateOnly AsOfDate { get; set; }
    public string StatusCode { get; set; } = "";
    public string CreatedByName { get; set; } = "";
    public string? ApprovedByName { get; set; }
    public long CreatorKey { get; set; }
    public string ContentJson { get; set; } = "";
}

public interface IFollowThroughStore
{
    Task<FollowSheet?> SheetAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct);
    /// <summary>The measure's value for a property at the end of a day; null when there is nothing to measure.</summary>
    Task<decimal?> ValueAsync(long propertyKey, string measureCode, DateOnly date, CancellationToken ct);
    Task<FollowResult> SetMeasureAsync(long userKey, DateTime now, Guid actionId, string measureCode, DateOnly baselineDate, decimal? baseline, CancellationToken ct);
    Task<FollowResult> OfferAsync(long userKey, DateTime now, Guid actionId, Guid personId, string? note, CancellationToken ct);
    Task<(FollowResult Result, Guid? ActionId)> DecideHandoffAsync(long userKey, DateTime now, Guid handoffId, bool accept, CancellationToken ct);
    Task<FollowResult> AskAsync(long userKey, DateTime now, Guid actionId, Guid personId, string question, CancellationToken ct);
    Task<(FollowResult Result, Guid? ActionId)> AnswerAsync(long userKey, DateTime now, Guid requestId, string answer, CancellationToken ct);
    Task<FollowResult> SetTeamAsync(long userKey, DateTime now, Guid actionId, string roleCode, CancellationToken ct);
    Task<FollowResult> ClaimAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct);
    Task<IReadOnlyList<QueueItemData>> QueueAsync(long userKey, DateTime now, CancellationToken ct);

    Task<Guid> CreateSnapshotAsync(long userKey, DateTime now, string title, string dashboard, string widget, DateOnly asOf, string contentJson, Guid? propertyId, CancellationToken ct);
    /// <summary>Snapshots whose every property the reader may see: their own, approved ones, and drafts when <paramref name="approver"/>.</summary>
    Task<IReadOnlyList<SnapshotRow>> SnapshotsAsync(long userKey, DateTime now, bool approver, Guid? id, CancellationToken ct);
    Task<bool> DecideSnapshotAsync(long userKey, DateTime now, Guid snapshotId, bool approve, CancellationToken ct);
}

public sealed class DapperFollowThroughStore(IDbConnectionFactory db) : IFollowThroughStore
{
    private const string ActionSql = """
        SELECT a.ActionItemKey, a.PropertyKey, a.Title, a.AssignedToUserKey AS AssigneeKey, a.CreatedByUserKey AS CreatorKey, a.StatusCode FROM app.ActionItem a
        JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId
        """;

    private const string MyRole = "EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.Role r ON r.RoleKey = ur.RoleKey WHERE ur.AppUserKey = @userKey AND r.RoleCode = t.RoleCode)";

    private static Task<ActionState?> FindAsync(DbConnection c, DbTransaction? tx, long userKey, DateTime now, Guid actionId, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<ActionState?>(new CommandDefinition(ActionSql, new { userKey, now, actionId }, tx, cancellationToken: ct));

    private static Task<long?> PersonAsync(DbConnection c, DbTransaction tx, Guid personId, long propertyKey, DateTime now, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @personId AND u.UserStatusCode = N'ACTIVE'
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
            """, new { personId, propertyKey, now }, tx, cancellationToken: ct));

    /// <summary>The history line and, for someone else, the notification.</summary>
    private static async Task RecordAsync(DbConnection c, DbTransaction tx, long actionKey, Guid actionId, long userKey, string code, string? detail, long? tell, string title, string summary, DateTime now, CancellationToken ct)
    {
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ActionActivity(ActionItemKey, AppUserKey, ActivityCode, Detail, CreatedAtUtc) VALUES(@actionKey, @userKey, @code, LEFT(@detail, 300), @now)",
            new { actionKey, userKey, code, detail, now }, tx, cancellationToken: ct));
        if (tell is { } to && to != userKey)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO app.AppNotification(AppUserKey, NotificationTypeCode, Title, Summary, TargetRoute, RelatedEntityPublicId, CreatedAtUtc)
                VALUES(@to, @code, @title, LEFT(@summary, 500), N'/work/actions/' + CONVERT(NVARCHAR(36), @actionId), @actionId, @now)
                """, new { to, code, title, summary, actionId, now }, tx, cancellationToken: ct));
    }

    public async Task<FollowSheet?> SheetAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var a = await FindAsync(c, null, userKey, now, actionId, ct);
        if (a is null) return null;
        var args = new { key = a.ActionItemKey, userKey };
        var measure = await c.QuerySingleOrDefaultAsync<MeasureRow>(new CommandDefinition("SELECT MeasureCode, BaselineDate, BaselineValue FROM app.ActionMeasure WHERE ActionItemKey = @key", args, cancellationToken: ct));
        var handoffs = (await c.QueryAsync<HandoffData>(new CommandDefinition("""
            SELECT TOP (10) h.PublicId AS HandoffId, f.DisplayName AS FromName, t.DisplayName AS ToName, h.Note, h.StatusCode, h.CreatedAtUtc,
                   CAST(CASE WHEN h.StatusCode = N'PENDING' AND h.ToUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS CanDecide
            FROM app.ActionHandoff h JOIN app.AppUser f ON f.AppUserKey = h.FromUserKey JOIN app.AppUser t ON t.AppUserKey = h.ToUserKey
            WHERE h.ActionItemKey = @key ORDER BY h.CreatedAtUtc DESC
            """, args, cancellationToken: ct))).Select(x => x with { CreatedAtUtc = DateTime.SpecifyKind(x.CreatedAtUtc, DateTimeKind.Utc) }).ToList();
        var requests = (await c.QueryAsync<InfoRequestData>(new CommandDefinition("""
            SELECT TOP (20) q.PublicId AS RequestId, b.DisplayName AS AskedByName, o.DisplayName AS AskedOfName, q.Question, q.Answer, q.CreatedAtUtc,
                   CAST(CASE WHEN q.Answer IS NULL AND q.AskedOfUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS CanAnswer
            FROM app.ActionRequest q JOIN app.AppUser b ON b.AppUserKey = q.AskedByUserKey JOIN app.AppUser o ON o.AppUserKey = q.AskedOfUserKey
            WHERE q.ActionItemKey = @key ORDER BY q.CreatedAtUtc DESC
            """, args, cancellationToken: ct))).Select(x => x with { CreatedAtUtc = DateTime.SpecifyKind(x.CreatedAtUtc, DateTimeKind.Utc) }).ToList();
        var team = await c.QuerySingleOrDefaultAsync<(string RoleCode, long? Claimer, bool Mine)?>(new CommandDefinition(
            $"SELECT t.RoleCode, t.ClaimedByUserKey, CAST(CASE WHEN {MyRole} THEN 1 ELSE 0 END AS BIT) FROM app.ActionTeam t WHERE t.ActionItemKey = @key", args, cancellationToken: ct));
        return new FollowSheet(a, measure, handoffs, requests, team?.RoleCode, team is { Claimer: null, Mine: true });
    }

    public async Task<decimal?> ValueAsync(long propertyKey, string measureCode, DateOnly date, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var sql = measureCode switch
        {
            "LEASED_OCCUPANCY" => "SELECT CAST(LeasedBeds AS DECIMAL(19,4)) / NULLIF(RentableBeds, 0) FROM sem.fnOccupancyInventoryAsOf(@date) WHERE PropertyKey = @propertyKey",
            "PHYSICAL_OCCUPANCY" => "SELECT CAST(PhysicalOccupiedBeds AS DECIMAL(19,4)) / NULLIF(RentableBeds, 0) FROM sem.fnOccupancyInventoryAsOf(@date) WHERE PropertyKey = @propertyKey",
            "RESIDENT_PAST_DUE" => """
                SELECT SUM(Amount - CASE WHEN PaidDate <= @date THEN PaidAmount ELSE 0 END - WrittenOffAmount) FROM app.ResidentCharge WHERE PropertyKey = @propertyKey AND DueDate < @date
                """,
            "OPEN_WORK_ORDERS" => """
                SELECT CAST(COUNT(*) AS DECIMAL(19,4)) FROM dw.FactWorkOrder w JOIN dw.DimDate o ON o.DateKey = w.OpenedDateKey LEFT JOIN dw.DimDate d ON d.DateKey = w.CompletedDateKey
                WHERE w.PropertyKey = @propertyKey AND o.DateValue <= @date AND (d.DateValue IS NULL OR d.DateValue > @date) AND w.StatusCode <> N'CANCELLED'
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(measureCode)),
        };
        return await c.QuerySingleOrDefaultAsync<decimal?>(new CommandDefinition(sql, new { propertyKey, date }, cancellationToken: ct));
    }

    public async Task<FollowResult> SetMeasureAsync(long userKey, DateTime now, Guid actionId, string measureCode, DateOnly baselineDate, decimal? baseline, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return FollowResult.NotFound;
        // A baseline is stored once: choosing the measure again would move the starting line.
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ActionMeasure(ActionItemKey, MeasureCode, BaselineDate, BaselineValue)
            SELECT @key, @measureCode, @baselineDate, @baseline WHERE NOT EXISTS(SELECT 1 FROM app.ActionMeasure WHERE ActionItemKey = @key)
            """, new { key = a.ActionItemKey, measureCode, baselineDate, baseline }, tx, cancellationToken: ct));
        if (rows == 0) return FollowResult.Conflict;
        await RecordAsync(c, tx, a.ActionItemKey, actionId, userKey, "MEASURE_SET", measureCode, null, "", "", now, ct);
        await tx.CommitAsync(ct);
        return FollowResult.Ok;
    }

    public async Task<FollowResult> OfferAsync(long userKey, DateTime now, Guid actionId, Guid personId, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return FollowResult.NotFound;
        if (a.AssigneeKey != userKey && a.CreatorKey != userKey) return FollowResult.Forbidden;
        var person = await PersonAsync(c, tx, personId, a.PropertyKey, now, ct);
        if (person is null || person == a.AssigneeKey) return FollowResult.InvalidPerson;
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ActionHandoff(ActionItemKey, FromUserKey, ToUserKey, Note, StatusCode, CreatedAtUtc)
            SELECT @key, @userKey, @person, @note, N'PENDING', @now WHERE NOT EXISTS(SELECT 1 FROM app.ActionHandoff WHERE ActionItemKey = @key AND StatusCode = N'PENDING')
            """, new { key = a.ActionItemKey, userKey, person, note, now }, tx, cancellationToken: ct));
        if (rows == 0) return FollowResult.Conflict;
        await RecordAsync(c, tx, a.ActionItemKey, actionId, userKey, "ACTION_HANDOFF", note, person, "An action is being handed to you", a.Title, now, ct);
        await tx.CommitAsync(ct);
        return FollowResult.Ok;
    }

    private sealed class Waiting
    {
        public Guid ActionId { get; set; }
        public long ActionItemKey { get; set; }
        public long OwnerKey { get; set; }
        public long OtherKey { get; set; }
        public string Title { get; set; } = "";
        public bool Open { get; set; }
    }

    public async Task<(FollowResult Result, Guid? ActionId)> DecideHandoffAsync(long userKey, DateTime now, Guid handoffId, bool accept, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var h = await c.QuerySingleOrDefaultAsync<Waiting>(new CommandDefinition("""
            SELECT a.PublicId AS ActionId, a.ActionItemKey, h.ToUserKey AS OwnerKey, h.FromUserKey AS OtherKey, a.Title, CAST(CASE WHEN h.StatusCode = N'PENDING' THEN 1 ELSE 0 END AS BIT) AS [Open]
            FROM app.ActionHandoff h JOIN app.ActionItem a ON a.ActionItemKey = h.ActionItemKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
            WHERE h.PublicId = @handoffId
            """, new { userKey, now, handoffId }, tx, cancellationToken: ct));
        if (h is null) return (FollowResult.NotFound, null);
        if (h.OwnerKey != userKey) return (FollowResult.Forbidden, null);
        if (!h.Open) return (FollowResult.Conflict, null);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionHandoff SET StatusCode = CASE WHEN @accept = 1 THEN N'ACCEPTED' ELSE N'RETURNED' END, DecidedAtUtc = @now WHERE PublicId = @handoffId;
            IF @accept = 1 UPDATE app.ActionItem SET AssignedToUserKey = @userKey WHERE ActionItemKey = @key;
            """, new { accept, now, handoffId, userKey, key = h.ActionItemKey }, tx, cancellationToken: ct));
        await RecordAsync(c, tx, h.ActionItemKey, h.ActionId, userKey, accept ? "HANDOFF_ACCEPTED" : "HANDOFF_RETURNED", null, h.OtherKey, accept ? "Your hand-off was accepted" : "Your hand-off was returned", h.Title, now, ct);
        await tx.CommitAsync(ct);
        return (FollowResult.Ok, h.ActionId);
    }

    public async Task<FollowResult> AskAsync(long userKey, DateTime now, Guid actionId, Guid personId, string question, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return FollowResult.NotFound;
        var person = await PersonAsync(c, tx, personId, a.PropertyKey, now, ct);
        if (person is null || person == userKey) return FollowResult.InvalidPerson;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ActionRequest(ActionItemKey, AskedByUserKey, AskedOfUserKey, Question, CreatedAtUtc) VALUES(@key, @userKey, @person, @question, @now)",
            new { key = a.ActionItemKey, userKey, person, question, now }, tx, cancellationToken: ct));
        await RecordAsync(c, tx, a.ActionItemKey, actionId, userKey, "ACTION_REQUEST", null, person, "A question about an action", question, now, ct);
        await tx.CommitAsync(ct);
        return FollowResult.Ok;
    }

    public async Task<(FollowResult Result, Guid? ActionId)> AnswerAsync(long userKey, DateTime now, Guid requestId, string answer, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var q = await c.QuerySingleOrDefaultAsync<Waiting>(new CommandDefinition("""
            SELECT a.PublicId AS ActionId, a.ActionItemKey, q.AskedOfUserKey AS OwnerKey, q.AskedByUserKey AS OtherKey, a.Title, CAST(CASE WHEN q.Answer IS NULL THEN 1 ELSE 0 END AS BIT) AS [Open]
            FROM app.ActionRequest q JOIN app.ActionItem a ON a.ActionItemKey = q.ActionItemKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
            WHERE q.PublicId = @requestId
            """, new { userKey, now, requestId }, tx, cancellationToken: ct));
        if (q is null) return (FollowResult.NotFound, null);
        if (q.OwnerKey != userKey) return (FollowResult.Forbidden, null);
        if (!q.Open) return (FollowResult.Conflict, null);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ActionRequest SET Answer = @answer, AnsweredAtUtc = @now WHERE PublicId = @requestId", new { answer, now, requestId }, tx, cancellationToken: ct));
        await RecordAsync(c, tx, q.ActionItemKey, q.ActionId, userKey, "ACTION_ANSWERED", null, q.OtherKey, "Your question was answered", q.Title, now, ct);
        await tx.CommitAsync(ct);
        return (FollowResult.Ok, q.ActionId);
    }

    public async Task<FollowResult> SetTeamAsync(long userKey, DateTime now, Guid actionId, string roleCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return FollowResult.NotFound;
        if (a.StatusCode is "COMPLETED" or "CANCELLED") return FollowResult.Conflict;
        // Back to the queue: it has no owner until someone in the team takes it.
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionTeam SET RoleCode = @roleCode, ClaimedByUserKey = NULL, ClaimedAtUtc = NULL WHERE ActionItemKey = @key;
            IF @@ROWCOUNT = 0 INSERT INTO app.ActionTeam(ActionItemKey, RoleCode) VALUES(@key, @roleCode);
            UPDATE app.ActionItem SET AssignedToUserKey = NULL WHERE ActionItemKey = @key;
            """, new { key = a.ActionItemKey, roleCode }, tx, cancellationToken: ct));
        await RecordAsync(c, tx, a.ActionItemKey, actionId, userKey, "TEAM_SET", roleCode, null, "", "", now, ct);
        await tx.CommitAsync(ct);
        return FollowResult.Ok;
    }

    public async Task<FollowResult> ClaimAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return FollowResult.NotFound;
        var rows = await c.ExecuteAsync(new CommandDefinition($"""
            UPDATE t SET ClaimedByUserKey = @userKey, ClaimedAtUtc = @now FROM app.ActionTeam t WHERE t.ActionItemKey = @key AND t.ClaimedByUserKey IS NULL AND {MyRole}
            """, new { userKey, now, key = a.ActionItemKey }, tx, cancellationToken: ct));
        if (rows == 0) return FollowResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ActionItem SET AssignedToUserKey = @userKey WHERE ActionItemKey = @key", new { userKey, key = a.ActionItemKey }, tx, cancellationToken: ct));
        await RecordAsync(c, tx, a.ActionItemKey, actionId, userKey, "CLAIMED", null, null, "", "", now, ct);
        await tx.CommitAsync(ct);
        return FollowResult.Ok;
    }

    public async Task<IReadOnlyList<QueueItemData>> QueueAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<QueueItemData>(new CommandDefinition($"""
            SELECT TOP (100) a.PublicId AS ActionId, a.Title, a.PriorityCode, a.DueDate, p.PropertyName, t.RoleCode
            FROM app.ActionTeam t JOIN app.ActionItem a ON a.ActionItemKey = t.ActionItemKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE t.ClaimedByUserKey IS NULL AND a.StatusCode NOT IN (N'COMPLETED', N'CANCELLED') AND {MyRole}
            ORDER BY CASE a.PriorityCode WHEN N'CRITICAL' THEN 0 WHEN N'HIGH' THEN 1 WHEN N'MEDIUM' THEN 2 ELSE 3 END, a.DueDate
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<Guid> CreateSnapshotAsync(long userKey, DateTime now, string title, string dashboard, string widget, DateOnly asOf, string contentJson, Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.PageSnapshot(PublicId, Title, DashboardCode, WidgetCode, AsOfDate, ContentJson, StatusCode, CreatedByUserKey, CreatedAtUtc)
            VALUES(@id, @title, @dashboard, @widget, @asOf, @contentJson, N'DRAFT', @userKey, @now);
            INSERT INTO app.PageSnapshotProperty(PageSnapshotKey, PropertyKey)
            SELECT s.PageSnapshotKey, al.PropertyKey FROM app.PageSnapshot s CROSS JOIN app.fnAllowedProperty(@userKey, @now) al JOIN dw.DimProperty p ON p.PropertyKey = al.PropertyKey
            WHERE s.PublicId = @id AND (@propertyId IS NULL OR p.PublicId = @propertyId);
            """, new { id, title, dashboard, widget, asOf, contentJson, userKey, now, propertyId }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return id;
    }

    private const string Readable = """
        NOT EXISTS(SELECT 1 FROM app.PageSnapshotProperty sp WHERE sp.PageSnapshotKey = s.PageSnapshotKey
                   AND NOT EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = sp.PropertyKey))
        """;

    public async Task<IReadOnlyList<SnapshotRow>> SnapshotsAsync(long userKey, DateTime now, bool approver, Guid? id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SnapshotRow>(new CommandDefinition($"""
            SELECT TOP (100) s.PublicId AS SnapshotId, s.Title, s.DashboardCode AS Dashboard, s.AsOfDate, s.StatusCode, u.DisplayName AS CreatedByName, a.DisplayName AS ApprovedByName,
                   s.CreatedByUserKey AS CreatorKey, CASE WHEN @id IS NULL THEN N'' ELSE s.ContentJson END AS ContentJson
            FROM app.PageSnapshot s JOIN app.AppUser u ON u.AppUserKey = s.CreatedByUserKey LEFT JOIN app.AppUser a ON a.AppUserKey = s.ApprovedByUserKey
            WHERE (@id IS NULL OR s.PublicId = @id) AND s.StatusCode <> N'DISCARDED'
              AND (s.CreatedByUserKey = @userKey OR s.StatusCode = N'APPROVED' OR @approver = 1) AND {Readable}
            ORDER BY s.CreatedAtUtc DESC
            """, new { userKey, now, approver, id }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> DecideSnapshotAsync(long userKey, DateTime now, Guid snapshotId, bool approve, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Approval is by someone else; discarding is by the author. Only a draft moves.
        var sql = approve
            ? $"UPDATE s SET StatusCode = N'APPROVED', ApprovedByUserKey = @userKey, ApprovedAtUtc = @now FROM app.PageSnapshot s WHERE s.PublicId = @snapshotId AND s.StatusCode = N'DRAFT' AND s.CreatedByUserKey <> @userKey AND {Readable}"
            : "UPDATE app.PageSnapshot SET StatusCode = N'DISCARDED' WHERE PublicId = @snapshotId AND StatusCode = N'DRAFT' AND CreatedByUserKey = @userKey";
        return await c.ExecuteAsync(new CommandDefinition(sql, new { userKey, now, snapshotId }, cancellationToken: ct)) > 0;
    }
}
