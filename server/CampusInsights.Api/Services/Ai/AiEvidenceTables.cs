using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Ai;

/// <summary>
/// One row of evidence beside an answer: what it is about, the figure, what it is set against and a note. <c>Label</c> is KNOWN (calculated by the API) or INDICATED (a measured relationship that fits an
/// explanation, never a cause); code sets it, the model never does. <c>Route</c> is an in-app route built from a public id, or null.
/// </summary>
public sealed record AiEvidenceRow(string Label, string Item, string Value, string? Against, string? Note, string? Route, decimal? Number = null);

/// <summary>A small table of evidence rows built by a tool from the numbers it returned. The model neither writes nor edits it.</summary>
public sealed record AiEvidenceTable(string Title, string? Basis, IReadOnlyList<AiEvidenceRow> Rows);

public static class EvidenceRows
{
    /// <summary>The most tables and rows beside one answer.</summary>
    public const int MaxTables = 3;

    public static AiEvidenceTable Table(string title, string? basis, IEnumerable<AiEvidenceRow> rows) => new(title, basis, rows.Take(AiLimits.ListLimit + 2).ToList());

    public static AiEvidenceRow Known(string item, string value, string? against = null, string? note = null, Guid? propertyId = null, decimal? number = null) =>
        new(EvidenceLabels.Known, item, value, against, note, propertyId is { } id ? DashboardBuilder.PropertyRoutePrefix + id.ToString("D") : null, number);

    public static AiEvidenceRow Indicated(string item, string value, string? against = null, string? note = null, decimal? number = null) => new(EvidenceLabels.Indicated, item, value, against, note, null, number);
}
