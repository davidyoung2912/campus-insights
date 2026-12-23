using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>No saved automation, so the tools over automations answer empty in the pipeline tests.</summary>
public sealed class EmptyAutomationStore : IAutomationStore
{
    public Task<IReadOnlyList<AutomationRow>> ListAsync(Guid? id, CancellationToken ct) => Task.FromResult<IReadOnlyList<AutomationRow>>([]);
    public Task<Guid> CreateAsync(string title, string kind, string code, string actionTitle, string checklist, string role, long userKey, DateTime nowUtc, CancellationToken ct,
        string? watchJson = null, string? watchAddress = null) => throw new InvalidOperationException();
    public Task<IReadOnlyDictionary<Guid, long>> PropertyKeysAsync(IReadOnlyList<Guid> propertyIds, CancellationToken ct) => Task.FromResult<IReadOnlyDictionary<Guid, long>>(new Dictionary<Guid, long>());
    public Task<bool> SwitchAsync(long automationKey, string state, long userKey, DateTime nowUtc, CancellationToken ct) => throw new InvalidOperationException();
    public Task<IReadOnlyList<TriggerHit>> HitsAsync(string kind, string code, DateTime sinceUtc, long? userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<TriggerHit>>([]);
    public Task<bool> DraftAsync(AutomationRow automation, TriggerHit hit, DateTime nowUtc, IReadOnlyList<string> permissions, CancellationToken ct) => throw new InvalidOperationException();
    public Task<IReadOnlyList<AutomationFireRow>> HistoryAsync(long userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<AutomationFireRow>>([]);
    public Task<IReadOnlyList<AutomationDraftRow>> DraftsAsync(long userKey, DateTime nowUtc, Guid? id, CancellationToken ct) => Task.FromResult<IReadOnlyList<AutomationDraftRow>>([]);
    public Task<bool> CloseDraftAsync(long draftKey, string state, long userKey, DateTime nowUtc, CancellationToken ct) => throw new InvalidOperationException();
}

public sealed class EmptyPredictionStore : IPredictionStore
{
    public Task<IReadOnlyList<PastValue>> HistoryAsync(string code, long userKey, DateTime nowUtc, DateOnly today, CancellationToken ct) => Task.FromResult<IReadOnlyList<PastValue>>([]);
}

public sealed class EmptySeasonStore : ISeasonStore
{
    public Task<SeasonRunRow?> LatestAsync(CancellationToken ct) => Task.FromResult<SeasonRunRow?>(null);
    public Task<IReadOnlyList<SeasonPeriodData>> PeriodsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<SeasonPeriodData>>([]);
    public Task<IReadOnlyList<SeasonPropertyRow>> PropertiesAsync(long runKey, long? userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<SeasonPropertyRow>>([]);
    public Task<IReadOnlyList<string>> CodesAsync(IReadOnlyList<Guid> propertyIds, long userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>([]);
    public Task<IReadOnlyList<SeasonLeverRow>> LeversAsync(long runKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<SeasonLeverRow>>([]);
    public Task<IReadOnlyList<SeasonWeekRow>> WeeksAsync(long runKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<SeasonWeekRow>>([]);
    public Task<IReadOnlyDictionary<string, IReadOnlyList<SeededPace>>> SeededPaceAsync(long runKey, CancellationToken ct) => throw new InvalidOperationException();
    public Task SaveDecisionAsync(long runKey, int weekNo, long propertyKey, string leverCode, decimal value, long userKey, DateTime nowUtc, CancellationToken ct) => throw new InvalidOperationException();
    public Task StartAsync(string seasonCode, int seed, DateOnly startDate, int weeks, int shockPercent, long userKey, DateTime nowUtc, IReadOnlyList<string> propertyCodes, CancellationToken ct) => throw new InvalidOperationException();
    public Task AdvanceAsync(long runKey, int weekNo, DateOnly toDate, IReadOnlyList<SeasonDelta> deltas, CancellationToken ct) => throw new InvalidOperationException();
    public Task EndAsync(long runKey, DateTime nowUtc, CancellationToken ct) => throw new InvalidOperationException();
    public Task ResetAsync(DateTime nowUtc, CancellationToken ct) => throw new InvalidOperationException();
}

/// <summary>The TE6 engine page and finding tools' fixtures (docs/tool-fixtures.md).</summary>
public class EngineToolTests
{
    private static readonly ToolChooserData Chooser = new("automation", "Watch", null, []);
    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void A_looser_limit_fires_less_often()
    {
        var watch = new WatchedAutomation(Guid.NewGuid(), "Cost", new WatchDef("EXPENSES", "COST", WatchRules.Above, 100m, null, []));
        WatchedValue At(string property, decimal? value) => new(property, property, new(2026, 3, 1), value);
        var r = ToolCalculators.ThresholdFinder(watch, [At("a", 85m), At("a", 105m), At("b", 125m), At("b", null)], Chooser);
        // Above 80: all three figures. Above 100 (as saved): 105 and 125. Above 120: 125 alone. A missing figure never counts.
        Assert.Equal(new decimal?[] { 3m, 2m }, r.Table!.Rows[0].Values);
        Assert.Equal(2m, Fact(r, "asSaved"));
        Assert.Equal(new decimal?[] { 1m, 1m }, r.Table!.Rows[^1].Values);
    }

    [Fact]
    public void A_relative_miss_is_a_share_of_the_figure_each_side()
    {
        var p = new PredictionData("C", "Cost", "Owner", "CURRENCY", "Mean", 6, 50, 0.1, 0.2, true, null, [], 1);
        var r = ToolCalculators.PredictionRange(p, new PredictedSubjectData("A", 200, 6), []);
        Assert.Equal(180m, Fact(r, "low"));
        Assert.Equal(220m, Fact(r, "high"));
    }

    [Fact]
    public void Only_findings_nobody_acted_on_are_listed_largest_first()
    {
        ValueFindingData F(string subject, decimal amount, DateOnly? acted) => new("Kind", subject, "A", "Title", amount, new(2026, 1, 5), acted, null, "UNKNOWN", null, null, "/reviews/x");
        var r = ToolCalculators.ValueOpen(new ValueRecordData([], [F("1", 10m, null), F("2", 30m, null), F("3", 99m, new(2026, 2, 1))], 3, false, "Basis"));
        Assert.Equal(2m, Fact(r, "count"));
        Assert.Equal(40m, Fact(r, "amount"));
        Assert.Equal(30m, r.Table!.Rows[0].Values[0]);
    }

    [Fact]
    public void Days_open_and_the_difference_from_the_limit()
    {
        var finding = new MycroftFindingSummary(Guid.NewGuid(), "R", "Rule", "Title", "S", "HIGH", "OPEN", null, null, null, null, null, null,
            new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), new(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc), 2, null);
        var evidence = new MycroftEvidence(1, null, null, "Days", 12m, 10m, null, null, null, "DAYS", null, DateTime.UtcNow, null, null, null);
        var detail = new MycroftFindingDetail(finding, [evidence], [], [], new MycroftViewer("OWNER", false, false), []);
        Assert.Equal(10m, Fact(ToolCalculators.FindingDays(detail, new(2026, 3, 11, 0, 0, 0, DateTimeKind.Utc)), "days"));
        Assert.Equal(2m, ToolCalculators.FindingDistance(detail).Table!.Rows.Single().Values[2]);
    }
}
