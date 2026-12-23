using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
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
                // The same timer escalates actions that are badly overdue.
                var clock = scope.ServiceProvider.GetRequiredService<IClock>();
                var escalated = await scope.ServiceProvider.GetRequiredService<ICollaborationStore>().EscalateOverdueAsync(clock.UtcNow,
                    clock.Today.AddDays(-CollaborationRules.AutoEscalateDays), CollaborationRules.EscalationRoles, CollaborationRules.AutoEscalateReason, stoppingToken);
                if (escalated > 0) log.LogInformation("Escalated {Count} overdue actions", escalated);
                // Passes on exceptions whose owner has not answered in time (RSP-05).
                var missed = await scope.ServiceProvider.GetRequiredService<IResponsibilityStore>().SweepMissedAsync(clock.UtcNow, stoppingToken);
                if (missed > 0) log.LogInformation("{Count} exceptions are past their response time", missed);
                // And tells people what changed in the things they follow.
                var told = await scope.ServiceProvider.GetRequiredService<ITeamworkService>().RunFollowsAsync(stoppingToken);
                if (told > 0) log.LogInformation("Sent {Count} follow notices", told);
                // And closes the loop on recommended actions: re-measures the watches whose window has passed (Phase 27 C6).
                var verdicts = await scope.ServiceProvider.GetRequiredService<IOutcomeService>().RunDueAsync(stoppingToken);
                if (verdicts > 0) log.LogInformation("Recorded {Count} outcome verdicts", verdicts);
                // And tells other teams what may affect them (EWS-04).
                await scope.ServiceProvider.GetRequiredService<IAutomationService>().RunAsync(stoppingToken);
                var knockOns = await scope.ServiceProvider.GetRequiredService<IEarlyWarningService>().RunKnockOnAsync(stoppingToken);
                if (knockOns > 0) log.LogInformation("Raised {Count} knock-on alerts", knockOns);
                // And moves operating cycles on from the records, telling owners what opened or is late (CYC-02, 03).
                var cycleSteps = await scope.ServiceProvider.GetRequiredService<ICycleService>().SweepAsync(stoppingToken);
                if (cycleSteps > 0) log.LogInformation("Moved {Count} cycle steps", cycleSteps);
                // And says when a decision is past its date or due for review (DEC-01, 06).
                var decisions = await scope.ServiceProvider.GetRequiredService<IDecisionAskService>().SweepAsync(stoppingToken);
                if (decisions > 0) log.LogInformation("{Count} decision requests are late or due for review", decisions);
                // The day before a meeting, its people are told (MTG-03).
                await scope.ServiceProvider.GetRequiredService<IMeetingService>().SweepAsync(stoppingToken);
                // And asks the owner of a saved answer to look at it again (KNW-01).
                await scope.ServiceProvider.GetRequiredService<IKnowledgeService>().SweepAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Scheduled exception rule run failed"); }
        }
    }
}
