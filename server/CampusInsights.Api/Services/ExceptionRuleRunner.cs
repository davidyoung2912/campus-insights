namespace CampusInsights.Api.Services;

/// <summary>
/// Runs the exception rules on a timer inside the API process (Phase 26 H6). The unique index on rule, property and month makes repeats, and a second instance, harmless.
/// Switched off with <c>Jobs:ExceptionRulesEnabled</c> = false (the tests do).
/// </summary>
public sealed class ExceptionRuleRunner(IServiceScopeFactory scopes, ILogger<ExceptionRuleRunner> log) : BackgroundService
{
    /// <summary>Untuned starting values: a short wait after start-up, then how often the rules run.</summary>
    public static readonly TimeSpan StartDelay = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var wait = StartDelay;
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(wait, stoppingToken); }
            catch (OperationCanceledException) { break; }
            wait = Interval;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IExceptionRuleService>().RunScheduledAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Scheduled exception rule run failed"); }
        }
    }
}
