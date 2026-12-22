using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>The academic year a leasing answer is about: the one requested, or the default (see <see cref="ILeasingStore.ResolveYearAsync"/>).</summary>
public sealed record AcademicYearRef(Guid AcademicYearId, string AcademicYearCode);

/// <summary>
/// Leasing reads. Every query starts from the caller's allowed properties (<see cref="ScopeSql"/>), so an out-of-scope property is never read, and returns counts
/// only; the ratios are computed by <see cref="LeasingCalculator"/>. Date arithmetic lives in the <c>sem</c> functions (<c>fnLeasingPaceAsOf</c>, <c>fnLeasingPaceCurve</c>, <c>fnLeasingFunnel</c>,
/// <c>fnApplicationStageTransitions</c>, <c>fnLeaseCancellationCohort</c>). The window lengths come from <see cref="LeasingParameters"/>.
/// </summary>
public interface ILeasingStore
{
    /// <summary>
    /// The requested academic year, or null when it does not exist. With no id requested: the academic year of the next term of this type that starts after the
    /// as-of date, else the latest one that has the term type; null when no term has that type.
    /// </summary>
    Task<AcademicYearRef?> ResolveYearAsync(Guid? academicYearId, string termTypeCode, DateOnly asOf, CancellationToken ct);

    /// <summary>One row for every in-scope active property whose campus has the term, with its latest pace snapshot and the matched prior-year snapshot.</summary>
    Task<IReadOnlyList<LeasingPaceRow>> PaceAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct);

    /// <summary>Every pace snapshot of the term: the current year up to the as-of date, and all of the prior academic year.</summary>
    Task<PaceCurveData> PaceCurveAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct);

    /// <summary>One row for every in-scope active property: funnel counts for prospects first inquiring, and applications created, between the dates.</summary>
    Task<IReadOnlyList<FunnelRow>> FunnelAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);

    /// <summary>One row per stage that has completed transitions, for applications created between the dates, completed on or before the as-of date.</summary>
    Task<IReadOnlyList<StageAgingRow>> StageAgingAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);

    /// <summary>One row for every in-scope active property: its executed lease cohort for the term, split into mature and not yet mature.</summary>
    Task<IReadOnlyList<CancellationRow>> CancellationsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, DateOnly executedFrom, DateOnly executedTo,
        OccupancyFilter filter, CancellationToken ct);

    Task<int> PropertiesInScopeAsync(long userKey, DateTime now, OccupancyFilter filter, CancellationToken ct);

    /// <summary>Executed agreements by day and floor plan for the selected academic year and the one before it.</summary>
    Task<IReadOnlyList<LeaseSigningRow>> SigningsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperLeasingStore(IDbConnectionFactory db) : ILeasingStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    private const string YearKey = "DECLARE @yearKey BIGINT = (SELECT AcademicYearKey FROM dw.DimAcademicYear WHERE PublicId = @academicYearId);";

    private static object Args(long userKey, DateTime now, OccupancyFilter f, object extra)
    {
        var p = new DynamicParameters(extra);
        p.AddDynamicParams(new { userKey, now, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId });
        return p;
    }

    public async Task<AcademicYearRef?> ResolveYearAsync(Guid? academicYearId, string termTypeCode, DateOnly asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<AcademicYearRef>(new CommandDefinition("""
            DECLARE @key BIGINT = CASE WHEN @academicYearId IS NOT NULL
                THEN (SELECT AcademicYearKey FROM dw.DimAcademicYear WHERE PublicId = @academicYearId)
                ELSE COALESCE((SELECT TOP(1) AcademicYearKey FROM dw.DimAcademicTerm WHERE TermTypeCode = @termTypeCode AND StartDate > @asOf ORDER BY StartDate),
                              (SELECT TOP(1) AcademicYearKey FROM dw.DimAcademicTerm WHERE TermTypeCode = @termTypeCode ORDER BY StartDate DESC)) END;
            SELECT PublicId AS AcademicYearId, AcademicYearCode FROM dw.DimAcademicYear WHERE AcademicYearKey = @key;
            """, new { academicYearId, termTypeCode, asOf }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<LeasingPaceRow>> PaceAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LeasingPaceRow>(new CommandDefinition($"""
            {YearKey}
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, l.TermStartDate, l.PaceSnapshotDate, CAST(l.DaysBeforeTermStart AS INT) AS DaysBeforeTermStart,
                   CAST(l.TargetBeds AS INT) AS TargetBeds, CAST(l.BasisBeds AS INT) AS BasisBeds, CAST(l.GrossLeasedBeds AS INT) AS GrossLeasedBeds,
                   CAST(l.CancelledBeds AS INT) AS CancelledBeds, CAST(l.NetLeasedBeds AS INT) AS NetLeasedBeds, CAST(l.ExecutedLeaseCount AS INT) AS ExecutedLeaseCount,
                   l.PriorSnapshotDate, CAST(l.PriorNetLeasedBeds AS INT) AS PriorNetLeasedBeds, CAST(l.PriorTargetBeds AS INT) AS PriorTargetBeds
            {ScopedProperties}
            JOIN sem.fnLeasingPaceAsOf(@asOf, @yearKey, @termTypeCode) l ON l.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, Args(userKey, now, f, new { asOf, academicYearId, termTypeCode }), cancellationToken: ct))).ToList();
    }

    public async Task<PaceCurveData> PaceCurveAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = Args(userKey, now, f, new { asOf, academicYearId, termTypeCode });
        const string columns = """
            SELECT p.PublicId AS PropertyId, pc.SnapshotDate, CAST(pc.DaysBeforeTermStart AS INT) AS DaysBeforeTermStart, CAST(pc.TargetBeds AS INT) AS TargetBeds,
                   CAST(pc.BasisBeds AS INT) AS BasisBeds, CAST(pc.GrossLeasedBeds AS INT) AS GrossLeasedBeds, CAST(pc.CancelledBeds AS INT) AS CancelledBeds,
                   CAST(pc.NetLeasedBeds AS INT) AS NetLeasedBeds
            """;
        var current = (await c.QueryAsync<PaceCurveRow>(new CommandDefinition($"""
            {YearKey}
            {columns}
            {ScopedProperties}
            JOIN sem.fnLeasingPaceCurve(@yearKey, @termTypeCode) pc ON pc.PropertyKey = p.PropertyKey
            WHERE {Filters} AND pc.SnapshotDate <= @asOf
            """, args, cancellationToken: ct))).ToList();
        // The prior academic year is the latest one that starts before this one; with none, the function returns no rows (a NULL key matches nothing).
        var prior = (await c.QueryAsync<PaceCurveRow>(new CommandDefinition($"""
            {YearKey}
            DECLARE @priorKey BIGINT = (SELECT TOP(1) y.AcademicYearKey FROM dw.DimAcademicYear y
                                        WHERE y.StartDate < (SELECT StartDate FROM dw.DimAcademicYear WHERE AcademicYearKey = @yearKey) ORDER BY y.StartDate DESC);
            {columns}
            {ScopedProperties}
            JOIN sem.fnLeasingPaceCurve(@priorKey, @termTypeCode) pc ON pc.PropertyKey = p.PropertyKey
            WHERE {Filters}
            """, args, cancellationToken: ct))).ToList();
        return new PaceCurveData(current, prior);
    }

    public async Task<IReadOnlyList<FunnelRow>> FunnelAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<FunnelRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName,
                   x.UniqueProspects, x.InquiryEvents, x.EligibleProspects, x.ProspectsWithApplication, x.EligibleApplications, x.ApplicationsWithLease, x.ToursCompleted
            {ScopedProperties}
            JOIN sem.fnLeasingFunnel(@from, @to, @asOf, @leadWindow, @appWindow) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, Args(userKey, now, f, new { asOf, from, to, leadWindow = LeasingParameters.LeadToApplicationWindowDays, appWindow = LeasingParameters.ApplicationToLeaseWindowDays }),
            cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<StageAgingRow>> StageAgingAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<StageAgingRow>(new CommandDefinition($"""
            WITH Done AS (
                SELECT t.StageCode, t.StageName, t.StageSequence, t.Days
                FROM sem.fnApplicationStageTransitions(@from, @to, @asOf) t
                JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
                {ScopeSql.AllowedJoins}
                WHERE {Filters}
            )
            SELECT q.StageCode, q.StageName, q.StageSequence, COUNT(*) AS Transitions, SUM(q.Days) AS TotalDays,
                   CAST(MAX(q.Median) AS DECIMAL(19,6)) AS MedianDays, CAST(MAX(q.P90) AS DECIMAL(19,6)) AS P90Days,
                   CAST(MIN(q.Days) AS DECIMAL(19,6)) AS MinDays, CAST(MAX(q.P25) AS DECIMAL(19,6)) AS P25Days, CAST(MAX(q.P75) AS DECIMAL(19,6)) AS P75Days,
                   CAST(MAX(q.Days) AS DECIMAL(19,6)) AS MaxDays
            FROM (SELECT d.*, PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY d.Days) OVER (PARTITION BY d.StageCode) AS Median,
                             PERCENTILE_CONT(0.9) WITHIN GROUP (ORDER BY d.Days) OVER (PARTITION BY d.StageCode) AS P90,
                             PERCENTILE_CONT(0.25) WITHIN GROUP (ORDER BY d.Days) OVER (PARTITION BY d.StageCode) AS P25,
                             PERCENTILE_CONT(0.75) WITHIN GROUP (ORDER BY d.Days) OVER (PARTITION BY d.StageCode) AS P75
                  FROM Done d) q
            GROUP BY q.StageCode, q.StageName, q.StageSequence
            ORDER BY q.StageSequence
            """, Args(userKey, now, f, new { asOf, from, to }), cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<CancellationRow>> CancellationsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, DateOnly executedFrom,
        DateOnly executedTo, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CancellationRow>(new CommandDefinition($"""
            {YearKey}
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName,
                   x.MatureExecuted, x.MatureCancelled, x.ImmatureExecuted, x.MatureExecutedBeds, x.MatureCancelledBeds
            {ScopedProperties}
            JOIN sem.fnLeaseCancellationCohort(@asOf, @yearKey, @termTypeCode, @executedFrom, @executedTo, @window) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, Args(userKey, now, f, new { asOf, academicYearId, termTypeCode, executedFrom, executedTo, window = LeasingParameters.CancellationWindowDays }),
            cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<LeaseSigningRow>> SigningsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LeaseSigningRow>(new CommandDefinition($"""
            {YearKey}
            DECLARE @priorKey BIGINT = (SELECT TOP(1) y.AcademicYearKey FROM dw.DimAcademicYear y
                                        WHERE y.StartDate < (SELECT StartDate FROM dw.DimAcademicYear WHERE AcademicYearKey = @yearKey) ORDER BY y.StartDate DESC);
            SELECT p.PublicId AS PropertyId, d.DateValue AS ExecutedDate, t.StartDate AS TermStartDate, ISNULL(plans.FloorPlanName, N'Not assigned') AS FloorPlanName,
                   COUNT(*) AS Leases, CAST(CASE WHEN t.AcademicYearKey = @priorKey THEN 1 ELSE 0 END AS BIT) AS IsPrior
            {ScopedProperties}
            JOIN dw.FactLeaseAgreement l ON l.PropertyKey = p.PropertyKey
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.AcademicYearKey IN (@yearKey, @priorKey) AND t.TermTypeCode = @termTypeCode
            JOIN dw.DimDate d ON d.DateKey = l.ExecutedDateKey AND d.DateValue <= @asOf
            OUTER APPLY (SELECT TOP(1) fp.FloorPlanName
                         FROM dw.BridgeLeaseSpaceAllocation al
                         LEFT JOIN dw.DimBed b ON b.BedKey = al.BedKey
                         JOIN dw.DimUnit u ON u.UnitKey = COALESCE(al.UnitKey, b.UnitKey)
                         JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = u.FloorPlanKey
                         WHERE al.LeaseKey = l.LeaseKey
                         ORDER BY al.LeaseSpaceAllocationKey) plans
            WHERE {Filters}
              AND NOT EXISTS (SELECT 1 FROM dw.FactLeaseEvent e JOIN dw.DimDate ed ON ed.DateKey = e.EventDateKey
                              WHERE e.LeaseKey = l.LeaseKey AND e.EventTypeCode = N'LEASE_CANCELLED' AND ed.DateValue <= @asOf)
            GROUP BY p.PublicId, d.DateValue, t.StartDate, plans.FloorPlanName, t.AcademicYearKey
            """, Args(userKey, now, f, new { asOf, academicYearId, termTypeCode }), cancellationToken: ct))).ToList();
    }

    public async Task<int> PropertiesInScopeAsync(long userKey, DateTime now, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) {ScopedProperties} WHERE {Filters}", Args(userKey, now, f, new { }), cancellationToken: ct));
    }
}
