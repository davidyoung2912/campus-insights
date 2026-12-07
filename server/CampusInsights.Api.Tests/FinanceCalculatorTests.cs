using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The finance calculations against the hand-calculated fixture of docs/kpi-fixtures.md section 13.</summary>
public class FinanceCalculatorTests
{
    private static readonly IReadOnlyList<FinanceLine> Actuals = FinanceFixtures.Actuals;
    private static readonly IReadOnlyList<FinanceLine> Budget = FinanceFixtures.Budget;
    private static readonly IReadOnlyList<FinanceLine> Forecast = FinanceFixtures.Forecast;

    [Fact]
    public void Totals_of_each_basis_match_the_hand_calculation()
    {
        var a = FinanceCalculator.Totals(Actuals);
        Assert.Equal((294_000m, 17_000m, 142_000m, 112_000m), (a.Revenue, a.Contra, a.Expenses, a.ControllableExpenses));
        Assert.Equal(277_000m, a.NetRevenue);
        Assert.Equal(135_000m, a.Noi);
        var b = FinanceCalculator.Totals(Budget);
        Assert.Equal((280_000m, 10_000m, 146_000m, 124_000m), (b.Revenue, b.Contra, b.Expenses, b.Noi));
        var f = FinanceCalculator.Totals(Forecast);
        Assert.Equal((286_000m, 13_000m, 145_000m, 128_000m), (f.Revenue, f.Contra, f.Expenses, f.Noi));
    }

    [Fact]
    public void An_unmapped_or_excluded_line_is_never_counted()
    {
        var withUnmapped = Actuals.Append(FinanceFixtures.UnmappedLine()).ToList();
        Assert.Equal(FinanceCalculator.Totals(Actuals), FinanceCalculator.Totals(withUnmapped));
        Assert.Equal(BasisTotals.Empty, FinanceCalculator.Totals([FinanceFixtures.UnmappedLine()]));
    }

    [Fact]
    public void Average_rentable_beds_is_the_sum_of_month_end_beds_over_the_months_with_actuals()
    {
        Assert.Equal(150m, FinanceCalculator.AverageRentableBeds(Actuals.ToList(), FinanceFixtures.Beds));
        // A bed row for a month with no ledger lines does not change the basis.
        var withDecember = FinanceFixtures.Beds.Append(new FinanceBedRow(FinanceFixtures.A, new DateOnly(2026, 12, 1), 999)).ToList();
        Assert.Equal(150m, FinanceCalculator.AverageRentableBeds(Actuals.ToList(), withDecember));
        Assert.Null(FinanceCalculator.AverageRentableBeds(Actuals.ToList(), []));
        Assert.Null(FinanceCalculator.AverageRentableBeds([], FinanceFixtures.Beds));
    }

    [Fact]
    public void Metrics_are_the_hand_calculated_values()
    {
        var m = FinanceCalculator.Metrics(FinanceCalculator.Totals(Actuals), 150m);
        Assert.Equal(277_000m, m.OperatingRevenue.Value);
        Assert.Equal(142_000m, m.OperatingExpenses.Value);
        Assert.Equal(135_000m, m.Noi.Value);
        Assert.Equal(0.487365m, Math.Round(m.NoiMargin.Value!.Value, 6));
        Assert.Equal((135_000m, 277_000m), (m.NoiMargin.Numerator, m.NoiMargin.Denominator));
        Assert.Equal(1846.6667m, Math.Round(m.RevenuePerBed.Value!.Value, 4));
        Assert.Equal(946.6667m, Math.Round(m.ExpensePerBed.Value!.Value, 4));
        Assert.Equal(900m, m.NoiPerBed.Value);
        Assert.Equal(746.6667m, Math.Round(m.ControllableExpensePerBed.Value!.Value, 4));
    }

    [Fact]
    public void A_ratio_without_a_denominator_is_unavailable_never_zero()
    {
        var noBeds = FinanceCalculator.Metrics(FinanceCalculator.Totals(Actuals), null);
        Assert.Null(noBeds.NoiPerBed.Value);
        Assert.Equal(UnavailableReason.NoData, noBeds.NoiPerBed.Reason);
        Assert.Equal(135_000m, noBeds.Noi.Value);

        var noRevenue = FinanceCalculator.Metrics(FinanceCalculator.Totals(Actuals.Where(l => l.NoiClassCode == NoiClasses.OperatingExpense)), 150m);
        Assert.Null(noRevenue.NoiMargin.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, noRevenue.NoiMargin.Reason);
        Assert.Equal(-142_000m, noRevenue.Noi.Value);

        var nothing = FinanceCalculator.Metrics(BasisTotals.Empty, null);
        Assert.All(new[] { nothing.OperatingRevenue, nothing.OperatingExpenses, nothing.Noi, nothing.NoiMargin, nothing.RevenuePerBed }, v =>
        {
            Assert.Null(v.Value);
            Assert.Equal(UnavailableReason.NoData, v.Reason);
        });
    }

