using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

public interface ISlackHealthReader
{
    Task<SlackHealthData> HealthAsync(CancellationToken ct);
}

public interface ISlackAdminService : ISlackHealthReader
{
    Task<SlackHealthData> SetSwitchAsync(UserRecord user, SlackSwitchRequest body, CancellationToken ct);
    Task<SlackHealthData> SetBindingAsync(UserRecord user, Guid bindingId, SlackBindingRequest body, CancellationToken ct);
    Task<SlackHealthData> SetPolicyAsync(UserRecord user, string eventCode, SlackPolicyRequest body, CancellationToken ct);
    Task<SlackHealthData> ReplayAsync(UserRecord user, Guid outboxId, CancellationToken ct);
    Task<SlackHealthData> SetInstalledAsync(UserRecord user, SlackInstallationRequest body, CancellationToken ct);
    Task<SlackWorkspaceData> WorkspaceAsync(UserRecord user, IReadOnlySet<string> permissions, string? channel, Guid? asUserId, CancellationToken ct, Guid? asShareId = null);
    Task<SlackPressData> SayAsync(UserRecord user, IReadOnlySet<string> permissions, SlackMessageRequest request, CancellationToken ct);
    Task<SlackPressData> CommandAsync(UserRecord user, IReadOnlySet<string> permissions, SlackMessageRequest request, CancellationToken ct);
    Task<SlackPressData> ShortcutAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShortcutRequest request, CancellationToken ct);
    Task<SlackViewResult> SubmitAsync(UserRecord user, IReadOnlySet<string> permissions, SlackViewRequest request, CancellationToken ct);
    Task<SlackViewResult> CloseViewAsync(UserRecord user, IReadOnlySet<string> permissions, Guid? asUserId, CancellationToken ct);
    Task<SlackPressData> OpenHomeAsync(UserRecord user, IReadOnlySet<string> permissions, SlackHomeRequest request, CancellationToken ct);
    Task<SlackHealthData> AddTurnChannelAsync(UserRecord user, SlackTurnChannelRequest request, CancellationToken ct);
    Task<SlackPressData> PressAsync(UserRecord user, IReadOnlySet<string> permissions, SlackPressRequest request, CancellationToken ct);
    Task<SlackWorkspaceData> SetFaultAsync(UserRecord user, IReadOnlySet<string> permissions, string faultCode, SlackFaultRequest body, CancellationToken ct);
    Task<SlackWorkspaceData> ClearFaultsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<SlackBackfillData> BackfillAsync(UserRecord user, CancellationToken ct);
    /// <summary>Sends the daily summaries without waiting for the hour, for a demonstration.</summary>
    Task<SlackBackfillData> DigestAsync(UserRecord user, CancellationToken ct);
}

