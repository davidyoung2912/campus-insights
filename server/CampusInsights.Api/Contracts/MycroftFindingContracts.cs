namespace CampusInsights.Api.Contracts;

// Mycroft findings (M3). A finding is addressed by its public id; its property by public id and business code; its entity by business code. No internal key is serialized. Evidence is
// structured readings (metric, actual, threshold, numerator, denominator), never a copy of a source row. A finding is shown only to people in its audience who are still in scope.

public sealed record MycroftFindingSummary(Guid Id, string RuleCode, string RuleName, string Title, string Summary, string Severity, string State, string? QualifiedReason, Guid? PropertyId,
    string? PropertyCode, string? PropertyName, string? EntityType, string? EntityCode, DateTime OpenedAtUtc, DateTime LastEvaluatedAtUtc, int OccurrenceCount, string? AudienceClass);

/// <summary>One mark a chart draws beside its data (Phase 27 C4): a finding opened, or recovered. Kind is OPENED or RECOVERED; the finding is addressed by public id only.</summary>
public sealed record MycroftChartMarker(Guid FindingId, string Kind, DateTime AtUtc, string Severity, string Title, string State, Guid? PropertyId, string? PropertyName);

public sealed record MycroftChartMarkers(string MetricCode, IReadOnlyList<MycroftChartMarker> Items);

public sealed record MycroftFindingList(IReadOnlyList<MycroftFindingSummary> Items, int Limit);

public sealed record MycroftEvidence(int Sequence, string? MetricCode, int? MetricVersion, string Label, decimal? Actual, decimal? Threshold, decimal? Baseline, decimal? Numerator, decimal? Denominator,
    string Unit, string? Period, DateTime AsOfUtc, string? Freshness, string? Completeness, string? Limitation);

public sealed record MycroftEvidenceList(IReadOnlyList<MycroftEvidence> Items);

public sealed record MycroftFindingHistoryItem(string? FromState, string ToState, string Severity, string Reason, DateTime OccurredAtUtc);

/// <summary>What was said or done on a finding: a comment, or an assignment (the assignee's display name). Written by people in the finding's audience.</summary>
public sealed record MycroftFindingNote(string Kind, string AuthorName, string? AssigneeName, string? Text, DateTime CreatedAtUtc);

/// <summary>A colleague who can already see the finding, so it can be handed to them. Shown only to someone who can assign.</summary>
public sealed record MycroftPerson(Guid UserId, string DisplayName, string RoleCode, string AudienceClass);

/// <summary>How the finding stands for the person reading it: the class they receive it in, whether they have acknowledged it and whether they may hand it on.</summary>
public sealed record MycroftViewer(string AudienceClass, bool Acknowledged, bool CanAssign);

public sealed record MycroftFindingDetail(MycroftFindingSummary Finding, IReadOnlyList<MycroftEvidence> Evidence, IReadOnlyList<MycroftFindingHistoryItem> History,
    IReadOnlyList<MycroftFindingNote> Notes, MycroftViewer You, IReadOnlyList<MycroftPerson> People);

public sealed record MycroftCommentRequest(string? Text);

public sealed record MycroftAssignRequest(Guid? AssigneeId, string? Note);

/// <summary>The result of a comment or an assignment: the finding's state afterwards.</summary>
public sealed record MycroftFindingChange(Guid Id, string State);

/// <summary>One thing that happened to a finding addressed to this person since their cursor (plan 5.4). Public id and fixed code only.</summary>
public sealed record MycroftChange(string Kind, Guid FindingId, DateTime AtUtc);

/// <summary>The change feed since a cursor. <c>Cursor</c> is opaque: send it back as <c>after</c>. With no <c>after</c> the list is empty and the cursor is "from now". <c>More</c> means call again.</summary>
public sealed record MycroftChangeFeed(IReadOnlyList<MycroftChange> Items, string Cursor, bool More);

public sealed record MycroftAcknowledgement(Guid Id, string State, DateTime AcknowledgedAtUtc, bool AlreadyAcknowledged);

/// <summary>What the data administrator sees of a finding (any scope): the finding plus how many people it reached.</summary>
public sealed record MycroftAdminFinding(MycroftFindingSummary Finding, int AudienceCount, int DeliveredCount, int AcknowledgedCount);

public sealed record MycroftAdminFindingList(IReadOnlyList<MycroftAdminFinding> Items, int Limit);

/// <summary>One monitor in the registry with its current version and what it has found. <c>Evaluating</c> is true when an evaluator is built and the version is active.</summary>
public sealed record MycroftRuleSummary(string RuleCode, string RuleName, string FamilyCode, string SupportCode, string StateCode, string? OwnerRoleCode, string BuildPart, string? Limitation,
    int? VersionNumber, string? VersionState, string? ModeCode, string? TrustPolicy, bool Evaluating, int FindingsOpen, int FindingsTotal, DateTime? LastEvaluatedAtUtc, string? LastOutcome);

public sealed record MycroftRuleList(IReadOnlyList<MycroftRuleSummary> Items);
