using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>No crew jobs, reviews or process history, so the tools over them answer empty in the pipeline tests.</summary>
public sealed class EmptyCrewPerformanceStore : ICrewPerformanceStore
{
    public Task<CrewPerformanceRows> ScopeAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct) => Task.FromResult(new CrewPerformanceRows([], []));
    public Task<CrewPerformanceRows?> OwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct) => Task.FromResult<CrewPerformanceRows?>(null);
    public Task<IReadOnlyList<CrewReworkCase>> ReworkByPropertyAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<CrewReworkCase>>([]);
}

public sealed class EmptyCrewReviewStore : ICrewReviewStore
{
    public Task<CrewReviewRows> QueueAsync(long userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult(new CrewReviewRows([], new Dictionary<Guid, IReadOnlyList<string>>()));
    public Task<CrewReviewRow?> OneAsync(long userKey, DateTime nowUtc, Guid jobId, CancellationToken ct) => Task.FromResult<CrewReviewRow?>(null);
    public Task<bool> DecideAsync(long userKey, DateTime nowUtc, Guid jobId, string decision, string? reasonCode, int maxReworkRounds, CancellationToken ct) => throw new InvalidOperationException();
}

public sealed class EmptyInsightStore : IInsightStore
{
    public Task<IReadOnlyList<ProcessStepInput>> StepsAsync(long userKey, DateTime now, DateOnly today, Guid? propertyId, CancellationToken ct) => Task.FromResult<IReadOnlyList<ProcessStepInput>>([]);
    public Task<IReadOnlyList<ProcessChangeInput>> ChangesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ProcessChangeInput>>([]);
    public Task<IReadOnlyList<ValueFindingRow>> FindingsAsync(long userKey, DateTime now, IReadOnlyList<string> reviewCodes, CancellationToken ct) => Task.FromResult<IReadOnlyList<ValueFindingRow>>([]);
    public Task SaveFindingsAsync(long userKey, DateTime now, IReadOnlyList<ValueChange> changes, CancellationToken ct) => throw new InvalidOperationException();
}

/// <summary>The TE5 operations, commercial, resident and legal desk tools' fixtures (docs/tool-fixtures.md).</summary>
public class OfficeToolTests
{
    private static readonly DateOnly AsOf = new(2026, 3, 20);
    private static readonly ToolChooserData Chooser = new("property", "Property", null, []);
    private static readonly Dictionary<string, decimal> None = [];

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static TurnItemData Turn(string unit, string stage, int days, string? vendor, string risk = "ON_TRACK") =>
        new(Guid.NewGuid(), unit, "A", stage, 1, AsOf.AddDays(days), days, risk, vendor, vendor, 0);

    private static TurnBoardData Board(params TurnItemData[] items) =>
        new(Guid.NewGuid(), "A", AsOf, null, items.Length, 0, 0, 0, items, [], [new VendorOption("V1", "One"), new VendorOption("V2", "Two")], false, "");

    [Fact]
    public void The_completions_ahead_that_must_be_on_time()
    {
        // 90% of 200 is 180; 80 are on time already, so all of the next 100.
        var r = ToolCalculators.SlaRecovery(MetricValue.Ratio("LEASED_OCCUPANCY", 80m, 100m), new Dictionary<string, decimal> { ["targetPercent"] = 90m });
        Assert.Equal(100m, Fact(r, "needed"));
        Assert.Equal(1m, Fact(r, "share"));
    }

    [Fact]
    public void Plan_items_move_to_the_first_year_with_room()
    {
        EquipmentData Item(string code, int condition) => new(Guid.NewGuid(), code, "A", "HVAC", 2010, 16, condition, 0, 0m, 60m, false, 2026, true);
        var m = new MaintenanceData(Guid.NewGuid(), "A", "USD", AsOf, [], 0, [Item("E1", 1), Item("E2", 2)], [], 0, [], [], false, "");
        var r = ToolCalculators.ReplaceCap(m, new Dictionary<string, decimal> { ["yearlyCap"] = 100m }, Chooser);
        Assert.Equal(1m, Fact(r, "moved"));
        Assert.Equal(2027m, Fact(r, "end"));
    }

