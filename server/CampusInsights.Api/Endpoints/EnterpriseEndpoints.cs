using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Endpoints;

/// <summary>Exception and action analytics (Phase 12.5 part C), <c>PORTFOLIO.READ</c>; scope is applied in the store.</summary>
public static class EnterpriseEndpoints
{
    public static RouteGroupBuilder MapEnterpriseEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/analytics/enterprise/exceptions-and-actions", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IEnterpriseService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var r = await svc.AnalyseAsync(u.Id, asOf, from, to, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var m = r.Metrics;
            var data = new ExceptionsAndActionsData(asOf, from, to, r.CurrencyCode, EnterpriseParameters.Basis, MetricMapper.Map(m.Exposure, m.ActionOverdue, m.TimeToAcknowledge, m.TimeToResolve), r.OpenExceptions,
                r.OpenWithoutEstimate, r.OpenActionsWithDue, r.OverdueActions, r.Acknowledged, r.Resolved, r.PropertiesInScope, r.PropertiesWithData,
                r.Properties.Select(p => new EnterprisePropertyData(PipelineMapper.Ref(p.Property), p.HasData, p.OpenExceptions, p.OpenWithoutEstimate, MetricMapper.Map(p.Exposure), p.OverdueActions,
                    MetricMapper.Map(p.ActionOverdue), MetricMapper.Map(p.TimeToAcknowledge), MetricMapper.Map(p.TimeToResolve))).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getExceptionsAndActions").WithTags("Enterprise Analytics");
        return v1;
    }
}
