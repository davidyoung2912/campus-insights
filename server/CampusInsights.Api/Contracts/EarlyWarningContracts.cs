namespace CampusInsights.Api.Contracts;

public sealed record HorizonItem(string Kind, string Label, string? Detail, DateOnly Date, int Count, Guid? PropertyId, string? PropertyName,
    string DutyCode, string DutyLabel, string Readiness, string ReadinessRule, string Route, bool Projected, string? Basis, int? LeadDays);
public sealed record HorizonLoad(string DutyCode, string DutyLabel, DateOnly WeekStart, int Count);
public sealed record Horizon(DateOnly AsOf, int Days, IReadOnlyList<HorizonItem> Items, IReadOnlyList<HorizonLoad> Load);

public sealed record KnockOnAlertData(Guid Id, string RuleCode, string RuleLabel, string What, Guid? PropertyId, string? PropertyName, string? DutyLabel, string MightDo,
    DateTime RaisedAtUtc, string? Response);
public sealed record KnockOnResponseRequest(string? Response);
public sealed record KnockOnRuleData(string Code, string Label, bool Enabled, int Raised, int Answered, int NotRelevant, decimal? NotRelevantPercent);
public sealed record KnockOnRuleRequest(bool Enabled);

public sealed record HeadsUpChoice(string Code, string Label);
public sealed record HeadsUpPlace(Guid Id, string Name);
public sealed record HeadsUpData(Guid Id, Guid PropertyId, string PropertyName, string DutyCode, string DutyLabel, string Text, DateOnly ExpectedDate, string RaisedByName,
    DateTime RaisedAtUtc, string? OwnerName, string? Outcome, DateTime? ClosedAtUtc, bool CanClose);
public sealed record HeadsUpBoard(IReadOnlyList<HeadsUpData> Items, IReadOnlyList<HeadsUpPlace> Properties, IReadOnlyList<HeadsUpChoice> Duties);
public sealed record HeadsUpRequest(Guid PropertyId, string? DutyCode, string? Text, DateOnly? ExpectedDate);
public sealed record HeadsUpCloseRequest(string? Outcome);
