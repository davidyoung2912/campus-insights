using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.AspNetCore.SignalR;

namespace CampusInsights.Api.Live;

/// <summary>Turns change-feed rows into hints: to the person the row is for only, one per record and kind.</summary>
public static class LiveHintPusher
{
    public static async Task PushAsync(IHubContext<LiveHub> hub, IReadOnlyList<CommChange> rows, CancellationToken ct)
    {
        foreach (var (userId, hint) in rows.Select(r => (r.UserId, new LiveHint(r.Kind, r.SubjectId))).Distinct())
            await hub.Clients.User(userId.ToString()).SendAsync(LiveFeed.Changed, hint, ct);
    }
}

/// <summary>
/// Reads `comm.ChangeFeed` past the last row it pushed, and closes connections whose token has ended. It starts from the newest row, so a restart replays nothing:
/// a client gets whatever it missed from its cursor. Switched off with <c>Jobs:LiveHintsEnabled</c> = false (the tests do).
/// </summary>
public sealed class LiveHintWorker(IServiceScopeFactory scopes, IHubContext<LiveHub> hub, ILiveConnections connections, DemoResetGate gate, ILogger<LiveHintWorker> log)
    : BackgroundService
{
    private long? last;
    private int generation;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failures = 0;
        var poll = TimeSpan.FromMilliseconds(LiveFeed.PollMs);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(StageBackoff.Delay(poll, failures), stoppingToken); }
            catch (OperationCanceledException) { break; }
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                using var tick = await gate.EnterAsync(stoppingToken);
                await TickAsync(scope.ServiceProvider, stoppingToken);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e)
            {
                failures++;
                log.LogError(e, "Live hints failed ({Failures} in a row)", failures);
            }
        }
    }

    private async Task TickAsync(IServiceProvider services, CancellationToken ct)
    {
        connections.AbortExpired(services.GetRequiredService<IClock>().UtcNow);
        var store = services.GetRequiredService<ICommChangeStore>();
        if (gate.Generation != generation) { generation = gate.Generation; last = null; }
        last ??= await store.HeadAsync(ct);
        while (!ct.IsCancellationRequested)
        {
            var rows = await store.AfterAsync(last.Value, LiveFeed.BatchSize, ct);
            if (rows.Count == 0) break;
            await LiveHintPusher.PushAsync(hub, rows, ct);
            last = rows[^1].Key;
            if (rows.Count < LiveFeed.BatchSize) break;
        }
    }
}
