using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Legal obligation register reads. An obligation belongs to an ownership vehicle and is reachable only through an OWNERSHIP_VEHICLE grant (<c>app.fnAllowedVehicle</c>). Counts come from
/// <c>sem.fnLegalObligations</c>; the register rows are read for the detail. Internal keys are joined on and never returned.
/// </summary>
public interface ILegalStore
{
    Task<LegalFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct);
}

public sealed class DapperLegalStore(IDbConnectionFactory db) : ILegalStore
{
    public async Task<LegalFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, horizon = LegalParameters.DueSoonDays };

        var vehicles = (await conn.QueryAsync<LegalVehicleFact>(new CommandDefinition("""
            SELECT v.PublicId AS VehicleId, v.VehicleCode, v.VehicleName, v.VehicleTypeCode AS TypeCode,
                   ISNULL(x.DueToDate, 0) AS DueToDate, ISNULL(x.CompletedToDate, 0) AS CompletedToDate, ISNULL(x.OpenCount, 0) AS OpenCount, ISNULL(x.OverdueCount, 0) AS OverdueCount,
                   ISNULL(x.DueSoonCount, 0) AS DueSoonCount, ISNULL(x.EvidenceIncompleteCount, 0) AS EvidenceIncompleteCount
            FROM app.fnAllowedVehicle(@userKey, @now) av
            JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey = av.OwnershipVehicleKey
            LEFT JOIN sem.fnLegalObligations(@asOf, @horizon) x ON x.OwnershipVehicleKey = v.OwnershipVehicleKey
            ORDER BY v.VehicleCode
            """, args, cancellationToken: ct))).ToList();

        var obligations = (await conn.QueryAsync<LegalObligationFact>(new CommandDefinition("""
            SELECT v.PublicId AS VehicleId, o.ObligationCode AS Code, o.ObligationName AS Name, o.CategoryCode, o.DueDate, o.ObligationStatusCode AS StatusCode, o.EvidenceStatusCode, o.OwnerRoleCode
            FROM app.fnAllowedVehicle(@userKey, @now) av
            JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey = av.OwnershipVehicleKey
            JOIN dw.FactLegalObligation o ON o.OwnershipVehicleKey = v.OwnershipVehicleKey
            ORDER BY v.VehicleCode, o.DueDate, o.ObligationCode
            """, args, cancellationToken: ct))).ToList();

        return new LegalFacts(vehicles, obligations);
    }
}
