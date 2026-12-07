using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// University partnerships (Phase 12). They need <c>PARTNER.READ</c> and a grant of the agreement's own scope type: region, property or portfolio access never reaches an agreement. An agreement
/// outside the grant is a 404 that reveals nothing. Obligations are read-only here; the period defaults to the last 90 days.
/// </summary>
public static class PartnershipEndpoints
{
    public static RouteGroupBuilder MapPartnershipEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/partnerships", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IPartnershipService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new PartnershipsData(r.From, r.To, PartnershipMapper.Map(r.Totals), PartnershipMapper.Basis, r.Agreements.Select(a => PartnershipMapper.Map(a)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Agreements.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.PartnerRead).WithName("listPartnerships").WithTags("Partnerships");

        v1.MapGet("/partnerships/{agreementId:guid}", async (Guid agreementId, [AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IPartnershipService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var a = r.Agreements.FirstOrDefault(x => x.Agreement.AgreementId == agreementId) ?? throw ApiException.NotFound();
            var data = new AgreementDetailData(PartnershipMapper.Map(a), a.Obligations.Select(o => PartnershipMapper.Map(o)).ToList(), PartnershipMapper.Basis);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, true, asOf, filter);
        }).RequirePermission(PermissionCodes.PartnerRead).WithName("getPartnership").WithTags("Partnerships");

        v1.MapGet("/partnerships/{agreementId:guid}/obligations", async (Guid agreementId, [AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IPartnershipService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var a = r.Agreements.FirstOrDefault(x => x.Agreement.AgreementId == agreementId) ?? throw ApiException.NotFound();
            return AnalyticsEndpoints.Respond(http, clock, a.Obligations.Select(o => PartnershipMapper.Map(o)).ToList(), r.Quality, a.Obligations.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.PartnerRead).WithName("listPartnershipObligations").WithTags("Partnerships");

        v1.MapGet("/dashboards/partnerships", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IPartnershipDashboardService dashboards, IPartnershipService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.PartnershipsAsync(u.Id, asOf, from, to, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.PartnerRead).WithName("getPartnershipsDashboard").WithTags("Dashboards");

        return v1;
    }

    private static async Task<(DateOnly AsOf, OccupancyFilter Filter, PartnershipResult Result)> LoadAsync(AnalyticsQuery q, ICurrentUser current, IPartnershipService svc, IClock clock, CancellationToken ct)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
        var u = await current.LoadAsync(ct);
        var r = await svc.PartnershipsAsync(u.Id, asOf, from, to, filter, ct);
        AnalyticsEndpoints.RequireProperty(q, r.AgreementsInScope);
        return (asOf, filter, r);
    }
}
