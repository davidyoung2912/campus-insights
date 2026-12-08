using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Following actions through (measured results, hand-offs, questions, team queues) and frozen snapshots (expansion batch 2).</summary>
public static class FollowThroughEndpoints
{
    public static RouteGroupBuilder MapFollowThroughEndpoints(this RouteGroupBuilder v1)
    {
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;
        const string export = PermissionCodes.ReportsExport;
        const string tag = "Follow-through";

        v1.MapGet("/actions/{actionId:guid}/follow-through", async (Guid actionId, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GetAsync(await cu.LoadAsync(ct), actionId, ct), DataStatuses.Illustrative))).RequirePermission(read).WithName("getFollowThrough").WithTags(tag);
        v1.MapPut("/actions/{actionId:guid}/measure", async (Guid actionId, MeasureRequest body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SetMeasureAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("setActionMeasure").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/handoffs", async (Guid actionId, HandoffRequest body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.OfferAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("offerHandoff").WithTags(tag);
        v1.MapPost("/actions/handoffs/{handoffId:guid}/decide", async (Guid handoffId, HandoffDecisionRequest body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideHandoffAsync(await cu.LoadAsync(ct), handoffId, body, ct)))).RequirePermission(write).WithName("decideHandoff").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/requests", async (Guid actionId, InfoRequestCreate body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AskAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("askForInformation").WithTags(tag);
        v1.MapPost("/actions/requests/{requestId:guid}/answer", async (Guid requestId, InfoAnswerRequest body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AnswerAsync(await cu.LoadAsync(ct), requestId, body, ct)))).RequirePermission(read).WithName("answerRequest").WithTags(tag);
        v1.MapPut("/actions/{actionId:guid}/team", async (Guid actionId, TeamRequest body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SetTeamAsync(await cu.LoadAsync(ct), actionId, body, ct)))).RequirePermission(write).WithName("setActionTeam").WithTags(tag);
        v1.MapPost("/actions/{actionId:guid}/claim", async (Guid actionId, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ClaimAsync(await cu.LoadAsync(ct), actionId, ct)))).RequirePermission(write).WithName("claimAction").WithTags(tag);
        v1.MapGet("/actions/team-queue", async (HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.QueueAsync(await cu.LoadAsync(ct), ct), DataStatuses.Illustrative))).RequirePermission(read).WithName("listTeamQueue").WithTags(tag);

        v1.MapGet("/snapshots", async (HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SnapshotsAsync(await cu.LoadAsync(ct), ct), DataStatuses.Illustrative))).RequirePermission(export).WithName("listSnapshots").WithTags(tag);
        v1.MapGet("/snapshots/{snapshotId:guid}", async (Guid snapshotId, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SnapshotAsync(await cu.LoadAsync(ct), snapshotId, ct), DataStatuses.Illustrative))).RequirePermission(export).WithName("getSnapshot").WithTags(tag);
        v1.MapPost("/snapshots", async (SnapshotCreateRequest body, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.FreezeAsync(await cu.LoadAsync(ct), body, ct)))).RequirePermission(export).WithName("createSnapshot").WithTags(tag);
        v1.MapPost("/snapshots/{snapshotId:guid}/approve", async (Guid snapshotId, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideSnapshotAsync(await cu.LoadAsync(ct), snapshotId, true, ct)))).RequirePermission(export, PermissionCodes.ReportsApprove).WithName("approveSnapshot").WithTags(tag);
        v1.MapPost("/snapshots/{snapshotId:guid}/discard", async (Guid snapshotId, HttpContext http, ICurrentUser cu, IFollowThroughService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideSnapshotAsync(await cu.LoadAsync(ct), snapshotId, false, ct)))).RequirePermission(export).WithName("discardSnapshot").WithTags(tag);

        return v1;
    }
}
