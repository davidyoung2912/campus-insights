using Dapper;

namespace CampusInsights.Api.Data;

public sealed class FamilyChargeRow
{
    public Guid PublicId { get; set; }
    public string ChargeCode { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime? PaidAtUtc { get; set; }
    public string? ConfirmationReference { get; set; }
    public string? StatementReference { get; set; }
    /// <summary>The state of the latest payment made for this charge, if any.</summary>
    public string? PaymentStatusCode { get; set; }
}

public sealed record FamilyMoneyRows(FamilyRelationshipRow Relationship, IReadOnlyList<FamilyChargeRow> Charges);

public interface IFamilyMoneyStore
{
    /// <summary>The person's own family relationship in force at <paramref name="nowUtc"/> (the one named, or the oldest) and the charges that relationship may see for the resident it is about. None when there is no such relationship.</summary>
    Task<FamilyMoneyRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records the authority's confirmation for a charge that is still due, only through the person's own relationship of the charge's kind. False when nothing matched.</summary>
    Task<bool> PayAsync(long userKey, Guid relationshipId, Guid chargeId, string confirmationReference, string transactionReference, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records a declined payment for a charge that is still due; the charge does not change. False when nothing matched.</summary>
    Task<bool> DeclineAsync(long userKey, Guid relationshipId, Guid chargeId, string transactionReference, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilyMoneyStore(IDbConnectionFactory db) : IFamilyMoneyStore
{
    public async Task<FamilyMoneyRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rel = await c.QuerySingleOrDefaultAsync<(long Profile, Guid PublicId, string Code, string? Property, DateTime? GuarantyEnd, DateTime? PayerExpiry)?>(new CommandDefinition($"""
            SELECT TOP (1) r.ResidentProfileKey, r.PublicId, r.RelationshipCode, p.PropertyName, {FamilyGuarantySql.EndDate} AS GuarantyEnd, {FamilyPayerSql.ExpiryDate} AS PayerExpiry
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (rel is null) return null;
        var x = rel.Value;
        // A relationship sees only the charges raised for its own kind, so a payer never sees the guarantor's deposit and the reverse.
        var charges = (await c.QueryAsync<FamilyChargeRow>(new CommandDefinition("""
            SELECT f.PublicId, f.ChargeCode, f.Amount, f.DueDate, f.StatusCode, f.PaidAtUtc, f.ConfirmationReference, f.StatementReference,
                   (SELECT TOP (1) a.StatusCode FROM app.FamilyPaymentAttempt a WHERE a.FamilyChargeKey = f.FamilyChargeKey ORDER BY a.CreatedAtUtc DESC, a.FamilyPaymentAttemptKey DESC) AS PaymentStatusCode
            FROM app.FamilyCharge f
            WHERE f.ResidentProfileKey = @profile AND f.RelationshipCode = @code ORDER BY CASE f.StatusCode WHEN N'DUE' THEN 0 ELSE 1 END, f.DueDate, f.FamilyChargeKey
            """, new { profile = x.Profile, code = x.Code }, cancellationToken: ct))).ToList();
        return new FamilyMoneyRows(new FamilyRelationshipRow { PublicId = x.PublicId, RelationshipCode = x.Code, PropertyName = x.Property, GuarantyEndDate = x.GuarantyEnd, PayerExpiryDate = x.PayerExpiry }, charges);
    }

    public async Task<bool> PayAsync(long userKey, Guid relationshipId, Guid chargeId, string confirmationReference, string transactionReference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The charge and its payment record change together. A charge with a payment still being confirmed is not paid again.
        return await c.ExecuteScalarAsync<int>(new CommandDefinition($"""
            SET XACT_ABORT ON;
            SET NOCOUNT ON;
            BEGIN TRANSACTION;
            DECLARE @changed TABLE(FamilyChargeKey BIGINT, RelationshipKey BIGINT, Amount DECIMAL(12,2));
            UPDATE c SET StatusCode = N'PAID', PaidAtUtc = @nowUtc, PaidByUserKey = @userKey, ConfirmationReference = @confirmationReference
            OUTPUT inserted.FamilyChargeKey, r.RelationshipKey, inserted.Amount INTO @changed
            {PayableSql};
            INSERT INTO app.FamilyPaymentAttempt(RelationshipKey, FamilyChargeKey, ReferenceCode, ConfirmationReference, Amount, StatusCode, CreatedAtUtc, UpdatedAtUtc)
            SELECT RelationshipKey, FamilyChargeKey, @transactionReference, @confirmationReference, Amount, N'SUCCEEDED', @nowUtc, @nowUtc FROM @changed;
            COMMIT TRANSACTION;
            SELECT COUNT(*) FROM @changed;
            """, new { userKey, relationshipId, chargeId, confirmationReference, transactionReference, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> DeclineAsync(long userKey, Guid relationshipId, Guid chargeId, string transactionReference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            INSERT INTO app.FamilyPaymentAttempt(RelationshipKey, FamilyChargeKey, ReferenceCode, Amount, StatusCode, CreatedAtUtc, UpdatedAtUtc)
            SELECT r.RelationshipKey, c.FamilyChargeKey, @transactionReference, c.Amount, N'DECLINED', @nowUtc, @nowUtc
            {PayableSql}
            """, new { userKey, relationshipId, chargeId, transactionReference, nowUtc }, cancellationToken: ct)) > 0;
    }

    /// <summary>A charge the person may pay now, through their own relationship of the charge's kind.</summary>
    private const string PayableSql = """
        FROM app.FamilyCharge c
        JOIN app.Relationship r ON r.ResidentProfileKey = c.ResidentProfileKey AND r.RelationshipCode = c.RelationshipCode AND r.AppUserKey = @userKey AND r.ProductCode = N'family'
             AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND r.PublicId = @relationshipId
        WHERE c.PublicId = @chargeId AND c.StatusCode = N'DUE'
          AND NOT EXISTS(SELECT 1 FROM app.FamilyPaymentAttempt p WHERE p.FamilyChargeKey = c.FamilyChargeKey AND p.StatusCode = N'PENDING')
        """;
}
