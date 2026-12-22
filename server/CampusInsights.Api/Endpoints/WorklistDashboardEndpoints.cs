using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The Home board's pricing, collections and turns widgets: the page services, once for each property in scope. Takes region, property and as-of date only.</summary>
public static class WorklistDashboardEndpoints
{
    /// <summary>The most properties one call reads: the whole synthetic portfolio and some room.</summary>
    private const int MaxProperties = 50;

    public static RouteGroupBuilder MapWorklistDashboardEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Dashboards";

        v1.MapGet("/dashboards/pricing", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReferenceStore reference, IPricingService s, IClock clock, CancellationToken ct)
            => Run(q, http, current, reference, clock, ct, s.SheetAsync, WorklistDashboardBuilder.Pricing))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getPricingDashboard").WithTags(tag);

        v1.MapGet("/dashboards/collections", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReferenceStore reference, IResidentCollectionsService s, IClock clock, CancellationToken ct)
            => Run(q, http, current, reference, clock, ct, s.GetAsync, WorklistDashboardBuilder.Collections))
            .RequirePermission(PermissionCodes.CollectionsWork).WithName("getCollectionsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/turns", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReferenceStore reference, ITurnService s, IClock clock, CancellationToken ct)
            => Run(q, http, current, reference, clock, ct, s.BoardAsync, WorklistDashboardBuilder.Turns))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getTurnsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/leads", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("leads", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getLeadsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/renewals", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("renewals", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getRenewalsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/assurance", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("assurance", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.FinanceRead).WithName("getAssuranceDashboard").WithTags(tag);

        v1.MapGet("/dashboards/screening", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("screening", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.ScreeningRead).WithName("getScreeningDashboard").WithTags(tag);

        v1.MapGet("/dashboards/changes", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("changes", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getChangesDashboard").WithTags(tag);

        v1.MapGet("/dashboards/assignments", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("assignments", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getAssignmentsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/deposits", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("deposits", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getDepositsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/payments", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("payments", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.FinanceRead).WithName("getPaymentsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/addons", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("addons", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getAddOnsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/shortstays", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("shortstays", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getShortStaysDashboard").WithTags(tag);

        v1.MapGet("/dashboards/movedays", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("movedays", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getMoveDaysDashboard").WithTags(tag);

        v1.MapGet("/dashboards/tax", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("tax", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.FinanceRead).WithName("getTaxDashboard").WithTags(tag);

        v1.MapGet("/dashboards/cash", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("cash", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.FinanceRead).WithName("getCashDashboard").WithTags(tag);

        v1.MapGet("/dashboards/deals", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("deals", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.DealsRead).WithName("getDealsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/agreements", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("agreements", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getAgreementsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/emergencies", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("emergencies", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.RiskRead).WithName("getEmergenciesDashboard").WithTags(tag);

        v1.MapGet("/dashboards/energy", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("energy", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getEnergyDashboard").WithTags(tag);

        v1.MapGet("/dashboards/licences", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("licences", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.RiskRead).WithName("getLicencesDashboard").WithTags(tag);

        v1.MapGet("/dashboards/condition", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("condition", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getConditionDashboard").WithTags(tag);
        v1.MapGet("/dashboards/fees", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("fees", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getFeeDashboard").WithTags(tag);
        v1.MapGet("/dashboards/requests", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("requests", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getRequestDashboard").WithTags(tag);
        v1.MapGet("/dashboards/programmes", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("programmes", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getProgrammeDashboard").WithTags(tag);
        v1.MapGet("/dashboards/reputation", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("reputation", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getReputationDashboard").WithTags(tag);
        v1.MapGet("/dashboards/conduct", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("conduct", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.ConductRead).WithName("getConductDashboard").WithTags(tag);
        v1.MapGet("/dashboards/accommodations", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("accommodations", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.AccommodationRead).WithName("getAccommodationDashboard").WithTags(tag);
        v1.MapGet("/dashboards/network", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("network", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getNetworkDashboard").WithTags(tag);
        v1.MapGet("/dashboards/access", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("access", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getAccessDashboard").WithTags(tag);
        v1.MapGet("/dashboards/sharedservices", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("sharedservices", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getSharedServiceDashboard").WithTags(tag);
        v1.MapGet("/dashboards/controls", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("controls", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.ControlsRead).WithName("getControlDashboard").WithTags(tag);
        v1.MapGet("/dashboards/supplychain", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("supplychain", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getSupplyChainDashboard").WithTags(tag);
        v1.MapGet("/dashboards/campus", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("campus", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getCampusSignalDashboard").WithTags(tag);
        v1.MapGet("/dashboards/benchmarks", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("benchmarks", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getBenchmarksDashboard").WithTags(tag);
        v1.MapGet("/dashboards/opportunities", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("opportunities", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getOpportunitiesDashboard").WithTags(tag);

        v1.MapGet("/dashboards/openings", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("openings", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getOpeningsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/contracts", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("contracts", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.FinanceRead).WithName("getContractsDashboard").WithTags(tag);

        v1.MapGet("/dashboards/utilities", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("utilities", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getUtilitiesDashboard").WithTags(tag);

        v1.MapGet("/dashboards/market", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("market", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getMarketDashboard").WithTags(tag);

        v1.MapGet("/dashboards/experience", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("experience", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.LeasingRead).WithName("getExperienceDashboard").WithTags(tag);

        v1.MapGet("/dashboards/capital", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("capital", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.FinanceRead).WithName("getCapitalDashboard").WithTags(tag);

        v1.MapGet("/dashboards/close", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("close", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.PlanWork).WithName("getCloseDashboard").WithTags(tag);

        v1.MapGet("/dashboards/people", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("people", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getPeopleDashboard").WithTags(tag);

        v1.MapGet("/dashboards/risk", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
            => Review("risk", q, http, current, s, clock, ct))
            .RequirePermission(PermissionCodes.RiskRead).WithName("getRiskDashboard").WithTags(tag);

        return v1;
    }

    /// <summary>The review page itself, arranged for the board. The review takes a property and the demonstration date; the other filters do not apply.</summary>
    private static async Task<IResult> Review(string code, AnalyticsQuery q, HttpContext http, ICurrentUser current, IReviewService s, IClock clock, CancellationToken ct)
    {
        var (_, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var data = await s.GetAsync(await current.LoadAsync(ct), code, q.PropertyId, ct);
        return Results.Ok(Envelope.Of(http, clock, ReviewDashboardBuilder.Build(data, AnalyticsEndpoints.ScopeOf(filter)), DataStatuses.Illustrative));
    }

    private static async Task<IResult> Run<T>(AnalyticsQuery q, HttpContext http, ICurrentUser current, IReferenceStore reference, IClock clock, CancellationToken ct,
        Func<UserRecord, Guid, CancellationToken, Task<T>> sheet, Func<IReadOnlyList<T>, ScopeContext, DateOnly, DashboardData> build)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var user = await current.LoadAsync(ct);
        var (all, _) = await reference.PropertiesAsync(user.Id, clock.UtcNow, new PropertyQuery(q.RegionId, null, null, 0, MaxProperties, DapperReferenceStore.PropertyOrders["propertyName:asc"]), ct);
        var chosen = all.Where(p => q.PropertyId is null || p.PropertyId == q.PropertyId).ToList();
        if (q.PropertyId is not null && chosen.Count == 0) throw ApiException.NotFound();
        var sheets = new List<T>();
        foreach (var p in chosen) sheets.Add(await sheet(user, p.PropertyId, ct));
        return Results.Ok(Envelope.Of(http, clock, build(sheets, AnalyticsEndpoints.ScopeOf(filter), asOf), DataStatuses.Illustrative));
    }
}
