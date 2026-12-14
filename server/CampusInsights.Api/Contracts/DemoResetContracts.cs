namespace CampusInsights.Api.Contracts;

/// <summary>The typed phrase that confirms a reset (RESET DEMONSTRATION, or RESET MYCROFT for the Mycroft-only reset).</summary>
public sealed record DemoResetRequest(string? Confirm);

/// <summary>
/// Where a demonstration reset stands. Anonymous, so it holds state and counts only: State is IDLE, RUNNING, DONE or FAILED; CurrentStep names a script file while one runs (and the failed one after a failure);
/// Maintenance says the API is answering 503 to everything else. Enabled says whether this server allows a reset at all.
/// </summary>
public sealed record DemoResetStatusData(string State, bool Enabled, bool Maintenance, int StepsDone, int StepsTotal, string? CurrentStep, DateTime? StartedAtUtc, DateTime? CompletedAtUtc, string? FailureText);

/// <summary>What the Mycroft-only reset did: simulator runs undone, runs that could not be, findings and captured events cleared, rules queued for a fresh baseline.</summary>
public sealed record MycroftResetResult(int RunsRecovered, int RunsNotRecovered, int FindingsCleared, int EventsCleared, int RulesQueued);
