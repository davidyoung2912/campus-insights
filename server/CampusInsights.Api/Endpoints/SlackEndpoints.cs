using System.Text;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using CampusInsights.Api.Services.Slack;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The simulated Slack integration (collaboration SL1): health and settings for a platform administrator, a person's own account link and the pretend workspace.
/// The workspace routes answer 404 unless the mode is simulated.
/// </summary>
public static class SlackEndpoints
{
    public static RouteGroupBuilder MapSlackEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Slack (simulated)";
        const string admin = PermissionCodes.AdminAccess;

        async Task<IResult> Reply<T>(HttpContext http, ICurrentUser current, IClock clock, Func<UserRecord, Task<T>> run, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await run(await current.LoadAsync(ct)), DataStatuses.Illustrative));

        async Task<IResult> Shared<T>(HttpContext http, ICurrentUser current, IAccessService access, IClock clock, Func<UserRecord, IReadOnlySet<string>, Task<T>> run, CancellationToken ct)
        {
            var have = await access.PermissionsAsync(ct);
            return await Reply(http, current, clock, u => run(u, have), ct);
        }

        v1.MapGet("/admin/communications/slack", (HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, _ => s.HealthAsync(ct), ct)).RequirePermission(admin).WithName("getSlackHealth").WithTags(tag);
        v1.MapPut("/admin/communications/slack/switch", (SlackSwitchRequest body, HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SetSwitchAsync(u, body, ct), ct)).RequirePermission(admin).WithName("setSlackSwitch").WithTags(tag);
        v1.MapPut("/admin/communications/slack/bindings/{bindingId:guid}", (Guid bindingId, SlackBindingRequest body, HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SetBindingAsync(u, bindingId, body, ct), ct)).RequirePermission(admin).WithName("setSlackBinding").WithTags(tag);
        v1.MapPut("/admin/communications/slack/policies/{eventCode}", (string eventCode, SlackPolicyRequest body, HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SetPolicyAsync(u, eventCode, body, ct), ct)).RequirePermission(admin).WithName("setSlackPolicy").WithTags(tag);
        v1.MapPost("/admin/communications/slack/outbox/{outboxId:guid}/replay", (Guid outboxId, HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ReplayAsync(u, outboxId, ct), ct)).RequirePermission(admin).WithName("replaySlackMessage").WithTags(tag);
        v1.MapPut("/admin/communications/slack/installation", (SlackInstallationRequest body, HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SetInstalledAsync(u, body, ct), ct)).RequirePermission(admin).WithName("setSlackInstallation").WithTags(tag);

        v1.MapPost("/admin/communications/slack/turn-channels", (SlackTurnChannelRequest body, HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.AddTurnChannelAsync(u, body, ct), ct)).RequirePermission(admin).WithName("addSlackTurnChannel").WithTags(tag);

        // Channels shared with a vendor or a university partner (SL5). The service decides who may ask, approve and end.
        v1.MapGet("/communications/slack/external", (HttpContext http, ICurrentUser cu, IAccessService access, ISlackConnectService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.ListAsync(u, have, ct), ct)).RequirePermission().WithName("getSlackExternal").WithTags(tag);
        v1.MapPost("/communications/slack/external", (SlackExternalRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackConnectService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.ProposeAsync(u, have, body, ct), ct)).RequirePermission(admin).WithName("proposeSlackExternal").WithTags(tag);
        v1.MapPost("/communications/slack/external/{shareId:guid}/approve", (Guid shareId, HttpContext http, ICurrentUser cu, IAccessService access, ISlackConnectService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.ApproveAsync(u, have, shareId, ct), ct)).RequirePermission(PermissionCodes.CommsExternalApprove).WithName("approveSlackExternal").WithTags(tag);
        v1.MapPost("/communications/slack/external/{shareId:guid}/revoke", (Guid shareId, HttpContext http, ICurrentUser cu, IAccessService access, ISlackConnectService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.RevokeAsync(u, have, shareId, ct), ct)).RequirePermission().WithName("revokeSlackExternal").WithTags(tag);

        // The pretend workspace's own side (SL4): each call is turned into what Slack would send and signed. The service decides who may act.
        v1.MapPost("/demo/slack/message", (SlackMessageRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.SayAsync(u, have, body, ct), ct)).RequirePermission().WithName("sayInSlack").WithTags(tag);
        v1.MapPost("/demo/slack/command", (SlackMessageRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.CommandAsync(u, have, body, ct), ct)).RequirePermission().WithName("runSlackCommand").WithTags(tag);
        v1.MapPost("/demo/slack/shortcut", (SlackShortcutRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.ShortcutAsync(u, have, body, ct), ct)).RequirePermission().WithName("runSlackShortcut").WithTags(tag);
        v1.MapPost("/demo/slack/view", (SlackViewRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.SubmitAsync(u, have, body, ct), ct)).RequirePermission().WithName("submitSlackView").WithTags(tag);
        v1.MapDelete("/demo/slack/view", (Guid? asUserId, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.CloseViewAsync(u, have, asUserId, ct), ct)).RequirePermission().WithName("closeSlackView").WithTags(tag);
        v1.MapPost("/demo/slack/home", (SlackHomeRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.OpenHomeAsync(u, have, body, ct), ct)).RequirePermission().WithName("openSlackHome").WithTags(tag);

        v1.MapGet("/demo/slack/workspace", async (string? channel, Guid? asUserId, Guid? asShareId, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct) =>
        {
            var have = await access.PermissionsAsync(ct);
            return await Reply(http, cu, clock, u => s.WorkspaceAsync(u, have, channel, asUserId, ct, asShareId), ct);
        }).RequirePermission().WithName("getSlackWorkspace").WithTags(tag);
        v1.MapPost("/demo/slack/press", async (SlackPressRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct) =>
        {
            var have = await access.PermissionsAsync(ct);
            return await Reply(http, cu, clock, u => s.PressAsync(u, have, body, ct), ct);
        }).RequirePermission().WithName("pressSlackButton").WithTags(tag);
        v1.MapPut("/demo/slack/faults/{faultCode}", async (string faultCode, SlackFaultRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct) =>
        {
            var have = await access.PermissionsAsync(ct);
            return await Reply(http, cu, clock, u => s.SetFaultAsync(u, have, faultCode, body, ct), ct);
        }).RequirePermission(admin).WithName("setSlackFault").WithTags(tag);
        v1.MapDelete("/demo/slack/faults", async (HttpContext http, ICurrentUser cu, IAccessService access, ISlackAdminService s, IClock clock, CancellationToken ct) =>
        {
            var have = await access.PermissionsAsync(ct);
            return await Reply(http, cu, clock, u => s.ClearFaultsAsync(u, have, ct), ct);
        }).RequirePermission(admin).WithName("clearSlackFaults").WithTags(tag);

        // A person's own Slack account (SL2). Any staff account; the service turns every other audience and a switched-off server away.
        v1.MapGet("/communications/slack/link", (HttpContext http, ICurrentUser cu, ISlackLinkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.StatusAsync(u, ct), ct)).RequirePermission().WithName("getSlackLink").WithTags(tag);
        v1.MapPost("/communications/slack/link/start", (HttpContext http, ICurrentUser cu, ISlackLinkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ConnectAsync(u, ct), ct)).RequirePermission().WithName("startSlackLink").WithTags(tag);
        v1.MapPost("/demo/slack/consent", (SlackStateRequest body, HttpContext http, ICurrentUser cu, ISlackLinkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ConsentAsync(u, body, ct), ct)).RequirePermission().WithName("consentSlack").WithTags(tag);
        v1.MapPost("/communications/slack/link/complete", (SlackCompleteRequest body, HttpContext http, ICurrentUser cu, ISlackLinkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.CompleteAsync(u, body, ct), ct)).RequirePermission().WithName("completeSlackLink").WithTags(tag);
        v1.MapDelete("/communications/slack/link", (HttpContext http, ICurrentUser cu, ISlackLinkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.DisconnectAsync(u, ct), ct)).RequirePermission().WithName("removeSlackLink").WithTags(tag);

        // Share to Slack (SL3). The record's own read rule is checked by the service.
        v1.MapGet("/communications/slack/targets", (string subjectType, Guid subjectId, HttpContext http, ICurrentUser cu, IAccessService access, ISlackShareService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.TargetsAsync(u, have, subjectType, subjectId, ct), ct)).RequirePermission().WithName("getSlackShareTargets").WithTags(tag);
        v1.MapGet("/communications/slack/references", (string subjectType, Guid subjectId, HttpContext http, ICurrentUser cu, IAccessService access, ISlackShareService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.ReferencesAsync(u, have, subjectType, subjectId, ct), ct)).RequirePermission().WithName("getSlackReferences").WithTags(tag);
        v1.MapPost("/communications/slack/share/preview", (SlackShareRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackShareService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.PreviewAsync(u, have, body, ct), ct)).RequirePermission().WithName("previewSlackShare").WithTags(tag);
        v1.MapPost("/communications/slack/share", (SlackShareRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISlackShareService s, IClock clock, CancellationToken ct)
            => Shared(http, cu, access, clock, (u, have) => s.ShareAsync(u, have, body, ct), ct)).RequirePermission().WithName("shareToSlack").WithTags(tag);

        v1.MapPost("/demo/slack/backfill", (HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.BackfillAsync(u, ct), ct)).RequirePermission(admin).WithName("backfillSlack").WithTags(tag);

        v1.MapPost("/demo/slack/digest", (HttpContext http, ICurrentUser cu, ISlackAdminService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.DigestAsync(u, ct), ct)).RequirePermission(admin).WithName("sendSlackDigests").WithTags(tag);

        return v1;
    }

    /// <summary>
    /// Slack's own door, outside /api/v1 and without a sign-in: each call is checked by its signature over the raw body, rate limited and capped in size.
    /// Both answer 404 unless the mode is simulated.
    /// </summary>
    public static IEndpointRouteBuilder MapSlackInbound(this IEndpointRouteBuilder app)
    {
        const string tag = "Slack (simulated)";
        app.MapPost("/integrations/slack/interactions", (HttpRequest request, ISlackReceiver receiver, CancellationToken ct) => Receive(request, receiver.InteractionAsync, ct))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithName("receiveSlackInteraction").WithTags(tag);
        app.MapPost("/integrations/slack/events", (HttpRequest request, ISlackReceiver receiver, CancellationToken ct) => Receive(request, receiver.EventAsync, ct))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithName("receiveSlackEvent").WithTags(tag);
        app.MapPost("/integrations/slack/commands", (HttpRequest request, ISlackReceiver receiver, CancellationToken ct) => Receive(request, receiver.CommandAsync, ct))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithName("receiveSlackCommand").WithTags(tag);
        return app;
    }

    private static async Task<IResult> Receive(HttpRequest request, Func<string, string?, string?, CancellationToken, Task<SlackAnswer>> handle, CancellationToken ct)
    {
        if (request.ContentLength > SlackReceiver.MaxBodyBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        // Read no more than the cap, whatever the length header said.
        var buffer = new byte[SlackReceiver.MaxBodyBytes + 1];
        var read = await request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
        if (read > SlackReceiver.MaxBodyBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        var answer = await handle(Encoding.UTF8.GetString(buffer, 0, read), request.Headers[SlackSecurity.TimestampHeader], request.Headers[SlackSecurity.SignatureHeader], ct);
        if (answer.Challenge is { } challenge) return Results.Text(challenge);
        return answer.Body is { } json ? Results.Content(json, "application/json") : Results.StatusCode(answer.Status);
    }
}
