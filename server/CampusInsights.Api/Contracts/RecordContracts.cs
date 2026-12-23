namespace CampusInsights.Api.Contracts;

/// <summary>One record and what the domains hold about it. A section the caller may not read is not in the list.</summary>
public sealed record RecordData(string Kind, string KindLabel, Guid RecordId, string Title, string? Subtitle, Guid? PropertyId, string? PropertyName, string ThreadSubjectType,
    IReadOnlyList<RecordFact> Facts, IReadOnlyList<RecordSection> Sections, IReadOnlyList<RecordMoment> Timeline, IReadOnlyList<RecordOpenItem> OpenItems, IReadOnlyList<RecordLink> Links);

/// <summary>Format is TEXT, NUMBER, MONEY, DATE or PERCENT (a ratio). Exactly the value matching it is set, or none when unknown.</summary>
public sealed record RecordValue(string? Text, decimal? Number, DateOnly? Date);

public sealed record RecordFact(string Label, string Format, RecordValue Value, string? Route);

public sealed record RecordColumn(string Label, string Format);

public sealed record RecordRow(IReadOnlyList<RecordValue> Cells, string? Route);

/// <summary>Rows are the first <c>Rows.Count</c> of <c>Total</c>.</summary>
public sealed record RecordSection(string Code, string Title, IReadOnlyList<RecordColumn> Columns, IReadOnlyList<RecordRow> Rows, int Total);

public sealed record RecordMoment(DateOnly Date, string Text);

public sealed record RecordOpenItem(string Kind, string Title, string Status, string Route);

public sealed record RecordLink(string Label, string Route);
