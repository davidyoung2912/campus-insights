using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>What qualifies a metric answer: its status, the freshness of the dataset behind it, and the plain-language warnings (never empty when data is missing).</summary>
public sealed record AnalyticsQuality(MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings);

public sealed record PropertyLeasing(LeasingPaceRow Row, LeasingMetricSet Metrics);

public sealed record LeasingSummaryResult(DateOnly AsOf, AcademicYearRef Year, string TermTypeCode, LeasingMetricSet Metrics, IReadOnlyList<PropertyLeasing> Properties,
    int PropertiesInScope, int PropertiesWithData, AnalyticsQuality Quality);

public sealed record LeasingPaceResult(DateOnly AsOf, AcademicYearRef Year, string TermTypeCode, IReadOnlyList<PacePoint> Points, int PropertiesInScope, int PropertiesWithData,
    AnalyticsQuality Quality, IReadOnlyList<PaceCurveRow>? Snapshots = null);

public sealed record PropertyFunnel(FunnelRow Row, FunnelMetricSet Metrics);

public sealed record FunnelResult(DateOnly AsOf, DateOnly From, DateOnly To, FunnelMetricSet Metrics, IReadOnlyList<PropertyFunnel> Properties, long EligibleProspects, long EligibleApplications,
    AnalyticsQuality Quality);

public sealed record StageAging(StageAgingRow Row, MetricValue Average);

public sealed record StageAgingResult(DateOnly AsOf, DateOnly From, DateOnly To, IReadOnlyList<StageAging> Stages, int PropertiesInScope, AnalyticsQuality Quality);

public sealed record PropertyCancellations(CancellationRow Row, CancellationSet Metrics);

public sealed record CancellationResult(DateOnly AsOf, AcademicYearRef Year, string TermTypeCode, CancellationSet Metrics, IReadOnlyList<PropertyCancellations> Properties, int PropertiesInScope,
    AnalyticsQuality Quality);

