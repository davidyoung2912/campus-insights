using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>What a tool of a family says about itself.</summary>
public sealed record FamilyTool(string Code, string Basis, string? CurrencyCode = null);

public sealed record DueItem(DateOnly Due, string Label);

public sealed record AgedItem(DateOnly Since, decimal? Amount = null);

public sealed record NamedAmount(string Name, decimal Amount);

public sealed record CheckItem(string Label, bool Done);

public sealed record ChangeLine(string Key, string Label, string Unit, decimal? Base);

/// <summary>
/// The shapes most calculating tools share (docs/tool-expansion-plan.md, section 3): a tool is then a catalogue entry, a data reader and one of these. Pure arithmetic over rows already
/// limited to the person's scope. Nothing to count is a figure with no value and a reason, never 0.
/// </summary>
public static partial class ToolCalculators
{
    private static ToolResultData Family(FamilyTool tool, IReadOnlyList<ToolFactData> facts, IReadOnlyList<string> working, ToolTableData? table = null,
        ToolComparisonData? comparison = null, bool hypothetical = false) =>
        new(tool.Code, hypothetical, tool.CurrencyCode, [], facts, comparison, table, working, tool.Basis);

    /// <summary>What is overdue and what falls due within the window, soonest first.</summary>
    public static ToolResultData DueList(FamilyTool tool, DateOnly asOf, int days, IReadOnlyList<DueItem> items)
    {
        var listed = items.Where(i => i.Due <= asOf.AddDays(days)).OrderBy(i => i.Due).ThenBy(i => i.Label, StringComparer.Ordinal).ToList();
        var overdue = listed.Count(i => i.Due < asOf);
        var next = items.Where(i => i.Due >= asOf).Select(i => (int?)(i.Due.DayNumber - asOf.DayNumber)).Min();
        var working = listed.Take(ToolParameters.DeadlineListLimit).Select(i => $"{Day(i.Due)}: {i.Label}{(i.Due < asOf ? " (overdue)" : "")}").ToList();
        if (listed.Count > working.Count) working.Add($"And {listed.Count - working.Count} more.");
        return Family(tool,
        [
            Fact("overdue", "Overdue", "COUNT", items.Count == 0 ? null : overdue),
            Fact("due", $"Due in {days} days", "COUNT", items.Count == 0 ? null : listed.Count - overdue),
            Fact("next", "Next one due in", "DAYS", next),
        ], working);
    }

    /// <summary>Open items by age. <paramref name="edges"/> are the upper ends of the bands in days, ascending; the last band has no end.</summary>
    public static ToolResultData Ageing(FamilyTool tool, DateOnly asOf, IReadOnlyList<int> edges, IReadOnlyList<AgedItem> items)
    {
        var withAmounts = items.Count > 0 && items.All(i => i.Amount is not null);
        var rows = new List<ToolTableRowData>();
        for (var band = 0; band <= edges.Count; band++)
        {
            var from = band == 0 ? 0 : edges[band - 1] + 1;
            var to = band == edges.Count ? int.MaxValue : edges[band];
            var inBand = items.Where(i => asOf.DayNumber - i.Since.DayNumber is var age && age >= from && age <= to).ToList();
            var label = band == edges.Count ? $"Over {from - 1} days" : $"{from} to {to} days";
            var values = new List<decimal?> { inBand.Count };
            if (withAmounts) values.Add(inBand.Sum(i => i.Amount!.Value));
            rows.Add(new($"band{band}", label, "COUNT", values));
        }
        // One unit to a row, so amounts are their own rows.
        if (withAmounts)
            rows = [.. rows.Select(r => r with { Values = [r.Values[0]] }), .. rows.Select(r => new ToolTableRowData($"{r.Key}-amount", $"{r.Label}, amount", "CURRENCY", [r.Values[1]]))];
        return Family(tool,
        [
            Fact("open", "Open items", "COUNT", items.Count == 0 ? null : items.Count),
            Fact("oldest", "Oldest", "DAYS", items.Select(i => (int?)Math.Max(0, asOf.DayNumber - i.Since.DayNumber)).Max()),
        ], [], items.Count == 0 ? null : new ToolTableData("By age", ["Now"], rows));
    }