    [Fact]
    public void Variances_are_actual_minus_comparison_with_category_aware_favorability()
    {
        var revenue = FinanceCalculator.Compare(Direction.HigherIsFavorable, 277_000m, 270_000m);
        Assert.Equal(7_000m, revenue.Amount);
        Assert.Equal("FAVORABLE", revenue.Favorability);

        var expenses = FinanceCalculator.Compare(Direction.LowerIsFavorable, 142_000m, 146_000m);
        Assert.Equal(-4_000m, expenses.Amount);
        Assert.Equal("FAVORABLE", expenses.Favorability);
        Assert.Equal("UNFAVORABLE", FinanceCalculator.Compare(Direction.LowerIsFavorable, 150_000m, 146_000m).Favorability);
        Assert.Equal("NEUTRAL", FinanceCalculator.Compare(Direction.LowerIsFavorable, 146_000m, 146_000m).Favorability);

        var noi = FinanceCalculator.Compare(Direction.HigherIsFavorable, 135_000m, 124_000m);
        Assert.Equal(11_000m, noi.Amount);
        Assert.Equal(0.088710m, Math.Round(noi.Percent.Value!.Value, 6));
    }

    [Fact]
    public void A_zero_budget_gives_an_amount_but_no_percent_and_no_budget_gives_neither()
    {
        var zero = FinanceCalculator.Compare(Direction.HigherIsFavorable, 5_000m, 0m);
        Assert.Equal(5_000m, zero.Amount);
        Assert.Null(zero.Percent.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, zero.Percent.Reason);
        Assert.Equal("FAVORABLE", zero.Favorability);

        var none = FinanceCalculator.Compare(Direction.HigherIsFavorable, 5_000m, null);
        Assert.Null(none.Amount);
        Assert.Equal(UnavailableReason.NoData, none.Percent.Reason);
        Assert.Equal("NOT_APPLICABLE", none.Favorability);
        Assert.Null(FinanceCalculator.AmountMetric(MetricRegistry.NoiBudgetVariance, none).Value);
    }

    [Fact]
    public void A_negative_budget_uses_its_absolute_value_for_the_percent()
    {
        var v = FinanceCalculator.Compare(Direction.HigherIsFavorable, -90m, -100m);
        Assert.Equal(10m, v.Amount);
        Assert.Equal(0.1m, v.Percent.Value);
    }

    [Fact]
    public void The_bridge_parts_add_up_to_the_noi_variance_with_nothing_left_over()
    {
        var bridge = FinanceCalculator.Bridge(Actuals.ToList(), Budget.ToList());
        Assert.Equal(124_000m, bridge.Starting);
        Assert.Equal(135_000m, bridge.Ending);
        Assert.Equal(11_000m, bridge.Variance);
        Assert.Equal(["RENT", "CONCESSION", "INSURANCE", "PAYROLL"], bridge.Steps.Select(s => s.Key));
        Assert.Equal([14_000m, -7_000m, 0m, 4_000m], bridge.Steps.Select(s => s.NoiImpact));
        Assert.Equal(bridge.Variance, bridge.Steps.Sum(s => s.NoiImpact));
        Assert.Equal(0m, bridge.Unexplained);
        Assert.True(bridge.Reconciles);
        Assert.Equal(["FAVORABLE", "UNFAVORABLE", "NEUTRAL", "FAVORABLE"], bridge.Steps.Select(s => s.Favorability));
    }

    [Fact]
    public void A_category_with_actuals_but_no_budget_still_reconciles()
    {
        var budgetWithoutInsurance = Budget.Where(l => l.CategoryCode != "INSURANCE").ToList();
        var bridge = FinanceCalculator.Bridge(Actuals.ToList(), budgetWithoutInsurance);
        Assert.Equal(-30_000m, bridge.Steps.Single(s => s.Key == "INSURANCE").NoiImpact);
        Assert.True(bridge.Reconciles);
        Assert.Equal(bridge.Variance, bridge.Steps.Sum(s => s.NoiImpact));
    }

    [Fact]
    public void Without_a_budget_the_bridge_is_unknown_not_empty_and_zero()
    {
        var bridge = FinanceCalculator.Bridge(Actuals.ToList(), []);
        Assert.Null(bridge.Variance);
        Assert.Null(bridge.Starting);
        Assert.Empty(bridge.Steps);
    }

