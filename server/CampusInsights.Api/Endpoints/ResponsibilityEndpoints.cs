using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The responsibility map and exception owners (collaboration C0). Reads need PORTFOLIO.READ. Keeping the map needs RESPONSIBILITY.MANAGE and sight of the whole place.
/// An owner acknowledges or returns their own item (the store checks it is theirs); assigning needs ACTIONS.WRITE.
/// </summary>
public static class ResponsibilityEndpoints
{
    public static RouteGroupBuilder MapResponsibilityEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Responsibility";
        const string read = PermissionCodes.PortfolioRead;
        const string manage = PermissionCodes.ResponsibilityManage;
        const string write = PermissionCodes.ActionsWrite;

        v1.MapGet("/responsibilities", async (HttpContext http, ICurrentUser current, IAccessService access, IResponsibilityService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var may = (await access.PermissionsAsync(ct)).Contains(manage);
            return Results.Ok(Envelope.Of(http, clock, await svc.OverviewAsync(user, may, ct), DataStatuses.Illustrative));
        }).RequirePermission(read).WithName("getResponsibilities").WithTags(tag);

        v1.MapPut("/responsibilities", async (ResponsibilitySetRequest body, HttpContext http, ICurrentUser current, IResponsibilityService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SetAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(manage).WithName("setResponsibility").WithTags(tag);

        v1.MapGet("/responsibilities/who", async (Guid propertyId, HttpContext http, ICurrentUser current, IResponsibilityService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WhoAsync(await current.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("getWhoHandles").WithTags(tag);

        v1.MapGet("/responsibilities/people", async (string? scopeType, Guid scopeId, HttpContext http, ICurrentUser current, IResponsibilityService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PeopleAsync(await current.LoadAsync(ct), scopeType, scopeId, ct))))
            .RequirePermission(manage).WithName("listResponsibilityPeople").WithTags(tag);

        v1.MapGet("/exceptions/{exceptionId:guid}/ownership", async (Guid exceptionId, HttpContext http, ICurrentUser current, IAccessService access, IResponsibilityService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var have = await access.PermissionsAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await svc.OwnershipAsync(user, exceptionId, have.Contains(manage), have.Contains(write), ct), DataStatuses.Illustrative));
        }).RequirePermission(read).WithName("getExceptionOwnership").WithTags(tag);

        v1.MapPost("/exceptions/{exceptionId:guid}/ownership/acknowledge", async (Guid exceptionId, HttpContext http, ICurrentUser current, IAccessService access, IResponsibilityService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var have = await access.PermissionsAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(user, exceptionId, have.Contains(manage), have.Contains(write), ct), DataStatuses.Illustrative));
        }).RequirePermission(read).WithName("acknowledgeException").WithTags(tag);

        v1.MapPost("/exceptions/{exceptionId:guid}/ownership/not-mine", async (Guid exceptionId, OwnershipReturnRequest body, HttpContext http, ICurrentUser current, IAccessService access, IResponsibilityService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var have = await access.PermissionsAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await svc.NotMineAsync(user, exceptionId, body, have.Contains(manage), have.Contains(write), ct), DataStatuses.Illustrative));
        }).RequirePermission(read).WithName("returnException").WithTags(tag);

        v1.MapPost("/exceptions/{exceptionId:guid}/ownership/assign", async (Guid exceptionId, OwnershipAssignRequest body, HttpContext http, ICurrentUser current, IAccessService access, IResponsibilityService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var may = (await access.PermissionsAsync(ct)).Contains(manage);
            return Results.Ok(Envelope.Of(http, clock, await svc.AssignAsync(user, exceptionId, body, may, ct), DataStatuses.Illustrative));
        }).RequirePermission(write).WithName("assignException").WithTags(tag);

        return v1;
    }
}
