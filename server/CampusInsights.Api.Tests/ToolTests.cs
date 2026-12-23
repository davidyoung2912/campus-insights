using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The pace history behind the "Beds to target" fixture (docs/kpi-fixtures.md section 27). Only the analyst (100) sees it, for property FX-S.</summary>
public static class ToolFixtures
{
    public static readonly DateOnly TermStart = new(2027, 8, 20);
    public static readonly DateOnly AsOf = TermStart.AddDays(-175);

    public static readonly PaceSeries Current = new("2027-28", TermStart, [new(245, 350m, 1000m), new(175, 500m, 1000m)]);
    public static readonly PaceSeries Prior = new("2026-27", TermStart.AddYears(-1), [new(175, 400m, 950m), new(0, 900m, 950m)]);

    public static IReadOnlyList<PaceHistoryRow> Rows =>
        new[] { Prior, Current }.SelectMany(s => s.Points.Select(p => new PaceHistoryRow(s.YearCode, s.TermStart, p.DaysBefore, (int)p.Net, (int)p.Target))).ToList();
}

public sealed class FixtureForecastStore : IForecastStore
{
    public Task<PaceHistory> PaceHistoryAsync(long userKey, DateTime now, DateOnly asOf, string termTypeCode, OccupancyFilter f, CancellationToken ct)
    {
        var visible = userKey == 100 && (f.PropertyId is null || f.PropertyId == KpiFixtures.S);
        return Task.FromResult(new PaceHistory(visible ? [new ScopedProperty(KpiFixtures.S, "FX-S", "Strong")] : [], visible ? ToolFixtures.Rows : []));
    }

    public Task<OccupancyHistory> OccupancyHistoryAsync(long userKey, DateTime now, DateOnly asOf, int years, OccupancyFilter f, CancellationToken ct) =>
        throw new InvalidOperationException("no database in tests"); // as before this fake: no tool reads it
}

/// <summary>The tool arithmetic against the hand-calculated fixtures in docs/kpi-fixtures.md section 27.</summary>
/// <summary>Stage gates for the tool tests: any project asked about has none requested yet. Nothing can be written through it.</summary>
public sealed class FixtureProjectGateStore : IDevelopmentGateStore
{
    public Task<int> CountAwaitingAsync(long userKey, DateTime now, CancellationToken ct) => Task.FromResult(0);
    public Task<IReadOnlyList<BenefitFact>> BenefitsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct) => Task.FromResult<IReadOnlyList<BenefitFact>>([]);
    public Task<(IReadOnlyList<GateRowDb> Gates, IReadOnlyList<GateEvidenceRowDb> Evidence)?> GatesAsync(long userKey, DateTime now, Guid projectId, CancellationToken ct) =>
        Task.FromResult<(IReadOnlyList<GateRowDb>, IReadOnlyList<GateEvidenceRowDb>)?>(([], []));
    public Task<(GateResult Result, Guid? Id)> RequestAsync(long userKey, DateTime now, Guid projectId, string gateCode, CancellationToken ct) => throw new InvalidOperationException();
    public Task<GateResult> AddEvidenceAsync(long userKey, DateTime now, Guid projectId, Guid gateId, string title, string reference, CancellationToken ct) => throw new InvalidOperationException();
    public Task<GateResult> DecideAsync(long userKey, DateTime now, Guid projectId, Guid gateId, bool approve, string? note, CancellationToken ct) => throw new InvalidOperationException();
}

/// <summary>Two datasets for the tool tests, one of them stale. Nothing can be written through it.</summary>
public sealed class FixtureDatasetStore : IDataOpsStore
{
    private static DatasetRefreshRow Row(string code, string status) =>
        new() { DatasetCode = code, SourceCode = "SYN", SourceName = "Synthetic", StatusCode = status, LastRefreshAtUtc = new DateTime(2026, 10, 30, 6, 0, 0, DateTimeKind.Utc), DataVersion = "1" };

    public Task<IReadOnlyList<DatasetRefreshRow>> DatasetsAsync(string? status, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<DatasetRefreshRow>>([Row("INVENTORY", "CURRENT"), Row("FACILITIES", "STALE")]);
    public Task<IReadOnlyList<PipelineRunRow>> RunsAsync(int limit, CancellationToken ct) => Task.FromResult<IReadOnlyList<PipelineRunRow>>([]);
    public Task<IReadOnlyList<DataQualityRow>> QualityAsync(string? status, CancellationToken ct) => Task.FromResult<IReadOnlyList<DataQualityRow>>([]);
    public Task<DataOpsChangeResult> ChangeAsync(string datasetCode, DataOpsAction action, DateTime nowUtc, CancellationToken ct) => throw new InvalidOperationException();
}

public class ToolCalculatorTests
{
    private static readonly Dictionary<string, decimal> None = new();

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static ToolComparisonLineData Line(ToolResultData r, string key) => r.Comparison!.Lines.Single(l => l.Key == key);

