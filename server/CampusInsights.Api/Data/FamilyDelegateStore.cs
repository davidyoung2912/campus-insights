using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A delegate's or emergency contact's own access in force. The keys stay inside the data layer and the service; only the relationship's public id is ever derived from.</summary>
public sealed class DelegateContext
{
    public long RelationshipKey { get; set; }
    public Guid RelationshipId { get; set; }
    public string RelationshipCode { get; set; } = "";
    public long ResidentProfileKey { get; set; }
    public long PropertyKey { get; set; }
    public string? PropertyName { get; set; }
    /// <summary>Comma-separated topic codes granted and active.</summary>
    public string? Topics { get; set; }
}

public sealed class DelegateStampRow
{
    public DateTime? BookedAtUtc { get; set; }
    public DateTime? ChecklistUpdatedUtc { get; set; }
}

public sealed class DelegatePickupRow
{
    public Guid PublicId { get; set; }
    public Guid ShareId { get; set; }
    public string ItemCode { get; set; } = "";
    public string TaskCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
}

public sealed class DelegateDelayRow
{
    public string Person { get; set; } = "";
    public string ReasonCode { get; set; } = "";
    public DateTime ExpectedDate { get; set; }
    public int ExpectedMinute { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class DelegateContactRow
{
    public string? ContactPhone { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public string? PendingPhone { get; set; }
    public string? PendingCode { get; set; }
    public DateTime? PendingExpiresAtUtc { get; set; }
}

public sealed class DeskDelegatePickupRow
{
    public Guid PublicId { get; set; }
    public string ItemCode { get; set; } = "";
    public string Delegate { get; set; } = "";
    public string Resident { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed record ResidentDelegateRows(IReadOnlyList<DelegatePickupRow> Pickups, IReadOnlyList<DelegateDelayRow> Delays);

/// <summary>Methods taking a relationship key get it from <see cref="ContextAsync"/>; the resident's and the desk's methods test ownership in the statement itself.</summary>
public interface IFamilyDelegateStore
{
    /// <summary>The person's own DELEGATE or EMERGENCY relationship in force (the one named, or the oldest), limited to the roles asked for.</summary>
    Task<DelegateContext?> ContextAsync(long userKey, Guid? relationshipId, IReadOnlyList<string> roles, DateOnly today, DateTime nowUtc, CancellationToken ct);
    Task<DelegateStampRow> StampsAsync(long residentProfileKey, CancellationToken ct);
    Task<IReadOnlyList<DelegatePickupRow>> PickupsAsync(long relationshipKey, CancellationToken ct);
    Task<DelegateDelayRow?> DelayAsync(long relationshipKey, CancellationToken ct);
    /// <summary>Replaces any report already open.</summary>
    Task ReportDelayAsync(long relationshipKey, string reasonCode, DateOnly expectedDate, int expectedMinute, DateTime nowUtc, CancellationToken ct);
    Task<bool> WithdrawDelayAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct);
    Task<DelegateContactRow?> ContactAsync(long relationshipKey, CancellationToken ct);
    Task StartVerificationAsync(long relationshipKey, string phone, string code, DateTime expiresUtc, CancellationToken ct);
    /// <summary>False when the code is wrong, out of date or has been tried too often; a wrong try is counted.</summary>
    Task<bool> ConfirmVerificationAsync(long relationshipKey, string code, int maxAttempts, DateTime nowUtc, CancellationToken ct);

    Task<ResidentDelegateRows> ResidentAsync(long userKey, CancellationToken ct);
    /// <summary>False when the resident has no such delegate with the pickup topic, or that item is already waiting.</summary>
    Task<bool> NamePickupAsync(long userKey, Guid relationshipId, string itemCode, string code, DateTime expiresUtc, DateTime nowUtc, CancellationToken ct);
    Task<bool> WithdrawPickupAsync(long userKey, Guid pickupId, CancellationToken ct);

    /// <summary>The pickups waiting at the front desk's own property. Null when the account has no front desk assignment.</summary>
    Task<IReadOnlyList<DeskDelegatePickupRow>?> DeskPickupsAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records that this staff member handed the item over. Null when the code matches nothing waiting at their property.</summary>
    Task<Guid?> ReleasePickupAsync(long userKey, string code, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilyDelegateStore(IDbConnectionFactory db) : IFamilyDelegateStore
{
    // The resident's own delegates, for the resident's statements.
    private const string ResidentShares = """
        FROM app.fnResidentSelf(@userKey) s
        JOIN app.Relationship r ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode = N'DELEGATE'
        """;

    // A pickup stands only while its access does and the pickup topic is still granted; the desk's property comes from the staff member's own assignment.
    private const string DeskWaiting = """
        FROM app.AppUser su
        JOIN app.Relationship staff ON staff.AppUserKey = su.AppUserKey AND staff.ProductCode = N'living' AND staff.RelationshipCode = N'FRONT_DESK' AND staff.StatusCode = N'ACTIVE'
        CROSS APPLY app.fnAllowedProperty(su.AppUserKey, @nowUtc) al
        JOIN dw.DimResidentAccount ra ON ra.PropertyKey = al.PropertyKey
        JOIN app.ResidentProfile rp ON rp.ResidentAccountKey = ra.ResidentAccountKey
        JOIN app.Relationship r ON r.ResidentProfileKey = rp.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode = N'DELEGATE'
             AND r.StatusCode = N'ACTIVE' AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
        JOIN app.FamilyPickup k ON k.RelationshipKey = r.RelationshipKey AND k.StatusCode = N'OPEN' AND k.ExpiresAtUtc > @nowUtc
        WHERE su.AppUserKey = @userKey
          AND EXISTS(SELECT 1 FROM app.ConsentGrant g WHERE g.RelationshipKey = r.RelationshipKey AND g.TopicCode = N'MOVE_IN_PICKUP' AND g.StatusCode = N'ACTIVE')
        """;

    private async Task<int> ExecuteAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    private async Task<T?> FirstAsync<T>(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    private async Task<IReadOnlyList<T>> ListAsync<T>(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
    }

    public Task<DelegateContext?> ContextAsync(long userKey, Guid? relationshipId, IReadOnlyList<string> roles, DateOnly today, DateTime nowUtc, CancellationToken ct) =>
        FirstAsync<DelegateContext>("""
            SELECT TOP (1) r.RelationshipKey, r.PublicId AS RelationshipId, r.RelationshipCode, r.ResidentProfileKey, ra.PropertyKey, p.PropertyName,
                   (SELECT STRING_AGG(g.TopicCode, N',') FROM app.ConsentGrant g WHERE g.RelationshipKey = r.RelationshipKey AND g.StatusCode = N'ACTIVE') AS Topics
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.RelationshipCode IN @roles AND r.StatusCode = N'ACTIVE'
              AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
              AND (r.EndsAtMoveIn = 0 OR @day <= COALESCE(rp.MoveInDate, DATEADD(DAY, rp.MoveInOffsetDays, @day)))
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, roles, nowUtc, day = today.ToDateTime(TimeOnly.MinValue) }, ct);

    public async Task<DelegateStampRow> StampsAsync(long residentProfileKey, CancellationToken ct) =>
        await FirstAsync<DelegateStampRow>("""
            SELECT (SELECT BookedAtUtc FROM app.MoveInBooking WHERE ResidentProfileKey = @residentProfileKey) AS BookedAtUtc,
                   (SELECT MAX(UpdatedAtUtc) FROM app.ResidentChecklist WHERE ResidentProfileKey = @residentProfileKey) AS ChecklistUpdatedUtc
            """, new { residentProfileKey }, ct) ?? new DelegateStampRow();

    public Task<IReadOnlyList<DelegatePickupRow>> PickupsAsync(long relationshipKey, CancellationToken ct) =>
        ListAsync<DelegatePickupRow>("""
            SELECT TOP (20) PublicId, ItemCode, TaskCode, StatusCode, ExpiresAtUtc, ReleasedAtUtc FROM app.FamilyPickup
            WHERE RelationshipKey = @relationshipKey AND StatusCode <> N'WITHDRAWN' ORDER BY CreatedAtUtc DESC, FamilyPickupKey DESC
            """, new { relationshipKey }, ct);

    public Task<DelegateDelayRow?> DelayAsync(long relationshipKey, CancellationToken ct) =>
        FirstAsync<DelegateDelayRow>("""
            SELECT ReasonCode, ExpectedDate, ExpectedMinute, CreatedAtUtc FROM app.FamilyArrivalDelay
            WHERE RelationshipKey = @relationshipKey AND WithdrawnAtUtc IS NULL
            """, new { relationshipKey }, ct);

    public Task ReportDelayAsync(long relationshipKey, string reasonCode, DateOnly expectedDate, int expectedMinute, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            UPDATE app.FamilyArrivalDelay SET WithdrawnAtUtc = @nowUtc WHERE RelationshipKey = @relationshipKey AND WithdrawnAtUtc IS NULL;
            INSERT INTO app.FamilyArrivalDelay(RelationshipKey, ReasonCode, ExpectedDate, ExpectedMinute, CreatedAtUtc)
            VALUES(@relationshipKey, @reasonCode, @date, @expectedMinute, @nowUtc);
            COMMIT TRANSACTION;
            """, new { relationshipKey, reasonCode, date = expectedDate.ToDateTime(TimeOnly.MinValue), expectedMinute, nowUtc }, ct);

    public async Task<bool> WithdrawDelayAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync("UPDATE app.FamilyArrivalDelay SET WithdrawnAtUtc = @nowUtc WHERE RelationshipKey = @relationshipKey AND WithdrawnAtUtc IS NULL",
            new { relationshipKey, nowUtc }, ct) > 0;

    public Task<DelegateContactRow?> ContactAsync(long relationshipKey, CancellationToken ct) =>
        FirstAsync<DelegateContactRow>("""
            SELECT ContactPhone, VerifiedAtUtc, PendingPhone, PendingCode, PendingExpiresAtUtc FROM app.FamilyContactVerification WHERE RelationshipKey = @relationshipKey
            """, new { relationshipKey }, ct);

    public Task StartVerificationAsync(long relationshipKey, string phone, string code, DateTime expiresUtc, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE app.FamilyContactVerification SET PendingPhone = @phone, PendingCode = @code, PendingExpiresAtUtc = @expiresUtc, Attempts = 0 WHERE RelationshipKey = @relationshipKey;
            IF @@ROWCOUNT = 0 INSERT INTO app.FamilyContactVerification(RelationshipKey, PendingPhone, PendingCode, PendingExpiresAtUtc) VALUES(@relationshipKey, @phone, @code, @expiresUtc);
            """, new { relationshipKey, phone, code, expiresUtc }, ct);

    public async Task<bool> ConfirmVerificationAsync(long relationshipKey, string code, int maxAttempts, DateTime nowUtc, CancellationToken ct)
    {
        const string live = "RelationshipKey = @relationshipKey AND PendingCode IS NOT NULL AND PendingExpiresAtUtc > @nowUtc AND Attempts < @maxAttempts";
        var args = new { relationshipKey, code, maxAttempts, nowUtc };
        var confirmed = await ExecuteAsync($"""
            UPDATE app.FamilyContactVerification
            SET ContactPhone = PendingPhone, VerifiedAtUtc = @nowUtc, PendingPhone = NULL, PendingCode = NULL, PendingExpiresAtUtc = NULL, Attempts = 0
            WHERE {live} AND PendingCode = @code
            """, args, ct) > 0;
        if (!confirmed) await ExecuteAsync($"UPDATE app.FamilyContactVerification SET Attempts = Attempts + 1 WHERE {live}", args, ct);
        return confirmed;
    }

    public async Task<ResidentDelegateRows> ResidentAsync(long userKey, CancellationToken ct)
    {
        var pickups = await ListAsync<DelegatePickupRow>($"""
            SELECT TOP (50) k.PublicId, r.PublicId AS ShareId, k.ItemCode, k.StatusCode, k.ExpiresAtUtc, k.ReleasedAtUtc
            {ResidentShares}
            JOIN app.FamilyPickup k ON k.RelationshipKey = r.RelationshipKey AND k.StatusCode <> N'WITHDRAWN'
            ORDER BY k.CreatedAtUtc DESC, k.FamilyPickupKey DESC
            """, new { userKey }, ct);
        var delays = await ListAsync<DelegateDelayRow>($"""
            SELECT TOP (20) u.DisplayName AS Person, d.ReasonCode, d.ExpectedDate, d.ExpectedMinute, d.CreatedAtUtc
            {ResidentShares}
            JOIN app.AppUser u ON u.AppUserKey = r.AppUserKey
            JOIN app.FamilyArrivalDelay d ON d.RelationshipKey = r.RelationshipKey AND d.WithdrawnAtUtc IS NULL
            WHERE r.StatusCode = N'ACTIVE'
            ORDER BY d.CreatedAtUtc DESC
            """, new { userKey }, ct);
        return new ResidentDelegateRows(pickups, delays);
    }

    public async Task<bool> NamePickupAsync(long userKey, Guid relationshipId, string itemCode, string code, DateTime expiresUtc, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync($"""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            UPDATE k SET StatusCode = N'WITHDRAWN'
            {ResidentShares}
            JOIN app.FamilyPickup k ON k.RelationshipKey = r.RelationshipKey AND k.ItemCode = @itemCode AND k.StatusCode = N'OPEN' AND k.ExpiresAtUtc <= @nowUtc
            WHERE r.PublicId = @relationshipId;
            INSERT INTO app.FamilyPickup(RelationshipKey, ItemCode, TaskCode, ExpiresAtUtc, CreatedAtUtc)
            SELECT r.RelationshipKey, @itemCode, @code, @expiresUtc, @nowUtc
            {ResidentShares}
            WHERE r.PublicId = @relationshipId AND r.StatusCode = N'ACTIVE' AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND EXISTS(SELECT 1 FROM app.ConsentGrant g WHERE g.RelationshipKey = r.RelationshipKey AND g.TopicCode = N'MOVE_IN_PICKUP' AND g.StatusCode = N'ACTIVE')
              AND NOT EXISTS(SELECT 1 FROM app.FamilyPickup k WITH (UPDLOCK, HOLDLOCK) WHERE k.RelationshipKey = r.RelationshipKey AND k.ItemCode = @itemCode AND k.StatusCode = N'OPEN');
            COMMIT TRANSACTION;
            """, new { userKey, relationshipId, itemCode, code, expiresUtc, nowUtc }, ct) > 0;

    public async Task<bool> WithdrawPickupAsync(long userKey, Guid pickupId, CancellationToken ct) =>
        await ExecuteAsync($"""
            UPDATE k SET StatusCode = N'WITHDRAWN'
            {ResidentShares}
            JOIN app.FamilyPickup k ON k.RelationshipKey = r.RelationshipKey
            WHERE k.PublicId = @pickupId AND k.StatusCode = N'OPEN'
            """, new { userKey, pickupId }, ct) > 0;

    public async Task<IReadOnlyList<DeskDelegatePickupRow>?> DeskPickupsAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        var desk = await FirstAsync<int?>("""
            SELECT TOP (1) 1 FROM app.Relationship WHERE AppUserKey = @userKey AND ProductCode = N'living' AND RelationshipCode = N'FRONT_DESK' AND StatusCode = N'ACTIVE'
            """, new { userKey }, ct);
        if (desk is null) return null;
        return await ListAsync<DeskDelegatePickupRow>($"""
            SELECT TOP (50) k.PublicId, k.ItemCode, du.DisplayName AS [Delegate], ru.DisplayName AS Resident, n.UnitCode, k.ExpiresAtUtc
            {DeskWaiting.Replace("WHERE su.AppUserKey = @userKey", """
                JOIN app.AppUser du ON du.AppUserKey = r.AppUserKey
                JOIN app.AppUser ru ON ru.AppUserKey = rp.AppUserKey
                JOIN dw.DimUnit n ON n.UnitKey = ra.UnitKey
                WHERE su.AppUserKey = @userKey
                """)}
            ORDER BY k.ExpiresAtUtc, k.FamilyPickupKey
            """, new { userKey, nowUtc }, ct);
    }

    public async Task<Guid?> ReleasePickupAsync(long userKey, string code, DateTime nowUtc, CancellationToken ct) =>
        await FirstAsync<Guid?>($"""
            UPDATE k SET StatusCode = N'RELEASED', ReleasedAtUtc = @nowUtc, ReleasedByUserKey = @userKey
            OUTPUT inserted.PublicId
            {DeskWaiting} AND k.TaskCode = @code
            """, new { userKey, code, nowUtc }, ct);
}
