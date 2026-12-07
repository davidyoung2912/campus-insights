using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the exception and action measures (ENT-001..004). UNTUNED; listed in docs/kpi-fixtures.md section 21.</summary>
public static class EnterpriseParameters
{
    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 1100;

    public const string Basis = "Status is the latest recorded one (there is no status history), exposure is the stated estimate on open exceptions and overlap is not detected, and the first response to an exception is its first status change in the audit trail. Calendar time only.";
}

/// <summary>One property's exception and action counts. Exposure is in the property's currency; minutes are sums.</summary>
public sealed record EnterpriseRow(Guid PropertyId, string CurrencyCode, int OpenExceptions, int OpenWithExposure, decimal OpenExposure, int AcknowledgedCount, long AcknowledgeMinutes, int ResolvedCount,
    long ResolveMinutes, int OpenActionsWithDue, int OverdueActions);

public sealed record EnterpriseFacts(IReadOnlyList<ScopedProperty> Properties, IReadOnlyList<EnterpriseRow> Rows);

public sealed record EnterpriseMetricSet(MetricValue Exposure, MetricValue ActionOverdue, MetricValue TimeToAcknowledge, MetricValue TimeToResolve);

public sealed record EnterprisePropertyResult(ScopedProperty Property, bool HasData, int OpenExceptions, int OpenWithoutEstimate, MetricValue Exposure, int OverdueActions, MetricValue ActionOverdue,
    MetricValue TimeToAcknowledge, MetricValue TimeToResolve);

/// <summary>Exception and action arithmetic, in one place and pure. Every ratio is a ratio of sums; a ratio of nothing is UNAVAILABLE, never 0.</summary>
public static class EnterpriseCalculator
{
    public static EnterpriseMetricSet Metrics(IReadOnlyCollection<EnterpriseRow> rows) =>
        new(MetricValue.Count(MetricRegistry.ExceptionExposure, rows.Sum(r => r.OpenExposure)),
            MetricValue.Ratio(MetricRegistry.ActionOverdueRate, rows.Sum(r => (decimal)r.OverdueActions), rows.Sum(r => (decimal)r.OpenActionsWithDue)),
            MetricValue.Ratio(MetricRegistry.TimeToAcknowledge, rows.Sum(r => (decimal)r.AcknowledgeMinutes) / 60m, rows.Sum(r => (decimal)r.AcknowledgedCount)),
            MetricValue.Ratio(MetricRegistry.TimeToResolve, rows.Sum(r => (decimal)r.ResolveMinutes) / 60m, rows.Sum(r => (decimal)r.ResolvedCount)));

    public static bool HasData(EnterpriseRow r) => r.OpenExceptions + r.AcknowledgedCount + r.ResolvedCount + r.OpenActionsWithDue > 0;

    public static EnterprisePropertyResult Property(ScopedProperty p, IEnumerable<EnterpriseRow> rows)
    {
        var mine = rows.Where(r => r.PropertyId == p.PropertyId).ToList();
        var m = Metrics(mine);
        return new EnterprisePropertyResult(p, mine.Any(HasData), mine.Sum(r => r.OpenExceptions), mine.Sum(r => r.OpenExceptions - r.OpenWithExposure), m.Exposure, mine.Sum(r => r.OverdueActions), m.ActionOverdue,
            m.TimeToAcknowledge, m.TimeToResolve);
    }
}

public interface IEnterpriseStore
{
    Task<EnterpriseFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the caller's allowed properties (<see cref="ScopeSql"/>); counts and sums only, no exception, action or person is identified.</summary>
public sealed class DapperEnterpriseStore(IDbConnectionFactory db) : IEnterpriseStore
{
    public async Task<EnterpriseFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, from, to, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var properties = (await c.QueryAsync<ScopedProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopeSql.ScopedProperties}
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var rows = (await c.QueryAsync<EnterpriseRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode, CAST(x.OpenExceptions AS INT) AS OpenExceptions, CAST(x.OpenWithExposure AS INT) AS OpenWithExposure,
                   CAST(x.OpenExposure AS DECIMAL(19,4)) AS OpenExposure, CAST(x.AcknowledgedCount AS INT) AS AcknowledgedCount, CAST(x.AcknowledgeMinutes AS BIGINT) AS AcknowledgeMinutes,
                   CAST(x.ResolvedCount AS INT) AS ResolvedCount, CAST(x.ResolveMinutes AS BIGINT) AS ResolveMinutes, CAST(x.OpenActionsWithDue AS INT) AS OpenActionsWithDue,
                   CAST(x.OverdueActions AS INT) AS OverdueActions
            {ScopeSql.ScopedProperties}
            JOIN sem.fnExceptionActivity(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        return new EnterpriseFacts(properties, rows);
    }
}

public sealed record EnterpriseResult(DateOnly AsOf, DateOnly From, DateOnly To, string CurrencyCode, EnterpriseMetricSet Metrics, int OpenExceptions, int OpenWithoutEstimate, int OpenActionsWithDue,
    int OverdueActions, int Acknowledged, int Resolved, IReadOnlyList<EnterprisePropertyResult> Properties, int PropertiesInScope, int PropertiesWithData, MetricStatus Status, DataFreshness Freshness,
    IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IEnterpriseService
{
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<EnterpriseResult> AnalyseAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class EnterpriseService(IEnterpriseStore store, IReferenceStore reference, IClock clock) : IEnterpriseService
{
    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-EnterpriseParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > EnterpriseParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {EnterpriseParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<EnterpriseResult> AnalyseAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync("LEASING", ct);
        // One currency per answer; exposure in another is left out and said so, never converted.
        var currency = facts.Rows.Where(r => r.OpenExposure != 0m).GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
        var rows = facts.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var warnings = new List<string> { EnterpriseParameters.Basis };
        if (rows.Count < facts.Rows.Count) warnings.Add($"{facts.Rows.Count - rows.Count} properties report in a currency other than {currency} and are not included; nothing is converted.");
        var properties = facts.Properties.Select(p => EnterpriseCalculator.Property(p, rows)).ToList();
        var withData = properties.Count(p => p.HasData);
        var inScope = facts.Properties.Count;
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no open exceptions, responses, resolutions or dated actions in this view and are not in the figures.");
        var withoutEstimate = rows.Sum(r => r.OpenExceptions - r.OpenWithExposure);
        if (withoutEstimate > 0) warnings.Add($"{withoutEstimate} open exceptions carry no exposure estimate; they are counted, not valued at 0.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new EnterpriseResult(asOf, from, to, currency, EnterpriseCalculator.Metrics(rows), rows.Sum(r => r.OpenExceptions), withoutEstimate, rows.Sum(r => r.OpenActionsWithDue), rows.Sum(r => r.OverdueActions),
            rows.Sum(r => r.AcknowledgedCount), rows.Sum(r => r.ResolvedCount), properties, inScope, withData, status, freshness, warnings, MetricRegistry.Version);
    }
}
