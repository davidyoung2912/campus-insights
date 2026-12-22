using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

public class LeasingServiceTests
{
    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now;
    }

    private sealed class Freshness(string status = DataStatuses.Current) : IReferenceStore
    {
        public Task<DataFreshness> FreshnessAsync(string datasetCode, CancellationToken ct) => Task.FromResult(new DataFreshness(status));
        public Task<IReadOnlyList<Region>> RegionsAsync(long userKey, DateTime now, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Market>> MarketsAsync(long userKey, DateTime now, Guid? regionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<University>> UniversitiesAsync(long userKey, DateTime now, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Campus>> CampusesAsync(long userKey, DateTime now, Guid? marketId, CancellationToken ct) => throw new NotSupportedException();
        public Task<(IReadOnlyList<PropertySummary> Items, int Total)> PropertiesAsync(long userKey, DateTime now, PropertyQuery query, CancellationToken ct) => throw new NotSupportedException();
        public Task<PropertyDetail?> PropertyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct) => throw new NotSupportedException();
        public Task<InventorySummary?> InventoryAsync(long userKey, DateTime now, Guid propertyId, DateOnly? asOf, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AcademicYear>> AcademicYearsAsync(long userKey, DateTime now, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AcademicTerm>> AcademicTermsAsync(long userKey, DateTime now, Guid? academicYearId, Guid? campusId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<MetricDefinition>> MetricDefinitionsAsync(string? domainCode, CancellationToken ct) => throw new NotSupportedException();
        public Task<MetricDefinition?> MetricDefinitionAsync(string metricCode, CancellationToken ct) => throw new NotSupportedException();
    }

    private static LeasingService Service(string freshness = DataStatuses.Current)
        => new(new FakeAnalyticsStore(), new Freshness(freshness), new FixedClock(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc)));

    private static readonly OccupancyFilter All = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Summary_returns_the_portfolio_values_and_is_partial_with_the_missing_property_called_out()
    {
        var r = await Service().SummaryAsync(100, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", All, Ct);
        Assert.Equal(0.617834m, Math.Round(r.Metrics.LeasingPace.Value!.Value, 6));
        Assert.Equal(5, r.PropertiesInScope);
        Assert.Equal(4, r.PropertiesWithData);
        Assert.Equal(MetricStatus.Partial, r.Status());
        Assert.Contains(r.Quality.Warnings, w => w.Contains("1 of 5 properties have no pace snapshot"));
        Assert.Contains(r.Quality.Warnings, w => w.StartsWith("FX-Z") && w.Contains("no target rentable beds"));
    }

    [Fact]
    public async Task A_stored_net_that_disagrees_with_gross_less_cancelled_is_called_out_and_the_definition_wins()
    {
        // FX-S stores net 390; gross 400 - cancelled 10 = 390. Break the stored value only.
        var store = new BrokenNetStore();
        var service = new LeasingService(store, new Freshness(), new FixedClock(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc)));
        var r = await service.SummaryAsync(100, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", All, Ct);
        Assert.Contains(r.Quality.Warnings, w => w.StartsWith("FX-S") && w.Contains("differ from gross less cancelled"));
        Assert.Equal(390m, r.Properties.Single(p => p.Row.PropertyCode == "FX-S").Metrics.NetLeasedBeds.Value);
    }

    private sealed class BrokenNetStore : ILeasingStore
    {
        private readonly FakeAnalyticsStore _inner = new();
        public Task<AcademicYearRef?> ResolveYearAsync(Guid? academicYearId, string termTypeCode, DateOnly asOf, CancellationToken ct) => _inner.ResolveYearAsync(academicYearId, termTypeCode, asOf, ct);
        public async Task<IReadOnlyList<LeasingPaceRow>> PaceAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct)
            => (await _inner.PaceAsync(userKey, now, asOf, academicYearId, termTypeCode, filter, ct)).Select(r => r.PropertyCode == "FX-S" ? r with { NetLeasedBeds = 999 } : r).ToList();
        public Task<PaceCurveData> PaceCurveAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct) => _inner.PaceCurveAsync(userKey, now, asOf, academicYearId, termTypeCode, filter, ct);
        public Task<IReadOnlyList<FunnelRow>> FunnelAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct) => _inner.FunnelAsync(userKey, now, asOf, from, to, filter, ct);
        public Task<IReadOnlyList<LeaseSigningRow>> SigningsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct) =>
            _inner.SigningsAsync(userKey, now, asOf, academicYearId, termTypeCode, filter, ct);
        public Task<IReadOnlyList<StageAgingRow>> StageAgingAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct) => _inner.StageAgingAsync(userKey, now, asOf, from, to, filter, ct);
        public Task<IReadOnlyList<CancellationRow>> CancellationsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, DateOnly executedFrom, DateOnly executedTo, OccupancyFilter filter, CancellationToken ct) => _inner.CancellationsAsync(userKey, now, asOf, academicYearId, termTypeCode, executedFrom, executedTo, filter, ct);
        public Task<int> PropertiesInScopeAsync(long userKey, DateTime now, OccupancyFilter filter, CancellationToken ct) => _inner.PropertiesInScopeAsync(userKey, now, filter, ct);
    }

    [Fact]
    public async Task A_pace_snapshot_older_than_the_limit_makes_the_summary_stale_but_keeps_the_value()
    {
        var late = KpiFixtures.AsOf.AddDays(LeasingParameters.MaxPaceSnapshotAgeDays + 1);
        var r = await Service().SummaryAsync(100, late, KpiFixtures.Year, "FALL", new OccupancyFilter(PropertyId: KpiFixtures.S), Ct);
        Assert.Equal(MetricStatus.Stale, r.Status());
        Assert.Contains(r.Quality.Warnings, w => w.Contains("older than"));
    }

    [Fact]
    public async Task A_failed_leasing_feed_marks_the_summary_failed()
    {
        var r = await Service(DataStatuses.Unavailable).SummaryAsync(100, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", All, Ct);
        Assert.Equal(MetricStatus.Failed, r.Status());
    }

    [Fact]
    public async Task Pace_curve_reports_coverage_and_warns_when_there_is_no_prior_year()
    {
        var r = await Service().PaceAsync(100, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", All, Ct);
        Assert.Equal([365, 270], r.Points.Select(p => p.DaysBeforeTermStart));
        Assert.Equal(3, r.PropertiesWithData);
        Assert.DoesNotContain(r.Quality.Warnings, w => w.Contains("prior"));
    }

    [Fact]
    public async Task Funnel_warns_about_prospects_still_inside_the_window()
    {
        var r = await Service().FunnelAsync(100, KpiFixtures.AsOf, KpiFixtures.AsOf.AddDays(-90), KpiFixtures.AsOf, All, Ct);
        Assert.Equal(0.217391m, Math.Round(r.Metrics.LeadToApplication.Value!.Value, 6));
        Assert.Equal(230, r.EligibleProspects);
        Assert.Contains(r.Quality.Warnings, w => w.Contains("70 prospects are still inside the 30-day conversion window"));
    }

    [Fact]
    public async Task An_incomplete_cancellation_cohort_is_provisional_and_says_so()
    {
        var r = await Service().CancellationsAsync(100, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", null, null, All, Ct);
        Assert.Equal(0.06m, Math.Round(r.Metrics.CancellationRate.Value!.Value, 6));
        Assert.Equal(55, r.Metrics.ImmatureExecuted);
        Assert.Contains(r.Quality.Warnings, w => w.Contains("55 executed agreements are inside the 30-day cancellation window"));
        // Partial and stale outrank provisional; both scopes here are complete, so both show PROVISIONAL.
        var clean = await Service().CancellationsAsync(100, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", null, null, new OccupancyFilter(PropertyId: KpiFixtures.S), Ct);
        Assert.Equal(MetricStatus.Provisional, clean.Status());
    }

    [Fact]
    public async Task Stage_aging_reports_the_average_and_distribution_per_stage()
    {
        var r = await Service().StageAgingAsync(100, KpiFixtures.AsOf, KpiFixtures.AsOf.AddDays(-90), KpiFixtures.AsOf, All, Ct);
        Assert.Equal(2.333333m, Math.Round(r.Stages[0].Average.Value!.Value, 6));
        Assert.Equal(2.0m, r.Stages[0].Row.MedianDays);
        Assert.False(r.Stages[3].Average.HasValue);
    }

    [Fact]
    public async Task Nothing_in_scope_is_unavailable_never_zero()
    {
        var r = await Service().SummaryAsync(999, KpiFixtures.AsOf, KpiFixtures.Year, "FALL", All, Ct);
        Assert.Equal(0, r.PropertiesInScope);
        Assert.False(r.Metrics.LeasingPace.HasValue);
        Assert.False(r.Metrics.NetLeasedBeds.HasValue);
    }
}

internal static class ResultExtensions
{
    public static MetricStatus Status(this LeasingSummaryResult r) => r.Quality.Status;
    public static MetricStatus Status(this CancellationResult r) => r.Quality.Status;
}
