using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

public sealed record ProcessTimeData(DateOnly AsOfDate, Guid? PropertyId, IReadOnlyList<ProcessView> Processes, string Basis);

public sealed record ValueFindingData(string Kind, string Subject, string PropertyName, string Title, decimal FoundAmount, DateOnly FoundDate, DateOnly? ActedDate, DateOnly? ClosedDate,
    string Basis, decimal? Value, string? BasisText, string Route);

public sealed record ValueRecordData(IReadOnlyList<ValueQuarter> Quarters, IReadOnlyList<ValueFindingData> Findings, int TotalFindings, bool CanRefresh, string Basis);
