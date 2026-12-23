namespace CampusInsights.Api.Contracts;

public sealed record SeasonKindData(string Code, string Title, string Description, int DefaultWeeks);
public sealed record SeasonLeverData(string Code, string Label, string Unit, decimal Min, decimal Max, decimal Standard);
public sealed record SeasonPropertyData(Guid PropertyId, string PropertyName, decimal RentPercent, decimal Concession, int FollowUp, decimal ExtraHours,
    int SeededLeases, int SimulatedLeases, decimal ConcessionCost, decimal LeasingCost, decimal AnnualRentDifference,
    int Crews, int WorkOpened, int WorkDone, int TurnsOpened, int TurnsReady, decimal OtherCost);
public sealed record SeasonDecisionData(int WeekNo, string PropertyName, string LeverCode, decimal Value, string ByName);
public sealed record SeasonRunData(string SeasonCode, string Title, string State, DateOnly StartDate, DateOnly SeasonDate, int WeekNo, int TotalWeeks, string? CheckResult,
    int? JournalRows, int? ResetMilliseconds, IReadOnlyList<SeasonPropertyData> Properties, IReadOnlyList<SeasonDecisionData> Decisions)
{
    /// <summary>The weeks played, for replaying the season. Running totals, so the client adds nothing.</summary>
    public IReadOnlyList<SeasonWeekData> Weeks { get; init; } = [];
}
/// <summary>A property's running totals at the end of one week of the season.</summary>
public sealed record SeasonWeekPropertyData(Guid PropertyId, string PropertyName, int SeededLeases, int SimulatedLeases, int WorkOpened, int WorkDone);
public sealed record SeasonWeekData(int WeekNo, IReadOnlyList<SeasonWeekPropertyData> Properties);
public sealed record SeasonData(SeasonRunData? Run, IReadOnlyList<SeasonKindData> Kinds, IReadOnlyList<SeasonLeverData> Levers, bool CanRun);
/// <summary>What every signed-in person is told while a season is held: nothing about any property.</summary>
/// <summary>When a season was held, so anything made then can be marked.</summary>
public sealed record SeasonPeriodData(DateTime StartedAtUtc, DateTime? ResetAtUtc);
public sealed record SeasonNoticeData(bool Held, string? Title, int? WeekNo, int? TotalWeeks, bool Ended, IReadOnlyList<SeasonPeriodData> Periods);

public sealed record SeasonStartRequest(string? SeasonCode, int? Weeks, IReadOnlyList<Guid>? PropertyIds);
public sealed record SeasonDecisionRequest(Guid PropertyId, string? LeverCode, decimal Value);
