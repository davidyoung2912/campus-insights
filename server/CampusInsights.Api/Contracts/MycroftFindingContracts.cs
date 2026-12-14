namespace CampusInsights.Api.Contracts;

// Mycroft findings (M3). A finding is addressed by its public id; its property by public id and business code; its entity by business code. No internal key is serialized. Evidence is
// structured readings (metric, actual, threshold, numerator, denominator), never a copy of a source row. A finding is shown only to people in its audience who are still in scope.

public sealed record MycroftFindingSummary(Guid Id, string RuleCode, string RuleName, string Title, string Summary, string Severity, string State, string? QualifiedReason, Guid? PropertyId,
    string? PropertyCode, string? PropertyName, string? EntityType, string? EntityCode, DateTime OpenedAtUtc, DateTime LastEvaluatedAtUtc, int OccurrenceCount, string? AudienceClass);

public sealed record MycroftFindingList(IReadOnlyList<MycroftFindingSummary> Items, int Limit);

public sealed record MycroftEvidence(int Sequence, string? MetricCode, int? MetricVersion, string Label, decimal? Actual, decimal? Threshold, decimal? Baseline, decimal? Numerator, decimal? Denominator,
    string Unit, string? Period, DateTime AsOfUtc, string? Freshness, string? Completeness, string? Limitation);

public sealed record MycroftEvidenceList(IReadOnlyList<MycroftEvidence> Items);

public sealed record MycroftFindingHistoryItem(string? FromState, string ToState, string Severity, string Reason, DateTime OccurredAtUtc);

public sealed record MycroftFindingDetail(MycroftFindingSummary Finding, IReadOnlyList<MycroftEvidence> Evidence, IReadOnlyList<MycroftFindingHistoryItem> History);

public sealed record MycroftAcknowledgement(Guid Id, string State, DateTime AcknowledgedAtUtc, bool AlreadyAcknowledged);

/// <summary>What the data administrator sees of a finding (any scope): the finding plus how many people it reached.</summary>
public sealed record MycroftAdminFinding(MycroftFindingSummary Finding, int AudienceCount, int DeliveredCount, int AcknowledgedCount);

public sealed record MycroftAdminFindingList(IReadOnlyList<MycroftAdminFinding> Items, int Limit);

/// <summary>One monitor in the registry with its current version and what it has found. <c>Evaluating</c> is true when an evaluator is built and the version is active.</summary>
public sealed record MycroftRuleSummary(string RuleCode, string RuleName, string FamilyCode, string SupportCode, string StateCode, string? OwnerRoleCode, string BuildPart, string? Limitation,
    int? VersionNumber, string? VersionState, string? ModeCode, string? TrustPolicy, bool Evaluating, int FindingsOpen, int FindingsTotal, DateTime? LastEvaluatedAtUtc, string? LastOutcome);

public sealed record MycroftRuleList(IReadOnlyList<MycroftRuleSummary> Items);
