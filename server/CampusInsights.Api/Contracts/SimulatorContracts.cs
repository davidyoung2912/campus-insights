namespace CampusInsights.Api.Contracts;

/// <summary>A property the scenario can be run at, with how many records it can use (applications for scenario 1; 1 or 0 for the others). Codes only.</summary>
public sealed record SimulatorProperty(string PropertyCode, string PropertyName, int Available);

/// <summary>Who the rule's audience policy addresses at the scenario's severity: the role and the class it hears in (OWNER, ESCALATE, ACTION or INFORM).</summary>
public sealed record SimulatorWho(string RoleCode, string RoleLabel, string ClassCode);

/// <summary>One scenario card: what will change, who should hear (resolved from the rule's own audience policy), what to watch and how it recovers.</summary>
public sealed record SimulatorScenarioData(int Number, string Code, string Title, string RuleCode, string ExpectedSeverity, IReadOnlyList<int> Counts, string WhatChanges,
    IReadOnlyList<SimulatorWho> WhoHears, string WhatToWatch, string RecoverText, string WatchRoute, string WatchLabel, IReadOnlyList<SimulatorProperty> Properties, bool TakesProperty = true);

/// <summary>A simulator run: what it was, where it stands and whether Recover is still possible.</summary>
public sealed record SimulatorRunData(Guid Id, string ScenarioCode, string ScenarioTitle, string StatusCode, string? PropertyCode, int? Count, string? EffectText, DateTime StartedAtUtc,
    DateTime? CompletedAtUtc, bool CanRecover);

public sealed record SimulatorOverview(bool Enabled, IReadOnlyList<SimulatorScenarioData> Scenarios, IReadOnlyList<SimulatorRunData> Runs, string Notice);

public sealed record SimulatorRunRequest(string ScenarioCode, string? PropertyCode, int? Count);

/// <summary>Re-baseline: the typed word must be REBASELINE (the confirmation the plan asks for).</summary>
public sealed record MycroftRebaselineRequest(string Confirm);

public sealed record MycroftRebaselineResult(int RulesQueued);

/// <summary>One line of "what Mycroft has done". The kind is CAPTURE, EVALUATION, FINDING, DELIVERY, SIMULATOR or ADMIN. A finding's public id lets the screen link to it; nothing else addresses a row.</summary>
public sealed record MycroftActivityItem(string Kind, DateTime AtUtc, string Title, string? Detail, string? SeverityCode, Guid? FindingId, string? PropertyCode);

public sealed record MycroftActivityList(IReadOnlyList<MycroftActivityItem> Items, int Limit, int WindowHours);

public sealed record MycroftFindingCount(string StateCode, string SeverityCode, int Count);

/// <summary>The overview's numbers: findings by state and severity, per-hour counts over the last 24 hours (oldest first, so index 23 is the current hour) and deliveries that failed.</summary>
public sealed record MycroftActivitySummary(IReadOnlyList<MycroftFindingCount> Findings, IReadOnlyList<int> ChangeBuckets, IReadOnlyList<int> FindingBuckets, int FailedDeliveries);

public sealed record WinstonToolInfo(string Name, string Description);
public sealed record WinstonUseCaseInfo(string Code, string Title, string Risk, string Control, IReadOnlyList<string> Tools);
public sealed record WinstonLimitsInfo(int MaxQuestionChars, int MaxToolCalls, int MaxOutputTokens, int UserTokensPerDay, int UserRequestsPerHour, int SystemTokensPerDay);

/// <summary>What the data administrator sees of Winston's configuration (M4, read-only). The key is never shown, only where it comes from.</summary>
public sealed record WinstonAdminOverview(string ModeCode, string ModeLabel, string KeySourceCode, string KeySourceLabel, string Model, bool Enabled, IReadOnlyList<string> DisabledKinds,
    int ProposalKindCount, int PageCount, int PersonaPackCount, IReadOnlyList<WinstonToolInfo> Tools, IReadOnlyList<WinstonUseCaseInfo> UseCases, IReadOnlyList<string> Prohibitions,
    WinstonLimitsInfo Limits);