    [Fact]
    public void The_profit_and_loss_has_each_category_the_subtotals_and_noi()
    {
        var pnl = FinanceCalculator.Pnl(Actuals.ToList(), Budget.ToList(), Forecast.ToList());
        Assert.Equal(["RENT", "CONCESSION", "OPERATING_REVENUE", "INSURANCE", "PAYROLL", "OPERATING_EXPENSES", "NOI"], pnl.Select(r => r.Key));
        var rent = pnl.Single(r => r.Key == "RENT");
        Assert.Equal((294_000m, 280_000m, 286_000m), (rent.Actual, rent.Budget, rent.Forecast));
        var concession = pnl.Single(r => r.Key == "CONCESSION");
        Assert.Equal(7_000m, concession.VsBudget.Amount);
        Assert.Equal("UNFAVORABLE", concession.VsBudget.Favorability);
        var revenue = pnl.Single(r => r.Key == "OPERATING_REVENUE");
        Assert.Equal((277_000m, 270_000m, 273_000m), (revenue.Actual, revenue.Budget, revenue.Forecast));
        var expenses = pnl.Single(r => r.Key == "OPERATING_EXPENSES");
        Assert.Equal((142_000m, 146_000m, 145_000m), (expenses.Actual, expenses.Budget, expenses.Forecast));
        var noi = pnl.Single(r => r.Key == "NOI");
        Assert.Equal((135_000m, 124_000m, 128_000m), (noi.Actual, noi.Budget, noi.Forecast));
        Assert.Equal(11_000m, noi.VsBudget.Amount);
        Assert.Equal(7_000m, noi.VsForecast.Amount);
        Assert.True(noi.IsSubtotal);
    }

    [Fact]
    public void A_basis_with_no_lines_is_unknown_in_the_profit_and_loss()
    {
        var pnl = FinanceCalculator.Pnl(Actuals.ToList(), [], []);
        Assert.All(pnl, r =>
        {
            Assert.NotNull(r.Actual);
            Assert.Null(r.Budget);
            Assert.Null(r.Forecast);
            Assert.Null(r.VsBudget.Amount);
        });
    }

    [Fact]
    public void Accounts_list_actual_budget_and_variance_in_code_order()
    {
        var rows = FinanceCalculator.Accounts(Actuals.ToList(), Budget.ToList(), Forecast.ToList());
        Assert.Equal(["4000", "4090", "5000", "5400"], rows.Select(r => r.AccountCode));
        Assert.Equal([294_000m, 17_000m, 112_000m, 30_000m], rows.Select(r => r.Actual));
        Assert.Equal([280_000m, 10_000m, 116_000m, 30_000m], rows.Select(r => r.Budget));
        Assert.Equal(["FAVORABLE", "UNFAVORABLE", "FAVORABLE", "NEUTRAL"], rows.Select(r => r.VsBudget.Favorability));
    }

    [Fact]
    public void An_unmapped_account_is_listed_as_unmapped_with_no_variance()
    {
        var rows = FinanceCalculator.Accounts(Actuals.Append(FinanceFixtures.UnmappedLine()).ToList(), Budget.ToList(), Forecast.ToList());
        var legal = rows.Single(r => r.AccountCode == "6100");
        Assert.Equal(NoiClasses.Unmapped, legal.NoiClassCode);
        Assert.Equal(999m, legal.Actual);
        Assert.Null(legal.VsBudget.Amount);
    }

    [Fact]
    public void Months_carry_noi_actual_budget_forecast_and_status()
    {
        var months = FinanceCalculator.Months(FinanceFixtures.Oct, FinanceFixtures.Nov, Actuals.ToList(), Budget.ToList(), Forecast.ToList(), FinanceFixtures.OpenPeriods.ToList());
        Assert.Equal([FinanceFixtures.Oct, FinanceFixtures.Nov], months.Select(m => m.MonthStart));
        Assert.Equal([65_000m, 70_000m], months.Select(m => m.Noi));
        Assert.Equal([62_000m, 62_000m], months.Select(m => m.BudgetNoi));
        Assert.Equal([64_000m, 64_000m], months.Select(m => m.ForecastNoi));
        Assert.Equal([135_000m, 142_000m], months.Select(m => m.Revenue));
        Assert.Equal(["CLOSED", "PROVISIONAL"], months.Select(m => m.StatusCode));
        Assert.Equal(135_000m, months.Sum(m => m.Noi));
    }

    [Fact]
    public void A_month_with_no_lines_has_no_value_not_zero()
    {
        var months = FinanceCalculator.Months(FinanceFixtures.Oct, new DateOnly(2026, 12, 1), Actuals.ToList(), Budget.ToList(), Forecast.ToList(), []);
        Assert.Null(months[2].Noi);
        Assert.Null(months[2].BudgetNoi);
        Assert.Null(months[2].StatusCode);
    }

