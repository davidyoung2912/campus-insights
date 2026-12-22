using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Operating cycles (collaboration C7). Anyone on staff reads; the service decides who may start, change and complete.</summary>
public static class CycleEndpoints
{
    public static RouteGroupBuilder MapCycleEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Cycles";

        v1.MapGet("/cycles", async (HttpContext http, ICurrentUser current, IAccessService access, ICycleService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listCycles").WithTags(tag);

        v1.MapGet("/cycles/{cycleId:guid}", async (Guid cycleId, HttpContext http, ICurrentUser current, IAccessService access, ICycleService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.BoardAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), cycleId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getCycle").WithTags(tag);

        v1.MapPost("/cycles", async (CycleStartRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICycleService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StartAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("startCycle").WithTags(tag);

        v1.MapPost("/cycles/{cycleId:guid}/steps/{stepId:guid}/complete", async (Guid cycleId, Guid stepId, CycleCompleteRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICycleService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CompleteAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), cycleId, stepId, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("completeCycleStep").WithTags(tag);

        v1.MapPut("/cycle-templates/{templateCode}/steps/{stepCode}", async (string templateCode, string stepCode, CycleStepChangeRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICycleService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ChangeStepAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), templateCode, stepCode, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("changeCycleTemplateStep").WithTags(tag);

        v1.MapPost("/cycle-templates/{templateCode}/steps", async (string templateCode, CycleStepAddRequest body, HttpContext http, ICurrentUser current, IAccessService access, ICycleService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddStepAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), templateCode, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("addCycleTemplateStep").WithTags(tag);
        return v1;
    }
}
