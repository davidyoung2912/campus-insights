using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Capital project reads. A project is reachable only through a grant of its own scope type (<c>app.fnAllowedProject</c>): region, property and portfolio access never reach it. Queries return
/// amounts and dates only; the variances are computed by <see cref="DevelopmentCalculator"/>. Internal keys are joined on and never returned.
/// </summary>
public interface IDevelopmentStore
{
    Task<DevelopmentFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperDevelopmentStore(IDbConnectionFactory db) : IDevelopmentStore
{
    private const string Scoped = """
        FROM app.fnAllowedProject(@userKey, @now) ap
        JOIN dw.DimProject pr ON pr.ProjectKey = ap.ProjectKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
        LEFT JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
        LEFT JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
        LEFT JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
        """;

    private const string Filters = """
        (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId)
          AND (@campusId IS NULL OR c.PublicId = @campusId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
        """;

    public async Task<DevelopmentFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };

        var projects = (await conn.QueryAsync<ProjectFact>(new CommandDefinition($"""
            SELECT pr.PublicId AS ProjectId, pr.ProjectCode, pr.ProjectName, p.PublicId AS PropertyId, ISNULL(p.PropertyCode, N'') AS PropertyCode, ISNULL(p.PropertyName, N'') AS PropertyName,
                   x.ProjectTypeCode AS TypeCode, x.ProjectStatusCode AS StatusCode, x.BaselineStartDate AS BaselineStart, x.BaselineEndDate AS BaselineEnd,
                   CAST(x.ApprovedBudget AS DECIMAL(19,4)) AS ApprovedBudget, CAST(x.SpentCost AS DECIMAL(19,4)) AS SpentCost, CAST(x.CommittedCost AS DECIMAL(19,4)) AS CommittedCost,
                   CAST(x.PendingChange AS DECIMAL(19,4)) AS PendingChange, x.CurrencyCode
            {Scoped}
            JOIN sem.fnCapitalProjects(@asOf) x ON x.ProjectKey = pr.ProjectKey
            WHERE {Filters}
            ORDER BY pr.ProjectCode
            """, args, cancellationToken: ct))).ToList();

        var milestones = (await conn.QueryAsync<MilestoneFact>(new CommandDefinition($"""
            SELECT pr.PublicId AS ProjectId, x.MilestoneCode AS Code, x.MilestoneName AS Name, x.BaselineDate AS Baseline, x.ForecastDate AS Forecast, x.ActualDate AS Actual,
                   x.MilestoneStatusCode AS StatusCode, x.IsCritical
            {Scoped}
            JOIN sem.fnProjectMilestones(@asOf) x ON x.ProjectKey = pr.ProjectKey
            WHERE {Filters}
            ORDER BY pr.ProjectCode, x.BaselineDate, x.MilestoneCode
            """, args, cancellationToken: ct))).ToList();

        return new DevelopmentFacts(projects, milestones);
    }
}