    [Fact]
    public void Beds_to_target_spreads_what_is_left_over_the_weeks_left()
    {
        var forecast = LeasingPaceForecaster.Forecast(ToolFixtures.Current, [ToolFixtures.Prior]);
        var r = ToolCalculators.PaceTarget(ToolFixtures.AsOf, forecast, ToolFixtures.Current, ToolFixtures.Prior, None);
        Assert.Equal(500m, Fact(r, "remaining"));
        Assert.Equal(25m, Fact(r, "weeks-left"));
        Assert.Equal(20m, Fact(r, "needed-per-week"));
        Assert.Equal(15m, Fact(r, "recent-per-week"));
        Assert.Equal(20m, Fact(r, "last-year-per-week"));
        Assert.Equal(1125m, Fact(r, "projected"));
        Assert.Equal(125m, Fact(r, "projected-gap"));
        Assert.False(r.Hypothetical);
        Assert.True(r.Inputs.Single().FromPage);
    }

    [Fact]
    public void A_typed_target_is_marked_as_the_persons_own_and_a_met_target_needs_nothing()
    {
        var forecast = LeasingPaceForecaster.Forecast(ToolFixtures.Current, [ToolFixtures.Prior]);
        var r = ToolCalculators.PaceTarget(ToolFixtures.AsOf, forecast, ToolFixtures.Current, ToolFixtures.Prior, new Dictionary<string, decimal> { ["targetBeds"] = 400m });
        Assert.Equal(0m, Fact(r, "remaining"));
        Assert.Equal(0m, Fact(r, "needed-per-week"));
        Assert.True(r.Hypothetical);
        Assert.False(r.Inputs.Single().FromPage);
    }

    [Fact]
    public void No_upcoming_term_and_no_weeks_left_have_no_value_and_a_reason_never_zero()
    {
        var none = ToolCalculators.PaceTarget(ToolFixtures.AsOf, null, null, null, None);
        Assert.All(none.Facts, f => { Assert.Null(f.Value); Assert.Equal("NoData", f.Reason); });

        var forecast = LeasingPaceForecaster.Forecast(ToolFixtures.Current, [ToolFixtures.Prior]);
        var late = ToolCalculators.PaceTarget(ToolFixtures.TermStart, forecast, ToolFixtures.Current, ToolFixtures.Prior, None);
        Assert.Equal("ZeroDenominator", late.Facts.Single(f => f.Key == "needed-per-week").Reason);
    }

    [Fact]
    public void A_concession_lowers_the_net_rent_and_takes_extra_beds_to_earn_back()
    {
        var r = ToolCalculators.NetRent(new MetricValue("LEA-016", 800m), new MetricValue("LEA-017", 760m), new MetricValue("LEA-018", 0.05m), "USD",
            new Dictionary<string, decimal> { ["concession"] = 500m });
        Assert.Equal(750m, Line(r, "net-rent").Scenario);
        Assert.Equal(-10m, Line(r, "net-rent").Delta);
        Assert.Equal(0.0625m, Line(r, "concession-rate").Scenario);
        Assert.Equal(10_000m, Fact(r, "concession-cost"));
        Assert.Equal(2m, Fact(r, "extra-beds")); // 10,000 / 7,500 rounded up
    }

    [Fact]
    public void An_offer_without_a_rent_has_no_value_and_an_oversized_concession_is_refused()
    {
        var unavailable = MetricValue.Unavailable("LEA-016", UnavailableReason.NoData);
        var r = ToolCalculators.NetRent(unavailable, unavailable, unavailable, "USD", None);
        Assert.Null(Line(r, "net-rent").Scenario);
        Assert.Null(Fact(r, "extra-beds"));
        Assert.Throws<ApiException>(() => ToolCalculators.NetRent(unavailable, unavailable, unavailable, "USD",
            new Dictionary<string, decimal> { ["monthlyRent"] = 100m, ["concession"] = 1_001m }));
    }

    [Fact]
    public void The_funnel_is_solved_backwards_and_rounded_up()
    {
        var lead = MetricValue.Ratio("LEA-004", 50m, 200m);
        var app = MetricValue.Ratio("LEA-005", 40m, 100m);
        var r = ToolCalculators.FunnelBack(lead, app, new DateOnly(2026, 8, 2), new DateOnly(2026, 10, 31), None);
        Assert.Equal(63m, Line(r, "applications").Base); // 25 / 40% = 62.5
        Assert.Equal(252m, Line(r, "prospects").Base);   // 63 / 25%
        var better = ToolCalculators.FunnelBack(lead, app, new DateOnly(2026, 8, 2), new DateOnly(2026, 10, 31), new Dictionary<string, decimal> { ["applicationToLeasePercent"] = 50m });
        Assert.Equal(50m, Line(better, "applications").Scenario);
        Assert.Equal(200m, Line(better, "prospects").Scenario);
        Assert.Equal(-13m, Line(better, "applications").Delta);
    }

    [Fact]
    public void A_zero_conversion_rate_has_no_answer()
    {
        var r = ToolCalculators.FunnelBack(MetricValue.Ratio("LEA-004", 50m, 200m), MetricValue.Ratio("LEA-005", 0m, 100m), new DateOnly(2026, 8, 2), new DateOnly(2026, 10, 31), None);
        Assert.Null(Line(r, "applications").Base);
        Assert.Null(Line(r, "prospects").Base);
    }

