using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Expense and vendor analytics and the procurement dashboard (Phase 12.5 part D), all <c>FINANCE.READ</c>. Scope is applied in the store, so an out-of-scope or unknown <c>propertyId</c> is a
/// 404 that reveals nothing. The period is <c>fromDate</c> to <c>toDate</c> (default: the last 90 days ending on <c>asOfDate</c>). Work orders are counted, never listed.
/// </summary>
public static class ExpenseEndpoints
{
    public static RouteGroupBuilder MapExpenseEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/analytics/expenses/summary", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IExpenseService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, from, to, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var m = r.Metrics;
            var data = new ExpenseSummaryData(asOf, from, to, r.CurrencyCode, ExpenseParameters.ExpenseBasis, MetricMapper.Map(m.UtilityCost, m.ControllableVariance, m.CommitmentExposure!), r.ControllableActual, r.ControllableBudget,
                r.UtilityActual, r.ClosedMonths, r.PropertiesInScope, r.PropertiesWithData, r.Properties.Select(x => ExpenseMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, m.UtilityCost.HasValue || m.ControllableVariance.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getExpenseSummary").WithTags("Operations Analytics");

        v1.MapGet("/analytics/vendors/performance", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IExpenseService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, from, to, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var m = r.Metrics;
            var data = new VendorPerformanceData(asOf, from, to, r.CurrencyCode, ExpenseParameters.VendorBasis, MetricMapper.Map(m.Concentration, m.VendorSla), r.VendorSpend, ExpenseParameters.TopVendorCount, r.Vendors.Count,
                r.Vendors.Take(ExpenseParameters.VendorLimit).Select(x => ExpenseMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Vendors.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getVendorPerformance").WithTags("Operations Analytics");

        v1.MapGet("/dashboards/procurement", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IExpenseService svc, IProcurementDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.ProcurementAsync(u.Id, asOf, from, to, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.FinanceRead).WithName("getProcurementDashboard").WithTags("Dashboards");

        return v1;
    }

    private static async Task<(DateOnly AsOf, DateOnly From, DateOnly To, OccupancyFilter Filter, ProcurementResult R)> LoadAsync(AnalyticsQuery q, ICurrentUser current, IExpenseService svc, IClock clock, CancellationToken ct)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
        var u = await current.LoadAsync(ct);
        var r = await svc.AnalyseAsync(u.Id, asOf, from, to, filter, ct);
        AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
        return (asOf, from, to, filter, r);
    }
}
