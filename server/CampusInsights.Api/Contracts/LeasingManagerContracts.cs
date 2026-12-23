namespace CampusInsights.Api.Contracts;

public sealed record ManagerChoice(string Code, string Label);
public sealed record ManagerProperty(Guid Id, string Name);

/// <summary>A table of words the server has already worked out. A flagged row wants a look; it is never a verdict about a person.</summary>
public sealed record ManagerRow(IReadOnlyList<string> Cells, bool Flag);
public sealed record ManagerTable(string Title, IReadOnlyList<string> Columns, IReadOnlyList<ManagerRow> Rows, string Empty, string? Note)
{
    /// <summary>One column of the table as figures, for drawing. The server chooses it; absent where a table has nothing to compare.</summary>
    public ManagerSeries? Series { get; init; }
}

/// <summary>A figure to draw and the words it is read in. A figure the server does not have is absent, never zero.</summary>
public sealed record ManagerPoint(string Label, decimal? Value, string ValueText, decimal? Target = null, string? TargetText = null);
public sealed record ManagerSeries(string Title, decimal? Limit, IReadOnlyList<ManagerPoint> Points);
public sealed record ManagerSection(string Code, IReadOnlyList<ManagerTable> Tables, string Note);
public sealed record ManagerMeasures(DateOnly AsOf, IReadOnlyList<ManagerProperty> Properties, Guid? PropertyId, int ExtraPlaces, IReadOnlyList<ManagerSection> Sections);

public sealed record ManagerOwner(Guid Id, string Name, IReadOnlyList<Guid> PropertyIds);
public sealed record ManagerReview(string State, string? Owner, string? Reason, DateOnly? DeferUntil, string By, DateTime AtUtc);
public sealed record ManagerFinding(Guid Id, Guid PropertyId, string PropertyName, string RuleCode, string RuleName, int RuleVersion, string Severity, string State, string Title, string Summary,
    DateTime OpenedAtUtc, IReadOnlyList<string> Evidence, ManagerReview? Review);
public sealed record ManagerMeasureChoice(string Code, string Label, bool LowerIsBetter);
public sealed record ManagerMeasureValue(Guid PropertyId, string MeasureCode, decimal? Value);
public sealed record ManagerMilestone(Guid Id, string Title, DateOnly DueOn, bool Done);
public sealed record ManagerCheck(DateOnly CheckedOn, decimal? Value, string? Note, string By);
public sealed record ManagerPlan(Guid Id, Guid PropertyId, string PropertyName, string MeasureCode, string MeasureLabel, decimal? Baseline, DateOnly BaselineDate, decimal Target, decimal? Current,
    string Verdict, string VerdictText, string Owner, DateOnly ReviewOn, IReadOnlyList<string> Tactics, string Status, IReadOnlyList<ManagerMilestone> Milestones, IReadOnlyList<ManagerCheck> Checks);
public sealed record ManagerBriefLine(string Text, string Page);
public sealed record ManagerBriefContent(IReadOnlyList<ManagerBriefLine> Facts, IReadOnlyList<ManagerBriefLine> Interpretations, IReadOnlyList<ManagerBriefLine> Missing, IReadOnlyList<ManagerBriefLine> OpenItems);
public sealed record ManagerBrief(Guid Id, DateOnly WeekStart, string Status, DateTime CreatedAtUtc, DateTime? ApprovedAtUtc, ManagerBriefContent Content);
public sealed record ManagerRecovery(DateOnly Today, IReadOnlyList<ManagerProperty> Properties, IReadOnlyList<ManagerOwner> Owners, IReadOnlyList<ManagerFinding> Findings, IReadOnlyList<ManagerChoice> DeferReasons,
    IReadOnlyList<ManagerMeasureChoice> Measures, IReadOnlyList<ManagerChoice> Tactics, IReadOnlyList<ManagerMeasureValue> CurrentValues, IReadOnlyList<ManagerPlan> Plans, IReadOnlyList<ManagerBrief> Briefs, string Note);

public sealed record LeasingFindingReviewRequest(string? Action, Guid? OwnerId, string? Reason, DateOnly? DeferUntil);
public sealed record LeasingMilestoneRequest(string? Title, DateOnly? DueOn);
public sealed record LeasingPlanRequest(Guid? PropertyId, string? MeasureCode, decimal? Target, Guid? OwnerId, DateOnly? ReviewOn, IReadOnlyList<string>? Tactics, IReadOnlyList<LeasingMilestoneRequest>? Milestones);
public sealed record LeasingMilestoneDoneRequest(bool Done);
public sealed record LeasingPlanCheckRequest(string? Note);
public sealed record LeasingPlanStatusRequest(string? Status);
