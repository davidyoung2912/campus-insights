using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Incident command (collaboration C6). The app is not an alarm system.</summary>
public static class IncidentEndpoints
{
    public static RouteGroupBuilder MapIncidentEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Incidents";

        v1.MapGet("/incidents", async (HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listIncidents").WithTags(tag);

        v1.MapGet("/incidents/status", async (HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LinesAsync(await current.LoadAsync(ct), false, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listIncidentStatus").WithTags(tag);

        v1.MapPost("/incidents", async (IncidentDeclareRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DeclareAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.IncidentManage).WithName("declareIncident").WithTags(tag);

        v1.MapGet("/incidents/{id:guid}", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getIncident").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/log", async (Guid id, IncidentTextRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LogAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("logIncident").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/tasks", async (Guid id, IncidentTaskRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddTaskAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("addIncidentTask").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/reports", async (Guid id, IncidentReportRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReportAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("reportIncident").WithTags(tag);

        v1.MapPut("/incidents/{id:guid}/status", async (Guid id, IncidentTextRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StatusAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("writeIncidentStatus").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/status/approve", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ApproveStatusAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("approveIncidentStatus").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/severity", async (Guid id, IncidentSeverityRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SeverityAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("setIncidentSeverity").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/stand-down", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StandDownAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("standDownIncident").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/review", async (Guid id, IncidentReviewRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReviewAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("reviewIncident").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/safe", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SafeAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("answerIncidentCheck").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/roles/{role}/accept", async (Guid id, string role, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AcceptAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, role, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("acceptIncidentRole").WithTags(tag);

        v1.MapPost("/incidents/{id:guid}/roles/{role}/offer", async (Guid id, string role, IncidentOfferRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OfferAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, role, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("offerIncidentRole").WithTags(tag);

        v1.MapPut("/incidents/{id:guid}/tasks/{taskId:guid}", async (Guid id, Guid taskId, IncidentTickRequest body, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.TickAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, taskId, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("tickIncidentTask").WithTags(tag);

        v1.MapGet("/living/team/incidents", async (HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("listLivingIncidents").WithTags(tag);

        v1.MapGet("/living/team/incidents/status", async (HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LinesAsync(await current.LoadAsync(ct), false, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("listLivingIncidentStatus").WithTags(tag);

        v1.MapPost("/living/team/incidents/{id:guid}/safe", async (Guid id, HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SafeAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), id, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("answerLivingIncidentCheck").WithTags(tag);

        v1.MapGet("/living/incident-status", async (HttpContext http, ICurrentUser current, IAccessService access, IIncidentService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.LinesAsync(await current.LoadAsync(ct), true, ct))))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getResidentIncidentStatus").WithTags(tag);

        return v1;
    }
}
