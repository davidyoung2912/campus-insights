using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Ownership vehicle reads. A vehicle is reachable only through an OWNERSHIP_VEHICLE grant (<c>app.fnAllowedVehicle</c>): region, property and portfolio access never reach it. Amounts come from
/// <c>sem.fnOwnershipPosition</c>; the ratios are computed by <see cref="InvestorCalculator"/>. Internal keys are joined on and never returned.
/// </summary>
public interface IInvestorStore
{
    Task<IReadOnlyList<VehicleFact>> FactsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct);
}

public sealed class DapperInvestorStore(IDbConnectionFactory db) : IInvestorStore
{
    public async Task<IReadOnlyList<VehicleFact>> FactsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        return (await conn.QueryAsync<VehicleFact>(new CommandDefinition("""
            SELECT v.PublicId AS VehicleId, v.VehicleCode, v.VehicleName, v.VehicleTypeCode AS TypeCode, x.ReportedAsOf,
                   CAST(x.CommittedAmount AS DECIMAL(19,4)) AS Committed, CAST(x.ContributedAmount AS DECIMAL(19,4)) AS Contributed, x.CurrencyCode,
                   CAST(x.IncomeDistributed AS DECIMAL(19,4)) AS IncomeDistributed, CAST(x.CapitalDistributed AS DECIMAL(19,4)) AS CapitalDistributed
            FROM app.fnAllowedVehicle(@userKey, @now) av
            JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey = av.OwnershipVehicleKey
            JOIN sem.fnOwnershipPosition(@asOf) x ON x.OwnershipVehicleKey = v.OwnershipVehicleKey
            ORDER BY v.VehicleCode
            """, new { userKey, now, asOf }, cancellationToken: ct))).ToList();
    }
}
