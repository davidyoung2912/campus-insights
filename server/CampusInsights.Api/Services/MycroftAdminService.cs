using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Capture;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services;

public interface IMycroftHealthReader
{
    Task<MycroftOverview> OverviewAsync(CancellationToken ct);
}

public interface IMycroftAdminService : IMycroftHealthReader
{
    Task<MycroftSourceList> SourcesAsync(CancellationToken ct);
    Task<MycroftEventList> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct);
    Task<MycroftQuarantineList> QuarantineAsync(int limit, CancellationToken ct);
    Task<MycroftCaptureControlResult> SetCapturePausedAsync(UserRecord user, bool paused, Guid correlationId, CancellationToken ct);
}

/// <summary>What the data administrator sees of Mycroft's capture and inbox (M2). Reads only, plus pausing and resuming the simulated capture agent, which is audited.</summary>
public sealed class MycroftAdminService(IMycroftAdminStore store, IMycroftHostStore host, IChangeCaptureProvider provider, IOptions<MycroftOptions> options, IClock clock, IAuditLog audit,
    IServiceProvider services) : IMycroftAdminService
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 200;

    private ISimulatedCaptureControl? Control => services.GetService<ISimulatedCaptureControl>();

    public static int ClampLimit(int? limit) => limit is null or <= 0 ? DefaultLimit : Math.Min(limit.Value, MaxLimit);

    private async Task<MycroftCaptureState> CaptureStateAsync(CancellationToken ct)
    {
        var label = provider.ProviderCode == CaptureProviders.Simulated ? CaptureProviders.SimulatedBadge : CaptureProviders.CdcUnverified;
        try
        {
            var h = await provider.HealthAsync(ct);
            return new MycroftCaptureState(h.ProviderCode, label, h.Verified, h.AgentState, h.AgentLastTickUtc, h.PendingChanges, h.LagSeconds, Control is not null);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // The capture objects are not installed (db/mycroft-capture-sim.sql has not been run): say so instead of failing the page.
            return new MycroftCaptureState(provider.ProviderCode, label, false, "NOT_INSTALLED", null, 0, null, false);
        }
    }

    public async Task<MycroftOverview> OverviewAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var counts = await store.CountsAsync(now, ct);
        var workers = (await host.HeartbeatsAsync(ct)).Select(h => new MycroftWorkerState(h.WorkerCode, h.StageCode, h.LastTickAtUtc, (int)Math.Max(0, (now - h.LastTickAtUtc).TotalSeconds), h.TickCount,
            MycroftHealth.WorkerState(h.LastTickAtUtc, h.LastErrorAtUtc, now), h.LastErrorAtUtc, h.LastErrorText)).ToList();
        return new MycroftOverview(options.Value.Enabled, await CaptureStateAsync(ct), counts.SourcesTotal, counts.SourcesActive, counts.SourcesNeedingAttention, counts.EventsTotal,
            counts.EventsLastHour, counts.EventsAwaiting, counts.Quarantined, counts.Gaps, workers);
    }

    public async Task<MycroftSourceList> SourcesAsync(CancellationToken ct)
    {
        var rows = await store.SourcesAsync(ct);
        var columns = (await store.SourceColumnsAsync(ct)).ToLookup(c => c.SourceKey);
        return new MycroftSourceList(rows.Select(r => new MycroftSource(r.SourceCode, r.SchemaName + "." + r.TableName, r.CaptureInstance, r.EntityType, r.StateCode, r.Purpose, r.EventCount, r.LastEventAtUtc,
            r.LastLsn is { Length: Lsn.Length } b && r.CheckpointStatus is { } status && r.CommittedAtUtc is { } committed
                ? new MycroftCheckpoint(Lsn.FromBytes(b).ToString(), r.LastLsnTimeUtc, r.EventsCaptured ?? 0, status, committed, r.GapDetectedAtUtc) : null,
            columns[r.SourceKey].Select(c => new MycroftColumn(c.ColumnName, c.SensitivityCode, c.PurposeText, c.DependentRules)).ToList())).ToList());
    }

    public async Task<MycroftEventList> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct)
    {
        var rows = await store.EventsAsync(sourceCode, categoryCode, limit, ct);
        return new MycroftEventList(rows.Select(r => new MycroftEvent(r.Id, r.CategoryCode, r.TypeCode, r.SourceCode, r.OperationCode,
            string.IsNullOrEmpty(r.ChangedColumns) ? [] : r.ChangedColumns.Split(',', StringSplitOptions.RemoveEmptyEntries), r.EntityType, r.EntityCode, r.EntityId, r.PropertyCode,
            DateTime.SpecifyKind(r.OccurredAtUtc, DateTimeKind.Utc), DateTime.SpecifyKind(r.IngestedAtUtc, DateTimeKind.Utc), r.ProcessingStatus)).ToList(), limit);
    }

    public async Task<MycroftQuarantineList> QuarantineAsync(int limit, CancellationToken ct) =>
        new((await store.QuarantineAsync(limit, ct)).Select(r => new MycroftQuarantineItem(r.Id, r.SourceCode, r.CaptureInstance, r.StartLsn is { Length: Lsn.Length } b ? Lsn.FromBytes(b).ToString() : null,
            r.ReasonCode, r.ReasonText, DateTime.SpecifyKind(r.QuarantinedAtUtc, DateTimeKind.Utc), r.DispositionCode)).ToList());

    public async Task<MycroftCaptureControlResult> SetCapturePausedAsync(UserRecord user, bool paused, Guid correlationId, CancellationToken ct)
    {
        var control = Control ?? throw ApiException.Conflict("Pausing the capture agent is only possible with the simulated capture.");
        await control.SetAgentPausedAsync(paused, ct);
        var action = paused ? "CAPTURE_AGENT_PAUSED" : "CAPTURE_AGENT_RESUMED";
        await store.AuditAsync(user.PublicId, action, "CAPTURE_AGENT", provider.ProviderCode, null, clock.UtcNow, correlationId, ct);
        await audit.WriteAsync(user.ExternalSubject, action, "MYCROFT_CAPTURE", null, AuditOutcome.Success, new { provider = provider.ProviderCode }, ct);
        return new MycroftCaptureControlResult((await CaptureStateAsync(ct)).AgentState);
    }
}