    private static readonly FinancePeriod OctNov = new(FinanceFixtures.Oct, FinanceFixtures.Nov);
    private static readonly BasisTotals Actual = new(true, 1_000m, 100m, 500m, 300m);
    private static readonly BasisTotals Planned = new(true, 1_000m, 100m, 450m, 280m);

    [Fact]
    public void Noi_moves_with_revenue_and_controllable_expense_only()
    {
        var r = ToolCalculators.NoiSensitivity(OctNov, "USD", Actual, Planned, new Dictionary<string, decimal> { ["revenuePercent"] = 10m, ["expensePercent"] = -10m });
        Assert.Equal(400m, Line(r, "noi").Base);          // 900 - 500
        Assert.Equal(520m, Line(r, "noi").Scenario);      // 990 - (200 + 270)
        Assert.Equal(-50m, Line(r, "vs-budget").Base);    // 400 - 450
        Assert.Equal(70m, Line(r, "vs-budget").Scenario);
        Assert.True(r.Hypothetical);
        var none = ToolCalculators.NoiSensitivity(OctNov, "USD", BasisTotals.Empty, BasisTotals.Empty, None);
        Assert.All(none.Comparison!.Lines, l => Assert.Null(l.Scenario));
    }

    [Fact]
    public void Covenant_headroom_is_cash_flow_over_what_the_covenant_needs()
    {
        var noi = AssetInvestmentCalculator.FinalNoi(FinanceFixtures.Actuals, FinanceFixtures.ClosedPeriods);
        var asset = AssetInvestmentCalculator.Compute(FinanceFixtures.Properties, AssetFixtures.Period, noi, AssetFixtures.Facts);
        var r = ToolCalculators.CovenantHeadroom("USD", asset.Properties, None);
        Assert.Equal(93_000m, Fact(r, "noi"));
        Assert.Equal(14_000m, Fact(r, "room"));                       // 89,000 - 1.25 x 60,000
        Assert.Equal(14_000m / 93_000m, Fact(r, "room-share"));
        Assert.Null(r.Table);                                          // only FX-A has debt
        var tighter = ToolCalculators.CovenantHeadroom("USD", asset.Properties, new Dictionary<string, decimal> { ["covenant"] = 1.5m });
        Assert.Equal(-1_000m, Fact(tighter, "room"));
        Assert.Contains("already under", tighter.Summary);
        Assert.Null(Fact(ToolCalculators.CovenantHeadroom("USD", [], None), "dscr"));
    }

    [Fact]
    public void Value_is_a_year_of_noi_over_the_cap_rate()
    {
        var implied = MetricValue.Ratio("AST-005", 600_000m, 10_000_000m);
        var r = ToolCalculators.ValueAtCapRate("USD", implied, None);
        Assert.Equal(10_000_000m, Line(r, "value").Base);
        Assert.Equal(10_500_000m, Line(r, "value").Scenario);          // 5% more NOI
        var typed = ToolCalculators.ValueAtCapRate("USD", implied, new Dictionary<string, decimal> { ["capRatePercent"] = 5m, ["noiChangePercent"] = 0m });
        Assert.Equal(12_000_000m, Line(typed, "value").Scenario);
        var none = ToolCalculators.ValueAtCapRate("USD", MetricValue.Unavailable("AST-005", UnavailableReason.NoData), None);
        Assert.Null(Line(none, "value").Scenario);
    }

    private static AccountRow Account(string code, string noiClass, decimal actual, decimal budget) =>
        new(code, $"Account {code}", noiClass, "X", true, actual, budget, null,
            FinanceCalculator.Compare(noiClass == NoiClasses.Revenue ? Direction.HigherIsFavorable : Direction.LowerIsFavorable, actual, budget));

    [Fact]
    public void The_commentary_says_what_moved_largest_first_and_never_why()
    {
        var r = ToolCalculators.VarianceNote(OctNov, "USD", FinanceCalculator.Compare(Direction.HigherIsFavorable, 400m, 450m),
            [Account("4000", NoiClasses.Revenue, 990m, 1_000m), Account("5000", NoiClasses.OperatingExpense, 340m, 300m), Account("6100", NoiClasses.Unmapped, 999m, 0m)], None);
        var lines = r.Draft!.Split('\n');
        Assert.Equal("Oct 2026 to Nov 2026: net operating income was 400 USD, 50 USD below the budget of 450 USD.", lines[0]);
        Assert.Equal("Account 5000 was 40 USD above budget (340 USD against 300 USD), which reduces NOI.", lines[1]);
        Assert.Equal("Account 4000 was 10 USD below budget (990 USD against 1,000 USD), which reduces NOI.", lines[2]);
        Assert.Equal(3, lines.Length);
        Assert.Null(ToolCalculators.VarianceNote(OctNov, "USD", FinanceCalculator.Compare(Direction.HigherIsFavorable, 400m, null), [], None).Draft);
    }

