namespace CampusInsights.Api.Contracts;

// Phase 27 C6: outcome verification for an action drafted from a recommendation. Public ids and measure values only.

/// <summary>Start watching the measure behind an action. The baseline is read by the server, never sent.</summary>
public sealed record OutcomeWatchRequest(string? MetricCode, string? PlaybookCode);

/// <summary>"Was this useful": a reason code from a fixed list. Allowed once a verdict exists.</summary>
public sealed record OutcomeFeedbackRequest(string? ReasonCode);

/// <summary>
/// The watch on one action. <c>VerdictCode</c> is null until the observation date has passed and the measure was read. <c>BaselineValue</c> and <c>VerdictValue</c> are the gap to last year in percentage points.
/// The verdict describes the measure, not the action: it is kept apart from the action's own status.
/// </summary>
public sealed record ActionOutcome(Guid ActionId, string MetricCode, string? PlaybookCode, decimal BaselineValue, string BaselineUnit, DateOnly BaselineDate, int WindowDays, DateOnly ObserveOnDate,
    string? VerdictCode, decimal? VerdictValue, DateOnly? VerdictDate, string? VerdictText, string? FeedbackReasonCode);

/// <summary>Null <c>Outcome</c> means the action is not being watched.</summary>
public sealed record ActionOutcomeResult(ActionOutcome? Outcome);
