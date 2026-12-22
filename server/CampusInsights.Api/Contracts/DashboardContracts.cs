namespace CampusInsights.Api.Contracts;

// Composite dashboards (Phase 5a). The shapes match DashboardData in the OpenAPI file. Every id is a public GUID; a value without a number is null with a reason, never 0.
// PERCENT is a ratio as a decimal (0.925 is 92.5%); PERCENT_POINTS is already in points. Routes are internal app paths only.

/// <summary>A metric on a card (<c>MetricValue</c> in the contract). Named differently from the calculator's MetricValue, which never leaves the server.</summary>
public sealed record KpiMetric(string Code, string Label, string Unit, decimal? Value, string CertificationStatus, string DefinitionVersion, decimal? TargetValue = null,
    decimal? PriorValue = null, decimal? Variance = null, string? VarianceUnit = null, string? Trend = null, string? Favorability = null, decimal? Numerator = null,
    decimal? Denominator = null, string? UnavailableReason = null, string? ComparisonLabel = null, string? DrilldownRoute = null,
    string? OwnerRoleCode = null, KpiYardstick? Yardstick = null);

/// <summary>What a figure is measured against, and how it stands. <c>Text</c> is the sentence to show; <c>Value</c> is the yardstick itself.</summary>
public sealed record KpiYardstick(string SourceCode, string StatusCode, string Text, decimal? Value = null);

/// <summary>A card's recent history for a sparkline: <c>From</c> and <c>To</c> name the first and last point, a null value is a gap (never zero).</summary>
public sealed record KpiSpark(string From, string To, IReadOnlyList<double?> Values);

public sealed record KpiCard(string Key, string Title, KpiMetric Metric, string? Subtitle = null, string? Severity = null, string? Route = null, KpiSpark? Spark = null);

/// <summary><c>Route</c> is an in-app link to drill into this point (a property page, by public id); absent when the point has no deeper view.</summary>
/// <summary><c>Low</c> and <c>High</c> are the ends of an expected band, a spread or a timeline bar (whole days since 1970-01-01).</summary>
/// <summary>
/// <c>Size</c>, <c>Group</c>, the quartiles, the plan position and the links are read by the chart forms that need them (industry expansion V0); all are worked out here, never in the client.
/// </summary>
public sealed record ChartPoint(object X, double? Y, string? Label = null, double? Target = null, string? Route = null, double? Low = null, double? High = null,
    double? Size = null, string? Group = null, double? Q1 = null, double? Q3 = null, IReadOnlyList<double>? Outliers = null, double? Px = null, double? Py = null,
    IReadOnlyList<ChartPointLink>? Links = null);

/// <summary>A step from one point to another, by the other point's <c>x</c>. <c>Related</c> marks an association that is not part of a sum.</summary>
public sealed record ChartPointLink(string To, double? Value = null, bool Related = false);

/// <summary><c>XUnit</c> is the unit of the across axis on a scatter, when it differs from <c>Unit</c> (the up axis); absent otherwise.</summary>
public sealed record ChartSeries(string SeriesId, string Name, string? Unit, IReadOnlyList<ChartPoint> Points, string? XUnit = null);

public sealed record ChartWidget(string WidgetType, string Title, IReadOnlyList<ChartSeries> Series, string? Description = null, string? XAxisLabel = null, string? YAxisLabel = null,
    string? EmptyMessage = null, string? Route = null, string? MetricCode = null);

/// <summary><c>Aggregation</c> is <c>SUM</c> only where the column is additive (a count or an amount of one kind), so the table's <c>Totals</c> row has a value for it; any other column is absent from
/// the totals, because a rate or an average is never the sum of its rows. <c>MetricCode</c> is a registry code when the column is that measure (the client offers its definition).</summary>
public sealed record TableColumn(string Key, string Label, string DataType, string? Align = null, bool? Sortable = null, string? Aggregation = null, string? MetricCode = null);

public sealed record DataTableWidget(string Title, IReadOnlyList<TableColumn> Columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows, string WidgetType = "TABLE", int? TotalRows = null,
    string? Route = null, IReadOnlyDictionary<string, object?>? Totals = null);

/// <summary>
/// One tile of a dashboard. A RANKING widget's <c>items</c> have a fixed shape: <c>label</c>, <c>value</c> (a number or absent), <c>unit</c>, <c>note</c>, <c>route</c> and
/// <c>propertyId</c> (a public GUID).
/// </summary>
public sealed record Widget(string Key, string WidgetType, string Title, int? Priority = null, bool? Visible = null, string? Description = null, IReadOnlyList<KpiCard>? Kpis = null,
    ChartWidget? Chart = null, DataTableWidget? Table = null, string? Text = null, IReadOnlyList<IReadOnlyDictionary<string, object?>>? Items = null, string? Route = null);

public sealed record ExceptionSummary(Guid ExceptionId, string SeverityCode, string StatusCode, string Title, string? ExceptionCode = null, Guid? PropertyId = null, string? PropertyName = null,
    string? MetricCode = null, DateTime? DetectedAtUtc = null, double? EstimatedExposure = null, string? CurrencyCode = null, string? OwnerName = null);

public sealed record ActionSummary(Guid ActionId, string Title, string PriorityCode, string StatusCode, DateOnly? DueDate = null, string? AssignedToName = null, Guid? PropertyId = null,
    string? PropertyName = null, bool? IsOverdue = null);

public sealed record QuickAction(string Key, string Label, string Route, string? ActionCode = null, bool? Enabled = null);

public sealed record DashboardData(string DashboardCode, string PersonaCode, string Title, ScopeContext Context, IReadOnlyList<KpiCard> Kpis, IReadOnlyList<Widget> Widgets,
    string? Subtitle = null, IReadOnlyList<string>? AvailableFilters = null, IReadOnlyList<ExceptionSummary>? PriorityExceptions = null, IReadOnlyList<ActionSummary>? ActionQueue = null,
    IReadOnlyList<QuickAction>? QuickActions = null, string? LastUpdatedText = null);
