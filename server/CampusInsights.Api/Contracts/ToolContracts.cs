using System.Text.Json;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

public sealed record ToolInputData(string Key, string Label, string Kind, decimal Min, decimal Max, string? Hint, IReadOnlyList<ToolOptionData>? Options = null);

public sealed record ToolData(string Code, string Title, string Summary, IReadOnlyList<string> Permissions, IReadOnlyList<string> Personas, IReadOnlyList<string> Pages,
    IReadOnlyList<ToolInputData> Inputs, int MinProperties, int MaxProperties, IReadOnlyList<string> Choices);

public sealed record ToolListData(int Version, IReadOnlyList<ToolData> Items);

/// <summary>The page's filters (the allow-listed ones), the inputs the person changed, and for a tool that asks, the properties chosen. Public ids only.</summary>
public sealed record ToolRunRequest(Dictionary<string, JsonElement>? Filters, Dictionary<string, decimal>? Inputs, IReadOnlyList<Guid>? PropertyIds, Dictionary<string, string>? Choices = null);

public sealed record ToolOptionData(string Value, string Label);

/// <summary>Something the tool lets the person pick, with what it used. The options hold only what their scope gives.</summary>
public sealed record ToolChooserData(string Key, string Label, string? Selected, IReadOnlyList<ToolOptionData> Options);

/// <summary>The value an input ran with. <see cref="FromPage"/> is false when the person typed it.</summary>
public sealed record ToolInputValueData(string Key, decimal? Value, bool FromPage);

/// <summary>One figure. Without a value it carries the reason, never a 0.</summary>
public sealed record ToolFactData(string Key, string Label, string Unit, decimal? Value, string? Reason);

public sealed record ToolComparisonLineData(string Key, string Label, string Unit, decimal? Base, decimal? Scenario, decimal? Delta);

public sealed record ToolComparisonData(string BaseLabel, string ScenarioLabel, IReadOnlyList<ToolComparisonLineData> Lines);

/// <summary>One measure across the table's columns; a column with no value is null.</summary>
public sealed record ToolTableRowData(string Key, string Label, string Unit, IReadOnlyList<decimal?> Values);

public sealed record ToolTableData(string Caption, IReadOnlyList<string> Columns, IReadOnlyList<ToolTableRowData> Rows);

/// <param name="Summary">The answer in one sentence, where a tool has one.</param>
/// <param name="Draft">Text for the person to edit and copy. It is never saved or sent from here.</param>
public sealed record ToolResultData(string Code, bool Hypothetical, string? CurrencyCode, IReadOnlyList<ToolInputValueData> Inputs, IReadOnlyList<ToolFactData> Facts,
    ToolComparisonData? Comparison, ToolTableData? Table, IReadOnlyList<string> Working, string Basis, string? Summary = null, string? Draft = null,
    IReadOnlyList<ToolChooserData>? Choosers = null);

public static class ToolMapper
{
    public static ToolData Map(ToolSpec t) => new(t.Code, t.Title, t.Summary, t.Permissions, t.Personas, t.Pages,
        t.Inputs.Select(i => new ToolInputData(i.Key, i.Label, i.Kind, i.Min, i.Max, i.Hint, i.Options?.Select(o => new ToolOptionData(o.Value, o.Label)).ToList())).ToList(), t.MinProperties, t.MaxProperties, t.Choices ?? []);
}
