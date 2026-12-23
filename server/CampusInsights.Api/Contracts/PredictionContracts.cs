namespace CampusInsights.Api.Contracts;

public sealed record PredictedSubjectData(string Subject, double Value, int HistoryCount);
public sealed record PredictionData(string Code, string Title, string Owner, string Unit, string Method, int Tests, double? TypicalMiss, double? RelativeMiss, double Limit, bool RelativeLimit,
    string? WithheldReason, IReadOnlyList<PredictedSubjectData> Subjects, int TotalSubjects)
{
    /// <summary>The typical miss for each past period, oldest first, in the unit of <see cref="Limit"/>.</summary>
    public IReadOnlyList<PredictionMissData> Misses { get; init; } = [];
}

public sealed record PredictionMissData(string Period, double? Miss);
public sealed record PredictionList(DateOnly AsOfDate, IReadOnlyList<PredictionData> Predictions, string Basis);
