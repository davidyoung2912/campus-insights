using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Finance analytics (Phase 9). They take the same query as the other analytics endpoints and need <c>FINANCE.READ</c>; scope is applied in the finance store, so an out-of-scope
/// or unknown <c>propertyId</c> is a 404 that reveals nothing. The period is the months <c>fromDate</c> and <c>toDate</c> fall in (default: the year to date of the last complete
/// month before <c>asOfDate</c>); it cannot reach into a month that is not over. Every answer names its basis (period, currency, budget and forecast versions, period statuses,
/// certification) and carries its status and warnings in <c>meta</c>.
/// </summary>
public static class FinanceEndpoints
{
    public static RouteGroupBuilder MapFinanceEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Financial Analytics";

        v1.MapGet("/analytics/finance/summary", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new FinanceSummaryData(FinanceMapper.Basis(r), FinanceMapper.Map(r.Metrics), r.Metrics.AverageRentableBeds,
                FinanceMapper.Map("BUDGET", MetricRegistry.RevenueBudgetVariance, r.RevenueVsBudget), FinanceMapper.Map("BUDGET", MetricRegistry.ExpenseBudgetVariance, r.ExpensesVsBudget),
                FinanceMapper.Map("BUDGET", MetricRegistry.NoiBudgetVariance, r.NoiVsBudget), FinanceMapper.Map("FORECAST", MetricRegistry.ForecastVariance, r.NoiVsForecast),
                r.PropertiesInScope, r.PropertiesWithData, r.Properties.Select(x => FinanceMapper.Map(x)).ToList(), r.Months.Select(x => FinanceMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getFinancialSummary").WithTags(tag);

        v1.MapGet("/analytics/asset/watchlist", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var items = AssetWatchlist.Evaluate(r.Properties).Select(e => new WatchlistItemData(FinanceMapper.Ref(e.Property), e.Reasons, MetricMapper.Map(e.Noi), MetricMapper.Map(e.NoiVsBudgetPercent),
                e.NoiVsBudgetAmount)).ToList();
            var data = new AssetWatchlistData(AssetParameters.NoiShortfall, r.PropertiesInScope, r.PropertiesWithData, items);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getAssetWatchlist").WithTags(tag);

        v1.MapGet("/analytics/finance/profit-and-loss", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new ProfitAndLossData(FinanceMapper.Basis(r), r.Pnl.Select(x => FinanceMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getProfitAndLoss").WithTags(tag);

        v1.MapGet("/analytics/finance/variance-bridge", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var b = r.Bridge;
            var data = new VarianceBridgeData(FinanceMapper.Basis(r), MetricRegistry.NoiBudgetVariance, "BUDGET", b.Starting, b.Ending, b.Variance, b.Steps.Select(x => FinanceMapper.Map(x)).ToList(),
                b.Reconciles, b.Unexplained);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, b.Variance.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getVarianceBridge").WithTags(tag);

        v1.MapGet("/analytics/finance/noi-tree", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new NoiTreeData(FinanceMapper.Basis(r), r.Tree, r.Bridge.Reconciles, r.Bridge.Unexplained);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Tree is not null, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getNoiTree").WithTags(tag);

        v1.MapGet("/analytics/finance/account-detail", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new AccountDetailData(FinanceMapper.Basis(r), r.Accounts.Select(x => FinanceMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getAccountDetail").WithTags(tag);

        v1.MapGet("/analytics/finance/noi", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var m = r.Metrics;
            var data = new NoiAnalysisData(FinanceMapper.Basis(r), FinanceMapper.NoiDefinition, MetricMapper.Map(m.Noi, m.NoiMargin, m.NoiPerBed), m.AverageRentableBeds,
                FinanceMapper.Map("BUDGET", MetricRegistry.NoiBudgetVariance, r.NoiVsBudget), FinanceMapper.Map("FORECAST", MetricRegistry.ForecastVariance, r.NoiVsForecast),
                r.Bridge.Steps.Select(x => FinanceMapper.Map(x)).ToList(), r.Bridge.Reconciles, r.Bridge.Unexplained, r.PropertiesInScope, r.PropertiesWithData,
                r.Properties.Select(x => FinanceMapper.Map(x)).ToList(), r.Months.Select(x => FinanceMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getNoiAnalysis").WithTags(tag);

        v1.MapGet("/analytics/finance/forecast-quality", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var fc = r.Forecasting;
            var data = new ForecastAnalysisData(FinanceMapper.Basis(r), FinanceMapper.ForecastBasisText, FinanceMapper.RunRateMethodText, fc.RunRateMonths, fc.RemainingMonths,
                MetricMapper.Map(fc.ExpenseRunRate, fc.ForecastAccuracy, fc.ForecastBias, fc.ActualizedShare), fc.ComparedMonths, fc.ComparedPropertyMonths,
                FinanceMapper.Map("FORECAST", MetricRegistry.ForecastVariance, r.NoiVsForecast), r.Months.Select(x => FinanceMapper.Map(x)).ToList());
            var warnings = r.Warnings.ToList();
            if (fc.ExpenseRunRate.HasValue) warnings.Add("The expense run rate is a simple average of recent months with no seasonality adjustment; do not read it as a forecast of seasonal costs.");
            if (fc.ForecastAccuracy.HasValue) warnings.Add("Accuracy compares actuals with the latest forecast version, not one frozen at a fixed horizon, so it flatters the forecast.");
            if (!fc.ExpenseRunRate.HasValue) warnings.Add($"There is no expense run rate: it needs {fc.RunRateMonths} months ending at the period end, each with ledger lines.");
            return AnalyticsEndpoints.Respond(http, clock, data, new AnalyticsQuality(r.Status, r.Freshness, warnings), r.Forecast.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getForecastQuality").WithTags(tag);

        v1.MapGet("/analytics/asset/investment", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService finance, IAssetInvestmentService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var period = finance.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var a = await svc.InvestmentAsync(u.Id, asOf, period, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, a.Finance.PropertiesInScope);
            var r = a.Result;
            var data = new AssetInvestmentData(FinanceMapper.Basis(a.Finance), FinanceMapper.AssetDataBasisText, AssetInvestmentParameters.DscrCovenant,
                MetricMapper.Map(r.UnderwritingVariance, r.MilestoneCompletion, r.ReturnOnCapital, r.CapRate, r.Dscr), r.UnderwritingVariancePercent,
                r.UnderwritingProperties, r.MilestoneProperties, r.CapRateProperties, r.DscrProperties, r.PropertiesBelowCovenant,
                r.Properties.Select(p => new AssetPropertyInvestmentData(FinanceMapper.Ref(p.Property), p.Noi, p.UnderwritingNoi, MetricMapper.Map(p.UnderwritingVariance), p.UnderwritingVariancePercent,
                    p.MilestonesDue, p.MilestonesCompleted, MetricMapper.Map(p.MilestoneCompletion), p.Value, MetricMapper.Map(p.CapRate), MetricMapper.Map(p.Dscr), p.BelowDscrCovenant)).ToList(),
                r.Projects.Select(x => new AssetProjectReturnData(x.Project.ProjectId, x.Project.ProjectCode, x.Project.ProjectName, x.Project.BaselineAnnualNoi, x.Project.MeasuredAnnualNoi,
                    x.Project.MeasuredThroughDate, x.Project.InvestedCapital, MetricMapper.Map(x.Return))).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, a.Quality, a.HasData, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getAssetInvestment").WithTags(tag);

        v1.MapGet("/analytics/finance/cash-applications", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService finance, ICashApplicationService cash, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var period = finance.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var r = await cash.CashAsync(u.Id, asOf, period, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new CashApplicationData(period.Start, period.End, r.CurrencyCode, FinanceMapper.CashDefinition, FinanceMapper.Map(r.Total), r.PropertiesInScope, r.PropertiesWithData,
                r.Months.Select(x => new CashMonthData(x.MonthStart, FinanceMapper.Map(x.Totals))).ToList(),
                r.Properties.Select(x => new CashPropertyData(FinanceMapper.Ref(x.Property), x.HasData, FinanceMapper.Map(x.Totals))).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Total.Entries > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getCashApplications").WithTags(tag);

        v1.MapGet("/analytics/finance/collections-forecast", async ([AsParameters] AnalyticsQuery q, int? horizon, HttpContext http, ICurrentUser current, ICollectionsForecastService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var months = CollectionsCalculator.ClampHorizon(horizon);
            var u = await current.LoadAsync(ct);
            var r = await svc.ForecastAsync(u.Id, asOf, months, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new CollectionsForecastData(r.CurrencyCode, "Trailing three-month average of net cash received (receipts less reversals), held flat; backtested against earlier months.", r.BaselineMonthly,
                r.Forecast.Select(x => new CollectionsForecastMonthData(x.Month, x.Amount)).ToList(), r.History.Select(x => new CollectionsPointData(x.Month, x.Net, x.HasData)).ToList(),
                r.Backtests.Select(x => new CollectionsBacktestData(x.Month, x.Predicted, x.Actual)).ToList(), r.Wape, r.OpenReceivables, r.PastDueReceivables, r.PastDueShare, r.PropertiesInScope, r.PropertiesWithData);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.BaselineMonthly is not null, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getCollectionsForecast").WithTags(tag);

        v1.MapGet("/assets/{propertyId:guid}/performance", async (Guid propertyId, DateOnly? asOfDate, DateOnly? fromDate, DateOnly? toDate, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            // The property in the path is the scope: an out-of-scope or unknown property is a 404 that reveals nothing.
            var q = new AnalyticsQuery(null, null, null, propertyId, null, null, fromDate, toDate, asOfDate);
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var own = r.Properties.Single();
            var reasons = AssetWatchlist.Evaluate(r.Properties).SingleOrDefault()?.Reasons ?? [];
            var data = new AssetPerformanceData(FinanceMapper.Ref(own.Property), reasons.Count > 0, reasons, FinanceMapper.Basis(r), FinanceMapper.Map(r.Metrics), r.Metrics.AverageRentableBeds,
                FinanceMapper.Map("BUDGET", MetricRegistry.NoiBudgetVariance, r.NoiVsBudget), FinanceMapper.Map("FORECAST", MetricRegistry.ForecastVariance, r.NoiVsForecast),
                r.Pnl.Select(x => FinanceMapper.Map(x)).ToList(), r.Months.Select(x => FinanceMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getAssetPerformance").WithTags("Asset & Development");

        v1.MapGet("/analytics/receivables/aging", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.ReceivablesAsync(u.Id, asOf, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new ReceivablesAgingData(asOf, r.SnapshotDate, r.CurrencyCode,
                $"Open balance 31 or more days past due ({string.Join(", ", ReceivablesParameters.DelinquentBuckets)}) over the whole open balance.",
                MetricMapper.Map(r.Balance), MetricMapper.Map(r.Delinquent),
                r.Buckets.Select(b => new AgingBucketData(b.Bucket, ReceivablesParameters.Label(b.Bucket), ReceivablesParameters.DelinquentBuckets.Contains(b.Bucket), MetricMapper.Map(b.Value))).ToList(),
                r.PropertiesInScope, r.PropertiesWithData,
                r.Properties.Select(p => new ReceivablesPropertyData(FinanceMapper.Ref(p.Property), MetricMapper.Map(p.Balance), MetricMapper.Map(p.Delinquent))).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Balance.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getReceivablesAging").WithTags(tag);

        v1.MapGet("/dashboards/finance", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService finance, IFinanceDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var period = finance.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.FinanceAsync(u.Id, asOf, period, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getFinanceDashboard").WithTags("Dashboards");

        v1.MapGet("/dashboards/asset", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService finance, IAssetDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var period = finance.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.AssetAsync(u.Id, asOf, period, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getAssetDashboard").WithTags("Dashboards");

        return v1;
    }

    /// <summary>The shared start of every period-based finance endpoint: resolve the period, load the result, 404 an out-of-scope property.</summary>
    internal static async Task<(DateOnly AsOf, OccupancyFilter Filter, FinanceResult Result)> LoadAsync(AnalyticsQuery q, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var period = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
        var u = await current.LoadAsync(ct);
        var r = await svc.FinanceAsync(u.Id, asOf, period, filter, ct);
        AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
        return (asOf, filter, r);
    }
}