    [Fact]
    public void The_close_check_names_the_open_months_and_unmapped_accounts()
    {
        var months = new[]
        {
            new FinanceMonth(FinanceFixtures.Oct, PeriodStatuses.Closed, null, null, null, null, null),
            new FinanceMonth(FinanceFixtures.Nov, PeriodStatuses.Provisional, null, null, null, null, null),
        };
        var r = ToolCalculators.CloseCheck(OctNov, "USD", months, [Account("6100", NoiClasses.Unmapped, 999m, 0m)]);
        Assert.Equal(1m, Fact(r, "not-closed"));
        Assert.Equal(1m, Fact(r, "unmapped"));
        Assert.Equal("The figures can still change: 1 of 2 months are not closed (Nov 2026), and 1 account has no approved mapping.", r.Summary);
        Assert.StartsWith("Every month", ToolCalculators.CloseCheck(OctNov, "USD", months.Take(1).ToList(), []).Summary);
    }

    [Fact]
    public void Collections_take_the_typed_share_off_each_age()
    {
        var rows = FinanceFixtures.Receivables.ToList();
        var buckets = ReceivablesParameters.Buckets.Select(b => (b, FinanceCalculator.Aged(rows, b))).ToList();
        var r = ToolCalculators.Collections("USD", FinanceCalculator.Balance(rows), FinanceCalculator.Delinquent(rows), buckets,
            new Dictionary<string, decimal> { ["collect1To30"] = 50m, ["collect31To60"] = 100m });
        Assert.Equal(13_000m, Fact(r, "collected"));               // half of 14,000 and all of 6,000
        Assert.Equal(95_000m, Line(r, "open").Base);
        Assert.Equal(82_000m, Line(r, "open").Scenario);
        Assert.Equal(11_000m, Line(r, "late").Base);
        Assert.Equal(5_000m, Line(r, "late").Scenario);
    }

    private static readonly ToolChooserData NoChoice = new("x", "X", null, []);

    [Fact]
    public void Backlog_weeks_are_open_work_over_the_weekly_rate()
    {
        var r = ToolCalculators.Backlog(70, 20, 130, 91, None);   // 130 in 13 weeks is 10 a week
        Assert.Equal(7m, Fact(r, "weeks-open"));
        Assert.Equal(2m, Fact(r, "weeks-overdue"));
        Assert.False(r.Hypothetical);
        Assert.Null(Fact(ToolCalculators.Backlog(70, 20, 0, 91, None), "weeks-open"));
        Assert.Equal(3.5m, Fact(ToolCalculators.Backlog(70, 20, 0, 91, new Dictionary<string, decimal> { ["perWeek"] = 20m }), "weeks-open"));
    }

    [Fact]
    public void Turn_capacity_is_crews_over_days_a_turn_within_the_horizon()
    {
        var exposure = new TurnExposure(20, 40, 5, 10, 7, 14);       // 12 late or due
        var cycle = MetricValue.Ratio("FAC-005", 70m, 10m);           // 7 days a turn
        var r = ToolCalculators.TurnCapacity(exposure, cycle, None);
        Assert.Equal(4m, Fact(r, "capacity"));                        // 2 crews x 14 days / 7
        Assert.Equal(8m, Fact(r, "missed"));
        Assert.Equal(70m, Fact(r, "days-all"));                       // 20 x 7 / 2
        Assert.Equal(0m, Fact(ToolCalculators.TurnCapacity(exposure, cycle, new Dictionary<string, decimal> { ["crews"] = 6m }), "missed"));
        Assert.Null(Fact(ToolCalculators.TurnCapacity(exposure, MetricValue.Unavailable("FAC-005", UnavailableReason.NoData), None), "capacity"));
    }

    [Fact]
    public void Headroom_takes_spent_committed_pending_and_the_typed_change_from_the_budget()
    {
        var alpha = DevelopmentCalculator.Projects(DevelopmentFixtures.Facts, DevelopmentFixtures.AsOf).Single(p => p.Project.ProjectName == "Alpha");
        var r = ToolCalculators.BudgetHeadroom(alpha, NoChoice, new Dictionary<string, decimal> { ["changeAmount"] = 200_000m });
        Assert.Equal(150_000m, Line(r, "room").Base);       // 1,000,000 - 300,000 - 500,000 - 50,000
        Assert.Equal(-50_000m, Line(r, "room").Scenario);
        Assert.Contains("over budget", r.Summary);
        Assert.Null(Line(ToolCalculators.BudgetHeadroom(null, NoChoice, None), "room").Base);
    }

    [Fact]
    public void Gate_readiness_names_what_the_first_unpassed_gate_needs()
    {
        static StageGateData Gate(string name, string status, int evidence = 0) =>
            new(name.ToUpperInvariant(), name, status, null, "Sam", null, null, null, null,
                Enumerable.Range(0, evidence).Select(i => new GateEvidenceData($"E{i}", $"REF-{i}", "Sam", DateTime.UnixEpoch)).ToList(), false, false);
        var r = ToolCalculators.GateReadiness("Alpha", [Gate("Feasibility", "APPROVED", 1), Gate("Design approval", "PENDING")], NoChoice);
        Assert.Equal("Design approval needs at least one piece of evidence before it can be approved.", r.Summary);
        Assert.Equal(1m, Fact(r, "approved"));
        Assert.Contains("someone other than Sam", ToolCalculators.GateReadiness("Alpha", [Gate("Feasibility", "PENDING", 1)], NoChoice).Summary);
        Assert.StartsWith("Every stage gate", ToolCalculators.GateReadiness("Alpha", [Gate("Feasibility", "APPROVED", 1)], NoChoice).Summary);
    }

