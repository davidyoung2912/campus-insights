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

        v1.MapGet("/analytics/finance/account-detail", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFinanceService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new AccountDetailData(FinanceMapper.Basis(r), r.Accounts.Select(x => FinanceMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Actual.HasRows, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getAccountDetail").WithTags(tag);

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
