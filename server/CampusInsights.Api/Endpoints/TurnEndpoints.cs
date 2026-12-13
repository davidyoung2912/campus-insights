using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The turn board, work order triage, equipment and preventive work (expansion plan R3). Reading needs <c>OPERATIONS.READ</c>; changing anything also needs <c>TURNS.WORK</c>.</summary>
public static class TurnEndpoints
{
    public static RouteGroupBuilder MapTurnEndpoints(this RouteGroupBuilder v1)
    {
        const string read = PermissionCodes.OperationsRead;
        const string work = PermissionCodes.TurnsWork;
        const string tag = "Turns & Maintenance";

        v1.MapGet("/turns/board", async (Guid propertyId, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.BoardAsync(await cu.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative))).RequirePermission(read).WithName("getTurnBoard").WithTags(tag);
        v1.MapPost("/turns/{turnId:guid}/advance", async (Guid turnId, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AdvanceAsync(await cu.LoadAsync(ct), turnId, ct)))).RequirePermission(read, work).WithName("advanceTurn").WithTags(tag);
        v1.MapPost("/turns/{turnId:guid}/fail-inspection", async (Guid turnId, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.FailInspectionAsync(await cu.LoadAsync(ct), turnId, ct)))).RequirePermission(read, work).WithName("failTurnInspection").WithTags(tag);
        v1.MapPut("/turns/{turnId:guid}/vendor", async (Guid turnId, TurnVendorRequest body, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SetVendorAsync(await cu.LoadAsync(ct), turnId, body, ct)))).RequirePermission(read, work).WithName("setTurnVendor").WithTags(tag);
        v1.MapPost("/turns/{turnId:guid}/damage-charge", async (Guid turnId, DamageChargeRequest body, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DamageChargeAsync(await cu.LoadAsync(ct), turnId, body, ct)))).RequirePermission(read, work).WithName("raiseDamageCharge").WithTags(tag);

        v1.MapGet("/maintenance", async (Guid propertyId, int? repairMonths, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.MaintenanceAsync(await cu.LoadAsync(ct), propertyId, ct, repairMonths ?? TurnParameters.RepairMonths), DataStatuses.Illustrative))).RequirePermission(read).WithName("getMaintenance").WithTags(tag);
        v1.MapPut("/maintenance/work-orders/{workOrderId:guid}/triage", async (Guid workOrderId, TriageRequest body, int? repairMonths, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.TriageAsync(await cu.LoadAsync(ct), workOrderId, body, ct, repairMonths ?? TurnParameters.RepairMonths)))).RequirePermission(read, work).WithName("triageWorkOrder").WithTags(tag);
        v1.MapPost("/maintenance/preventive/{taskId:guid}/complete", async (Guid taskId, int? repairMonths, HttpContext http, ICurrentUser cu, ITurnService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.CompletePreventiveAsync(await cu.LoadAsync(ct), taskId, ct, repairMonths ?? TurnParameters.RepairMonths)))).RequirePermission(read, work).WithName("completePreventiveTask").WithTags(tag);
        return v1;
    }
}
