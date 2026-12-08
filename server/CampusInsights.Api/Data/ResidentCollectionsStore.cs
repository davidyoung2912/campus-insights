using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ResidentAccountRow
{
    public long AccountKey { get; set; }
    public Guid AccountId { get; set; }
    public string AccountCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public bool HasGuarantor { get; set; }
    public string? StageCode { get; set; }
    public DateOnly? PromiseDate { get; set; }
    public decimal? PromiseAmount { get; set; }
    public decimal? PendingWriteOff { get; set; }
}

public sealed class WriteOffRow
{
    public Guid WriteOffId { get; set; }
    public string AccountCode { get; set; } = "";
    public decimal Amount { get; set; }
    public string ReasonCode { get; set; } = "";
    public string RequestedByName { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; }
    public long RequesterKey { get; set; }
}

/// <summary>The account keys in here join the charges to their accounts inside the service; they are never serialized.</summary>
public sealed record ResidentLedger(string PropertyName, string? CurrencyCode, IReadOnlyList<ResidentAccountRow> Accounts, IReadOnlyList<ResidentChargeFact> Charges, IReadOnlyList<WriteOffRow> WriteOffs);

public enum CollectionsResult { Ok, NotFound, Conflict, SelfDecision, TooMuch }

public interface IResidentCollectionsStore
{
    Task<ResidentLedger?> LedgerAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    Task<(CollectionsResult Result, Guid? PropertyId)> SetCaseAsync(long userKey, DateTime now, Guid accountId, string stage, DateOnly? promiseDate, decimal? promiseAmount, CancellationToken ct);
    Task<(CollectionsResult Result, Guid? PropertyId, Guid? WriteOffId)> RequestWriteOffAsync(long userKey, DateTime now, DateOnly today, Guid accountId, decimal amount, string reason, CancellationToken ct);
    /// <summary>Approving applies the amount to the oldest open charges, in the same transaction.</summary>
    Task<(CollectionsResult Result, Guid? PropertyId)> DecideWriteOffAsync(long userKey, DateTime now, Guid writeOffId, bool approve, CancellationToken ct);
}

public sealed class DapperResidentCollectionsStore(IDbConnectionFactory db) : IResidentCollectionsStore
{
    private sealed class ChargeRow
    {
        public long AccountKey { get; set; }
        public string ChargeTypeCode { get; set; } = "";
        public DateOnly DueDate { get; set; }
        public decimal Amount { get; set; }
        public decimal PaidAmount { get; set; }
        public DateOnly? PaidDate { get; set; }
        public decimal WrittenOffAmount { get; set; }
    }

    private sealed class AccountRef
    {
        public long ResidentAccountKey { get; set; }
        public Guid PropertyId { get; set; }
    }

    private static Task<AccountRef?> FindAccountAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction? tx, long userKey, DateTime now, Guid accountId, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<AccountRef?>(new CommandDefinition("""
            SELECT a.ResidentAccountKey, p.PublicId AS PropertyId FROM dw.DimResidentAccount a
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE a.PublicId = @accountId
            """, new { userKey, now, accountId }, tx, cancellationToken: ct));

