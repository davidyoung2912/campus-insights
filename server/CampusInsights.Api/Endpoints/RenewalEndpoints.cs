using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Renewal and rent analytics (Phase 12.5), both <c>LEASING.READ</c>. Scope is applied in the store, so an out-of-scope or unknown <c>propertyId</c> is a 404 that reveals nothing.
/// Renewals are the latest cohort per property as of <c>asOfDate</c>; rent covers charges from <c>fromDate</c> to <c>toDate</c> (default: the last 90 days ending on <c>asOfDate</c>).
/// </summary>
public static class RenewalEndpoints
{
    public static RouteGroupBuilder MapRenewalEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/analytics/renewals/summary", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IRenewalService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.RenewalsAsync(u.Id, asOf, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new RenewalSummaryData(asOf, RenewalParameters.CohortBasis, RenewalParameters.MaturityDays, RenewalMapper.Map(r.Metrics), r.Pending, r.Declined, r.AllMature, r.PropertiesInScope,
                r.PropertiesWithData, r.Properties.Select(x => RenewalMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getRenewalSummary").WithTags("Renewal Analytics");

        v1.MapGet("/analytics/leasing/rent-realization", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IRenewalService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var r = await svc.RentAsync(u.Id, asOf, from, to, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new RentRealizationData(asOf, from, to, r.CurrencyCode, RenewalParameters.RentBasis, RenewalMapper.Map(r.Metrics), r.InForceLeases, r.InForceBeds, r.PropertiesInScope,
                r.PropertiesWithData, r.Properties.Select(x => RenewalMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getRentRealization").WithTags("Leasing Analytics");

        return v1;
    }
}