    [Fact]
    public void Moving_budget_trades_leases_at_each_channels_past_cost()
    {
        var channels = MarketingCalculator.Channels(FacilitiesFixtures.Channels.ToList());
        var web = channels.Single(c => c.LeadSourceCode == "WEB");   // 1,500 for 15 leases: 100 a lease
        var referral = channels.Single(c => c.LeadSourceCode == "REF");  // 200 for 5: 40 a lease
        var r = ToolCalculators.ChannelShift("USD", web, referral, [], new Dictionary<string, decimal> { ["amount"] = 400m });
        Assert.Equal(20m, Line(r, "leases").Base);
        Assert.Equal(26m, Line(r, "leases").Scenario);                // -4 web, +10 referral
        var capped = ToolCalculators.ChannelShift("USD", web, referral, [], new Dictionary<string, decimal> { ["amount"] = 5_000m });
        Assert.Equal(1_500m, capped.Inputs[0].Value);
        Assert.Null(Line(ToolCalculators.ChannelShift("USD", web, web, [], None), "leases").Scenario);
    }

    [Fact]
    public void Only_a_declared_choice_gets_through()
    {
        var tool = ToolCatalog.Find("vendor-sheet")!;
        Assert.Null(ToolCatalog.Problem(tool, None, [], new Dictionary<string, string> { ["vendor"] = "V1" }));
        Assert.Equal("choices", ToolCatalog.Problem(tool, None, [], new Dictionary<string, string> { ["project"] = "V1" })!.Value.Field);
        Assert.Equal("choices", ToolCatalog.Problem(tool, None, [], new Dictionary<string, string> { ["vendor"] = new string('x', 65) })!.Value.Field);
    }

    [Fact]
    public void Deadlines_list_what_is_overdue_or_inside_the_window()
    {
        var asOf = new DateOnly(2026, 12, 6);
        var r = ToolCalculators.Deadlines(asOf, 30, ["partnership obligations"],
        [
            new(new DateOnly(2027, 1, 5), "Legal", "V1", "Filing", false, "ACCEPTED"),          // day 30: in
            new(new DateOnly(2027, 1, 6), "Legal", "V1", "Later filing", false, "INCOMPLETE"),  // day 31: out
            new(new DateOnly(2026, 11, 1), "Partnership", "P1", "Report", true, "NOT_STARTED"),
            new(new DateOnly(2026, 12, 20), "Project", "PRJ-A", "Permit", false, null),
        ], NoChoice);
        Assert.Equal(1m, Fact(r, "overdue"));
        Assert.Equal(2m, Fact(r, "due"));
        Assert.Equal(1m, Fact(r, "evidence"));
        Assert.StartsWith("2026-11-01 OVERDUE - Partnership, P1: Report (evidence not started)", r.Draft);
        Assert.Null(ToolCalculators.Deadlines(asOf, 30, [], [], NoChoice).Draft);
    }

    [Fact]
    public void A_capital_call_and_a_distribution_move_the_vehicles_ratios()
    {
        var vehicle = new VehicleFact(Guid.NewGuid(), "V1", "Vehicle One", "FUND", new DateOnly(2026, 9, 30), 1_000m, 600m, "USD", 90m, 60m);
        var r = ToolCalculators.CapitalPosition(vehicle, NoChoice, new Dictionary<string, decimal> { ["call"] = 150m, ["distribution"] = 75m });
        Assert.Equal(400m, Line(r, "unfunded").Base);
        Assert.Equal(250m, Line(r, "unfunded").Scenario);
        Assert.Equal(0.75m, Line(r, "contributed").Scenario);
        Assert.Equal(0.25m, Line(r, "dpi").Base);           // 150 of 600
        Assert.Equal(0.30m, Line(r, "dpi").Scenario);       // 225 of 750
        var none = ToolCalculators.CapitalPosition(vehicle with { Committed = null }, NoChoice, None);
        Assert.Null(Line(none, "unfunded").Base);
        Assert.Contains("no commitment snapshot", none.Summary);
    }

    [Fact]
    public void A_datasets_reach_follows_the_documented_lineage()
    {
        var dataset = new DatasetRefreshData("FACILITIES", "SYN", "Synthetic", "STALE", new DateTime(2026, 12, 1, 6, 0, 0, DateTimeKind.Utc), null, 10, "1", null, null, "Reload it.");
        var r = ToolCalculators.DatasetReach(dataset, NoChoice);
        Assert.Equal(2m, Fact(r, "areas"));                  // Facilities and Procurement
        Assert.Contains("- Procurement", r.Draft);
        Assert.StartsWith("FACILITIES is stale.", r.Summary);
        Assert.Null(Fact(ToolCalculators.DatasetReach(null, NoChoice), "areas"));
    }

