using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The Insights side of Campus Living (CL7): how residents are being talked to, and the staff sends. Reading needs <c>RESIDENTCOMMS.READ</c>, sending, deciding and withdrawing need
/// <c>RESIDENTCOMMS.SEND</c>. Everything is scoped by property in the SQL. The ids are public ids; a resident is only ever an account code and a unit code.
/// </summary>
public static class ResidentCommsEndpoints
{
    public static RouteGroupBuilder MapResidentCommsEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Resident communications";
        var g = v1.MapGroup("/resident-comms").WithTags(tag);

        g.MapGet("", async (Guid? propertyId, HttpContext http, ICurrentUser current, IAccessService access, IResidentCommsService svc, IClock clock, CancellationToken ct) =>
        {
            var canSend = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.ResidentCommsSend);
            return Results.Ok(Envelope.Of(http, clock, await svc.PageAsync(await current.LoadAsync(ct), propertyId, canSend, ct), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ResidentCommsRead).WithName("getResidentComms");

        g.MapPost("/preview", async (CommsSendRequest body, HttpContext http, ICurrentUser current, IResidentCommsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PreviewAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.ResidentCommsSend).WithName("previewResidentCommsSend");

        g.MapPost("/send", async (CommsSendRequest body, HttpContext http, ICurrentUser current, IResidentCommsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SendAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.ResidentCommsSend).WithName("sendResidentComms");

        g.MapPost("/broadcasts/{broadcastId:guid}/decision", async (Guid broadcastId, CommsDecisionRequest body, HttpContext http, ICurrentUser current, IResidentCommsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), broadcastId, body.Decision, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.ResidentCommsSend).WithName("decideResidentCommsSend");

        g.MapPost("/touchpoints/{touchpointId:guid}/withdraw", async (Guid touchpointId, ICurrentUser current, IResidentCommsService svc, CancellationToken ct) =>
        {
            await svc.WithdrawAsync(await current.LoadAsync(ct), touchpointId, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.ResidentCommsSend).WithName("withdrawResidentCommsTouchpoint");

        v1.MapGet("/dashboards/resident-comms", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IResidentCommsService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var data = await svc.PageAsync(await current.LoadAsync(ct), q.PropertyId, false, ct);
            return Results.Ok(Envelope.Of(http, clock, ResidentCommsDashboardBuilder.Build(data, AnalyticsEndpoints.ScopeOf(filter), asOf), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ResidentCommsRead).WithName("getResidentCommsDashboard").WithTags("Dashboards");

        return v1;
    }
}