    public async Task<ResidentLedger?> LedgerAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = await VisibleProperty.FindAsync(c, null, userKey, now, propertyId, ct);
        if (p is null) return null;
        var args = new { propertyKey = p.PropertyKey };
        var accounts = (await c.QueryAsync<ResidentAccountRow>(new CommandDefinition("""
            SELECT a.ResidentAccountKey AS AccountKey, a.PublicId AS AccountId, a.AccountCode, u.UnitCode, a.HasGuarantor, k.StageCode, k.PromiseDate, k.PromiseAmount, w.Amount AS PendingWriteOff
            FROM dw.DimResidentAccount a JOIN dw.DimUnit u ON u.UnitKey = a.UnitKey
            LEFT JOIN app.CollectionCase k ON k.ResidentAccountKey = a.ResidentAccountKey
            LEFT JOIN app.WriteOffRequest w ON w.ResidentAccountKey = a.ResidentAccountKey AND w.StatusCode = N'PENDING'
            WHERE a.PropertyKey = @propertyKey
            """, args, cancellationToken: ct))).ToList();
        var charges = (await c.QueryAsync<ChargeRow>(new CommandDefinition("""
            SELECT ResidentAccountKey AS AccountKey, ChargeTypeCode, DueDate, Amount, PaidAmount, PaidDate, WrittenOffAmount FROM app.ResidentCharge WHERE PropertyKey = @propertyKey
            """, args, cancellationToken: ct))).Select(r => new ResidentChargeFact(r.AccountKey, r.ChargeTypeCode, r.DueDate, r.Amount, r.PaidAmount, r.PaidDate, r.WrittenOffAmount)).ToList();
        var writeOffs = (await c.QueryAsync<WriteOffRow>(new CommandDefinition("""
            SELECT w.PublicId AS WriteOffId, a.AccountCode, w.Amount, w.ReasonCode, u.DisplayName AS RequestedByName, w.RequestedAtUtc, w.RequestedByUserKey AS RequesterKey
            FROM app.WriteOffRequest w JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = w.ResidentAccountKey JOIN app.AppUser u ON u.AppUserKey = w.RequestedByUserKey
            WHERE a.PropertyKey = @propertyKey AND w.StatusCode = N'PENDING' ORDER BY w.RequestedAtUtc
            """, args, cancellationToken: ct))).ToList();
        foreach (var w in writeOffs) w.RequestedAtUtc = DateTime.SpecifyKind(w.RequestedAtUtc, DateTimeKind.Utc);
        return new ResidentLedger(p.PropertyName, p.CurrencyCode, accounts, charges, writeOffs);
    }

    public async Task<(CollectionsResult Result, Guid? PropertyId)> SetCaseAsync(long userKey, DateTime now, Guid accountId, string stage, DateOnly? promiseDate, decimal? promiseAmount, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAccountAsync(c, tx, userKey, now, accountId, ct);
        if (a is null) return (CollectionsResult.NotFound, null);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CollectionCase SET StageCode = @stage, PromiseDate = @promiseDate, PromiseAmount = @promiseAmount, UpdatedByUserKey = @userKey, UpdatedAtUtc = @now WHERE ResidentAccountKey = @key;
            IF @@ROWCOUNT = 0 INSERT INTO app.CollectionCase(ResidentAccountKey, StageCode, PromiseDate, PromiseAmount, UpdatedByUserKey, UpdatedAtUtc) VALUES(@key, @stage, @promiseDate, @promiseAmount, @userKey, @now);
            """, new { key = a.ResidentAccountKey, stage, promiseDate, promiseAmount, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return (CollectionsResult.Ok, a.PropertyId);
    }

    public async Task<(CollectionsResult Result, Guid? PropertyId, Guid? WriteOffId)> RequestWriteOffAsync(long userKey, DateTime now, DateOnly today, Guid accountId, decimal amount, string reason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAccountAsync(c, tx, userKey, now, accountId, ct);
        if (a is null) return (CollectionsResult.NotFound, null, null);
        var owed = await c.ExecuteScalarAsync<decimal>(new CommandDefinition("""
            SELECT COALESCE(SUM(Amount - PaidAmount - WrittenOffAmount), 0) FROM app.ResidentCharge WHERE ResidentAccountKey = @key AND DueDate < @today
            """, new { key = a.ResidentAccountKey, today }, tx, cancellationToken: ct));
        if (amount > owed) return (CollectionsResult.TooMuch, null, null);
        try
        {
            var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
                DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
                INSERT INTO app.WriteOffRequest(ResidentAccountKey, Amount, ReasonCode, StatusCode, RequestedByUserKey, RequestedAtUtc) OUTPUT inserted.PublicId INTO @out
                VALUES(@key, @amount, @reason, N'PENDING', @userKey, @now);
                SELECT PublicId FROM @out;
                """, new { key = a.ResidentAccountKey, amount, reason, userKey, now }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return (CollectionsResult.Ok, a.PropertyId, id);
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return (CollectionsResult.Conflict, null, null);
        }
    }

    private sealed class WriteOffRef
    {
        public long WriteOffRequestKey { get; set; }
        public long ResidentAccountKey { get; set; }
        public Guid PropertyId { get; set; }
        public long RequesterKey { get; set; }
        public decimal Amount { get; set; }
    }

    public async Task<(CollectionsResult Result, Guid? PropertyId)> DecideWriteOffAsync(long userKey, DateTime now, Guid writeOffId, bool approve, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var w = await c.QuerySingleOrDefaultAsync<WriteOffRef?>(new CommandDefinition("""
            SELECT w.WriteOffRequestKey, w.ResidentAccountKey, p.PublicId AS PropertyId, w.RequestedByUserKey AS RequesterKey, w.Amount
            FROM app.WriteOffRequest w JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = w.ResidentAccountKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE w.PublicId = @writeOffId
            """, new { userKey, now, writeOffId }, tx, cancellationToken: ct));
        if (w is null) return (CollectionsResult.NotFound, null);
        if (w.RequesterKey == userKey) return (CollectionsResult.SelfDecision, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.WriteOffRequest SET StatusCode = @status, DecidedByUserKey = @userKey, DecidedAtUtc = @now WHERE WriteOffRequestKey = @key AND StatusCode = N'PENDING'
            """, new { status = approve ? "APPROVED" : "REJECTED", userKey, now, key = w.WriteOffRequestKey }, tx, cancellationToken: ct));
        if (rows != 1) return (CollectionsResult.Conflict, null);
        if (approve)
        {
            // Oldest first: each open charge takes as much of the amount as it still owes.
            await c.ExecuteAsync(new CommandDefinition("""
                WITH O AS(SELECT ResidentChargeKey, Amount - PaidAmount - WrittenOffAmount AS Owed,
                                 COALESCE(SUM(Amount - PaidAmount - WrittenOffAmount) OVER(ORDER BY DueDate, ResidentChargeKey ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING), 0) AS Before
                          FROM app.ResidentCharge WHERE ResidentAccountKey = @account AND Amount - PaidAmount - WrittenOffAmount > 0)
                UPDATE x SET WrittenOffAmount = x.WrittenOffAmount + CASE WHEN @amount - O.Before >= O.Owed THEN O.Owed ELSE @amount - O.Before END
                FROM app.ResidentCharge x JOIN O ON O.ResidentChargeKey = x.ResidentChargeKey WHERE @amount > O.Before
                """, new { account = w.ResidentAccountKey, amount = w.Amount }, tx, cancellationToken: ct));
        }
        await tx.CommitAsync(ct);
        return (CollectionsResult.Ok, w.PropertyId);
    }
}