    [Fact]
    public void A_tool_over_several_sources_needs_one_whole_set()
    {
        var tool = ToolCatalog.Find("deadlines")!;
        Assert.True(ToolCatalog.Allows(tool, new HashSet<string> { "LEGAL.READ" }));
        Assert.True(ToolCatalog.Allows(tool, new HashSet<string> { "FINANCE.READ", "OPERATIONS.READ" }));
        Assert.True(ToolCatalog.Allows(tool, new HashSet<string> { "FINANCE.READ" })); // contract ends and certificates
        Assert.True(ToolCatalog.Allows(tool, new HashSet<string> { "RISK.READ" }));
        Assert.False(ToolCatalog.Allows(tool, new HashSet<string> { "OPERATIONS.READ" }));
    }

    [Fact]
    public void Only_declared_inputs_inside_their_limits_get_through()
    {
        var funnel = ToolCatalog.Find("funnel-back")!;
        Assert.Null(ToolCatalog.Problem(funnel, new Dictionary<string, decimal> { ["leases"] = 10m }, []));
        Assert.NotNull(ToolCatalog.Problem(funnel, new Dictionary<string, decimal> { ["sql"] = 1m }, []));
        Assert.NotNull(ToolCatalog.Problem(funnel, new Dictionary<string, decimal> { ["leases"] = 0m }, []));
        Assert.NotNull(ToolCatalog.Problem(funnel, new Dictionary<string, decimal> { ["leases"] = 1.5m }, []));
        Assert.NotNull(ToolCatalog.Problem(funnel, None, [KpiFixtures.S]));
        var compare = ToolCatalog.Find("compare")!;
        Assert.Null(ToolCatalog.Problem(compare, None, [KpiFixtures.S, KpiFixtures.A]));
        Assert.NotNull(ToolCatalog.Problem(compare, None, [KpiFixtures.S]));
        Assert.NotNull(ToolCatalog.Problem(compare, None, [KpiFixtures.S, KpiFixtures.S]));
    }

    [Fact]
    public void The_tool_service_depends_only_on_things_that_read()
    {
        var allowed = new[] { typeof(IForecastStore), typeof(IForecastService), typeof(ILeasingService), typeof(IOccupancyService), typeof(IRenewalService), typeof(IScenarioService),
            typeof(IFinanceService), typeof(IAssetInvestmentService), typeof(IFacilitiesService), typeof(IExpenseService), typeof(IDevelopmentService),
            typeof(IProjectGateReader), typeof(IMarketingService), typeof(IWorkReader), typeof(IPartnershipService), typeof(ILegalService), typeof(IInvestorService),
            typeof(IDatasetReader), typeof(IReviewFactsReader), typeof(IPricingReader), typeof(ICollectionsReader), typeof(ITurnReader), typeof(IRecordService),
            typeof(IWorkItemReader), typeof(ICaseReader), typeof(IBlockerReader), typeof(IDutyReader), typeof(IFindingReader), typeof(IKpiService), typeof(IPropertyStructureReader), typeof(IScenarioReader),
            typeof(ICrewPerformanceService), typeof(ICrewReviewReader), typeof(IProcessTimeReader), typeof(IResidentCommsReader),
            typeof(IAutomationReader), typeof(IPredictionReader), typeof(ISeasonReader), typeof(IValueRecordReader),
            typeof(IInboxReader), typeof(IOutcomeReader), typeof(ICycleReader), typeof(IRollOutReader), typeof(ICommentaryReader), typeof(IDecisionReader),
            typeof(IAnnouncementReader), typeof(IIncidentReader), typeof(IResidentNoticeReader), typeof(IDayReader), typeof(IFieldCheckReader), typeof(IPlaceReader), typeof(IThreadReader),
            typeof(IHorizonReader), typeof(IPublicationReader), typeof(IHandoverReader), typeof(IKnowledgeReader), typeof(IApprovalReader),
            typeof(IMeetingPackReader), typeof(IMeetingReader), typeof(CampusInsights.Api.Services.Slack.ISlackHealthReader), typeof(CampusInsights.Api.Services.Slack.ISlackShareListReader),
            typeof(ISnapshotReader), typeof(ITeamworkReader),
            typeof(IAccessReviewReader), typeof(IGovernanceReader), typeof(IDutyOverviewReader), typeof(CampusInsights.Api.Data.IReportReader), typeof(IReportRecipientReader),
            typeof(IMycroftHealthReader), typeof(IMycroftConsoleReader), typeof(IMycroftRuleListReader), typeof(IMycroftSettingsReader), typeof(IMycroftActivityReader), typeof(ISimulatorReader), typeof(IClock) };
        var used = typeof(ToolService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType);
        Assert.Empty(used.Except(allowed));
    }
}

/// <summary>The tool endpoints through the real pipeline: who is offered what, and that running a tool can never see more than the dashboards.</summary>
public class ToolApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static object Body(Dictionary<string, decimal>? inputs = null, Guid? propertyId = null, Guid[]? propertyIds = null)
    {
        var filters = new Dictionary<string, string> { ["asOfDate"] = "2026-10-31" };
        if (propertyId is { } p) filters["propertyId"] = p.ToString();
        return new { filters, inputs, propertyIds };
    }

