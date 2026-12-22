using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The finance service and dashboard over the fixture store: status, warnings, the period and the composed dashboard.</summary>
public class FinanceServiceTests
{
    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now;
    }

    private static readonly OccupancyFilter All = new();
    private static readonly FinancePeriod Both = new(FinanceFixtures.Oct, FinanceFixtures.Nov);

    private static FinanceService Service(FixtureFinanceStore? store = null)
        => new(store ?? new FixtureFinanceStore(), new FakeReferenceStore(), new FixedClock(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc)));

    private static FinanceFacts Facts(IReadOnlyList<FinanceLine>? actuals = null, IReadOnlyList<FinanceLine>? budget = null, IReadOnlyList<FinanceLine>? forecast = null,
        IReadOnlyList<FinancePeriodRow>? periods = null, IReadOnlyList<FinanceProperty>? properties = null)
        => new(properties ?? FinanceFixtures.Properties, actuals ?? FinanceFixtures.Actuals, budget ?? FinanceFixtures.Budget, forecast ?? FinanceFixtures.Forecast, FinanceFixtures.Beds,
            periods ?? FinanceFixtures.ClosedPeriods);

    [Fact]
    public async Task A_clean_closed_period_is_synthetic_with_the_hand_calculated_values_and_no_warnings()
    {
        var r = await Service().FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Synthetic, r.Status);
        Assert.Empty(r.Warnings);
        Assert.Equal(135_000m, r.Metrics.Noi.Value);
        Assert.Equal(11_000m, r.NoiVsBudget.Amount);
        Assert.Equal(7_000m, r.NoiVsForecast.Amount);
        Assert.Equal(7_000m, r.RevenueVsBudget.Amount);
        Assert.Equal(-4_000m, r.ExpensesVsBudget.Amount);
        Assert.Equal(["FX-BUDGET-V1"], r.BudgetVersions);
        Assert.Equal(["FX-FORECAST-V2"], r.ForecastVersions);
        Assert.Equal((2, 2), (r.PropertiesInScope, r.PropertiesWithData));
        Assert.Equal("USD", r.CurrencyCode);
        Assert.True(r.Bridge.Reconciles);
        Assert.Equal(MetricRegistry.Version, r.MetricDefinitionVersion);
    }

    [Fact]
    public async Task A_month_that_is_provisional_makes_the_result_provisional_and_says_so()
    {
        var store = new FixtureFinanceStore(FinanceFixtures.Facts(FinanceFixtures.OpenPeriods));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Provisional, r.Status);
        Assert.Contains(r.Warnings, w => w.Contains("1 of 2 months are not closed"));
        Assert.Equal(135_000m, r.Metrics.Noi.Value);
        Assert.Equal("PROVISIONAL", FinanceMapper.Basis(r).Certification);
        Assert.Equal([new PeriodStatusCount("CLOSED", 1), new PeriodStatusCount("PROVISIONAL", 1)], r.PeriodStatuses);
    }

    [Fact]
    public async Task A_month_with_no_status_row_is_not_final()
    {
        var store = new FixtureFinanceStore(Facts(periods: []));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Provisional, r.Status);
        Assert.Contains(r.Warnings, w => w.Contains("without a status"));
    }

    [Fact]
    public async Task A_restated_month_is_flagged_but_does_not_block_certification()
    {
        var store = new FixtureFinanceStore(Facts(periods: [new(FinanceFixtures.Oct, PeriodStatuses.Restated), new(FinanceFixtures.Nov, PeriodStatuses.Closed)]));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Synthetic, r.Status);
        Assert.Contains(r.Warnings, w => w.Contains("restated"));
    }

    [Fact]
    public async Task An_unmapped_account_blocks_certification_and_is_left_out_of_the_totals()
    {
        var store = new FixtureFinanceStore(Facts(actuals: FinanceFixtures.Actuals.Append(FinanceFixtures.UnmappedLine()).ToList()));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Provisional, r.Status);
        Assert.Equal(["6100"], r.UnmappedAccounts);
        Assert.Equal(135_000m, r.Metrics.Noi.Value);
        Assert.Contains(r.Warnings, w => w.Contains("6100") && w.Contains("no approved mapping"));
        Assert.Contains(r.Accounts, a => a.AccountCode == "6100" && a.NoiClassCode == NoiClasses.Unmapped);
    }

    [Fact]
    public async Task A_property_with_no_ledger_lines_makes_the_result_partial()
    {
        var third = new FinanceProperty(Guid.NewGuid(), "FX-N", "Fixture N");
        var store = new FixtureFinanceStore(Facts(properties: [.. FinanceFixtures.Properties, third]));
        // The fixture store hides nothing for the finance user, so the third property is in scope with no lines.
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Partial, r.Status);
        Assert.Equal((3, 2), (r.PropertiesInScope, r.PropertiesWithData));
        Assert.Contains(r.Warnings, w => w.Contains("1 of 3 properties have no ledger lines"));
        Assert.False(r.Properties.Single(p => p.Property.PropertyCode == "FX-N").HasData);
    }

    [Fact]
    public async Task Old_ledger_months_make_the_result_stale()
    {
        var r = await Service().FinanceAsync(102, new DateOnly(2027, 3, 15), Both, All, CancellationToken.None);
        Assert.Equal(MetricStatus.Stale, r.Status);
        Assert.Contains(r.Warnings, w => w.Contains("2 properties have no ledger month newer than"));
    }

    [Fact]
    public async Task Nothing_visible_is_failed_and_every_metric_is_unavailable()
    {
        var r = await Service().FinanceAsync(100, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal(0, r.PropertiesInScope);
        Assert.False(r.Actual.HasRows);
        Assert.Null(r.Metrics.Noi.Value);
        Assert.Null(r.NoiVsBudget.Amount);
        Assert.Empty(r.Bridge.Steps);
    }

    [Fact]
    public async Task No_budget_means_no_variance_and_a_warning_never_a_zero_variance()
    {
        var store = new FixtureFinanceStore(Facts(budget: []));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Null(r.NoiVsBudget.Amount);
        Assert.Equal(135_000m, r.Metrics.Noi.Value);
        Assert.Contains(r.Warnings, w => w.Contains("no approved budget"));
        Assert.Empty(r.BudgetVersions);
    }

    [Fact]
    public async Task An_account_with_actuals_and_no_budget_line_is_named_in_a_warning()
    {
        var store = new FixtureFinanceStore(Facts(budget: FinanceFixtures.Budget.Where(l => l.AccountCode != "5400").ToList()));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Contains(r.Warnings, w => w.Contains("5400"));
        Assert.True(r.Bridge.Reconciles);
    }

    [Fact]
    public async Task Amounts_in_another_currency_are_left_out_and_never_converted()
    {
        var euro = FinanceFixtures.Actuals.Select(l => l with { CurrencyCode = "EUR" }).Take(1).ToList();
        var store = new FixtureFinanceStore(Facts(actuals: [.. FinanceFixtures.Actuals, .. euro]));
        var r = await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal("USD", r.CurrencyCode);
        Assert.Equal(135_000m, r.Metrics.Noi.Value);
        Assert.Contains(r.Warnings, w => w.Contains("currency other than USD"));
    }

    [Fact]
    public async Task The_store_is_asked_for_the_months_of_the_period_for_the_callers_own_key()
    {
        var store = new FixtureFinanceStore();
        await Service(store).FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);
        Assert.Equal((102L, FinanceFixtures.Oct, FinanceFixtures.Nov), (store.LastUserKey, store.LastFromMonth, store.LastToMonth));
    }

    [Fact]
    public void The_default_period_is_the_year_to_date_of_the_last_complete_month()
    {
        var p = Service().ResolvePeriod(new DateOnly(2026, 12, 6), null, null);
        Assert.Equal((new DateOnly(2026, 1, 1), new DateOnly(2026, 11, 1), 11), (p.FromMonth, p.ToMonth, p.Months));
        Assert.Equal(new DateOnly(2026, 11, 30), p.End);
        var onMonthEnd = Service().ResolvePeriod(new DateOnly(2026, 11, 30), null, null);
        Assert.Equal(new DateOnly(2026, 11, 1), onMonthEnd.ToMonth);
    }

    [Fact]
    public void Dates_are_read_as_the_months_they_fall_in_and_cannot_reach_a_month_that_is_not_over()
    {
        var p = Service().ResolvePeriod(new DateOnly(2026, 12, 6), new DateOnly(2026, 9, 17), new DateOnly(2026, 10, 3));
        Assert.Equal((new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1)), (p.FromMonth, p.ToMonth));
        var capped = Service().ResolvePeriod(new DateOnly(2026, 12, 6), new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30));
        Assert.Equal(new DateOnly(2026, 11, 1), capped.ToMonth);
    }

    [Fact]
    public void A_period_that_is_backwards_or_too_long_is_a_400()
    {
        var backwards = Assert.Throws<ApiException>(() => Service().ResolvePeriod(new DateOnly(2026, 12, 6), new DateOnly(2026, 11, 1), new DateOnly(2026, 9, 30)));
        Assert.Equal(400, backwards.Status);
        var tooLong = Assert.Throws<ApiException>(() => Service().ResolvePeriod(new DateOnly(2026, 12, 6), new DateOnly(2023, 1, 1), new DateOnly(2026, 11, 1)));
        Assert.Equal(400, tooLong.Status);
        // Asking only for a start after the last complete month is backwards too.
        Assert.Throws<ApiException>(() => Service().ResolvePeriod(new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 1), null));
    }

    [Fact]
    public async Task Receivables_are_the_hand_calculated_values_with_a_snapshot_date()
    {
        var r = await Service().ReceivablesAsync(102, FinanceFixtures.AsOf, All, CancellationToken.None);
        Assert.Equal(95_000m, r.Balance.Value);
        Assert.Equal(0.115789m, Math.Round(r.Delinquent.Value!.Value, 6));
        Assert.Equal(new DateOnly(2026, 11, 30), r.SnapshotDate);
        Assert.Equal(MetricStatus.Synthetic, r.Status);
        Assert.Equal(5, r.Buckets.Count);
        Assert.Equal((2, 2), (r.PropertiesInScope, r.PropertiesWithData));
    }

    [Fact]
    public async Task Receivables_with_no_snapshot_are_unavailable_not_zero()
    {
        var store = new FixtureFinanceStore(receivables: []);
        var r = await Service(store).ReceivablesAsync(102, FinanceFixtures.AsOf, All, CancellationToken.None);
        Assert.Null(r.Balance.Value);
        Assert.Null(r.SnapshotDate);
        Assert.Equal(MetricStatus.Failed, r.Status);
    }

    [Fact]
    public async Task A_snapshot_after_the_as_of_date_is_never_read()
    {
        var r = await Service().ReceivablesAsync(102, new DateOnly(2026, 11, 1), All, CancellationToken.None);
        Assert.Null(r.Balance.Value);
    }

    // ---- The dashboard --------------------------------------------------------------------------------------------------------------------------------------

    private static async Task<DashboardResult> Dashboard(FixtureFinanceStore? store = null, OccupancyFilter? filter = null, ScopeContext? scope = null)
    {
        var finance = Service(store);
        return await new FinanceDashboardService(finance).FinanceAsync(102, FinanceFixtures.AsOf, Both, filter ?? All, scope ?? new ScopeContext(), CancellationToken.None);
    }

    [Fact]
    public async Task The_dashboard_has_the_scorecard_basis_trend_bridge_pnl_properties_accounts_and_receivables_in_order()
    {
        var d = (await Dashboard()).Data;
        Assert.Equal("FINANCE", d.DashboardCode);
        Assert.Equal(["finance-kpis", "finance-basis", "finance-trend", "finance-revenue-month", "noi-bridge", "finance-pnl", "property-noi-ranking",
            "finance-noi-vs-budget", "finance-margin-strip", "finance-margin-map", "finance-revenue-mix", "property-noi", "account-detail", "finance-expense-map", "receivables-aging"],
            d.Widgets.Select(w => w.Key));
        Assert.Equal(["revenue", "expenses", "noi", "noi-margin", "noi-per-bed", "delinquent"], d.Kpis.Select(k => k.Key));
    }

    [Fact]
    public async Task The_cards_carry_the_value_the_budget_variance_and_whether_it_is_good()
    {
        var kpis = (await Dashboard()).Data.Kpis.ToDictionary(k => k.Key);
        var noi = kpis["noi"].Metric;
        Assert.Equal((MetricRegistry.Noi, 135_000m, 11_000m, 124_000m), (noi.Code, noi.Value, noi.Variance, noi.PriorValue));
        Assert.Equal(("CURRENCY", "UP", "FAVORABLE", "budget"), (noi.VarianceUnit, noi.Trend, noi.Favorability, noi.ComparisonLabel));
        Assert.Equal("CERTIFIED", noi.CertificationStatus);
        var expenses = kpis["expenses"].Metric;
        Assert.Equal((-4_000m, "DOWN", "FAVORABLE"), (expenses.Variance, expenses.Trend, expenses.Favorability));
        Assert.Equal(0.115789m, Math.Round(kpis["delinquent"].Metric.Value!.Value, 6));
        Assert.Null(kpis["noi"].Severity);
    }

    [Fact]
    public async Task Noi_well_behind_budget_puts_a_warning_on_the_card()
    {
        var behind = FinanceFixtures.Actuals.Select(l => l.AccountCode == "5000" ? l with { Amount = l.Amount * 2m } : l).ToList();
        var d = (await Dashboard(new FixtureFinanceStore(Facts(actuals: behind)))).Data;
        var noi = d.Kpis.Single(k => k.Key == "noi");
        Assert.Equal("WARNING", noi.Severity);
        Assert.Equal("UNFAVORABLE", noi.Metric.Favorability);
    }

    [Fact]
    public async Task A_provisional_period_marks_every_card_provisional()
    {
        var d = (await Dashboard(new FixtureFinanceStore(FinanceFixtures.Facts(FinanceFixtures.OpenPeriods)))).Data;
        Assert.All(d.Kpis.Where(k => k.Key != "delinquent"), k => Assert.Equal("PROVISIONAL", k.Metric.CertificationStatus));
    }

    [Fact]
    public async Task The_bridge_widget_ends_with_a_total_that_equals_the_sum_of_its_parts()
    {
        var table = (await Dashboard()).Data.Widgets.Single(w => w.Key == "noi-bridge").Table!;
        var impacts = table.Rows.Select(r => (decimal)r["impact"]!).ToList();
        Assert.Equal(5, impacts.Count);
        Assert.Equal(impacts[..^1].Sum(), impacts[^1]);
        Assert.Equal("NOI variance", table.Rows[^1]["step"]);
        Assert.Equal(11_000m, impacts[^1]);
    }

    [Fact]
    public async Task The_ranking_puts_the_property_furthest_behind_budget_first_and_links_to_its_finance_page()
    {
        var items = (await Dashboard()).Data.Widgets.Single(w => w.Key == "property-noi-ranking").Items!;
        Assert.Equal(["Fixture B", "Fixture A"], items.Select(i => (string)i["label"]!));
        Assert.Equal(2_000m, items[0]["value"]);
        Assert.Equal($"/finance/properties/{FinanceFixtures.B:D}", items[0]["route"]);
    }

    [Fact]
    public async Task A_single_property_dashboard_has_no_ranking_and_carries_the_property_name()
    {
        var filter = new OccupancyFilter(PropertyId: FinanceFixtures.A);
        var d = (await Dashboard(filter: filter, scope: new ScopeContext(PropertyIds: [FinanceFixtures.A]))).Data;
        Assert.DoesNotContain(d.Widgets, w => w.Key == "property-noi-ranking");
        Assert.Equal("Fixture A", d.Title);
        Assert.Equal(93_000m, d.Kpis.Single(k => k.Key == "noi").Metric.Value);
    }

    [Fact]
    public async Task The_basis_text_names_the_period_currency_versions_statuses_and_certification()
    {
        var text = (await Dashboard()).Data.Widgets.Single(w => w.Key == "finance-basis").Text!;
        Assert.Contains("October 2026 to November 2026", text);
        Assert.Contains("USD", text);
        Assert.Contains("FX-BUDGET-V1", text);
        Assert.Contains("FX-FORECAST-V2", text);
        Assert.Contains("2 closed", text);
        Assert.Contains("Every account has an approved mapping", text);
        Assert.Contains("certified", text);
    }

    [Fact]
    public async Task The_dashboard_quality_is_the_weakest_of_its_parts()
    {
        var provisional = await Dashboard(new FixtureFinanceStore(FinanceFixtures.Facts(FinanceFixtures.OpenPeriods)));
        Assert.Equal(MetricStatus.Provisional, provisional.Quality.Status);
        Assert.True(provisional.HasValue);
        var empty = await new FinanceDashboardService(Service()).FinanceAsync(100, FinanceFixtures.AsOf, Both, All, new ScopeContext(), CancellationToken.None);
        Assert.False(empty.HasValue);
    }

    [Fact]
    public async Task No_widget_text_or_table_cell_names_an_internal_key()
    {
        var d = (await Dashboard()).Data;
        var json = System.Text.Json.JsonSerializer.Serialize(d);
        Assert.DoesNotMatch(@"""\w+Key""\s*:", json);
    }
}

/// <summary>The finance persona's workspace configuration and what finance permissions open.</summary>
public class FinanceWorkspaceTests
{
    private static readonly IReadOnlySet<string> FinanceUser = new HashSet<string> { PermissionCodes.PortfolioRead, PermissionCodes.FinanceRead, PermissionCodes.ActionsWrite, PermissionCodes.ReportsExport };

    [Fact]
    public void The_finance_persona_has_its_own_home_and_finance_tab_and_no_leasing_screens()
    {
        var config = WorkspaceCatalog.For("finance");
        Assert.Same(WorkspaceCatalog.Finance, config);
        Assert.Equal("finance", config.HomeDashboard);
        Assert.Equal(["home", "finance", "work", "me"], WorkspaceCatalog.NavigationFor(config, FinanceUser).Select(t => t.Key));
        Assert.Equal("/finance", WorkspaceCatalog.NavigationFor(config, FinanceUser).Single(t => t.Key == "finance").Route);
        Assert.Equal(config.Widgets.Count, config.Widgets.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void The_finance_tab_and_home_need_finance_read_and_nothing_else_is_asked_of_the_leasing_permissions()
    {
        Assert.Equal(["home", "work", "me"], WorkspaceCatalog.NavigationFor(WorkspaceCatalog.Finance, new HashSet<string> { PermissionCodes.ActionsWrite }).Select(t => t.Key));
        Assert.True(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Finance, new HashSet<string> { PermissionCodes.FinanceRead }));
        Assert.False(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Finance, new HashSet<string> { PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead }));
    }

    [Fact]
    public void The_other_personas_do_not_get_the_finance_tab()
    {
        var everything = new HashSet<string>(FinanceUser) { PermissionCodes.LeasingRead };
        foreach (var c in new[] { WorkspaceCatalog.Executive, WorkspaceCatalog.Coo, WorkspaceCatalog.Default })
            Assert.DoesNotContain("finance", WorkspaceCatalog.NavigationFor(c, everything).Select(t => t.Key));
    }
}
