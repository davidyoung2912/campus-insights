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
}

public sealed record FamilyMoneyRows(FamilyRelationshipRow Relationship, IReadOnlyList<FamilyChargeRow> Charges);

public interface IFamilyMoneyStore
{
    /// <summary>The person's own family relationship in force at <paramref name="nowUtc"/> (the one named, or the oldest) and the charges that relationship may see for the resident it is about. None when there is no such relationship.</summary>
    Task<FamilyMoneyRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records the authority's confirmation for a charge that is still due, only through the person's own relationship of the charge's kind. False when nothing matched.</summary>
    Task<bool> PayAsync(long userKey, Guid relationshipId, Guid chargeId, string confirmationReference, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilyMoneyStore(IDbConnectionFactory db) : IFamilyMoneyStore
{
    public async Task<FamilyMoneyRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rel = await c.QuerySingleOrDefaultAsync<(long Profile, Guid PublicId, string Code, string? Property)?>(new CommandDefinition("""
            SELECT TOP (1) r.ResidentProfileKey, r.PublicId, r.RelationshipCode, p.PropertyName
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
            SELECT PublicId, ChargeCode, Amount, DueDate, StatusCode, PaidAtUtc, ConfirmationReference FROM app.FamilyCharge
            WHERE ResidentProfileKey = @profile AND RelationshipCode = @code ORDER BY CASE StatusCode WHEN N'DUE' THEN 0 ELSE 1 END, DueDate, FamilyChargeKey
            """, new { profile = x.Profile, code = x.Code }, cancellationToken: ct))).ToList();
        return new FamilyMoneyRows(new FamilyRelationshipRow { PublicId = x.PublicId, RelationshipCode = x.Code, PropertyName = x.Property }, charges);
    }

    public async Task<bool> PayAsync(long userKey, Guid relationshipId, Guid chargeId, string confirmationReference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE c SET StatusCode = N'PAID', PaidAtUtc = @nowUtc, PaidByUserKey = @userKey, ConfirmationReference = @confirmationReference
            FROM app.FamilyCharge c
            JOIN app.Relationship r ON r.ResidentProfileKey = c.ResidentProfileKey AND r.RelationshipCode = c.RelationshipCode AND r.AppUserKey = @userKey AND r.ProductCode = N'family'
                 AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND r.PublicId = @relationshipId
            WHERE c.PublicId = @chargeId AND c.StatusCode = N'DUE'
            """, new { userKey, relationshipId, chargeId, confirmationReference, nowUtc }, cancellationToken: ct));
        return changed > 0;
    }
}
