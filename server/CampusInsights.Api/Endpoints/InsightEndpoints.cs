using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Where the company's time goes (V6d) and what the app was worth (V6e). Property scope applies to both.</summary>
public static class InsightEndpoints
{
    public static RouteGroupBuilder MapInsightEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/process-time", async (Guid? propertyId, HttpContext http, ICurrentUser cu, IInsightService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ProcessTimeAsync(await cu.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getProcessTime").WithTags("Process");

        v1.MapGet("/value-record", async (HttpContext http, ICurrentUser cu, IAccessService access, IInsightService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ValueRecordAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getValueRecord").WithTags("Value");

        v1.MapPost("/value-record/refresh", async (HttpContext http, ICurrentUser cu, IAccessService access, IInsightService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.RefreshAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("refreshValueRecord").WithTags("Value");

        return v1;
    }
}