    [Fact]
    public void A_stage_needs_the_steepest_pace_any_move_in_asks_for()
    {
        // Two units to inspect: one in 4 days (0.25 a day), both in 5 days (0.4 a day).
        var r = ToolCalculators.TurnDaily(Board(Turn("1", "INSPECT", 4, null), Turn("2", "INSPECT", 5, null)), Chooser);
        Assert.Equal(0.4m, r.Table!.Rows.Single(x => x.Key == "INSPECT").Values[1]);
    }

    [Fact]
    public void Open_units_go_to_the_lightest_vendor()
    {
        var r = ToolCalculators.TurnSplit(Board(Turn("1", "PAINT", 4, "V1"), Turn("2", "PAINT", 4, "V1"), Turn("3", "PAINT", 5, null), Turn("4", "PAINT", 6, null)), Chooser);
        Assert.Equal(2m, r.Table!.Rows.Single(x => x.Key == "V2").Values[1]);
    }

    [Fact]
    public void Spend_of_the_largest_vendors()
    {
        VendorResult Vendor(string code, decimal spend) => new(code, code, "X", spend, MetricValue.Ratio("LEASED_OCCUPANCY", spend, 100m), 0, MetricValue.Unavailable("x", UnavailableReason.NoData));
        var r = ToolCalculators.SpendConcentration([Vendor("a", 40m), Vendor("b", 30m), Vendor("c", 20m), Vendor("d", 10m)], "USD", new Dictionary<string, decimal> { ["topN"] = 2m });
        Assert.Equal(0.7m, Fact(r, "share"));
        Assert.Equal(2m, Fact(r, "half"));
    }

    [Fact]
    public void A_promise_still_to_fall_due_is_not_called_and_a_broken_one_is_first()
    {
        CollectionAccountData Account(string code, decimal due, DateOnly? promise, bool broken) => new(Guid.NewGuid(), code, "1", false, due, 10, null, promise, null, broken, null);
        var data = new ResidentCollectionsData(Guid.NewGuid(), "A", "USD", AsOf, 0m, 0m, 3, 3, 1, [], [], [],
            [Account("big", 500m, null, false), Account("waiting", 900m, AsOf.AddDays(2), false), Account("broken", 100m, AsOf.AddDays(-2), true)], 3, [], "");
        var r = ToolCalculators.ChaseCalls(data, new Dictionary<string, decimal> { ["calls"] = 1m }, Chooser);
        Assert.Equal(100m, Fact(r, "amount"));
    }

    [Fact]
    public void Accounts_move_as_their_band_moved_last()
    {
        var data = new ResidentCollectionsData(Guid.NewGuid(), "A", "USD", AsOf, 0m, 0m, 0, 0, 0, [new("B1", 0m, 10), new("B2", 0m, 4)],
            [new("B1", "B1", 1), new("B1", "B2", 1)], [], [], 0, [], "");
        var r = ToolCalculators.BucketsNext(data, Chooser);
        Assert.Equal(9m, r.Table!.Rows.Single(x => x.Key == "B2").Values[1]);
        Assert.Equal(4m, Fact(r, "unmoved"));
    }

    [Fact]
    public void Rent_when_full_is_beds_times_rate()
    {
        var plan = new FloorPlanPricing("2B", "Two", 2, 10, 500m, 550m, null, null, null, null, null, null, "X");
        var sheet = new PricingData(Guid.NewGuid(), "A", "USD", "Now", "Next", null, [plan], [], [], false, "");
        var r = ToolCalculators.RevenueMix(sheet, None, Chooser);
        Assert.Equal(500m, Fact(r, "change"));
    }
}
