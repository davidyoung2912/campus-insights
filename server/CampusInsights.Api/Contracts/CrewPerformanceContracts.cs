namespace CampusInsights.Api.Contracts;

/// <summary>One crew measure. Value is null (and Status UNAVAILABLE) when there is nothing to divide. Unit is percent or hours.</summary>
public sealed record CrewMeasureData(string Code, string Title, string Unit, decimal? Value, int Numerator, int Denominator, string Status, string Basis);

/// <summary>One company's measures over the window. CompanyId is a public id; null for the overall row. SmallSample says there are too few jobs to compare.</summary>
public sealed record CrewScorecardData(Guid? CompanyId, string CompanyName, int Jobs, bool SmallSample, IReadOnlyList<CrewMeasureData> Measures);

/// <summary>Crew performance over the window. The overall row is a ratio of sums over every job in view, never an average of the company rows.</summary>
public sealed record CrewPerformanceData(DateOnly From, DateOnly To, int WindowDays, CrewScorecardData Overall, IReadOnlyList<CrewScorecardData> Companies, string Note);