    /// <summary>The permissions the test accounts hold (FakeStores).</summary>
    private static readonly Dictionary<string, string[]> Held = new()
    {
        ["demo.analyst"] = ["FINANCE.READ", "FORECAST.MANAGE", "LEASING.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "SCREENING.READ", "ACCOMMODATION.READ", "CONDUCT.READ", "PLAN.WORK", "RISK.READ", "CONTROLS.READ", "MYCROFT.READ", "SEASON.PLAY", "AUTOMATION.MANAGE", "REPORTS.EXPORT"],
        ["demo.cfo"] = ["COLLECTIONS.WORK", "FINANCE.READ", "PORTFOLIO.READ"],
        ["demo.development"] = ["DEALS.READ", "FINANCE.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["demo.investor"] = ["INVESTOR.READ", "REPORTS.EXPORT"],
        ["demo.dataadmin"] = ["ADMIN.ACCESS", "ADMIN.DATA"],
        ["demo.legal"] = ["INVESTOR.READ", "LEGAL.READ", "PARTNER.READ"],
        ["demo.commsread"] = ["PORTFOLIO.READ", "RESIDENTCOMMS.READ"],
    };

    private static string[] Offered(string who) => ToolCatalog.For(Held[who].ToHashSet()).Select(t => t.Code).ToArray();

    private static async Task<string[]> Codes(HttpClient c) =>
        (await Json(await c.GetAsync("/api/v1/tools"))).GetProperty("data").GetProperty("items").EnumerateArray().Select(i => i.GetProperty("code").GetString()!).ToArray();

    [Fact]
    public async Task Anonymous_callers_get_401()
    {
        var c = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/v1/tools")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/v1/tools/funnel-back/run", Body())).StatusCode);
    }

    [Fact]
    public async Task The_list_holds_only_what_the_permissions_allow_and_running_checks_them_again()
    {
        foreach (var who in Held.Keys) Assert.Equal(Offered(who), await Codes(await As(who)));
        var coo = await As("demo.coo"); // no FORECAST.MANAGE
        Assert.DoesNotContain("whatif", await Codes(coo));
        Assert.Equal(HttpStatusCode.Forbidden, (await coo.PostAsJsonAsync("/api/v1/tools/whatif/run", Body())).StatusCode);

        var cfo = await As("demo.cfo"); // FINANCE.READ, no LEASING.READ
        foreach (var code in ToolCatalog.All.Select(t => t.Code).Except(Offered("demo.cfo")))
            Assert.Equal(HttpStatusCode.Forbidden, (await cfo.PostAsJsonAsync($"/api/v1/tools/{code}/run", Body())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await coo.PostAsJsonAsync("/api/v1/tools/noi-sense/run", Body())).StatusCode);
    }

    [Fact]
    public async Task A_property_outside_the_scope_is_a_404()
    {
        var coo = await As("demo.coo"); // sees FX-S only
        foreach (var code in new[] { "funnel-back", "net-rent" })
            Assert.Equal(HttpStatusCode.NotFound, (await coo.PostAsJsonAsync($"/api/v1/tools/{code}/run", Body(propertyId: Guid.NewGuid()))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await coo.PostAsJsonAsync("/api/v1/tools/compare/run", Body(propertyIds: [KpiFixtures.S, KpiFixtures.A]))).StatusCode);
    }

    [Fact]
    public async Task Bad_requests_are_refused()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/v1/tools/nothing/run", Body())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/tools/funnel-back/run", Body(new() { ["leases"] = -1m }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/tools/funnel-back/run", new { filters = new { propertyKey = "1" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/tools/compare/run", Body(propertyIds: [KpiFixtures.S]))).StatusCode);
    }

    [Fact]
    public async Task Every_tool_runs_and_no_answer_exposes_an_internal_key()
    {
        var clients = new Dictionary<string, HttpClient>();
        foreach (var who in Held.Keys) clients[who] = await As(who);
        foreach (var t in ToolCatalog.All)
        {
            var c = clients[Held.Keys.First(who => Offered(who).Contains(t.Code))];
            var r = await c.PostAsJsonAsync($"/api/v1/tools/{t.Code}/run", Body(propertyIds: t.MaxProperties > 0 ? [KpiFixtures.S, KpiFixtures.A] : null));
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{t.Code}: {r.StatusCode}");
            var text = await r.Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), text);
            Assert.Equal(t.Code, JsonDocument.Parse(text).RootElement.GetProperty("data").GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task A_finance_tool_on_a_property_outside_the_scope_is_a_404()
    {
        var cfo = await As("demo.cfo");
        foreach (var code in new[] { "noi-sense", "dscr", "value", "variance-note", "close-check", "collect" })
            Assert.Equal(HttpStatusCode.NotFound, (await cfo.PostAsJsonAsync($"/api/v1/tools/{code}/run", Body(propertyId: Guid.NewGuid()))).StatusCode);
    }

    [Fact]
    public async Task A_choice_that_is_not_an_option_is_a_404()
    {
        var cfo = await As("demo.cfo");
        var body = new { choices = new Dictionary<string, string> { ["vendor"] = "NOT-A-VENDOR" } };
        Assert.Equal(HttpStatusCode.NotFound, (await cfo.PostAsJsonAsync("/api/v1/tools/vendor-sheet/run", body)).StatusCode);
        // The asset manager holds the permissions but no project grant, so no project is an option.
        var asset = await As("demo.asset");
        var project = new { choices = new Dictionary<string, string> { ["project"] = DevelopmentFixtures.Alpha.ToString() } };
        var r = await asset.PostAsJsonAsync("/api/v1/tools/headroom/run", project);
        Assert.True(r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden, r.StatusCode.ToString());
    }

    [Fact]
    public async Task A_vehicle_is_an_option_only_through_a_grant()
    {
        // The asset manager holds INVESTOR.READ but no vehicle grant.
        var asset = await As("demo.asset");
        var data = (await Json(await asset.PostAsJsonAsync("/api/v1/tools/capital/run", Body()))).GetProperty("data");
        Assert.Empty(data.GetProperty("choosers")[0].GetProperty("options").EnumerateArray());
    }

    [Fact]
    public async Task The_funnel_tool_starts_from_the_scopes_own_rates()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.PostAsJsonAsync("/api/v1/tools/funnel-back/run", Body()))).GetProperty("data");
        var lines = data.GetProperty("comparison").GetProperty("lines").EnumerateArray().ToDictionary(l => l.GetProperty("key").GetString()!);
        Assert.Equal(63m, lines["applications"].GetProperty("base").GetDecimal()); // 25 / (40 of 100)
        Assert.Equal(290m, lines["prospects"].GetProperty("base").GetDecimal());   // 63 x 230 / 50, rounded up
    }
}

