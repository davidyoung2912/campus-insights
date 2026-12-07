using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The structure of a property (Phase 16 part E). Reading needs <c>PORTFOLIO.READ</c> and the property in scope. A lifecycle change needs <c>ADMIN.DATA</c> (a steward keeps the history);
/// annual targets are proposed with <c>FORECAST.MANAGE</c> and decided, by someone else, with <c>FORECAST.PUBLISH</c>.
/// </summary>
public static class PropertyStructureEndpoints
{
    private const string Tag = "Portfolio Structure";

    public static RouteGroupBuilder MapPropertyStructureEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/properties/{propertyId:guid}/structure", async (Guid propertyId, DateOnly? asOfDate, HttpContext http, ICurrentUser current, IAccessService access, IPropertyStructureService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.StructureAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, asOfDate, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getPropertyStructure").WithTags(Tag);

        v1.MapPost("/properties/{propertyId:guid}/lifecycle", async (Guid propertyId, LifecycleChangeRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPropertyStructureService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RecordLifecycleAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, body, ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("recordPropertyLifecycle").WithTags(Tag);

        v1.MapPost("/properties/{propertyId:guid}/targets", async (Guid propertyId, TargetProposalRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPropertyStructureService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ProposeTargetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, body, ct))))
            .RequirePermission(PermissionCodes.ForecastManage).WithName("proposePropertyTarget").WithTags(Tag);

        v1.MapPost("/properties/{propertyId:guid}/targets/{targetId:guid}/approve", async (Guid propertyId, Guid targetId, TargetDecisionRequest? body, HttpContext http, ICurrentUser current, IAccessService access, IPropertyStructureService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DecideTargetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, targetId, true, body, ct))))
            .RequirePermission(PermissionCodes.ForecastPublish).WithName("approvePropertyTarget").WithTags(Tag);

        v1.MapPost("/properties/{propertyId:guid}/targets/{targetId:guid}/reject", async (Guid propertyId, Guid targetId, TargetDecisionRequest? body, HttpContext http, ICurrentUser current, IAccessService access, IPropertyStructureService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DecideTargetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, targetId, false, body, ct))))
            .RequirePermission(PermissionCodes.ForecastPublish).WithName("rejectPropertyTarget").WithTags(Tag);

        return v1;
    }
}
