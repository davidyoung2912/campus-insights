using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

public class OccupancyServiceTests
{
    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now;
    }

    /// <summary>Returns the fixture rows for user 100 and nothing for anyone else, standing in for the scope join in the real query.</summary>
    private sealed class FixtureOccupancyStore(IReadOnlyList<OccupancyInventoryRow>? inventory = null, IReadOnlyList<PreleasingRow>? preleasing = null) : IOccupancyStore
    {
        public long? LastUserKey { get; private set; }
        public DateOnly? LastAsOf { get; private set; }
        public OccupancyFilter? LastFilter { get; private set; }

        public Task<IReadOnlyList<OccupancyInventoryRow>> InventoryAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct)
        {
            (LastUserKey, LastAsOf, LastFilter) = (userKey, asOf, filter);
            return Task.FromResult<IReadOnlyList<OccupancyInventoryRow>>(userKey == 100 ? inventory ?? KpiFixtures.InventoryRows : []);
        }

        public Task<IReadOnlyList<PreleasingRow>> PreleasingAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PreleasingRow>>(userKey == 100 ? preleasing ?? KpiFixtures.PreleasingRows : []);

        public Task<OccupancyTrendSet> TrendAsync(long userKey, DateTime now, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
            => Task.FromResult(userKey == 100 ? new OccupancyTrendSet(2, KpiFixtures.TrendRows) : new OccupancyTrendSet(0, []));
    }

    private sealed class FreshnessReference(string inventoryStatus = DataStatuses.Current, string leasingStatus = DataStatuses.Current) : IReferenceStore
    {
        public Task<DataFreshness> FreshnessAsync(string datasetCode, CancellationToken ct)
            => Task.FromResult(new DataFreshness(datasetCode == "INVENTORY" ? inventoryStatus : leasingStatus));

        // Only freshness is used by the occupancy service.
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

    private static OccupancyService Service(FixtureOccupancyStore? store = null, FreshnessReference? reference = null)
        => new(store ?? new FixtureOccupancyStore(), reference ?? new FreshnessReference(), new FixedClock(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc)));

    [Fact]
    public async Task Fixture_portfolio_returns_the_hand_calculated_values_and_is_partial()
    {
        var r = await Service().OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(1570m, r.Metrics.RentableBeds.Value);
        Assert.Equal(0.900637m, Math.Round(r.Metrics.PhysicalOccupancy.Value!.Value, 6));
        Assert.Equal(5, r.PropertiesInScope);
        Assert.Equal(4, r.PropertiesWithData);
        Assert.Equal(MetricStatus.Partial, r.Status);
        Assert.Contains(r.Warnings, w => w.Contains("1 of 5 properties have no data"));
        Assert.Equal(MetricRegistry.Version, r.MetricDefinitionVersion);
    }

    [Fact]
    public async Task Per_property_results_include_the_property_without_data_as_unavailable()
    {
        var r = await Service().OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(["FX-A", "FX-N", "FX-S", "FX-W", "FX-Z"], r.Properties.Select(p => p.PropertyCode).Order());
        var none = r.Properties.Single(p => p.PropertyCode == "FX-N");
        Assert.Null(none.SnapshotDate);
        Assert.False(none.Metrics.PhysicalOccupancy.HasValue);
        Assert.Equal(0.97m, r.Properties.Single(p => p.PropertyCode == "FX-S").Metrics.PhysicalOccupancy.Value);
    }

    [Fact]
    public async Task With_all_properties_present_and_healthy_the_status_is_synthetic()
    {
        var store = new FixtureOccupancyStore([KpiFixtures.Strong, KpiFixtures.Average, KpiFixtures.Weak]);
        var r = await Service(store).OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(MetricStatus.Synthetic, r.Status);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public async Task A_user_with_no_properties_in_scope_gets_unavailable_never_zero()
    {
        var r = await Service().OccupancyAsync(999, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(0, r.PropertiesInScope);
        Assert.False(r.Metrics.RentableBeds.HasValue);
        Assert.Equal(UnavailableReason.NoData, r.Metrics.RentableBeds.Reason);
        Assert.Empty(r.Properties);
    }

    [Fact]
    public async Task A_snapshot_more_than_35_days_old_makes_the_result_stale_but_keeps_the_value()
    {
        var old = KpiFixtures.Strong with { SnapshotDate = KpiFixtures.AsOf.AddDays(-36) };
        var r = await Service(new FixtureOccupancyStore([old, KpiFixtures.Average])).OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(MetricStatus.Stale, r.Status);
        Assert.True(r.Metrics.PhysicalOccupancy.HasValue);
        Assert.Contains(r.Warnings, w => w.Contains("older than 35 days"));
        var edge = KpiFixtures.Strong with { SnapshotDate = KpiFixtures.AsOf.AddDays(-35) };
        Assert.Equal(MetricStatus.Synthetic, (await Service(new FixtureOccupancyStore([edge])).OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None)).Status);
    }

    [Fact]
    public async Task A_failed_inventory_feed_marks_the_result_failed()
    {
        var r = await Service(reference: new FreshnessReference(inventoryStatus: DataStatuses.Unavailable)).OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(MetricStatus.Failed, r.Status);
        Assert.Equal(DataStatuses.Unavailable, r.Freshness.Status);
    }

    [Fact]
    public async Task A_bridge_that_does_not_reconcile_is_called_out()
    {
        var broken = KpiFixtures.Weak with { OfflineBeds = 10 }; // 270 + 10 != 300
        var r = await Service(new FixtureOccupancyStore([broken])).OccupancyAsync(100, KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Contains(r.Warnings, w => w.StartsWith("FX-W") && w.Contains("do not equal total physical inventory"));
    }

    [Fact]
    public async Task Caller_scope_and_filters_reach_the_store_unchanged()
    {
        var store = new FixtureOccupancyStore();
        var filter = new OccupancyFilter(PropertyId: KpiFixtures.S);
        await Service(store).OccupancyAsync(100, KpiFixtures.AsOf, filter, CancellationToken.None);
        Assert.Equal(100, store.LastUserKey);
        Assert.Equal(KpiFixtures.AsOf, store.LastAsOf);
        Assert.Equal(filter, store.LastFilter);
    }

    [Fact]
    public async Task Preleasing_portfolio_matches_the_hand_calculation()
    {
        var r = await Service().PreleasingAsync(100, KpiFixtures.AsOf, Guid.NewGuid(), "FALL", new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(0.712102m, Math.Round(r.Preleasing.Value!.Value, 6));
        Assert.Equal(5, r.PropertiesInScope);
        Assert.Equal(4, r.PropertiesWithData);
        Assert.Equal(MetricStatus.Partial, r.Status);
        Assert.False(r.Properties.Single(p => p.Row.PropertyCode == "FX-Z").Value.HasValue);
        Assert.DoesNotContain(r.Warnings, w => w.Contains("already started"));
    }

    [Fact]
    public async Task Preleasing_warns_when_the_term_has_already_started()
    {
        var started = KpiFixtures.PreleasingRows.Select(p => p with { TermStartDate = KpiFixtures.AsOf.AddDays(-1) }).ToList();
        var r = await Service(new FixtureOccupancyStore(preleasing: started)).PreleasingAsync(100, KpiFixtures.AsOf, Guid.NewGuid(), "FALL", new OccupancyFilter(), CancellationToken.None);
        Assert.Contains(r.Warnings, w => w.Contains("already started"));
    }

    [Fact]
    public async Task Preleasing_for_an_unknown_term_is_unavailable_with_a_warning()
    {
        var r = await Service(new FixtureOccupancyStore(preleasing: [])).PreleasingAsync(100, KpiFixtures.AsOf, Guid.NewGuid(), "NOPE", new OccupancyFilter(), CancellationToken.None);
        Assert.False(r.Preleasing.HasValue);
        Assert.Contains(r.Warnings, w => w.Contains("No property in scope has this academic term"));
    }

    [Fact]
    public async Task Preleasing_status_takes_the_weaker_of_leasing_and_inventory_freshness()
    {
        var store = new FixtureOccupancyStore(preleasing: KpiFixtures.PreleasingRows.Where(p => p.HasData).ToList());
        var r = await Service(store, new FreshnessReference(inventoryStatus: DataStatuses.Current, leasingStatus: DataStatuses.Stale))
            .PreleasingAsync(100, KpiFixtures.AsOf, Guid.NewGuid(), "FALL", new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(MetricStatus.Stale, r.Status);
    }

    [Fact]
    public async Task Trend_is_one_point_per_date_with_coverage_and_a_partial_status()
    {
        var r = await Service().TrendAsync(100, KpiFixtures.AsOf, new DateOnly(2026, 9, 1), KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Equal(2, r.Points.Count);
        Assert.Equal(2, r.PropertiesInScope);
        Assert.Equal(2, r.PropertiesWithData);
        Assert.Contains(r.Warnings, w => w.Contains("fewer properties"));
        Assert.Equal(0.923077m, Math.Round(r.Points[0].Metrics.LeasedOccupancy.Value!.Value, 6));
    }

    [Fact]
    public async Task Trend_for_a_user_with_nothing_in_scope_is_empty_not_zero()
    {
        var r = await Service().TrendAsync(999, KpiFixtures.AsOf, new DateOnly(2026, 9, 1), KpiFixtures.AsOf, new OccupancyFilter(), CancellationToken.None);
        Assert.Empty(r.Points);
        Assert.Equal(0, r.PropertiesInScope);
    }
}
