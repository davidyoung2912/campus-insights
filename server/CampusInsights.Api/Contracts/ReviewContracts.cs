namespace CampusInsights.Api.Contracts;

// Reviews (expansion batch 3): a page of figures, charts and lists whose rows offer actions. A row key is a record's public GUID or a business code, never an internal key.

public sealed record ReviewSummary(string ReviewCode, string Title, string Subtitle);

public sealed record ReviewOption(string Value, string Label);

/// <summary>One input of an action. <c>Type</c> is TEXT, NUMBER, DATE or CHOICE.</summary>
public sealed record ReviewField(string Key, string Label, string Type, bool Required, IReadOnlyList<ReviewOption>? Options = null, decimal? Min = null, decimal? Max = null);

public sealed record ReviewAction(string ActionCode, string Label, IReadOnlyList<ReviewField> Fields);

/// <summary>An in-app page a row leads to. <c>PaceShiftPoints</c> prefills a what-if scenario.</summary>
public sealed record ReviewLink(string Label, string Route, decimal? PaceShiftPoints = null);

public sealed record ReviewListRow(string RowRef, IReadOnlyDictionary<string, object?> Cells, IReadOnlyList<ReviewAction> Actions, ReviewLink? Link = null);

public sealed record ReviewList(string Key, string Title, IReadOnlyList<TableColumn> Columns, IReadOnlyList<ReviewListRow> Rows, string EmptyMessage, int TotalRows);

/// <summary>A headline figure. A figure without a value is shown as not available, never as 0.</summary>
public sealed record ReviewFigure(string Key, string Label, string Unit, decimal? Value, string? Note = null);

public sealed record ReviewData(string ReviewCode, string Title, DateOnly AsOfDate, IReadOnlyList<ReviewFigure> Figures, IReadOnlyList<ChartWidget> Charts, IReadOnlyList<ReviewList> Lists,
    IReadOnlyList<ReviewAction> Commands, string Basis, Guid? PropertyId = null);

/// <summary><c>PropertyId</c> is the page's property filter, <c>RowRef</c> the row acted on (absent for a page command), <c>Values</c> the action's inputs by field key.</summary>
public sealed record ReviewActionRequest(Guid? PropertyId, string? RowRef, IReadOnlyDictionary<string, string?>? Values);