/// <summary>The tools over the expansion data. Hand calculations: docs/kpi-fixtures.md section 39.</summary>
public class ExpansionToolTests
{
    private static readonly Dictionary<string, decimal> None = new();

    [Fact]
    public void A_payment_plan_gives_the_odd_cents_to_the_last_instalment()
    {
        var account = new CollectionAccountData(Guid.NewGuid(), "RA-1", "101", true, 1000m, 40, null, null, null, false, null);
        var r = ToolCalculators.PaymentPlan(account, new DateOnly(2026, 12, 1), "USD", None, []);
        Assert.Equal(333.33m, r.Facts.Single(f => f.Key == "each").Value);
        Assert.Contains("15 Feb 2027: 333.34 USD", r.Draft);
    }

    [Fact]
    public void Move_in_readiness_counts_what_cannot_be_finished_by_each_date()
    {
        TurnItemData Unit(int days) => new(Guid.NewGuid(), "U", "B", "CLEAN", 1, new DateOnly(2026, 12, 1).AddDays(days), days, "AT_RISK", null, null, 0);
        var board = new TurnBoardData(Guid.NewGuid(), "P", new DateOnly(2026, 12, 1), "S", 5, 0, 5, 0, [Unit(1), Unit(1), Unit(1), Unit(5), Unit(5)], [], [], false, "");
        // Two a day: three due after one day, so one misses; five due after five days all fit.
        var r = ToolCalculators.MoveInPlan(board, new Dictionary<string, decimal> { ["perDay"] = 2m }, []);
        Assert.Equal(1m, r.Facts.Single(f => f.Key == "missed").Value);
    }

    [Fact]
    public void Refinancing_moves_interest_on_the_balance_and_finds_the_rate_at_the_minimum()
    {
        var loan = new LoanRow { LoanCode = "L", Balance = 10_000_000m, RatePercent = 5m, MinimumDscr = 1.25m, MaturityDate = new DateOnly(2028, 1, 1) };
        var test = new CovenantRow { LoanCode = "L", TrailingNoi = 1_000_000m, TrailingDebtService = 700_000m };
        var r = ToolCalculators.Refinance(loan, test, "P", new Dictionary<string, decimal> { ["ratePercent"] = 6m }, []);
        Assert.Equal(100_000m, r.Facts.Single(f => f.Key == "extra").Value);
        Assert.Equal(1.25m, r.Facts.Single(f => f.Key == "cover").Value);
        Assert.Equal(6m, r.Facts.Single(f => f.Key == "limit").Value);
    }

    [Fact]
    public void Overtime_is_annualised_at_time_and_a_half()
    {
        var weeks = Enumerable.Range(0, 4).Select(i => new StaffWeekRow { WeekStartDate = new DateOnly(2026, 11, 2).AddDays(7 * i), OvertimeHours = 20m }).ToList();
        var r = ToolCalculators.OvertimeOrHire(weeks, null, new Dictionary<string, decimal> { ["hourlyRate"] = 30m, ["hireCost"] = 50_000m }, []);
        Assert.Equal(46_800m, r.Facts.Single(f => f.Key == "overtime").Value);
        Assert.Equal(0.5m, r.Facts.Single(f => f.Key == "fte").Value);
    }

    [Fact]
    public void A_tool_with_nothing_to_read_says_so_and_invents_no_figure()
    {
        Assert.All(ToolCalculators.RateCheck(null, "USD", None, []).Facts, f => Assert.Null(f.Value));
        Assert.All(ToolCalculators.RepairOrReplace(null, "USD", None, []).Facts, f => Assert.Null(f.Value));
        Assert.All(ToolCalculators.RenewalPrice(null, null, new DateOnly(2026, 12, 1), None, []).Facts, f => Assert.Null(f.Value));
        Assert.All(ToolCalculators.DemandCheck(null, 0, None, []).Facts, f => Assert.Null(f.Value));
    }
}
