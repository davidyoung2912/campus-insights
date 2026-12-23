using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services;

public interface IMycroftSettingsReader
{
    Task<MycroftConfiguration> ListAsync(bool canEdit, CancellationToken ct);
}

public interface IMycroftConfigService : IMycroftSettingsReader
{
    Task<MycroftConfiguration> SetAsync(UserRecord user, string code, string? value, Guid correlationId, CancellationToken ct);
    /// <summary>Removes the administrator's change, so the setting returns to the configuration.</summary>
    Task<MycroftConfiguration> ClearAsync(UserRecord user, string code, Guid correlationId, CancellationToken ct);
}

/// <summary>
/// Effective settings with their source, the editable subset and the kill switches (M8). A change is stored in <c>mycroft.Setting</c>, audited in <c>mycroft.AdminAudit</c> and the general audit log,
/// and takes effect within seconds without a deployment. The rest is shown read-only with its source, because changing it needs a restart.
/// </summary>
public sealed class MycroftConfigService(IRuntimeSettingStore store, IRuntimeSettings settings, IOptions<WinstonOptions> winston, IOptions<MycroftOptions> mycroft, IConfiguration configuration,
    IMycroftAdminStore adminStore, IAuditLog audit, IClock clock) : IMycroftConfigService
{
    private static IReadOnlySet<string> KnownKinds => WinstonProposalCatalogue.All.Select(k => k.Code).ToHashSet(StringComparer.Ordinal);

    private string? FileValue(SettingDefinition def) => def.Code switch
    {
        RuntimeSettingRules.WinstonEnabled => configuration.GetSection("Winston:Enabled").Exists() ? winston.Value.Enabled.ToString().ToLowerInvariant() : null,
        RuntimeSettingRules.WinstonDisabledKinds => configuration.GetSection("Winston:DisabledKinds").Exists() ? string.Join(',', winston.Value.DisabledKinds.Order(StringComparer.Ordinal)) : null,
        _ => bool.TryParse(configuration[def.ConfigKey], out var b) ? b.ToString().ToLowerInvariant() : null,
    };

    private MycroftSettingItem ReadOnly(string code, string title, string description, string value, string configKey) =>
        new(code, title, description, SettingGroups.MycroftFile, SettingTypes.Text, false, false, value, configuration.GetSection(configKey).Exists() ? SettingSources.Configuration : SettingSources.Default, null, value, null);

    public async Task<MycroftConfiguration> ListAsync(bool canEdit, CancellationToken ct)
    {
        var rows = (await store.ListAsync(ct)).ToDictionary(r => r.SettingCode, StringComparer.Ordinal);
        var items = new List<MycroftSettingItem>();
        foreach (var def in RuntimeSettingRules.Editable)
        {
            rows.TryGetValue(def.Code, out var row);
            var file = FileValue(def);
            var (value, source) = RuntimeSettingRules.Effective(def, row?.ValueText, file);
            items.Add(new MycroftSettingItem(def.Code, def.Title, def.Description, def.GroupCode, def.TypeCode, true, def.KillSwitch, value, source, file, def.DefaultText,
                row is null ? null : DateTime.SpecifyKind(row.UpdatedAtUtc, DateTimeKind.Utc)));
        }
        var m = mycroft.Value;
        items.AddRange(
        [
            ReadOnly("mycroft.enabled", "Mycroft is on", "The master switch for every Mycroft stage. Off at start-up means no stage runs.", m.Enabled.ToString().ToLowerInvariant(), "Mycroft:Enabled"),
            ReadOnly("mycroft.capture.provider", "Capture provider", "Simulated is the demonstration's change capture; Cdc is SQL Server change data capture, not yet run against a live instance.", m.Capture.Provider, "Mycroft:Capture:Provider"),
            ReadOnly("mycroft.capture.pollMs", "Capture poll (ms)", "How often capture looks for new changes.", m.Capture.PollMs.ToString(), "Mycroft:Capture:PollMs"),
            ReadOnly("mycroft.capture.batchSize", "Capture batch size", "Most change rows read from one source in one read.", m.Capture.BatchSize.ToString(), "Mycroft:Capture:BatchSize"),
            ReadOnly("mycroft.capture.maxReads", "Reads per cycle", "Most reads for one source in one cycle, so a backlog does not starve the others.", m.Capture.MaxReadsPerCycle.ToString(), "Mycroft:Capture:MaxReadsPerCycle"),
            ReadOnly("mycroft.capture.agentTickMs", "Simulated agent tick (ms)", "How often the simulated capture agent advances its watermark.", m.Capture.AgentTickMs.ToString(), "Mycroft:Capture:AgentTickMs"),
            ReadOnly("mycroft.capture.leaseSeconds", "Lease length (s)", "How long a worker holds a source before another instance may take it.", m.Capture.LeaseSeconds.ToString(), "Mycroft:Capture:LeaseSeconds"),
            ReadOnly("mycroft.rules.plannerPollMs", "Planner poll (ms)", "How often the planner looks for accepted events.", m.Rules.PlannerPollMs.ToString(), "Mycroft:Rules:PlannerPollMs"),
            ReadOnly("mycroft.rules.evaluatorPollMs", "Evaluator poll (ms)", "How often the evaluator looks for queued checks.", m.Rules.EvaluatorPollMs.ToString(), "Mycroft:Rules:EvaluatorPollMs"),
            ReadOnly("mycroft.live.pollMs", "Live hint poll (ms)", "How often new change-feed rows are pushed to connected browsers.", m.Live.PollMs.ToString(), "Mycroft:Live:PollMs"),
            ReadOnly("mycroft.simulator.enabled", "Simulator is on", "The Simulator changes demonstration facts through four fixed procedures; keep it off outside the demonstration database.", m.Simulator.Enabled.ToString().ToLowerInvariant(), "Mycroft:Simulator:Enabled"),
            ReadOnly("demo.resetEnabled", "In-app reset is on", "Allows the demonstration reset buttons. Refused unless the database is the demonstration database.", (configuration["Demo:ResetEnabled"] ?? "false").ToLowerInvariant(), "Demo:ResetEnabled"),
        ]);
        var kinds = WinstonProposalCatalogue.All.Select(k => new MycroftProposalKind(k.Code, k.Title)).OrderBy(k => k.Title, StringComparer.Ordinal).ToList();
        return new MycroftConfiguration(items, kinds, canEdit);
    }

    private static ApiException Field(string message) => ApiException.Invalid("value is not valid.", new Dictionary<string, string[]> { ["value"] = [message] });

    public async Task<MycroftConfiguration> SetAsync(UserRecord user, string code, string? value, Guid correlationId, CancellationToken ct)
    {
        var def = RuntimeSettingRules.Find(code) ?? throw ApiException.NotFound("That setting was not found.");
        var check = RuntimeSettingRules.Check(def, value, KnownKinds);
        if (!check.Ok) throw Field(check.Problem ?? "Not valid.");
        var before = (await store.ListAsync(ct)).FirstOrDefault(r => r.SettingCode == def.Code)?.ValueText ?? FileValue(def) ?? def.DefaultText;
        await store.UpsertAsync(def.Code, check.Value, def.TypeCode, def.Title, user.PublicId, clock.UtcNow, ct);
        settings.Invalidate();
        await RecordAsync(user, "SETTING_CHANGED", def.Code, $"{def.Code}: '{before}' to '{check.Value}'", correlationId, ct);
        return await ListAsync(true, ct);
    }

    public async Task<MycroftConfiguration> ClearAsync(UserRecord user, string code, Guid correlationId, CancellationToken ct)
    {
        var def = RuntimeSettingRules.Find(code) ?? throw ApiException.NotFound("That setting was not found.");
        if (await store.RemoveAsync(def.Code, ct))
        {
            settings.Invalidate();
            await RecordAsync(user, "SETTING_CLEARED", def.Code, $"{def.Code}: back to the configuration", correlationId, ct);
        }
        return await ListAsync(true, ct);
    }

    private async Task RecordAsync(UserRecord user, string action, string code, string detail, Guid correlationId, CancellationToken ct)
    {
        await adminStore.AuditAsync(user.PublicId, action, "SETTING", code, detail.Length > 480 ? detail[..480] : detail, clock.UtcNow, correlationId, ct);
        await audit.WriteAsync(user.ExternalSubject, action, "MYCROFT_SETTING", null, AuditOutcome.Success, new { code }, ct);
    }
}
