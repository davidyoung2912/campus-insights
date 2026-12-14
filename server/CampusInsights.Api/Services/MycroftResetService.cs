using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services;

public interface IMycroftResetService
{
    Task<MycroftResetResult> ResetAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct);
}

/// <summary>
/// Reset Mycroft state (M7): undo the Simulator runs that are still applied (the Simulator's own recovery puts each fact back from what it recorded), stop the workers at the gate, clear what Mycroft
/// captured, found and told people, then ask every rule for a fresh baseline so the next scan tells nobody about what already exists. The demonstration data, the registries, the rules and the capture
/// checkpoints are untouched, and no sign-in is lost. Needs the Simulator to be on and the typed phrase.
/// </summary>
public sealed class MycroftResetService(IOptions<MycroftOptions> options, IDemoResetService reset, DemoResetGate gate, ISimulatorService simulator, IDemoResetStore store, IRebaselineService rebaseline,
    IMycroftAdminStore adminStore, IClock clock, IAuditLog audit) : IMycroftResetService
{
    public async Task<MycroftResetResult> ResetAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct)
    {
        if (!options.Value.Simulator.Enabled) throw ApiException.Conflict("This is a demonstration control, and the Simulator is switched off on this server.");
        if (!string.Equals(confirm?.Trim(), DemoResetRules.MycroftPhrase, StringComparison.Ordinal))
            throw ApiException.Invalid("The confirmation is not right.", new Dictionary<string, string[]> { ["confirm"] = [$"Type {DemoResetRules.MycroftPhrase} to confirm."] });

        using var exclusive = reset.BeginExclusive();
        var recovered = 0;
        var notRecovered = 0;
        foreach (var run in (await simulator.OverviewAsync(ct)).Runs.Where(r => r.CanRecover))
        {
            try { await simulator.RecoverAsync(user, run.Id, correlationId, ct); recovered++; }
            catch (ApiException) { notRecovered++; }
        }

        MycroftStateCleared cleared;
        if (!await gate.BeginAsync(maintenance: false, TimeSpan.FromSeconds(DemoResetRules.DrainSeconds), ct)) throw ApiException.Conflict("A demonstration reset is already running.");
        try { cleared = await store.ClearMycroftStateAsync(ct); }
        finally { gate.End(); }

        var queued = await rebaseline.RebaselineAsync(user, RebaselineService.Confirmation, correlationId, ct);
        var detail = $"{recovered} run(s) recovered, {cleared.Findings} finding(s) and {cleared.Events} event(s) cleared";
        await adminStore.AuditAsync(user.PublicId, "MYCROFT_STATE_RESET", "MYCROFT", null, detail, clock.UtcNow, correlationId, ct);
        await audit.WriteAsync(user.ExternalSubject, "MYCROFT_STATE_RESET", "MYCROFT", null, AuditOutcome.Success, new { recovered, notRecovered, cleared.Findings, cleared.Events }, ct);
        return new MycroftResetResult(recovered, notRecovered, cleared.Findings, cleared.Events, queued.RulesQueued);
    }
}