public interface ILeasingService
{
    Task<AcademicYearRef?> ResolveYearAsync(Guid? academicYearId, string termTypeCode, DateOnly asOf, CancellationToken ct);
    Task<LeasingSummaryResult> SummaryAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, OccupancyFilter filter, CancellationToken ct);
    Task<LeasingPaceResult> PaceAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, OccupancyFilter filter, CancellationToken ct);

    Task<IReadOnlyList<LeaseSigningRow>> SigningsAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, OccupancyFilter filter, CancellationToken ct);
    Task<FunnelResult> FunnelAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
    Task<StageAgingResult> StageAgingAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
    Task<CancellationResult> CancellationsAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, DateOnly? executedFrom, DateOnly? executedTo, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store, computes with <see cref="LeasingCalculator"/>, and qualifies each result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class LeasingService(ILeasingStore store, IReferenceStore reference, IClock clock) : ILeasingService
{
    private const string LeasingDataset = "LEASING";

    public Task<AcademicYearRef?> ResolveYearAsync(Guid? academicYearId, string termTypeCode, DateOnly asOf, CancellationToken ct) => store.ResolveYearAsync(academicYearId, termTypeCode, asOf, ct);

    public async Task<LeasingSummaryResult> SummaryAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, OccupancyFilter filter, CancellationToken ct)
    {
        var rows = await store.PaceAsync(userKey, clock.UtcNow, asOf, year.AcademicYearId, termTypeCode, filter, ct);
        var withData = rows.Where(r => r.HasData).ToList();
        var stale = withData.Count(r => IsStale(r.PaceSnapshotDate!.Value, asOf));
        var quality = await QualityAsync(MetricRegistry.SyntheticCertified, rows.Count, withData.Count, stale, Warnings(rows.Count, withData.Count, stale), ct);
        var warnings = quality.Warnings.ToList();
        if (rows.Count == 0) warnings.Add("No property in scope has this academic term.");
        warnings.AddRange(withData.Where(r => r.NetLeasedBeds != r.Net).Select(r => $"{r.PropertyCode}: stored net leased beds differ from gross less cancelled; the definition (gross less cancelled) is used."));
        warnings.AddRange(withData.Where(r => r.BasisBeds == 0).Select(r => $"{r.PropertyCode}: no target rentable beds, so pace has no value."));
        return new LeasingSummaryResult(asOf, year, termTypeCode, LeasingCalculator.Pace(withData),
            rows.Select(r => new PropertyLeasing(r, LeasingCalculator.Pace(r))).ToList(), rows.Count, withData.Count, quality with { Warnings = warnings });
    }

    public async Task<LeasingPaceResult> PaceAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, OccupancyFilter filter, CancellationToken ct)
    {
        var data = await store.PaceCurveAsync(userKey, clock.UtcNow, asOf, year.AcademicYearId, termTypeCode, filter, ct);
        var inScope = await store.PropertiesInScopeAsync(userKey, clock.UtcNow, filter, ct);
        var latest = data.Current.GroupBy(r => r.PropertyId).Select(g => g.Max(r => r.SnapshotDate)).ToList();
        var stale = latest.Count(d => IsStale(d, asOf));
        var quality = await QualityAsync(MetricRegistry.SyntheticCertified, inScope, latest.Count, stale, Warnings(inScope, latest.Count, stale), ct);
        var warnings = quality.Warnings.ToList();
        if (data.Prior.Count == 0) warnings.Add("No prior academic year has pace snapshots for this term type, so there is no prior-year comparison.");
        return new LeasingPaceResult(asOf, year, termTypeCode, LeasingCalculator.Curve(data), inScope, latest.Count, quality with { Warnings = warnings }, data.Current);
    }

    public Task<IReadOnlyList<LeaseSigningRow>> SigningsAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, OccupancyFilter filter, CancellationToken ct) =>
        store.SigningsAsync(userKey, clock.UtcNow, asOf, year.AcademicYearId, termTypeCode, filter, ct);

    public async Task<FunnelResult> FunnelAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var rows = await store.FunnelAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var warnings = new List<string>();
        long eligibleProspects = rows.Sum(r => (long)r.EligibleProspects), eligibleApplications = rows.Sum(r => (long)r.EligibleApplications);
        var prospects = rows.Sum(r => (long)r.UniqueProspects);
        if (eligibleProspects < prospects)
            warnings.Add($"{prospects - eligibleProspects} prospects are still inside the {LeasingParameters.LeadToApplicationWindowDays}-day conversion window and are left out of lead-to-application conversion.");
        if (eligibleApplications == 0 && rows.Count > 0)
            warnings.Add($"No application in the cohort has completed its {LeasingParameters.ApplicationToLeaseWindowDays}-day window, so application-to-lease conversion has no value.");
        var quality = await QualityAsync(MetricRegistry.SyntheticCertified, rows.Count, rows.Count, 0, warnings, ct);
        return new FunnelResult(asOf, from, to, LeasingCalculator.Funnel(rows), rows.Select(r => new PropertyFunnel(r, LeasingCalculator.Funnel(r))).ToList(),
            eligibleProspects, eligibleApplications, quality);
    }

    public async Task<StageAgingResult> StageAgingAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var rows = await store.StageAgingAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var inScope = await store.PropertiesInScopeAsync(userKey, clock.UtcNow, filter, ct);
        var warnings = new List<string>();
        if (rows.Count == 0) warnings.Add("No application stage transition has completed for this scope and period.");
        var quality = await QualityAsync(MetricRegistry.SyntheticCertified, inScope, rows.Count == 0 ? 0 : inScope, 0, warnings, ct);
        return new StageAgingResult(asOf, from, to, rows.Select(r => new StageAging(r, LeasingCalculator.AverageDays(r))).ToList(), inScope, quality);
    }

    public async Task<CancellationResult> CancellationsAsync(long userKey, DateOnly asOf, AcademicYearRef year, string termTypeCode, DateOnly? executedFrom, DateOnly? executedTo,
        OccupancyFilter filter, CancellationToken ct)
    {
        var rows = await store.CancellationsAsync(userKey, clock.UtcNow, asOf, year.AcademicYearId, termTypeCode, executedFrom ?? new DateOnly(1900, 1, 1), executedTo ?? asOf, filter, ct);
        var set = LeasingCalculator.Cancellations(rows);
        var warnings = new List<string>();
        if (set.ImmatureExecuted > 0)
            warnings.Add($"{set.ImmatureExecuted} executed agreements are inside the {LeasingParameters.CancellationWindowDays}-day cancellation window and are left out of the rate; the cohort is incomplete.");
        if (rows.Count > 0 && set.MatureExecuted == 0) warnings.Add("No executed agreement in scope has completed the cancellation window, so the rate has no value.");
        // An incomplete cohort is provisional (docs/02 LEA-015); the resolver reads that from a certification that is not a certified one.
        var certification = set.ImmatureExecuted > 0 ? "PROVISIONAL" : MetricRegistry.SyntheticCertified;
        var quality = await QualityAsync(certification, rows.Count, rows.Count, 0, warnings, ct);
        return new CancellationResult(asOf, year, termTypeCode, set, rows.Select(r => new PropertyCancellations(r, LeasingCalculator.Cancellations(r))).ToList(), rows.Count, quality);
    }

    private async Task<AnalyticsQuality> QualityAsync(string certification, int inScope, int withData, int stale, IReadOnlyList<string> warnings, CancellationToken ct)
    {
        var freshness = await reference.FreshnessAsync(LeasingDataset, ct);
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(certification, freshness.Status, inScope, withData, stale));
        return new AnalyticsQuality(status, freshness, warnings);
    }

    private static bool IsStale(DateOnly snapshot, DateOnly asOf) => asOf.DayNumber - snapshot.DayNumber > LeasingParameters.MaxPaceSnapshotAgeDays;

    private static List<string> Warnings(int inScope, int withData, int stale)
    {
        var warnings = new List<string>();
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no pace snapshot on or before the as-of date and are not in the totals.");
        if (stale > 0) warnings.Add($"{stale} properties have a pace snapshot older than {LeasingParameters.MaxPaceSnapshotAgeDays} days before the as-of date.");
        return warnings;
    }
}
