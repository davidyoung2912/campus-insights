using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

public interface ISlackAdminService
{
    Task<SlackHealthData> HealthAsync(CancellationToken ct);
    Task<SlackHealthData> SetSwitchAsync(UserRecord user, SlackSwitchRequest body, CancellationToken ct);
    Task<SlackHealthData> SetBindingAsync(UserRecord user, Guid bindingId, SlackBindingRequest body, CancellationToken ct);
    Task<SlackHealthData> SetPolicyAsync(UserRecord user, string eventCode, SlackPolicyRequest body, CancellationToken ct);
    Task<SlackHealthData> ReplayAsync(UserRecord user, Guid outboxId, CancellationToken ct);
    Task<SlackHealthData> SetInstalledAsync(UserRecord user, SlackInstallationRequest body, CancellationToken ct);
    Task<SlackWorkspaceData> WorkspaceAsync(UserRecord user, IReadOnlySet<string> permissions, string? channel, CancellationToken ct);
    Task<SlackPressData> PressAsync(UserRecord user, IReadOnlySet<string> permissions, SlackPressRequest request, CancellationToken ct);
    Task<SlackWorkspaceData> SetFaultAsync(UserRecord user, IReadOnlySet<string> permissions, string faultCode, SlackFaultRequest body, CancellationToken ct);
    Task<SlackWorkspaceData> ClearFaultsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<SlackBackfillData> BackfillAsync(UserRecord user, CancellationToken ct);
    /// <summary>Sends the daily summaries without waiting for the hour, for a demonstration.</summary>
    Task<SlackBackfillData> DigestAsync(UserRecord user, CancellationToken ct);
}

/// <summary>Running the integration and the demonstration workspace (collaboration SL1). Every change is audited.</summary>
public sealed class SlackAdminService(ISlackAdminStore admin, ISlackSimStore sim, ISlackReceiver receiver, ISlackDigestStore digests, SlackOptions options, IAuditLog audit, IClock clock) : ISlackAdminService
{
    public const string Notice = "Simulated: nothing is sent to Slack.";
    public const string OffNotice = "Slack is switched off on this server. Set Slack:Mode to Simulated to turn the simulation on.";
    private static readonly string[] Severities = ["LOW", "MEDIUM", "HIGH", "CRITICAL"];
    private static readonly string[] Faults = ["RATE_LIMIT", "OUTAGE", "TIMEOUT", "REVOKED_TOKEN", "BAD_SIGNATURE", "OLD_TIMESTAMP", "DUPLICATE_DELIVERY"];
    /// <summary>Untuned: the most calls one fault may be set to fail.</summary>
    private const int MaxFaultCalls = 100;

    public async Task<SlackHealthData> HealthAsync(CancellationToken ct)
        => (await admin.HealthAsync(clock.UtcNow, ct)) with { Simulated = options.Simulated, Notice = options.Simulated ? Notice : OffNotice };

    public async Task<SlackHealthData> SetSwitchAsync(UserRecord user, SlackSwitchRequest body, CancellationToken ct)
    {
        await admin.SetSwitchAsync(body.Off, user.Id, clock.UtcNow, ct);
        await AuditAsync(user, "SLACK_SWITCH", null, new { off = body.Off }, ct);
        return await HealthAsync(ct);
    }

    public async Task<SlackHealthData> SetBindingAsync(UserRecord user, Guid bindingId, SlackBindingRequest body, CancellationToken ct)
    {
        if (body.Status is not ("ACTIVE" or "OFF")) throw ApiException.Invalid("status must be ACTIVE or OFF.");
        var severity = Severity(body.MinSeverity);
        if (!await admin.SetBindingAsync(bindingId, body.Status, severity, body.AllowActions, clock.UtcNow, ct)) throw ApiException.NotFound();
        await AuditAsync(user, "SLACK_BINDING", bindingId, new { status = body.Status, minSeverity = severity, allowActions = body.AllowActions }, ct);
        return await HealthAsync(ct);
    }

