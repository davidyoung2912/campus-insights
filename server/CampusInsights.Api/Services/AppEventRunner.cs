using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;

namespace CampusInsights.Api.Services;

/// <summary>
/// Looks over the other apps' records and tells the duty holder through the hub (collaboration SL3), so no writer needs to know. It runs whether or not Slack is on.
/// <c>Jobs:AppEventsEnabled</c> = false switches it off (the tests do).
/// </summary>
public sealed class AppEventRunner(IServiceScopeFactory scopes, DemoResetGate gate, ILogger<AppEventRunner> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failures = 0;
        var poll = TimeSpan.FromSeconds(AppEvents.SweepSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(StageBackoff.Delay(poll, failures), stoppingToken); }
            catch (OperationCanceledException) { break; }
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                using var tick = await gate.EnterAsync(stoppingToken);
                var store = scope.ServiceProvider.GetRequiredService<IAppEventStore>();
                var clock = scope.ServiceProvider.GetRequiredService<IClock>();
                var found = await store.ScanAsync(clock.UtcNow, clock.Today, stoppingToken);
                var made = await store.PublishAsync(found, clock.UtcNow, clock.Today, stoppingToken);
                if (made > 0) log.LogInformation("Told {Count} app events", made);
                var incidents = await scope.ServiceProvider.GetRequiredService<IIncidentStore>().SweepAsync(clock.UtcNow, stoppingToken);
                if (incidents > 0) log.LogInformation("Told {Count} incident events", incidents);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e)
            {
                failures++;
                log.LogError(e, "App event sweep failed ({Failures} in a row)", failures);
            }
        }
    }
}
