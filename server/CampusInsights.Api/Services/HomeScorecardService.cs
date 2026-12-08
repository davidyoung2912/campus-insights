using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IHomeScorecardService
{
    /// <summary>The headline cards of a role's Home page as of the date, over the person's whole scope, each with its yardstick. The caller has checked the page's permissions.</summary>
    Task<IReadOnlyList<KpiCard>> CardsAsync(long userKey, string homeDashboard, DateOnly asOf, CancellationToken ct);
}

/// <summary>
/// Reads the scorecard through the same dashboard services Home's endpoints use, so Winston's "behind" alert and the scorecard share one calculation. It uses the pages' default
/// filters; a person who has narrowed the context bar sees figures for that selection instead. The property page is about one property: the first by name, as Home starts with.
/// </summary>
public sealed class HomeScorecardService(IDashboardService dashboards, IFinanceDashboardService financeDashboards, IAssetDashboardService assets, IFacilitiesDashboardService facilitiesDashboards,
    IProcurementDashboardService procurement, IDevelopmentDashboardService development, IPartnershipDashboardService partnershipDashboards, IInvestorDashboardService investor, ILegalDashboardService legal,
    ILeasingService leasing, IFinanceService finance, IFacilitiesService facilities, IMarketingService marketing, IExpenseService expenses, IPartnershipService partnerships, IReferenceStore reference, IClock clock) : IHomeScorecardService
{
    public async Task<IReadOnlyList<KpiCard>> CardsAsync(long userKey, string homeDashboard, DateOnly asOf, CancellationToken ct)
    {
        var result = await BuildAsync(userKey, homeDashboard, asOf, ct);
        return result is null ? [] : Yardsticks.Fill(result.Data).Kpis;
    }

    private async Task<DashboardResult?> BuildAsync(long userKey, string page, DateOnly asOf, CancellationToken ct)
    {
        var all = new OccupancyFilter();
        var scope = AnalyticsEndpoints.ScopeOf(all);
        switch (page)
        {
            case "executive" or "operations" or "leasing" or "regional" or "property":
                const string term = AnalyticsEndpoints.DefaultTermType;
                if (await leasing.ResolveYearAsync(null, term, asOf, ct) is not { } year) return null;
                var filter = all;
                if (page == "property")
                {
                    var (first, _) = await reference.PropertiesAsync(userKey, clock.UtcNow, new PropertyQuery(null, null, null, 0, 1, DapperReferenceStore.PropertyOrders["propertyName:asc"]), ct);
                    if (first.Count == 0) return null;
                    filter = new OccupancyFilter(PropertyId: first[0].PropertyId);
                }
                var request = new DashboardRequest(asOf, year, term, filter, (asOf.AddDays(-LeasingParameters.DefaultCohortDays), asOf), AnalyticsEndpoints.ScopeOf(filter));
                // The cockpit queues are lists, not measures, so they are left empty here.
                var none = new DashboardExtras([], 0, [], 0);
                return page switch
                {
                    "executive" => await dashboards.ExecutiveAsync(userKey, request, none, ct),
                    "operations" => await dashboards.OperationsAsync(userKey, request, none, ct),
                    "leasing" => await dashboards.LeasingAsync(userKey, request, ct),
                    "regional" => await dashboards.RegionalAsync(userKey, request, ct),
                    _ => await dashboards.PropertyAsync(userKey, request, ct),
                };
            case "finance":
                return await financeDashboards.FinanceAsync(userKey, asOf, finance.ResolvePeriod(asOf, null, null), all, scope, ct);
            case "asset":
                return await assets.AssetAsync(userKey, asOf, finance.ResolvePeriod(asOf, null, null), all, scope, ct);
            case "facilities":
                var (ff, ft) = facilities.ResolvePeriod(asOf, null, null);
                return await facilitiesDashboards.FacilitiesAsync(userKey, asOf, ff, ft, all, scope, ct);
            case "marketing":
                var (mf, mt) = marketing.ResolvePeriod(asOf, null, null);
                return await facilitiesDashboards.MarketingAsync(userKey, asOf, mf, mt, all, scope, ct);
            case "procurement":
                var (ef, et) = expenses.ResolvePeriod(asOf, null, null);
                return await procurement.ProcurementAsync(userKey, asOf, ef, et, all, scope, ct);
            case "development":
                return await development.DevelopmentAsync(userKey, asOf, all, scope, ct);
            case "partnerships":
                var (pf, pt) = partnerships.ResolvePeriod(asOf, null, null);
                return await partnershipDashboards.PartnershipsAsync(userKey, asOf, pf, pt, all, scope, ct);
            case "investor":
                return await investor.InvestorAsync(userKey, asOf, scope, ct);
            case "legal":
                return await legal.LegalAsync(userKey, asOf, scope, ct);
            default:
                // The platform page has no measures.
                return null;
        }
    }
}
