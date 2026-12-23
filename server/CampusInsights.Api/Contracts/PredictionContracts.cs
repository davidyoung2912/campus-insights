namespace CampusInsights.Api.Contracts;

public sealed record PredictedSubjectData(string Subject, double Value, int HistoryCount);
public sealed record PredictionData(string Code, string Title, string Owner, string Unit, string Method, int Tests, double? TypicalMiss, double? RelativeMiss, double Limit, bool RelativeLimit,
    string? WithheldReason, IReadOnlyList<PredictedSubjectData> Subjects, int TotalSubjects);
public sealed record PredictionList(DateOnly AsOfDate, IReadOnlyList<PredictionData> Predictions, string Basis);
