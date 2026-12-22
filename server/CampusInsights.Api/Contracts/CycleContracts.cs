namespace CampusInsights.Api.Contracts;

public sealed record CycleTemplateStepData(string Code, string Title, string? DutyCode, string OwnerLabel, int DueDay, bool PerProperty, bool CompletesItself, bool Added, IReadOnlyList<string> After);
public sealed record CycleTemplateData(string Code, string Label, string Rhythm, bool FromStart, IReadOnlyList<CycleTemplateStepData> Steps);
public sealed record CycleSummary(Guid Id, string TemplateCode, string Label, string PeriodLabel, DateOnly PeriodStart, int Total, int Done, int Late, bool Complete);
public sealed record CycleDuty(string Code, string Label);
public sealed record CycleList(IReadOnlyList<CycleSummary> Items, IReadOnlyList<CycleTemplateData> Templates, IReadOnlyList<CycleDuty> Duties, bool CanManage);
public sealed record CycleStepData(Guid Id, string Code, string Title, Guid? PropertyId, string? PropertyName, string OwnerLabel, string? OwnerName, DateOnly DueDate, string State,
    bool Late, DateOnly? ExpectedDate, bool CompletesItself, bool CanComplete, IReadOnlyList<string> HoldsUp, string? Note, DateTime? CompletedAtUtc);
public sealed record CycleStepTime(string Code, string Title, decimal? Days, decimal? PreviousDays);
public sealed record CycleBoard(CycleSummary Cycle, DateOnly AsOf, IReadOnlyList<CycleStepData> Steps, DateOnly? PlannedEnd, DateOnly? ExpectedEnd, IReadOnlyList<CycleStepTime> Times);
public sealed record CycleStartRequest(string? TemplateCode, DateOnly? PeriodStart);
public sealed record CycleCompleteRequest(string? Note);
public sealed record CycleStepChangeRequest(int DueDay);
public sealed record CycleStepAddRequest(string? Title, string? DutyCode, int DueDay, bool PerProperty, IReadOnlyList<string>? After);
