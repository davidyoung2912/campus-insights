namespace CampusInsights.Api.Contracts;

// Project comparison and stage gates (Phase 16 part E6). Public ids and names only.

public sealed record ComparisonRowData(Guid ProjectId, string ProjectCode, string ProjectName, string? PropertyName, string StatusCode, bool IsComplete, string CurrencyCode, decimal ApprovedBudget,
    decimal SpentCost, decimal ForecastAtCompletion, decimal CostVariance, decimal? CostVarianceRatio, DateOnly? BaselineEnd, DateOnly? ForecastFinish, int? FinishSlipDays,
    decimal? BaselineAnnualNoi, decimal? MeasuredAnnualNoi, decimal? NoiChangeRatio, DateOnly? NoiMeasuredThrough);
public sealed record DevelopmentComparisonData(IReadOnlyList<ComparisonRowData> Rows, string Basis);

public sealed record GateEvidenceData(string Title, string ReferenceCode, string AddedByName, DateTime AddedAtUtc);
public sealed record StageGateData(string GateCode, string GateName, string StatusCode, Guid? GateId, string? RequestedByName, DateTime? RequestedAtUtc, string? DecidedByName, DateTime? DecidedAtUtc,
    string? DecisionNote, IReadOnlyList<GateEvidenceData> Evidence, bool CanRequest, bool CanDecide);
public sealed record ProjectGatesData(Guid ProjectId, IReadOnlyList<StageGateData> Gates);
public sealed record GateRequestRequest(string? GateCode);
public sealed record GateEvidenceRequest(string? Title, string? ReferenceCode);
public sealed record GateDecisionRequest(string? Note);
