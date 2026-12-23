namespace CampusInsights.Api.Contracts;

public sealed record DecisionPerson(Guid Id, string Name);
public sealed record DecisionAskSummary(Guid Id, string Title, string Status, DateOnly NeededBy, bool Late, bool IsCommittee, string? PropertyName, string RequesterName, string DeciderName,
    string MyPart, bool NeedsMe);
public sealed record DecisionAskList(IReadOnlyList<DecisionAskSummary> Items, IReadOnlyList<DecisionPerson> People);
public sealed record DecisionViewData(string Name, string Role, string? Response, int? Option, string? Note, DateOnly RespondBy, DateTime? RespondedAtUtc);
public sealed record DecisionHistoryData(DateTime AtUtc, string ByName, string Kind, string? Note);
public sealed record DecisionAskDetail(DecisionAskSummary Summary, string Question, IReadOnlyList<string> Options, int RecommendedOption, string? Recommendation,
    IReadOnlyList<DecisionViewData> Views, IReadOnlyList<DecisionHistoryData> History, int? ChosenOption, string? Reason, string? DecidedByName, string? CoveringForName,
    DateOnly? ReviewDate, string? ReviewOutcome, string? ReviewNote, int VotesNeeded, int VotesIn, string? CannotDecideReason,
    bool CanRespond, bool CanReturn, bool CanAnswer, bool CanDecide, bool CanWithdraw, bool CanReview, Guid? CaseId, string? Kind, IReadOnlyList<DecisionFigureData> Figures);

public sealed record DecisionFigureData(int Option, int FigureNo, string Label, string Unit, decimal Projected, string Basis, decimal? Actual);
public sealed record DecisionFigureRequest(int Option, string? Label, string? Unit, decimal Projected, string? Basis);
public sealed record DecisionActualRequest(int FigureNo, decimal Actual);
public sealed record CalibrationData(IReadOnlyList<CalibrationLineData> Lines, int TolerancePercent, int MinFigures);
public sealed record CalibrationLineData(string Kind, int Figures, decimal? MedianDifferencePercent, int WithinTolerance);

public sealed record DecisionAskRequest(string? Title, string? Question, IReadOnlyList<string>? Options, int? RecommendedOption, string? Recommendation, Guid? DeciderId,
    IReadOnlyList<Guid>? ConsultedIds, IReadOnlyList<Guid>? VoterIds, bool IsCommittee, DateOnly? NeededBy, DateOnly? ReviewDate, Guid? PropertyId, Guid? CaseId, string? Kind = null, IReadOnlyList<DecisionFigureRequest>? Figures = null);
public sealed record DecisionRespondRequest(string? Response, int? Option, string? Note);
public sealed record DecisionTextRequest(string? Text);
public sealed record DecisionChooseRequest(int Option, string? Reason);
public sealed record DecisionReviewRequest(string? Outcome, string? Note, IReadOnlyList<DecisionActualRequest>? Actuals = null);
