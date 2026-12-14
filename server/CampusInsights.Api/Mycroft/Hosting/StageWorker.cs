using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Mycroft.Hosting;

/// <summary>Back-off for a stage that keeps failing: the poll interval doubles per consecutive failure up to a ceiling, and a success returns it at once.</summary>
public static class StageBackoff
{
    public static readonly TimeSpan Ceiling = TimeSpan.FromSeconds(60);
    public static TimeSpan Delay(TimeSpan poll, int consecutiveFailures)
    {
        if (consecutiveFailures <= 0) return poll;
        var factor = Math.Pow(2, Math.Min(consecutiveFailures, 10));
        var ms = Math.Min(poll.TotalMilliseconds * factor, Ceiling.TotalMilliseconds);
        return TimeSpan.FromMilliseconds(Math.Max(ms, poll.TotalMilliseconds));
    }
}

/// <summary>
/// The base of every Mycroft stage (plan 5.1): wait for the master switch and any demonstration reset, run one tick in its own scope, record a heartbeat that says whether it worked,
/// and back off when it did not. A stage that fails never stops the host; the heartbeat's last error says why.
/// </summary>
public abstract class StageWorker(string stage, IServiceScopeFactory scopes, IOptions<MycroftOptions> options, ILogger log) : BackgroundService
{
    protected IOptions<MycroftOptions> Options { get; } = options;
    protected ILogger Log { get; } = log;

    private readonly DateTime _started = DateTime.UtcNow;
    protected readonly string HostCode = $"{Environment.MachineName}:{Environment.ProcessId}";
    public string StageCode => stage;
    protected string WorkerCode => $"{stage}@{Environment.MachineName}";

    protected abstract TimeSpan PollInterval { get; }
    protected abstract Task TickAsync(IServiceProvider services, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Options.Value.Enabled) { Log.LogInformation("Mycroft stage {Stage} not started: Mycroft is switched off.", stage); return; }
        try { await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken); } catch (OperationCanceledException) { return; }
        var failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            string? error = null;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                using var tick = await scope.ServiceProvider.GetRequiredService<IDemoResetGate>().EnterAsync(stoppingToken);
                // A paused stage (M8, an administrator's switch) skips its work but still reports in, so the overview shows it alive and the Configuration page shows it paused.
                var paused = scope.ServiceProvider.GetService<IRuntimeSettings>() is { } live && await live.StagePausedAsync(stage, stoppingToken);
                if (!paused) await TickAsync(scope.ServiceProvider, stoppingToken);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e)
            {
                failures++;
                error = e.GetType().Name + ": " + e.Message;
                Log.LogError(e, "Mycroft stage {Stage} failed ({Failures} in a row)", stage, failures);
            }
            await BeatAsync(error, stoppingToken);
            try { await Task.Delay(StageBackoff.Delay(PollInterval, failures), stoppingToken); } catch (OperationCanceledException) { break; }
        }
    }

    private async Task BeatAsync(string? error, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            using var tick = await scope.ServiceProvider.GetRequiredService<IDemoResetGate>().EnterAsync(ct);
            var clock = scope.ServiceProvider.GetRequiredService<IClock>();
            await scope.ServiceProvider.GetRequiredService<IMycroftHostStore>().HeartbeatAsync(WorkerCode, stage, HostCode, BuildCode, _started, clock.UtcNow, error is null, error, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException) { Log.LogWarning(e, "Mycroft heartbeat for {Stage} could not be written", stage); }
    }

    private static string BuildCode => typeof(StageWorker).Assembly.GetName().Version?.ToString() ?? "dev";
}