    [Fact]
    public void Property_results_sum_to_the_portfolio_and_the_margin_is_a_ratio_of_sums()
    {
        var a = FinanceCalculator.PropertyResult(FinanceFixtures.Properties[0], Actuals.ToList(), Budget.ToList());
        var b = FinanceCalculator.PropertyResult(FinanceFixtures.Properties[1], Actuals.ToList(), Budget.ToList());
        Assert.Equal((93_000m, 9_000m), (a.Noi.Value, a.NoiVsBudget.Amount));
        Assert.Equal((42_000m, 2_000m), (b.Noi.Value, b.NoiVsBudget.Amount));
        Assert.Equal(11_000m, a.NoiVsBudget.Amount + b.NoiVsBudget.Amount);
        Assert.Equal(0.476923m, Math.Round(a.NoiMargin.Value!.Value, 6));
        Assert.Equal(0.512195m, Math.Round(b.NoiMargin.Value!.Value, 6));

        var portfolio = FinanceCalculator.Metrics(FinanceCalculator.Totals(Actuals), 150m).NoiMargin.Value!.Value;
        var mean = (a.NoiMargin.Value!.Value + b.NoiMargin.Value!.Value) / 2m;
        Assert.Equal(0.487365m, Math.Round(portfolio, 6));
        Assert.NotEqual(Math.Round(mean, 6), Math.Round(portfolio, 6));
    }

    [Fact]
    public void A_property_with_no_lines_has_no_values()
    {
        var none = FinanceCalculator.PropertyResult(new FinanceProperty(Guid.NewGuid(), "FX-N", "Fixture N"), Actuals.ToList(), Budget.ToList());
        Assert.False(none.HasData);
        Assert.Null(none.Noi.Value);
        Assert.Null(none.NoiVsBudget.Amount);
    }

    [Fact]
    public void Receivables_are_hand_calculated_and_the_delinquent_rate_is_a_ratio_of_sums()
    {
        var rows = FinanceFixtures.Receivables;
        var balance = FinanceCalculator.Balance(rows);
        Assert.Equal(95_000m, balance.Value);
        var late = FinanceCalculator.Delinquent(rows);
        Assert.Equal((11_000m, 95_000m), (late.Numerator, late.Denominator));
        Assert.Equal(0.115789m, Math.Round(late.Value!.Value, 6));

        var a = FinanceCalculator.Delinquent(rows.Where(r => r.PropertyId == FinanceFixtures.A).ToList());
        var b = FinanceCalculator.Delinquent(rows.Where(r => r.PropertyId == FinanceFixtures.B).ToList());
        Assert.Equal(10_000m / 70_000m, a.Value);
        Assert.Equal(0.04m, b.Value);
        Assert.NotEqual(Math.Round((a.Value!.Value + b.Value!.Value) / 2m, 6), Math.Round(late.Value!.Value, 6));

        Assert.Equal([70_000m, 14_000m, 6_000m, 3_000m, 2_000m], ReceivablesParameters.Buckets.Select(x => FinanceCalculator.Aged(rows, x).Value));
        Assert.Equal(balance.Value, ReceivablesParameters.Buckets.Sum(x => FinanceCalculator.Aged(rows, x).Value));
    }

    [Fact]
    public void No_receivable_rows_means_unavailable_and_an_empty_balance_is_a_zero_denominator()
    {
        Assert.Equal(UnavailableReason.NoData, FinanceCalculator.Balance([]).Reason);
        Assert.Equal(UnavailableReason.NoData, FinanceCalculator.Delinquent([]).Reason);
        var zeros = new[] { FinanceFixtures.R(FinanceFixtures.A, "CURRENT", 0m), FinanceFixtures.R(FinanceFixtures.A, "31_60", 0m) };
        var rate = FinanceCalculator.Delinquent(zeros);
        Assert.Null(rate.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, rate.Reason);
        Assert.Equal(0m, FinanceCalculator.Balance(zeros).Value);
    }

    [Theory]
    [InlineData("2026-12-06", "2026-11-01")]
    [InlineData("2026-11-30", "2026-11-01")]
    [InlineData("2026-11-29", "2026-10-01")]
    [InlineData("2027-01-01", "2026-12-01")]
    public void The_last_complete_month_is_the_as_of_month_only_on_its_last_day(string asOf, string expected)
        => Assert.Equal(DateOnly.Parse(expected), FinanceCalculator.LastCompleteMonth(DateOnly.Parse(asOf)));

    [Fact]
    public void Months_between_counts_both_ends()
    {
        Assert.Equal(1, FinanceCalculator.MonthsBetween(FinanceFixtures.Oct, FinanceFixtures.Oct));
        Assert.Equal(11, FinanceCalculator.MonthsBetween(new DateOnly(2026, 1, 1), FinanceFixtures.Nov));
        Assert.Equal(14, FinanceCalculator.MonthsBetween(new DateOnly(2025, 10, 1), new DateOnly(2026, 11, 1)));
    }
}
