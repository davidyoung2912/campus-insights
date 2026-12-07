using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Finance analytics (Phase 9). Every id is a public GUID; there are no transaction, account or mapping ids (accounts are named by their ledger code). A figure that cannot be
// worked out has a null value, never 0. Amounts are in the currency the basis names. PERCENT is a ratio as a decimal. Every answer carries its basis: period, currency,
// the budget and forecast versions used, the period statuses, and whether the figures are certified.

/// <summary>How many months of the period have this status (MISSING when a month has no status row).</summary>
public sealed record PeriodStatusData(string StatusCode, int Months);

/// <summary>What every finance number is measured on.</summary>
public sealed record FinanceBasisData(string CurrencyCode, DateOnly PeriodStart, DateOnly PeriodEnd, int Months, string ActualBasis, IReadOnlyList<string> BudgetVersions,
    IReadOnlyList<string> ForecastVersions, string ForecastScenario, IReadOnlyList<PeriodStatusData> PeriodStatuses, IReadOnlyList<string> UnmappedAccountCodes, string Certification);

/// <summary>An actual against a comparison: the amount (actual minus comparison), the percent of the absolute comparison, and whether the difference is good for the business.</summary>
public sealed record VarianceData(string ComparisonBasis, decimal? Actual, decimal? Comparison, MetricResult Amount, MetricResult Percent, string Favorability);

public sealed record FinancePropertyData(PropertyRef Property, bool HasData, MetricResult Revenue, MetricResult Noi, MetricResult NoiMargin, VarianceData NoiVsBudget);

public sealed record FinanceMonthData(DateOnly Month, string? PeriodStatus, decimal? Revenue, decimal? Expenses, decimal? Noi, decimal? BudgetNoi, decimal? ForecastNoi);

public sealed record FinanceSummaryData(FinanceBasisData Basis, IReadOnlyList<MetricResult> Metrics, decimal? AverageRentableBeds, VarianceData RevenueVsBudget, VarianceData ExpensesVsBudget,
    VarianceData NoiVsBudget, VarianceData NoiVsForecast, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<FinancePropertyData> Properties, IReadOnlyList<FinanceMonthData> Months);

public sealed record PnlLineData(string Key, string Label, string Section, bool IsSubtotal, decimal? Actual, decimal? Budget, decimal? Forecast, decimal? BudgetVariance,
    MetricResult BudgetVariancePercent, string BudgetFavorability, decimal? ForecastVariance, string ForecastFavorability);

public sealed record ProfitAndLossData(FinanceBasisData Basis, IReadOnlyList<PnlLineData> Lines);

public sealed record BridgeStepData(string Key, string Label, string Section, decimal Actual, decimal Budget, decimal NoiImpact, string Favorability);

/// <summary>The NOI budget variance (FIN-007) split into the parts that add up to it. Unexplained is what the parts do not cover; it is 0 when the bridge reconciles.</summary>
public sealed record VarianceBridgeData(FinanceBasisData Basis, string MetricCode, string ComparisonBasis, decimal? StartingValue, decimal? EndingValue, decimal? Variance,
    IReadOnlyList<BridgeStepData> Steps, bool Reconciles, decimal Unexplained);

public sealed record AccountDetailRowData(string AccountCode, string AccountName, string NoiClassCode, string CategoryCode, bool IsControllable, decimal Actual, decimal? Budget,
    decimal? Forecast, decimal? BudgetVariance, MetricResult BudgetVariancePercent, string Favorability);

public sealed record AccountDetailData(FinanceBasisData Basis, IReadOnlyList<AccountDetailRowData> Rows);

public sealed record AgingBucketData(string BucketCode, string Label, bool IsDelinquent, MetricResult OpenBalance);

public sealed record ReceivablesPropertyData(PropertyRef Property, MetricResult Balance, MetricResult Delinquent);

public sealed record ReceivablesAgingData(DateOnly AsOf, DateOnly? SnapshotDate, string CurrencyCode, string DelinquentDefinition, MetricResult Balance, MetricResult Delinquent,
    IReadOnlyList<AgingBucketData> Buckets, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<ReceivablesPropertyData> Properties);

/// <summary>Maps finance results to the contract shapes. It copies calculator results and adds no number of its own.</summary>
/// <summary>One property on the asset watchlist: why it is there, and the two figures behind the reasons.</summary>
public sealed record WatchlistItemData(PropertyRef Property, IReadOnlyList<string> Reasons, MetricResult Noi, MetricResult NoiVsBudgetPercent, decimal? NoiVsBudgetAmount);

/// <summary><c>NoiShortfall</c> is the untuned threshold the rule used (0.05 = 5% below budget), so a reader can see the rule with the list.</summary>
public sealed record AssetWatchlistData(decimal NoiShortfall, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<WatchlistItemData> Items);

public static class FinanceMapper
{
    public const string ActualBasisText = "Monthly ledger totals by accounting date; each account is classed by the approved mapping in effect on the first day of the month.";
    public const string ForecastScenario = "BASE";

    public static FinanceBasisData Basis(FinanceResult r) => new(r.CurrencyCode, r.Period.Start, r.Period.End, r.Period.Months, ActualBasisText, r.BudgetVersions, r.ForecastVersions,
        ForecastScenario, r.PeriodStatuses.Select(s => new PeriodStatusData(s.StatusCode, s.Months)).ToList(), r.UnmappedAccounts, r.Status == MetricStatus.Provisional ? "PROVISIONAL" : "CERTIFIED");

    public static VarianceData Map(string basis, string metricCode, Variance v) =>
        new(basis, v.Actual, v.Comparison, MetricMapper.Map(FinanceCalculator.AmountMetric(metricCode, v)), MetricMapper.Map(v.Percent), v.Favorability);

    public static PropertyRef Ref(FinanceProperty p) => new(p.PropertyId, p.PropertyCode, p.PropertyName);

    public static FinancePropertyData Map(FinancePropertyResult p) =>
        new(Ref(p.Property), p.HasData, MetricMapper.Map(p.Revenue), MetricMapper.Map(p.Noi), MetricMapper.Map(p.NoiMargin), Map("BUDGET", MetricRegistry.NoiBudgetVariance, p.NoiVsBudget));

    public static FinanceMonthData Map(FinanceMonth m) => new(m.MonthStart, m.StatusCode, m.Revenue, m.Expenses, m.Noi, m.BudgetNoi, m.ForecastNoi);

    public static IReadOnlyList<MetricResult> Map(FinanceMetricSet m) =>
        MetricMapper.Map(m.OperatingRevenue, m.OperatingExpenses, m.Noi, m.NoiMargin, m.RevenuePerBed, m.ExpensePerBed, m.NoiPerBed, m.ControllableExpensePerBed);

    public static PnlLineData Map(PnlRow r) => new(r.Key, r.Label, r.Section, r.IsSubtotal, r.Actual, r.Budget, r.Forecast, r.VsBudget.Amount, MetricMapper.Map(r.VsBudget.Percent),
        r.VsBudget.Favorability, r.VsForecast.Amount, r.VsForecast.Favorability);

    public static BridgeStepData Map(BridgeStep s) => new(s.Key, s.Label, s.Section, s.Actual, s.Budget, s.NoiImpact, s.Favorability);

    public static AccountDetailRowData Map(AccountRow a) => new(a.AccountCode, a.AccountName, a.NoiClassCode, a.CategoryCode, a.IsControllable, a.Actual, a.Budget, a.Forecast,
        a.VsBudget.Amount, MetricMapper.Map(a.VsBudget.Percent), a.VsBudget.Favorability);
}
