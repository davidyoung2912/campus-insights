using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Field mode for Campus Insights staff (V5e). A technician's checks on a job are with the crew job endpoints.</summary>
public static class FieldCheckEndpoints
{
    public static RouteGroupBuilder MapFieldCheckEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Field";

        v1.MapGet("/field-checks", async (Guid? propertyId, HttpContext http, ICurrentUser current, IAccessService access, IFieldCheckService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("listFieldChecks").WithTags(tag);

        v1.MapPost("/field-checks", async (FieldCheckRequest body, HttpContext http, ICurrentUser current, IAccessService access, IFieldCheckService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RecordAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.OperationsRead, PermissionCodes.ActionsWrite).WithName("recordFieldCheck").WithTags(tag);

        return v1;
    }
}
