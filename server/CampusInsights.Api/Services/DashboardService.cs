using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>A composite dashboard with the single quality (status, freshness, warnings) of everything it was built from.</summary>
public sealed record DashboardResult(DashboardData Data, AnalyticsQuality Quality, bool HasValue, int PropertiesInScope);

/// <param name="Cohort">The funnel and stage-aging period, already validated.</param>
public sealed record DashboardRequest(DateOnly AsOf, AcademicYearRef Year, string TermTypeCode, OccupancyFilter Filter, (DateOnly From, DateOnly To) Cohort, ScopeContext Scope, int TrendMonths = DashboardParameters.TrendMonths);

public interface IDashboardService
{
    Task<DashboardResult> LeasingAsync(long userKey, DashboardRequest r, CancellationToken ct);
    Task<DashboardResult> RegionalAsync(long userKey, DashboardRequest r, CancellationToken ct);
    Task<DashboardResult> PropertyAsync(long userKey, DashboardRequest r, CancellationToken ct);
    Task<DashboardResult> ExecutiveAsync(long userKey, DashboardRequest r, DashboardExtras extras, CancellationToken ct);
    Task<DashboardResult> OperationsAsync(long userKey, DashboardRequest r, DashboardExtras extras, CancellationToken ct);
}

/// <summary>
/// Composes the leasing and occupancy services into page-level dashboards (one request per page, not one per widget). It adds no calculation and no data access of its own,
/// so scope is enforced exactly where the services enforce it (the approved targets are read for the caller's allowed properties only). The reads run one after another: the services share one scoped database connection per request.
/// </summary>
public sealed class DashboardService(ILeasingService leasing, IOccupancyService occupancy, ITargetStore targets, IClock clock, IRenewalService renewals) : IDashboardService
{
    public async Task<DashboardResult> LeasingAsync(long userKey, DashboardRequest r, CancellationToken ct)
    {
        var summary = await leasing.SummaryAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var pace = await leasing.PaceAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var funnel = await leasing.FunnelAsync(userKey, r.AsOf, r.Cohort.From, r.Cohort.To, r.Filter, ct);
        var aging = await leasing.StageAgingAsync(userKey, r.AsOf, r.Cohort.From, r.Cohort.To, r.Filter, ct);
        var cancellations = await leasing.CancellationsAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, null, null, r.Filter, ct);
        var occ = await occupancy.OccupancyAsync(userKey, r.AsOf, r.Filter, ct);
        var trend = await occupancy.TrendAsync(userKey, r.AsOf, TrendFrom(r.AsOf, r.TrendMonths), r.AsOf, r.Filter, ct);
        var signings = await leasing.SigningsAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var inputs = new DashboardInputs(r.AsOf, r.TermTypeCode, summary, occ, pace, trend, funnel, aging, cancellations, Signings: signings);
        return Result(await TargetedAsync(userKey, r, DashboardBuilder.Leasing(inputs, r.Scope), occ, null, ct), summary.PropertiesInScope, summary.Metrics.LeasingPace.HasValue,
            summary.Quality, pace.Quality, funnel.Quality, aging.Quality, cancellations.Quality, Quality(occ.Status, occ.Freshness, occ.Warnings), Quality(trend.Status, trend.Freshness, trend.Warnings));
    }

    public async Task<DashboardResult> RegionalAsync(long userKey, DashboardRequest r, CancellationToken ct)
    {
        var summary = await leasing.SummaryAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var cancellations = await leasing.CancellationsAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, null, null, r.Filter, ct);
        var occ = await occupancy.OccupancyAsync(userKey, r.AsOf, r.Filter, ct);
        var trend = await occupancy.TrendAsync(userKey, r.AsOf, TrendFrom(r.AsOf, r.TrendMonths), r.AsOf, r.Filter, ct);
        var preleasing = await occupancy.PreleasingAsync(userKey, r.AsOf, r.Year.AcademicYearId, r.TermTypeCode, r.Filter, ct);
        var renewal = await renewals.RenewalsAsync(userKey, r.AsOf, r.Filter, ct);
        var inputs = new DashboardInputs(r.AsOf, r.TermTypeCode, summary, occ, Trend: trend, Cancellations: cancellations, Preleasing: preleasing, Renewals: renewal);
        return Result(await TargetedAsync(userKey, r, DashboardBuilder.Regional(inputs, r.Scope), occ, preleasing, ct), summary.PropertiesInScope, summary.Metrics.LeasingPace.HasValue,
            summary.Quality, cancellations.Quality, Quality(occ.Status, occ.Freshness, occ.Warnings), Quality(trend.Status, trend.Freshness, trend.Warnings),
            Quality(preleasing.Status, preleasing.Freshness, preleasing.Warnings),
            renewal.Quality);
    }

    public async Task<DashboardResult> PropertyAsync(long userKey, DashboardRequest r, CancellationToken ct)
    {
        if (r.Filter.PropertyId is null) throw ApiException.Invalid("propertyId is required.");
        var summary = await leasing.SummaryAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        // An out-of-scope or unknown property matches nothing: 404, the same as a property that does not exist.
        if (summary.PropertiesInScope == 0) throw ApiException.NotFound();
        var pace = await leasing.PaceAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var funnel = await leasing.FunnelAsync(userKey, r.AsOf, r.Cohort.From, r.Cohort.To, r.Filter, ct);
        var cancellations = await leasing.CancellationsAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, null, null, r.Filter, ct);
        var occ = await occupancy.OccupancyAsync(userKey, r.AsOf, r.Filter, ct);
        var trend = await occupancy.TrendAsync(userKey, r.AsOf, TrendFrom(r.AsOf, r.TrendMonths), r.AsOf, r.Filter, ct);
        var inputs = new DashboardInputs(r.AsOf, r.TermTypeCode, summary, occ, pace, trend, funnel, null, cancellations);
        var name = summary.Properties.FirstOrDefault()?.Row.PropertyName;
        var scope = r.Scope with { PropertyName = name };
        return Result(await TargetedAsync(userKey, r, DashboardBuilder.Property(inputs, scope), occ, null, ct), summary.PropertiesInScope, summary.Metrics.LeasingPace.HasValue || occ.Metrics.PhysicalOccupancy.HasValue,
            summary.Quality, pace.Quality, funnel.Quality, cancellations.Quality, Quality(occ.Status, occ.Freshness, occ.Warnings), Quality(trend.Status, trend.Freshness, trend.Warnings));
    }

    public async Task<DashboardResult> ExecutiveAsync(long userKey, DashboardRequest r, DashboardExtras extras, CancellationToken ct)
    {
        var summary = await leasing.SummaryAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var cancellations = await leasing.CancellationsAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, null, null, r.Filter, ct);
        var occ = await occupancy.OccupancyAsync(userKey, r.AsOf, r.Filter, ct);
        var trend = await occupancy.TrendAsync(userKey, r.AsOf, TrendFrom(r.AsOf, r.TrendMonths), r.AsOf, r.Filter, ct);
        var inputs = new DashboardInputs(r.AsOf, r.TermTypeCode, summary, occ, Trend: trend, Cancellations: cancellations, Extras: extras);
        return Result(await TargetedAsync(userKey, r, DashboardBuilder.Executive(inputs, r.Scope), occ, null, ct), summary.PropertiesInScope, summary.Metrics.LeasingPace.HasValue || occ.Metrics.PhysicalOccupancy.HasValue,
            summary.Quality, cancellations.Quality, Quality(occ.Status, occ.Freshness, occ.Warnings), Quality(trend.Status, trend.Freshness, trend.Warnings));
    }

    public async Task<DashboardResult> OperationsAsync(long userKey, DashboardRequest r, DashboardExtras extras, CancellationToken ct)
    {
        var summary = await leasing.SummaryAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, r.Filter, ct);
        var cancellations = await leasing.CancellationsAsync(userKey, r.AsOf, r.Year, r.TermTypeCode, null, null, r.Filter, ct);
        var occ = await occupancy.OccupancyAsync(userKey, r.AsOf, r.Filter, ct);
        var trend = await occupancy.TrendAsync(userKey, r.AsOf, TrendFrom(r.AsOf, r.TrendMonths), r.AsOf, r.Filter, ct);
        var preleasing = await occupancy.PreleasingAsync(userKey, r.AsOf, r.Year.AcademicYearId, r.TermTypeCode, r.Filter, ct);
        var inputs = new DashboardInputs(r.AsOf, r.TermTypeCode, summary, occ, Trend: trend, Cancellations: cancellations, Preleasing: preleasing, Extras: extras);
        return Result(await TargetedAsync(userKey, r, DashboardBuilder.Operations(inputs, r.Scope), occ, preleasing, ct), summary.PropertiesInScope, summary.Metrics.LeasingPace.HasValue || occ.Metrics.PhysicalOccupancy.HasValue,
            summary.Quality, cancellations.Quality, Quality(occ.Status, occ.Freshness, occ.Warnings), Quality(trend.Status, trend.Freshness, trend.Warnings),
            Quality(preleasing.Status, preleasing.Freshness, preleasing.Warnings));
    }

    /// <summary>The dashboard with the year's approved annual targets on its physical occupancy and preleasing cards.</summary>
    private async Task<DashboardData> TargetedAsync(long userKey, DashboardRequest r, DashboardData data, OccupancyResult occ, PreleasingResult? preleasing, CancellationToken ct)
    {
        var approved = await targets.ApprovedAsync(userKey, clock.UtcNow, r.Year.AcademicYearCode, ct);
        var byProperty = approved.ToDictionary(t => (t.PropertyId, t.MetricCode), t => t.TargetValue);
        TargetPart Part(Guid id, MetricValue v) => new(v.Numerator, v.Denominator, byProperty.TryGetValue((id, v.MetricCode), out var t) ? t : null);
        data = Yardsticks.WithTargets(data, MetricRegistry.PhysicalOccupancy, occ.Properties.Select(p => Part(p.PropertyId, p.Metrics.PhysicalOccupancy)).ToList());
        if (preleasing is not null)
            data = Yardsticks.WithTargets(data, MetricRegistry.PreleasingPercentage, preleasing.Properties.Select(p => Part(p.Row.PropertyId, p.Value)).ToList());
        return data;
    }

    /// <summary>The trend window: the last <paramref name="months"/> months ending on the as-of date (12 gives the usual first month, 11 months back).</summary>
    private static DateOnly TrendFrom(DateOnly asOf, int months) => asOf.AddMonths(1 - months);

    private static AnalyticsQuality Quality(MetricStatus status, DataFreshness freshness, IReadOnlyList<string> warnings) => new(status, freshness, warnings);

    private static DashboardResult Result(DashboardData data, int inScope, bool hasValue, params AnalyticsQuality[] parts) =>
        new(data, Merge(parts), hasValue, inScope);

    // ---- Merging quality ------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>The page is only as good as its weakest part: the worst status and freshness win, and every warning is kept once.</summary>
    public static AnalyticsQuality Merge(IReadOnlyList<AnalyticsQuality> parts)
    {
        var status = parts.Select(p => p.Status).MaxBy(s => Severity(s));
        var freshness = parts.Select(p => p.Freshness).MaxBy(f => Rank(f.Status))!;
        return new AnalyticsQuality(status, freshness, parts.SelectMany(p => p.Warnings).Distinct(StringComparer.Ordinal).ToList());
    }

    private static int Severity(MetricStatus s) => s switch
    {
        MetricStatus.Failed => 5,
        MetricStatus.Stale => 4,
        MetricStatus.Partial => 3,
        MetricStatus.Provisional => 2,
        MetricStatus.Current => 1,
        _ => 0,
    };

    private static int Rank(string status) => status switch
    {
        DataStatuses.Unavailable => 4,
        DataStatuses.Stale => 3,
        DataStatuses.Partial => 2,
        DataStatuses.Uncertified => 1,
        _ => 0,
    };
}
