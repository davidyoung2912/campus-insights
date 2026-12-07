namespace CampusInsights.Api.Contracts;

// Exception rules (Phase 16 part B, ACT-001, ACT-005). Codes and counts only.

public sealed record ExceptionRuleData(string RuleCode, string RuleName, string RuleKindCode, string ExceptionTypeCode, string? MetricCode, string? DatasetCode, string SeverityCode,
    decimal ThresholdValue, string ThresholdUnit, bool IsEnabled, int OpenExceptions, int RaisedExceptions, DateTime? LastRaisedAtUtc);

public sealed record ExceptionRuleListData(IReadOnlyList<ExceptionRuleData> Items);

/// <summary>A null field means no change.</summary>
public sealed record ExceptionRuleUpdateRequest(bool? IsEnabled, decimal? ThresholdValue, string? SeverityCode);

public sealed record ExceptionRuleRunRequest(DateOnly? AsOfDate);

public sealed record ExceptionRuleRunItem(string RuleCode, int Observed, int Breaching, int Raised, int AlreadyRaised);

/// <summary>What a run did. <c>AlreadyRaised</c> counts breaches that already had an exception for the rule, property and month: they are suppressed, not duplicated.</summary>
public sealed record ExceptionRuleRunData(DateOnly AsOfDate, DateOnly PeriodMonthStartDate, int RulesEvaluated, int Raised, int AlreadyRaised, IReadOnlyList<ExceptionRuleRunItem> Rules);