    public async Task<SlackHealthData> SetPolicyAsync(UserRecord user, string eventCode, SlackPolicyRequest body, CancellationToken ct)
    {
        if (CommCatalog.Find(eventCode) is null || SlackRules.KindOf(eventCode) is null) throw ApiException.NotFound();
        var severity = Severity(body.MinSeverity);
        await admin.SetPolicyAsync(eventCode, body.Enabled, severity, user.Id, clock.UtcNow, ct);
        await AuditAsync(user, "SLACK_POLICY", null, new { eventCode, enabled = body.Enabled, minSeverity = severity }, ct);
        return await HealthAsync(ct);
    }

    public async Task<SlackHealthData> ReplayAsync(UserRecord user, Guid outboxId, CancellationToken ct)
    {
        if (!await admin.ReplayAsync(outboxId, clock.UtcNow, ct)) throw ApiException.NotFound();
        await AuditAsync(user, "SLACK_REPLAY", outboxId, null, ct);
        return await HealthAsync(ct);
    }

    public async Task<SlackHealthData> SetInstalledAsync(UserRecord user, SlackInstallationRequest body, CancellationToken ct)
    {
        if (!await admin.SetInstalledAsync(body.Installed, user.Id, clock.UtcNow, ct)) throw ApiException.NotFound();
        // A new simulated consent gives a new token, so the revoked-token fault ends with it.
        if (body.Installed && options.Simulated) await sim.ClearFaultsAsync("REVOKED_TOKEN", ct);
        await AuditAsync(user, body.Installed ? "SLACK_INSTALL" : "SLACK_REVOKE", null, null, ct);
        return await HealthAsync(ct);
    }

    /// <summary>A staff account's own view; a platform administrator sees every channel (plan decision 12).</summary>
    public async Task<SlackWorkspaceData> WorkspaceAsync(UserRecord user, IReadOnlySet<string> permissions, string? channel, CancellationToken ct)
    {
        RequireSimulation();
        var all = RequireViewer(permissions);
        var visible = await admin.VisibleChannelsAsync(user.Id, all, clock.UtcNow, ct);
        var (channels, chosen, messages, faults) = await sim.WorkspaceAsync(channel, visible, user.PublicId, all, ct);
        IReadOnlyList<SlackMemberData> actAs = permissions.Contains(PermissionCodes.CommsSimulate) ? await sim.MembersAsync(ct) : [];
        return new SlackWorkspaceData(Notice, channels, chosen, messages, faults, all, actAs);
    }

    /// <summary>
    /// A button pressed in the pretend workspace: it builds what Slack would send, signs it and knocks on the same receiver. Pressing as anyone but yourself needs
    /// COMMS.SIMULATE (SIM-06) and is audited as simulated.
    /// </summary>
    public async Task<SlackPressData> PressAsync(UserRecord user, IReadOnlySet<string> permissions, SlackPressRequest request, CancellationToken ct)
    {
        RequireSimulation();
        var all = RequireViewer(permissions);
        if (request.MessageId is not { } messageId || request.ActionId is not { } actionId || !SlackActionIds.Acting.Contains(actionId))
            throw ApiException.Invalid("Choose a button on a message.");
        var message = await sim.MessageAsync(messageId, ct);
        if (message is null || !(await admin.VisibleChannelsAsync(user.Id, all, clock.UtcNow, ct)).Contains(message.ChannelName)) throw ApiException.NotFound();
        var value = SlackPayloads.ButtonValue(message.BlocksJson, actionId) ?? throw ApiException.NotFound();
        var asUser = request.AsUserId ?? user.PublicId;
        if (asUser != user.PublicId && !permissions.Contains(PermissionCodes.CommsSimulate)) throw ApiException.Forbidden();
        var member = await sim.MemberAsync(asUser, ct) ?? throw ApiException.Conflict("That person is not a member of the simulated workspace.");

        var fault = await sim.TakeInboundFaultAsync(ct);
        var now = clock.UtcNow;
        var payload = JsonSerializer.Serialize(new
        {
            type = "block_actions",
            team = new { id = DapperSlackSimStore.WorkspaceRef },
            user = new { id = member },
            container = new { channel_id = message.ChannelRef, message_ts = message.MessageTs },
            actions = new[] { new { action_id = actionId, value, action_ts = now.Ticks.ToString(CultureInfo.InvariantCulture) } },
        });
        var body = "payload=" + Uri.EscapeDataString(payload);
        var sent = (SlackSecurity.Seconds(now) - (fault == "OLD_TIMESTAMP" ? 2 * SlackSecurity.WindowSeconds : 0)).ToString(CultureInfo.InvariantCulture);
        var signature = SlackSecurity.Sign(fault == "BAD_SIGNATURE" ? "not-the-secret" : options.SigningSecret, sent, body);
        var deliveries = fault == "DUPLICATE_DELIVERY" ? 2 : 1;
        SlackAnswer answer = new(0);
        for (var i = 0; i < deliveries; i++) answer = await receiver.InteractionAsync(body, sent, signature, ct);
        await AuditAsync(user, "SLACK_SIM_PRESS", null, new { action = actionId, asUserId = asUser, simulated = true }, ct);
        return new SlackPressData(answer.Status, deliveries);
    }

