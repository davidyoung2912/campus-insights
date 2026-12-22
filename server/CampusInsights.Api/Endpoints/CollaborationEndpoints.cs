using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Working an action together (expansion plan R1), sending a colleague a link and the approvals inbox.</summary>
public static class CollaborationEndpoints
{
    public static RouteGroupBuilder MapCollaborationEndpoints(this RouteGroupBuilder v1)
    {
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;
        const string tag = "Collaboration";

        v1.MapGet("/actions/{actionId:guid}/collaboration", async (Guid actionId, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GetAsync(await cu.LoadAsync(ct), actionId, ct)))).RequirePermission(read).WithName("getActionCollaboration").WithTags(tag);
        v1.MapPut("/actions/{actionId:guid}/kind", async (Guid actionId, ActionKindRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SetKindAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("setActionKind").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/participants", async (Guid actionId, ParticipantRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AddParticipantAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("addActionParticipant").WithTags(tag);
        v1.MapDelete("/actions/{actionId:guid}/participants/{userId:guid}", async (Guid actionId, Guid userId, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.RemoveParticipantAsync(await cu.LoadAsync(ct), actionId, userId, ct)))).RequirePermission(write).WithName("removeActionParticipant").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/checklist", async (Guid actionId, ChecklistCreateRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AddChecklistAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("addChecklistItem").WithTags(tag);
        v1.MapPatch("/actions/{actionId:guid}/checklist/{itemId:guid}", async (Guid actionId, Guid itemId, ChecklistUpdateRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SetChecklistAsync(await cu.LoadAsync(ct), actionId, itemId, body, ct)))).RequirePermission(write).WithName("updateChecklistItem").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/escalate", async (Guid actionId, EscalateRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.EscalateAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("escalateAction").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/mentions", async (Guid actionId, MentionRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.MentionAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("mentionOnAction").WithTags(tag);

        v1.MapGet("/shares/recipients", async (string? route, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ShareRecipientsAsync(await cu.LoadAsync(ct), route, ct)))).RequirePermission().WithName("listShareRecipients").WithTags(tag);
        v1.MapPost("/shares", async (ShareRequest body, HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ShareAsync(await cu.LoadAsync(ct), body, ct)))).RequirePermission().WithName("sharePage").WithTags(tag);
        v1.MapGet("/approvals", async (HttpContext http, ICurrentUser cu, ICollaborationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ApprovalsAsync(await cu.LoadAsync(ct), ct)))).RequirePermission().WithName("listApprovals").WithTags(tag);
        return v1;
    }
}
