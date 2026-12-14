namespace CampusInsights.Api.Contracts;

// The data administrator's console for Mycroft and Winston (M8): configuration, delivery, replay, finding and monitor detail, and the Winston sections. Public ids and fixed codes only;
// a person is named by display name (the administrator already sees names on findings), never by an internal key.

/// <summary>One setting with its effective value and where that comes from. A setting that is not <c>Editable</c> needs a configuration change and a restart.</summary>
public sealed record MycroftSettingItem(string Code, string Title, string Description, string Group, string Type, bool Editable, bool KillSwitch, string Value, string Source, string? FileValue,
    string DefaultValue, DateTime? ChangedAtUtc);

public sealed record MycroftProposalKind(string Code, string Title);

public sealed record MycroftConfiguration(IReadOnlyList<MycroftSettingItem> Items, IReadOnlyList<MycroftProposalKind> ProposalKinds, bool CanEdit);

public sealed record MycroftSettingRequest(string? Value);

public sealed record MycroftDeliveryCount(string ChannelCode, string StatusCode, int Total);

public sealed record MycroftDeliveryFailure(Guid FindingId, string RuleCode, string ChannelCode, string PersonName, string? FailureText, DateTime CreatedAtUtc);

public sealed record MycroftDeliveryPerson(string PersonName, string? RoleCode, int Bell, int Briefing, int Failed, int Unread);

public sealed record MycroftChangeFeedDepth(int Total, int LastDay, DateTime? OldestAtUtc);

/// <summary>Delivery as it stands: counts by channel and state over the window, the oldest waiting item, recent failures, who received how much, live connections (a count) and the change feed's depth.</summary>
public sealed record MycroftDeliveryData(int WindowHours, IReadOnlyList<MycroftDeliveryCount> Counts, DateTime? OldestPendingAtUtc, IReadOnlyList<MycroftDeliveryFailure> Failures,
    IReadOnlyList<MycroftDeliveryPerson> People, int HubConnections, MycroftChangeFeedDepth Feed);

public sealed record MycroftReplayResult(Guid EventId, string PreviousStatus, string Status);

public sealed record MycroftAudienceMember(string PersonName, string RoleCode, string AudienceClass, DateTime ResolvedAtUtc, DateTime? FirstSeenAtUtc, bool Acknowledged);

public sealed record MycroftDeliveryRow(string PersonName, string ChannelCode, string StatusCode, DateTime CreatedAtUtc, DateTime? DeliveredAtUtc, DateTime? ReadAtUtc, string? FailureText);

public sealed record MycroftAdminFindingDetail(MycroftFindingSummary Finding, IReadOnlyList<MycroftEvidence> Evidence, IReadOnlyList<MycroftFindingHistoryItem> History,
    IReadOnlyList<MycroftAudienceMember> Audience, IReadOnlyList<MycroftDeliveryRow> Deliveries);

public sealed record MycroftRuleVersionInfo(int VersionNumber, string StateCode, string EvaluatorCode, string ModeCode, string TrustPolicy, string ParametersJson, string AudiencePolicyJson, DateTime CreatedAtUtc, DateTime? ApprovedAtUtc);

public sealed record MycroftRuleDependencyInfo(string SourceCode, string? ColumnName, string ModeCode);

public sealed record MycroftRuleRunInfo(DateTime CompletedAtUtc, string OutcomeCode);

public sealed record MycroftRuleStateCount(string StateCode, int Total);

public sealed record MycroftRuleDetail(MycroftRuleSummary Rule, IReadOnlyList<MycroftRuleVersionInfo> Versions, IReadOnlyList<MycroftRuleDependencyInfo> Dependencies,
    IReadOnlyList<MycroftRuleRunInfo> RecentRuns, IReadOnlyList<MycroftRuleStateCount> FindingsByState);

public sealed record WinstonOutcomeRow(string KindCode, string Title, string OutcomeCode, int Total);

public sealed record WinstonBriefingTuning(string Name, string Meaning, string Value);

/// <summary>The briefing's resolved outcomes over the window (counts only, no person) and the starting values that shape it. The values are untuned.</summary>
public sealed record WinstonBriefingAdmin(int WindowDays, IReadOnlyList<WinstonOutcomeRow> Outcomes, IReadOnlyList<WinstonBriefingTuning> Tuning);

public sealed record WinstonEvaluationCheck(string Name, string Proves, string TestClass);

public sealed record WinstonEvaluationData(IReadOnlyList<WinstonEvaluationCheck> Checks, int ToolCount, int UseCaseCount, string HowToRun, string DocPath, string LastRunNote);