    /// <summary>True for a platform administrator; otherwise the person must be able to read the portfolio.</summary>
    private static bool RequireViewer(IReadOnlySet<string> permissions)
        => permissions.Contains(PermissionCodes.AdminAccess) || (permissions.Contains(PermissionCodes.PortfolioRead) ? false : throw ApiException.Forbidden());

    public async Task<SlackWorkspaceData> SetFaultAsync(UserRecord user, IReadOnlySet<string> permissions, string faultCode, SlackFaultRequest body, CancellationToken ct)
    {
        RequireSimulation();
        if (!Faults.Contains(faultCode)) throw ApiException.NotFound();
        if (body.Remaining is < 1 or > MaxFaultCalls) throw ApiException.Invalid($"remaining must be between 1 and {MaxFaultCalls}, or left out.");
        await sim.SetFaultAsync(faultCode, body.Remaining, clock.UtcNow, ct);
        await AuditAsync(user, "SLACK_SIM_FAULT", null, new { faultCode, body.Remaining }, ct);
        return await WorkspaceAsync(user, permissions, null, ct);
    }

    public async Task<SlackWorkspaceData> ClearFaultsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        RequireSimulation();
        await sim.ClearFaultsAsync(null, ct);
        await AuditAsync(user, "SLACK_SIM_FAULT", null, new { cleared = true }, ct);
        return await WorkspaceAsync(user, permissions, null, ct);
    }

    public async Task<SlackBackfillData> BackfillAsync(UserRecord user, CancellationToken ct)
    {
        RequireSimulation();
        var cards = await admin.BackfillAsync(options, clock.UtcNow, ct);
        await AuditAsync(user, "SLACK_SIM_BACKFILL", null, new { cards }, ct);
        return new SlackBackfillData(cards);
    }

    public async Task<SlackBackfillData> DigestAsync(UserRecord user, CancellationToken ct)
    {
        RequireSimulation();
        var cards = await digests.QueueAsync(options, clock.UtcNow, ct);
        await AuditAsync(user, "SLACK_SIM_DIGEST", null, new { cards }, ct);
        return new SlackBackfillData(cards);
    }

    /// <summary>The demonstration routes do not exist unless the mode is simulated.</summary>
    private void RequireSimulation()
    {
        if (!options.Simulated) throw ApiException.NotFound();
    }

    private static string? Severity(string? value)
        => string.IsNullOrEmpty(value) ? null : Severities.Contains(value) ? value : throw ApiException.Invalid("minSeverity is not a recognised value.");

    private Task AuditAsync(UserRecord user, string type, Guid? id, object? metadata, CancellationToken ct)
        => audit.WriteAsync(user.ExternalSubject, type, "SLACK", id, AuditOutcome.Success, metadata, ct);
}