    /// <summary>How far an actual is from a target, and what each remaining week would have to add.</summary>
    public static ToolResultData GapToTarget(FamilyTool tool, string unit, decimal? actual, decimal? target, decimal? weeksLeft)
    {
        decimal? gap = actual is { } a && target is { } t ? Math.Max(0m, t - a) : null;
        return Family(tool,
        [
            Fact("actual", "Now", unit, actual),
            Fact("target", "Target", unit, target),
            Fact("gap", "Still to go", unit, gap),
            Fact("perWeek", "Needed each week", unit, gap is { } g && weeksLeft is > 0m ? Math.Round(g / weeksLeft.Value, 2) : null, weeksLeft is null ? NoData : ZeroDenominator),
        ], []);
    }

    /// <summary>A total shared as evenly as it goes; any remainder goes to the first parts.</summary>
    public static ToolResultData EvenSplit(FamilyTool tool, int total, int parts)
    {
        var each = parts > 0 ? total / parts : (int?)null;
        var over = parts > 0 ? total % parts : (int?)null;
        return Family(tool,
        [
            Fact("total", "To share", "COUNT", total),
            Fact("each", "Each", "COUNT", each, ZeroDenominator),
            Fact("extra", "Taking one more", "COUNT", over, ZeroDenominator),
        ], [], hypothetical: true);
    }

    /// <summary>Each line moved by the same percentage, beside where it stands.</summary>
    public static ToolResultData PercentChange(FamilyTool tool, decimal percent, IReadOnlyList<ChangeLine> lines) =>
        Family(tool, [], [], comparison: new ToolComparisonData("Now", "With the change",
            lines.Select(l => Line(l.Key, l.Label, l.Unit, l.Base, l.Base is { } b ? Math.Round(b * (1m + percent / 100m), 2) : null)).ToList()), hypothetical: true);

    /// <summary>The share of a total held by the largest <paramref name="top"/> names.</summary>
    public static ToolResultData Concentration(FamilyTool tool, string unit, int top, IReadOnlyList<NamedAmount> rows)
    {
        var ranked = rows.GroupBy(r => r.Name).Select(g => new NamedAmount(g.Key, g.Sum(r => r.Amount)))
            .OrderByDescending(r => r.Amount).ThenBy(r => r.Name, StringComparer.Ordinal).ToList();
        var total = ranked.Sum(r => r.Amount);
        var largest = ranked.Take(top).ToList();
        return Family(tool,
        [
            Fact("total", "Total", unit, ranked.Count == 0 ? null : total),
            Fact("share", $"Held by the largest {top}", "PERCENT", total > 0m ? largest.Sum(r => r.Amount) / total : null, ranked.Count == 0 ? NoData : ZeroDenominator),
        ], [], largest.Count == 0 ? null : new ToolTableData("Largest", ["Amount"], largest.Select((r, i) => new ToolTableRowData($"top{i}", r.Name, unit, [r.Amount])).ToList()));
    }

    /// <summary>What is done and what is still open.</summary>
    public static ToolResultData Checklist(FamilyTool tool, IReadOnlyList<CheckItem> items)
    {
        var done = items.Count(i => i.Done);
        return Family(tool,
        [
            Fact("done", "Done", "COUNT", items.Count == 0 ? null : done),
            Fact("open", "Still open", "COUNT", items.Count == 0 ? null : items.Count - done),
            Fact("share", "Share done", "PERCENT", items.Count == 0 ? null : (decimal)done / items.Count),
        ], items.Where(i => !i.Done).Select(i => $"Open: {i.Label}").ToList());
    }
}
