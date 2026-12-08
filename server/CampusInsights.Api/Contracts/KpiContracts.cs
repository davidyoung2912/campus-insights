namespace CampusInsights.Api.Contracts;

// The KPI page. Every id is a public GUID; a value without a number is null, never 0.

public sealed record KpiDefinitionData(string Code, string Name, string Definition, string Formula, string Unit, string OwnerRoleCode, string CertificationStatus, string Version);

/// <summary>A point of the history; <c>Compare</c> is the value of the line it is read against (budget or last year).</summary>
public sealed record KpiTrendPointData(string Label, decimal? Value, decimal? Compare = null);

public sealed record KpiPropertyData(Guid PropertyId, string PropertyName, decimal? Value, KpiYardstick Yardstick, string? Route = null);

public sealed record KpiDetailData(KpiDefinitionData Definition, KpiMetric? Metric, IReadOnlyList<KpiTrendPointData> Trend, IReadOnlyList<KpiPropertyData> Properties,
    string? CompareLabel = null, string? CurrencyCode = null, string? Note = null);
