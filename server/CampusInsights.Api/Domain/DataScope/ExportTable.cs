namespace CampusInsights.Api.Domain.DataScope;

/// <summary>A pivot result as a flat table: the row tree as shown (subtotals included), one column per column member and figure, and a grand total.</summary>
public static class DataScopeTable
{
    public static (IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<object?>> Rows) Build(ValidSpec spec, ShapedResult result)
    {
        var measures = spec.Measures.Select(m => Lenses.Describe(spec.Lens, m).Label).ToList();
        var compared = spec.Compare is not null;
        var across = spec.Columns.Count > 0 ? result.Columns : [];

        var headers = spec.Rows.Select(d => d.Label).ToList();
        if (headers.Count == 0) headers.Add("Total");
        var lead = headers.Count;
        void Head(string prefix)
        {
            foreach (var m in measures)
            {
                headers.Add(prefix + m);
                if (compared) { headers.Add(prefix + m + " (set against)"); headers.Add(prefix + m + " (change)"); }
            }
        }
        foreach (var column in across) Head(string.Join(" / ", column.Path.Select(p => p.Label)) + (column.IsSubtotal ? " total: " : ": "));
        Head(across.Count > 0 ? "All: " : "");

        IReadOnlyList<object?> Line(IEnumerable<string?> labels, IEnumerable<IReadOnlyList<Cell>> groups)
        {
            var line = labels.Cast<object?>().ToList();
            while (line.Count < lead) line.Add(null);
            foreach (var cell in groups.SelectMany(g => g))
            {
                line.Add(cell.Value);
                if (compared) { line.Add(cell.Compare); line.Add(cell.Change); }
            }
            return line;
        }

        var rows = new List<IReadOnlyList<object?>>();
        foreach (var row in result.Rows)
            rows.Add(Line(row.Path.Select(p => p.Label), (across.Count > 0 ? row.Cells : []).Append(row.Total)));
        if (spec.Rows.Count > 0 || result.Rows.Count == 0)
            rows.Add(Line(["Grand total"], (across.Count > 0 ? result.ColumnTotals : []).Append(result.GrandTotal)));
        return (headers, rows);
    }
}
