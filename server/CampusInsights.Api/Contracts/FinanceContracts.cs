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
/// <summary>The NOI budget variance as a tree (V6b). The root is null when there is no actual or no budget.</summary>
public sealed record NoiTreeData(FinanceBasisData Basis, Metrics.NoiTreeNode? Root, bool Reconciles, decimal Unexplained);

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

/// <summary>Cash applied, in the basis currency. <c>NetReceived</c> is receipts less reversals; adjustments and other applications stand alone because the ledger gives them no sign.</summary>
public sealed record CashTotalsData(decimal Receipts, decimal Reversals, decimal NetReceived, decimal Adjustments, decimal Other, int Entries);

public sealed record CashMonthData(DateOnly Month, CashTotalsData Totals);

public sealed record CashPropertyData(PropertyRef Property, bool HasData, CashTotalsData Totals);

public sealed record CashApplicationData(DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, string Definition, CashTotalsData Total, int PropertiesInScope, int PropertiesWithData,
    IReadOnlyList<CashMonthData> Months, IReadOnlyList<CashPropertyData> Properties);

/// <summary>NOI on its own: the figures, how it compares with budget and forecast, what drove the budget variance, and each property and month. <c>Definition</c> states what NOI includes.</summary>
public sealed record NoiAnalysisData(FinanceBasisData Basis, string Definition, IReadOnlyList<MetricResult> Metrics, decimal? AverageRentableBeds, VarianceData NoiVsBudget, VarianceData NoiVsForecast,
    IReadOnlyList<BridgeStepData> Drivers, bool DriversReconcile, decimal Unexplained, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<FinancePropertyData> Properties,
    IReadOnlyList<FinanceMonthData> Months);

/// <summary>One property's financial scorecard: whether it is on the asset watchlist and why, its NOI against budget and forecast, its profit and loss and its months.</summary>
public sealed record AssetPerformanceData(PropertyRef Property, bool OnWatchlist, IReadOnlyList<string> WatchlistReasons, FinanceBasisData Basis, IReadOnlyList<MetricResult> Metrics,
    decimal? AverageRentableBeds, VarianceData NoiVsBudget, VarianceData NoiVsForecast, IReadOnlyList<PnlLineData> Lines, IReadOnlyList<FinanceMonthData> Months);

/// <summary>
/// Expense run rate and forecast quality. <c>ForecastBasis</c> says what the forecast is (the latest version, not frozen at a fixed horizon) and <c>RunRateMethod</c> how the run rate is
/// projected (a simple average, no seasonality adjustment); both are always shown beside the figures.
/// </summary>
public sealed record ForecastAnalysisData(FinanceBasisData Basis, string ForecastBasis, string RunRateMethod, int RunRateMonths, int MonthsRemainingInYear, IReadOnlyList<MetricResult> Metrics,
    int ComparedMonths, int ComparedPropertyMonths, VarianceData NoiVsForecast, IReadOnlyList<FinanceMonthData> Months);

/// <summary>One property's asset investment figures: underwriting variance, plan milestones, value estimate, implied cap rate and DSCR. A figure without its inputs has no value.</summary>
public sealed record AssetPropertyInvestmentData(PropertyRef Property, decimal? Noi, decimal? UnderwritingNoi, MetricResult UnderwritingVariance, decimal? UnderwritingVariancePercent,
    int MilestonesDue, int MilestonesCompleted, MetricResult MilestoneCompletion, decimal? ValueEstimate, MetricResult CapRate, MetricResult Dscr, bool BelowDscrCovenant);

/// <summary>A completed capital project with its measured annual NOI benefit and the capital invested (AST-004). Reached only through a project grant.</summary>
public sealed record AssetProjectReturnData(Guid ProjectId, string ProjectCode, string ProjectName, decimal BaselineAnnualNoi, decimal MeasuredAnnualNoi, DateOnly MeasuredThroughDate,
    decimal InvestedCapital, MetricResult Return);

/// <summary>AST-002 to AST-006. <c>DataBasis</c> says that underwriting, plans, values, debt and benefits are synthetic; <c>DscrCovenant</c> is the untuned flag threshold.</summary>
public sealed record AssetInvestmentData(FinanceBasisData Basis, string DataBasis, decimal DscrCovenant, IReadOnlyList<MetricResult> Metrics, decimal? UnderwritingVariancePercent,
    int UnderwritingProperties, int MilestoneProperties, int CapRateProperties, int DscrProperties, int PropertiesBelowCovenant,
    IReadOnlyList<AssetPropertyInvestmentData> Properties, IReadOnlyList<AssetProjectReturnData> Projects);

public static class FinanceMapper
{
    public const string AssetDataBasisText = "Underwriting NOI, asset plan milestones, value estimates, debt service and project benefits are synthetic demonstration data. Underwriting is the original version (a reforecast is kept apart); value is an internal estimate, not an appraisal; coverage is NOI less a replacement reserve over debt service.";

    public const string ForecastBasisText = "The latest forecast version (current, else working) for each fiscal year, base case. It is not a forecast frozen 30, 60 or 90 days before period end, so accuracy is flattering until forecast versions are snapshotted.";
    public const string RunRateMethodText = "Average monthly operating expenses of the last 3 months of the period times the months left in the calendar year. A simple average with no seasonality adjustment: utilities, payroll, turns and academic-cycle costs are seasonal.";

    public const string NoiDefinition = "Operating revenue net of concessions, less operating expenses. Capital items and accounts without an approved mapping are not in NOI.";
    public const string CashDefinition = "Cash applied to receivables by application date. Net received is rent receipts less reversals. This is not operating cash flow.";

    public static CashTotalsData Map(CashTotals t) => new(t.Receipts, t.Reversals, t.NetReceived, t.Adjustments, t.Other, t.Entries);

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

// Collections forecast (Phase 16 part E7, requirement REV-005). Amounts, months and shares only.
public sealed record CollectionsPointData(DateOnly Month, decimal NetReceived, bool HasData);
public sealed record CollectionsForecastMonthData(DateOnly Month, decimal Amount);
public sealed record CollectionsBacktestData(DateOnly Month, decimal Predicted, decimal Actual);
public sealed record CollectionsForecastData(string CurrencyCode, string Method, decimal? BaselineMonthly, IReadOnlyList<CollectionsForecastMonthData> Forecast, IReadOnlyList<CollectionsPointData> History,
    IReadOnlyList<CollectionsBacktestData> Backtests, decimal? Wape, decimal OpenReceivables, decimal PastDueReceivables, decimal? PastDueShare, int PropertiesInScope, int PropertiesWithData);
