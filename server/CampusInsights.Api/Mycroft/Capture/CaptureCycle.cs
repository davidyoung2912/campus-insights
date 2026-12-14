using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Mycroft.Capture;

public sealed record CaptureCycleResult(int SourcesRead, int EventsAccepted, int Quarantined, int Gaps, int Skipped)
{
    public static readonly CaptureCycleResult None = new(0, 0, 0, 0, 0);
}

/// <summary>
/// One pass of the capture stage over every registered source (plan 5.1): check the instance still matches the registry, take the lease, plan from the checkpoint and the
/// provider's window, read in bounded batches, pair update rows, normalise, and commit events and checkpoint together. Everything it needs is behind an interface, so the
/// ordering, duplicate, restart, gap, drift and burst cases are tested with fakes.
/// </summary>
public sealed class CaptureCycle(IChangeCaptureProvider provider, IMycroftCaptureStore store, IMycroftHostStore host, IClock clock, IOptions<MycroftOptions> options, ILogger<CaptureCycle> log)
{
    private CaptureOptions Cfg => options.Value.Capture;

    public async Task<CaptureCycleResult> RunAsync(string holderCode, CancellationToken ct)
    {
        var sources = await store.ListSourcesAsync(provider.ProviderCode, ct);
        var instances = (await provider.ListInstancesAsync(ct)).ToDictionary(i => i.Instance, StringComparer.Ordinal);
        int read = 0, accepted = 0, quarantined = 0, gaps = 0, skipped = 0;
        foreach (var source in sources)
        {
            ct.ThrowIfCancellationRequested();
            if (source.StateCode is "PAUSED" or "RETIRED") { skipped++; continue; }

            instances.TryGetValue(source.CaptureInstance, out var instance);
            var problem = instance is null ? "The capture instance does not exist." : EventNormalizer.Drift(source, instance.Columns);
            if (problem is not null)
            {
                if (source.StateCode != "SCHEMA_DRIFT")
                {
                    await store.SetSourceStateAsync(source.SourceKey, "SCHEMA_DRIFT", ct);
                    await store.QuarantineAsync(new QuarantineItem(source.SourceKey, source.CaptureInstance, null, EventNormalizer.ReasonSchemaDrift, problem), clock.UtcNow, ct);
                    quarantined++;
                    log.LogWarning("Source {Source} quarantined: {Reason}", source.SourceCode, problem);
                }
                skipped++;
                continue;
            }
            if (source.StateCode == "SCHEMA_DRIFT") await store.SetSourceStateAsync(source.SourceKey, "ACTIVE", ct); // the instance agrees with the registry again

            if (!await host.TryLeaseAsync($"capture:{source.CaptureInstance}", holderCode, TimeSpan.FromSeconds(Cfg.LeaseSeconds), clock.UtcNow, ct)) { skipped++; continue; }

            var window = await provider.GetWindowAsync(source.CaptureInstance, ct);
            if (window is null) { skipped++; continue; }

            var checkpoint = await store.GetCheckpointAsync(source.SourceKey, ct);
            if (checkpoint is null)
            {
                // A source with no checkpoint starts from now: history before it was registered is not replayed.
                await store.CommitAsync(new CaptureCommit(source.SourceKey, window.MaxLsn, window.MaxLsnTimeUtc, [], [], clock.UtcNow), ct);
                continue;
            }

            var last = checkpoint.Last;
            var plan = CaptureRules.Plan(last, window);
            if (plan.Action == CaptureAction.Gap)
            {
                await store.MarkGapAsync(source, plan.From, plan.Reason ?? "Gap", clock.UtcNow, ct);
                gaps++;
                log.LogWarning("Capture gap on {Source}: {Reason}", source.SourceCode, plan.Reason);
                last = plan.From.Previous();
                plan = CaptureRules.Plan(last, window);
            }
            if (plan.Action != CaptureAction.Read) continue;

            read++;
            var start = plan.From;
            var batch = Math.Max(2, Cfg.BatchSize);
            for (var reads = 0; reads < Cfg.MaxReadsPerCycle && start <= window.MaxLsn; reads++)
            {
                var rows = await provider.ReadAsync(source.CaptureInstance, start, window.MaxLsn, batch, ct);
                if (rows.Count == 0) break;
                var limited = rows.Count >= batch;
                var pairing = ChangePairing.Pair(rows, limited);
                if (pairing.ConsumedThrough is null)
                {
                    if (limited && batch < Cfg.BatchSize * 8) { batch *= 2; continue; } // one statement changed more rows than a batch: read wider
                    await store.QuarantineAsync(new QuarantineItem(source.SourceKey, source.CaptureInstance, rows[0].StartLsn, EventNormalizer.ReasonMalformed, "A single change was larger than the largest read."), clock.UtcNow, ct);
                    quarantined++;
                    break;
                }

                var events = new List<NormalizedEvent>();
                var held = new List<QuarantineItem>();
                foreach (var change in pairing.Changes)
                {
                    var n = EventNormalizer.Normalize(source, change);
                    if (n.Event is not null) events.Add(n.Event); else held.Add(n.Quarantine!);
                }
                held.AddRange(pairing.Orphans.Select(o => EventNormalizer.FromOrphan(source, o)));

                // Rows to the end of the window were all read, so the checkpoint can move to its end; a limited read moves only as far as it fully accounted for.
                var through = limited ? pairing.ConsumedThrough.Value : window.MaxLsn;
                var consumedTime = rows.Where(r => r.StartLsn <= through).Select(r => (DateTime?)r.CapturedAtUtc).LastOrDefault();
                accepted += await store.CommitAsync(new CaptureCommit(source.SourceKey, through, consumedTime, events, held, clock.UtcNow), ct);
                quarantined += held.Count;
                if (!limited) break;
                start = through.Next();
            }
        }
        return new CaptureCycleResult(read, accepted, quarantined, gaps, skipped);
    }
}
