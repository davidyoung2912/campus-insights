namespace CampusInsights.Api.Contracts;

// Reviews (expansion batch 3): a page of figures, charts and lists whose rows offer actions. A row key is a record's public GUID or a business code, never an internal key.

public sealed record ReviewSummary(string ReviewCode, string Title, string Subtitle);

public sealed record ReviewOption(string Value, string Label);

/// <summary>One input of an action. <c>Type</c> is TEXT, NUMBER, DATE or CHOICE.</summary>
public sealed record ReviewField(string Key, string Label, string Type, bool Required, IReadOnlyList<ReviewOption>? Options = null, decimal? Min = null, decimal? Max = null);

/// <summary><c>Bulk</c> says one set of inputs may be applied to many rows at once; an approval never may.</summary>
public sealed record ReviewAction(string ActionCode, string Label, IReadOnlyList<ReviewField> Fields, bool Bulk = false);

/// <summary>An in-app page a row leads to. <c>PaceShiftPoints</c> prefills a what-if scenario.</summary>
public sealed record ReviewLink(string Label, string Route, decimal? PaceShiftPoints = null);

/// <summary><c>Queues</c> are the work lists the row belongs to: MINE, APPROVAL, DUE_WEEK and NOTHING_OPEN.</summary>
public sealed record ReviewListRow(string RowRef, IReadOnlyDictionary<string, object?> Cells, IReadOnlyList<ReviewAction> Actions, ReviewLink? Link = null, IReadOnlyList<string>? Queues = null);

public sealed record ReviewList(string Key, string Title, IReadOnlyList<TableColumn> Columns, IReadOnlyList<ReviewListRow> Rows, string EmptyMessage, int TotalRows);

/// <summary>A headline figure. A figure without a value is shown as not available, never as 0.</summary>
public sealed record ReviewFigure(string Key, string Label, string Unit, decimal? Value, string? Note = null);

public sealed record ReviewData(string ReviewCode, string Title, DateOnly AsOfDate, IReadOnlyList<ReviewFigure> Figures, IReadOnlyList<ChartWidget> Charts, IReadOnlyList<ReviewList> Lists,
    IReadOnlyList<ReviewAction> Commands, string Basis, Guid? PropertyId = null, ReviewPicker? Picker = null);

/// <summary>One choice that changes what a whole page shows, sent back as a query value of the same name.</summary>
public sealed record ReviewPicker(string Key, string Label, string Selected, IReadOnlyList<ReviewOption> Options);

/// <summary><c>PropertyId</c> is the page's property filter, <c>RowRef</c> the row acted on (absent for a page command), <c>Values</c> the action's inputs by field key.</summary>
public sealed record ReviewActionRequest(Guid? PropertyId, string? RowRef, IReadOnlyDictionary<string, string?>? Values);

public sealed record ReviewBulkRequest(Guid? PropertyId, IReadOnlyList<string>? RowRefs, IReadOnlyDictionary<string, string?>? Values);

public sealed record ReviewBulkResult(string RowRef, bool Done, string Message);

public sealed record ReviewBulkData(IReadOnlyList<ReviewBulkResult> Results, ReviewData Review);

public sealed record ReviewHistoryEntry(string Status, string Label, string ByName, DateOnly Date, string? Note);

public sealed record ReviewRecordLineData(Guid LineId, string Description, decimal Amount);

/// <summary>A document held elsewhere, named by its reference code. Never a file or a link.</summary>
public sealed record ReviewEvidenceData(string Title, string ReferenceCode, string AddedByName);

/// <summary>A state a record of this kind can be in, in order. <c>Current</c> is where this record is.</summary>
public sealed record ReviewStage(string Status, string Label, bool Current);

/// <summary><c>CanAdd</c>: the caller may add or remove lines and evidence while the record is live.</summary>
public sealed record ReviewRecordDetail(Guid RecordId, string Title, string Status, IReadOnlyList<ReviewStage> Stages, IReadOnlyList<ReviewRecordLineData> Lines, decimal? LinesTotal,
    IReadOnlyList<ReviewEvidenceData> Evidence, IReadOnlyList<ReviewHistoryEntry> History, bool CanAdd, ChartWidget? LinesChart = null);

/// <summary>The records about one listed row, the newest first. A row with none has an empty list.</summary>
public sealed record ReviewRowDetail(string RowRef, IReadOnlyList<ReviewRecordDetail> Records);

public sealed record ReviewLineRequest(string? Description, decimal? Amount);

public sealed record ReviewEvidenceRequest(string? Title, string? ReferenceCode);
