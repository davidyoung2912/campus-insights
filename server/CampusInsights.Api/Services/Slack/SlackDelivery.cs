using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;

namespace CampusInsights.Api.Services.Slack;

/// <summary>One pass over the outbox: try what is due and record what happened.</summary>
public static class SlackDelivery
{
    /// <summary>Untuned.</summary>
    public const int BatchSize = 10;
    public const int PollMs = 2000;

    public static async Task<int> RunAsync(ISlackOutboxStore store, ISlackApi api, IClock clock, CancellationToken ct)
    {
        var due = await store.DueAsync(clock.UtcNow, BatchSize, ct);
        var tried = 0;
        foreach (var row in due)
        {
            if (row.ChannelRef.Length == 0 && row.DirectUserRef is { } member) row.ChannelRef = await api.OpenDirectAsync(member, ct) ?? "";
            var reply = row.MethodCode == "UPDATE" && row.TargetTs is { } target
                ? await api.UpdateMessageAsync(row.ToPost(), target, ct)
                : await api.PostMessageAsync(row.ToPost(), ct);
            var now = clock.UtcNow;
            var next = SlackRules.Next(reply, row.AttemptCount, now);
            await store.RecordAsync(row, next, reply.Ts, now, ct);
            tried++;
            // A revoked token holds everything else.
            if (next.Revoked) break;
        }
        return tried;
    }
}

/// <summary>Archives temporary channels whose time is up (strategy 10.2).</summary>
public static class SlackExpiry
{
    public static async Task<int> RunAsync(ISlackInteractiveStore store, ISlackApi api, DateTime nowUtc, CancellationToken ct)
    {
        var due = await store.ExpiredAsync(nowUtc, ct);
        foreach (var (key, channelRef) in due)
        {
            await api.ArchiveChannelAsync(channelRef, ct);
            await store.OffAsync(key, nowUtc, ct);
        }
        return due.Count;
    }
}

/// <summary>Runs the presses that came in, tells cards what changed, and sends what is in the outbox (plan section 6.1). Runs only in simulated mode, and <c>Jobs:SlackDeliveryEnabled</c> = false switches it off (the tests do).</summary>
public sealed class SlackDeliveryWorker(IServiceScopeFactory scopes, DemoResetGate gate, ILogger<SlackDeliveryWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failures = 0;
        var poll = TimeSpan.FromMilliseconds(SlackDelivery.PollMs);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(StageBackoff.Delay(poll, failures), stoppingToken); }
            catch (OperationCanceledException) { break; }
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                using var tick = await gate.EnterAsync(stoppingToken);
                var services = scope.ServiceProvider;
                // Presses first, so that what they change is told in the same pass.
                await SlackInbound.RunAsync(services.GetRequiredService<ISlackInboundStore>(), services.GetRequiredService<ISlackActionHandler>(), services.GetRequiredService<ISlackApi>(), services.GetRequiredService<IClock>(), log, services.GetRequiredService<ISlackInteractive>(), stoppingToken);
                if (services.GetRequiredService<SlackOptions>().Simulated)
                    await services.GetRequiredService<ISlackFollowStore>().FollowAsync(services.GetRequiredService<SlackOptions>(), services.GetRequiredService<IClock>().UtcNow, stoppingToken);
                if (services.GetRequiredService<SlackOptions>().Simulated && services.GetRequiredService<IClock>().UtcNow.Hour >= SlackRules.DigestHourUtc)
                    await services.GetRequiredService<ISlackDigestStore>().QueueAsync(services.GetRequiredService<SlackOptions>(), services.GetRequiredService<IClock>().UtcNow, stoppingToken);
                if (services.GetRequiredService<SlackOptions>().Simulated)
                    await services.GetRequiredService<ISlackIncidentStore>().SyncAsync(services.GetRequiredService<ISlackApi>(), services.GetRequiredService<SlackOptions>(), services.GetRequiredService<IClock>().UtcNow, stoppingToken);
                if (services.GetRequiredService<SlackOptions>().Simulated)
                    await SlackExpiry.RunAsync(services.GetRequiredService<ISlackInteractiveStore>(), services.GetRequiredService<ISlackApi>(), services.GetRequiredService<IClock>().UtcNow, stoppingToken);
                await SlackDelivery.RunAsync(services.GetRequiredService<ISlackOutboxStore>(), services.GetRequiredService<ISlackApi>(), services.GetRequiredService<IClock>(), stoppingToken);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e)
            {
                failures++;
                log.LogError(e, "Slack delivery failed ({Failures} in a row)", failures);
            }
        }
    }
}