/// <summary>Running the integration and the demonstration workspace (collaboration SL1). Every change is audited.</summary>
public sealed class SlackAdminService(ISlackAdminStore admin, ISlackSimStore sim, ISlackReceiver receiver, ISlackDigestStore digests, ISlackInteractiveStore interactive, ISlackApi api,
    SlackOptions options, IAuditLog audit, IClock clock, ISlackConnectStore connect) : ISlackAdminService
{
    public const string Notice = "Simulated: nothing is sent to Slack.";
    public const string OffNotice = "Slack is switched off on this server. Set Slack:Mode to Simulated to turn the simulation on.";
    private static readonly string[] Severities = ["LOW", "MEDIUM", "HIGH", "CRITICAL"];
    private static readonly string[] Faults = ["RATE_LIMIT", "OUTAGE", "TIMEOUT", "REVOKED_TOKEN", "BAD_SIGNATURE", "OLD_TIMESTAMP", "DUPLICATE_DELIVERY"];
    /// <summary>Untuned: the most calls one fault may be set to fail.</summary>
    private const int MaxFaultCalls = 100;
    /// <summary>Untuned: the longest message or command typed into the pretend workspace.</summary>
    private const int MaxTyped = 300;
    /// <summary>Untuned: the furthest ahead a turn channel may be set to end.</summary>
    private const int MaxTurnDays = 400;

    public async Task<SlackHealthData> HealthAsync(CancellationToken ct)
        => (await admin.HealthAsync(clock.UtcNow, ct)) with
        {
            Simulated = options.Simulated, Notice = options.Simulated ? Notice : OffNotice,
            TurnProperties = (await interactive.AllPropertiesAsync(ct)).Select(p => new SlackPropertyData(p.Id, $"{p.Name} ({p.Code})")).ToList(),
        };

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
        // A shared channel is opened and ended only by its approval (SL5).
        if (await connect.IsSharedBindingAsync(bindingId, ct)) throw ApiException.Conflict("This channel is shared with another organisation. Change it under Slack Connect.");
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
    public async Task<SlackWorkspaceData> WorkspaceAsync(UserRecord user, IReadOnlySet<string> permissions, string? channel, Guid? asUserId, CancellationToken ct, Guid? asShareId = null)
    {
        RequireSimulation();
        var all = RequireViewer(permissions);
        var shared = (await connect.ListAsync(ct)).Where(s => s.ChannelRef is not null && SlackConnectRules.InForce(s.StatusCode, DateOnly.FromDateTime(s.ExpiresOn), clock.Today, s.OrganisationActive)).ToList();
        var canSimulate = permissions.Contains(PermissionCodes.CommsSimulate);
        IReadOnlyList<SlackMemberData> viewAs = canSimulate ? shared.Select(s => new SlackMemberData(s.Id, s.Organisation)).ToList() : [];
        SlackChannelData Marked(SlackChannelData h) => h with { SharedWith = shared.FirstOrDefault(s => s.ChannelName == h.Name)?.Organisation };
        // As the other organisation sees it (SLK-042): its own shared channel, and nothing else of the workspace.
        if (asShareId is { } shareId)
        {
            if (!canSimulate) throw ApiException.Forbidden();
            var share = shared.FirstOrDefault(s => s.Id == shareId) ?? throw ApiException.NotFound();
            var only = new HashSet<string>(StringComparer.Ordinal) { share.ChannelName };
            var (outer, open, said, _) = await sim.WorkspaceAsync(share.ChannelName, only, Guid.Empty, false, ct);
            return new SlackWorkspaceData(Notice, outer.Select(Marked).ToList(), open, said, [], false, [], ViewAs: viewAs);
        }
        var viewer = await MemberAsync(user, permissions, asUserId, required: false, ct);
        var (modal, home) = viewer is null ? (null, null) : await sim.ViewsAsync(viewer, ct);
        var visible = await admin.VisibleChannelsAsync(user.Id, all, clock.UtcNow, ct);
        var (channels, chosen, messages, faults) = await sim.WorkspaceAsync(channel, visible, user.PublicId, all, ct);
        IReadOnlyList<SlackMemberData> actAs = permissions.Contains(PermissionCodes.CommsSimulate) ? await sim.MembersAsync(ct) : [];
        return new SlackWorkspaceData(Notice, channels.Select(Marked).ToList(), chosen, messages, faults, all, actAs, modal?.ViewJson, home?.ViewJson, viewAs);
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
        var member = (await MemberAsync(user, permissions, request.AsUserId, required: true, ct))!;

        var now = clock.UtcNow;
        var payload = JsonSerializer.Serialize(new
        {
            type = "block_actions",
            team = new { id = DapperSlackSimStore.WorkspaceRef },
            user = new { id = member },
            container = new { channel_id = message.ChannelRef, message_ts = message.MessageTs },
            actions = new[] { new { action_id = actionId, value, action_ts = now.Ticks.ToString(CultureInfo.InvariantCulture) } },
        });
        var (answer, deliveries) = await DeliverAsync("payload=" + Uri.EscapeDataString(payload), receiver.InteractionAsync, ct);
        await AuditAsync(user, "SLACK_SIM_PRESS", null, new { action = actionId, asUserId = request.AsUserId ?? user.PublicId, simulated = true }, ct);
        return new SlackPressData(answer.Status, deliveries);
    }

    public async Task<SlackPressData> SayAsync(UserRecord user, IReadOnlySet<string> permissions, SlackMessageRequest request, CancellationToken ct)
    {
        var (member, text, channel) = await TypedAsync(user, permissions, request, ct);
        var blocks = JsonSerializer.Serialize(new object[] { new { type = "section", text = new { type = "mrkdwn", text = SlackInteractiveRules.Escape(text) } } });
        var said = await sim.SayAsync(channel, member, text, blocks, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var links = SlackInteractiveRules.LinksIn(text, options.AppBaseUrl);
        var status = 200;
        var deliveries = 0;
        // Slack tells the app about links to its own pages.
        if (links.Count > 0)
        {
            var body = JsonSerializer.Serialize(new
            {
                type = "event_callback", team_id = DapperSlackSimStore.WorkspaceRef, event_id = "Ev" + Guid.NewGuid().ToString("N"),
                @event = new { type = "link_shared", user = member, channel = said.ChannelRef, message_ts = said.MessageTs, links = links.Select(l => new { url = l.Url }) },
            });
            var (answer, sent) = await DeliverAsync(body, receiver.EventAsync, ct);
            (status, deliveries) = (answer.Status, sent);
        }
        await AuditAsync(user, "SLACK_SIM_MESSAGE", null, new { asUserId = request.AsUserId ?? user.PublicId, simulated = true }, ct);
        return new SlackPressData(status, deliveries);
    }

    public async Task<SlackPressData> CommandAsync(UserRecord user, IReadOnlySet<string> permissions, SlackMessageRequest request, CancellationToken ct)
    {
        var (member, text, channel) = await TypedAsync(user, permissions, request, ct);
        if (!text.Equals("/campus", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("/campus ", StringComparison.OrdinalIgnoreCase))
            throw ApiException.Invalid("A command starts with /campus.");
        var channelRef = await sim.ChannelRefAsync(channel, ct) ?? throw ApiException.NotFound();
        var trigger = await sim.IssueTriggerAsync(member, clock.UtcNow, ct);
        var body = string.Join('&', new (string Name, string Value)[]
        {
            ("command", "/campus"), ("text", text.Length > 7 ? text[8..] : ""), ("team_id", DapperSlackSimStore.WorkspaceRef), ("user_id", member), ("channel_id", channelRef), ("trigger_id", trigger),
        }.Select(f => $"{f.Name}={Uri.EscapeDataString(f.Value)}"));
        var (answer, deliveries) = await DeliverAsync(body, receiver.CommandAsync, ct);
        // Slack shows the answer to the asker alone.
        if (answer.Body is { } reply)
        {
            using var doc = JsonDocument.Parse(reply);
            await api.PostEphemeralAsync(new SlackPost(channelRef, $"C-{trigger}", doc.RootElement.GetProperty("text").GetString()!, doc.RootElement.GetProperty("blocks").GetRawText()), member, ct);
        }
        await AuditAsync(user, "SLACK_SIM_COMMAND", null, new { asUserId = request.AsUserId ?? user.PublicId, simulated = true }, ct);
        return new SlackPressData(answer.Status, deliveries);
    }

    public async Task<SlackPressData> ShortcutAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShortcutRequest request, CancellationToken ct)
    {
        RequireSimulation();
        var all = RequireViewer(permissions);
        if (request.MessageId is not { } messageId || request.CallbackId is not { } callback || SlackCallbacks.Shortcuts.All(s => s.Value != callback))
            throw ApiException.Invalid("Choose a shortcut on a message.");
        var message = await sim.MessageAsync(messageId, ct);
        if (message is null || !(await admin.VisibleChannelsAsync(user.Id, all, clock.UtcNow, ct)).Contains(message.ChannelName)) throw ApiException.NotFound();
        var member = (await MemberAsync(user, permissions, request.AsUserId, required: true, ct))!;
        var trigger = await sim.IssueTriggerAsync(member, clock.UtcNow, ct);
        var payload = JsonSerializer.Serialize(new
        {
            type = "message_action", callback_id = callback, trigger_id = trigger,
            team = new { id = DapperSlackSimStore.WorkspaceRef }, user = new { id = member }, channel = new { id = message.ChannelRef },
            message = new { ts = message.MessageTs, text = message.FallbackText },
        });
        var (answer, deliveries) = await DeliverAsync("payload=" + Uri.EscapeDataString(payload), receiver.InteractionAsync, ct);
        await AuditAsync(user, "SLACK_SIM_SHORTCUT", null, new { shortcut = callback, asUserId = request.AsUserId ?? user.PublicId, simulated = true }, ct);
        return new SlackPressData(answer.Status, deliveries);
    }

    public async Task<SlackViewResult> SubmitAsync(UserRecord user, IReadOnlySet<string> permissions, SlackViewRequest request, CancellationToken ct)
    {
        RequireSimulation();
        RequireViewer(permissions);
        var member = (await MemberAsync(user, permissions, request.AsUserId, required: true, ct))!;
        var (modal, _) = await sim.ViewsAsync(member, ct);
        if (modal is null) throw ApiException.NotFound();
        var (callback, state) = Filled(modal.ViewJson, request.Values ?? new Dictionary<string, string>());
        var payload = JsonSerializer.Serialize(new
        {
            type = "view_submission", team = new { id = DapperSlackSimStore.WorkspaceRef }, user = new { id = member },
            view = new { id = modal.ViewRef, hash = modal.ViewRef, callback_id = callback, state = new { values = state } },
        });
        var (answer, _) = await DeliverAsync("payload=" + Uri.EscapeDataString(payload), receiver.InteractionAsync, ct);
        await AuditAsync(user, "SLACK_SIM_VIEW", null, new { form = callback, asUserId = request.AsUserId ?? user.PublicId, simulated = true }, ct);
        var errors = new Dictionary<string, string>();
        if (answer.Status != 200) return new SlackViewResult(answer.Status, errors);
        if (answer.Body is not { } body)
        {
            // An empty answer closes the form.
            await sim.CloseModalAsync(member, ct);
            return new SlackViewResult(200, errors);
        }
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.GetProperty("response_action").GetString() == "errors")
            foreach (var e in doc.RootElement.GetProperty("errors").EnumerateObject()) errors[e.Name] = e.Value.GetString() ?? "";
        else await sim.SetModalAsync(modal.ViewRef, doc.RootElement.GetProperty("view").GetRawText(), clock.UtcNow, ct);
        return new SlackViewResult(200, errors);
    }

    public async Task<SlackViewResult> CloseViewAsync(UserRecord user, IReadOnlySet<string> permissions, Guid? asUserId, CancellationToken ct)
    {
        RequireSimulation();
        RequireViewer(permissions);
        await sim.CloseModalAsync((await MemberAsync(user, permissions, asUserId, required: true, ct))!, ct);
        return new SlackViewResult(200, new Dictionary<string, string>());
    }

    public async Task<SlackPressData> OpenHomeAsync(UserRecord user, IReadOnlySet<string> permissions, SlackHomeRequest request, CancellationToken ct)
    {
        RequireSimulation();
        RequireViewer(permissions);
        var member = (await MemberAsync(user, permissions, request.AsUserId, required: true, ct))!;
        var body = JsonSerializer.Serialize(new
        {
            type = "event_callback", team_id = DapperSlackSimStore.WorkspaceRef, event_id = "Ev" + Guid.NewGuid().ToString("N"),
            @event = new { type = "app_home_opened", user = member, tab = "home" },
        });
        var (answer, deliveries) = await DeliverAsync(body, receiver.EventAsync, ct);
        return new SlackPressData(answer.Status, deliveries);
    }

    public async Task<SlackHealthData> AddTurnChannelAsync(UserRecord user, SlackTurnChannelRequest request, CancellationToken ct)
    {
        RequireSimulation();
        if (request.PropertyId is not { } property) throw ApiException.Invalid("Choose a property.");
        if (request.ExpiresOn is not { } ends || ends <= clock.Today || ends > clock.Today.AddDays(MaxTurnDays))
            throw ApiException.Invalid($"Choose an end date within {MaxTurnDays} days.");
        var code = await interactive.PropertyCodeAsync(property, ct) ?? throw ApiException.NotFound();
        var name = string.Create(CultureInfo.InvariantCulture, $"turn-{code.ToLowerInvariant()}-{ends.Year}");
        const string taken = "That channel already exists.";
        if (await interactive.ChannelNameTakenAsync(name, ct)) throw ApiException.Conflict(taken);
        var channel = await api.CreateChannelAsync(name, ct) ?? throw ApiException.Conflict(taken);
        // It ends at the end of the chosen day.
        await interactive.AddTurnBindingAsync(channel, name, property, user.Id, ends.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), clock.UtcNow, ct);
        await AuditAsync(user, "SLACK_TURN_CHANNEL", property, new { name, ends }, ct);
        return await HealthAsync(ct);
    }

    /// <summary>The member acting: yourself, or anyone with COMMS.SIMULATE (SIM-06).</summary>
    private async Task<string?> MemberAsync(UserRecord user, IReadOnlySet<string> permissions, Guid? asUserId, bool required, CancellationToken ct)
    {
        var asUser = asUserId ?? user.PublicId;
        if (asUser != user.PublicId && !permissions.Contains(PermissionCodes.CommsSimulate)) throw ApiException.Forbidden();
        var member = await sim.MemberAsync(asUser, ct);
        return member is null && required ? throw ApiException.Conflict("That person is not a member of the simulated workspace.") : member;
    }

    private async Task<(string Member, string Text, string Channel)> TypedAsync(UserRecord user, IReadOnlySet<string> permissions, SlackMessageRequest request, CancellationToken ct)
    {
        RequireSimulation();
        var all = RequireViewer(permissions);
        var text = request.Text?.Trim() ?? "";
        if (text.Length is 0 or > MaxTyped) throw ApiException.Invalid($"Type 1 to {MaxTyped} characters.");
        if (request.Channel is not { } channel || !(await admin.VisibleChannelsAsync(user.Id, all, clock.UtcNow, ct)).Contains(channel)) throw ApiException.NotFound();
        return ((await MemberAsync(user, permissions, request.AsUserId, required: true, ct))!, text, channel);
    }

    /// <summary>Signs a call as Slack would and knocks on the receiver, with any inbound fault that is set (SIM-05).</summary>
    private async Task<(SlackAnswer Answer, int Deliveries)> DeliverAsync(string body, Func<string, string?, string?, CancellationToken, Task<SlackAnswer>> receive, CancellationToken ct)
    {
        var fault = await sim.TakeInboundFaultAsync(ct);
        var sent = (SlackSecurity.Seconds(clock.UtcNow) - (fault == "OLD_TIMESTAMP" ? 2 * SlackSecurity.WindowSeconds : 0)).ToString(CultureInfo.InvariantCulture);
        var signature = SlackSecurity.Sign(fault == "BAD_SIGNATURE" ? "not-the-secret" : options.SigningSecret, sent, body);
        var deliveries = fault == "DUPLICATE_DELIVERY" ? 2 : 1;
        var first = await receive(body, sent, signature, ct);
        // The first answer is the one Slack keeps.
        for (var i = 1; i < deliveries; i++) await receive(body, sent, signature, ct);
        return (first, deliveries);
    }

    /// <summary>The stored modal's callback and its values in Slack's state shape.</summary>
    private static (string Callback, Dictionary<string, object> State) Filled(string viewJson, IReadOnlyDictionary<string, string> values)
    {
        using var doc = JsonDocument.Parse(viewJson);
        var state = new Dictionary<string, object>();
        foreach (var block in doc.RootElement.GetProperty("blocks").EnumerateArray())
        {
            if (!block.TryGetProperty("block_id", out var id) || !values.TryGetValue(id.GetString()!, out var value) || value.Length == 0) continue;
            object entry = block.GetProperty("element").GetProperty("type").GetString() switch
            {
                "static_select" => new { selected_option = new { value } },
                "datepicker" => new { selected_date = value },
                _ => new { value },
            };
            state[id.GetString()!] = new Dictionary<string, object> { ["v"] = entry };
        }
        return (doc.RootElement.TryGetProperty("callback_id", out var callback) ? callback.GetString()! : "", state);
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
        return await WorkspaceAsync(user, permissions, null, null, ct);
    }

    public async Task<SlackWorkspaceData> ClearFaultsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        RequireSimulation();
        await sim.ClearFaultsAsync(null, ct);
        await AuditAsync(user, "SLACK_SIM_FAULT", null, new { cleared = true }, ct);
        return await WorkspaceAsync(user, permissions, null, null, ct);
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
