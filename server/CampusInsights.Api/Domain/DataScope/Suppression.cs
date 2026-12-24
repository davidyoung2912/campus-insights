namespace CampusInsights.Api.Domain.DataScope;

/// <summary>
/// Hides small groups in a dataset about people (docs/datascope-plan.md, DS6c). A group of fewer than the minimum has no figures, and enough others are hidden
/// with it that it cannot be worked out by subtracting from a total in the same result, down the rows or across the columns. It does not protect against
/// comparing two different queries, such as with and without a filter. Pure.
/// </summary>
public static class Suppression
{
    public const string SmallGroup = "SmallGroup";
    public const string SizeMeasure = "_SIZE";

    /// <summary>The figure that says how many people's records a cell holds. It is added to a query so that it is summed with the rest, and never returned.</summary>
    public static MeasureDef Size(DatasetDef dataset) => new(SizeMeasure, "Group size", DataScopeRegistry.Count, "NONE", dataset.SizePart!, null, null, "Rows in the group", []);

    /// <summary><paramref name="shaped"/> carries the size as its last figure; the answer does not.</summary>
    public static ShapedResult Apply(ShapedResult shaped, int minimum)
    {
        var rows = shaped.Rows;
        var width = shaped.Columns.Count + 1;
        // Row 0 is the totals row and column 0 the totals column.
        var cells = new List<IReadOnlyList<Cell>[]> { new[] { shaped.GrandTotal }.Concat(shaped.ColumnTotals).ToArray() };
        cells.AddRange(rows.Select(r => new[] { r.Total }.Concat(r.Cells).ToArray()));

        var children = Enumerable.Range(0, cells.Count).Select(_ => new List<int>()).ToArray();
        var last = new List<int> { 0 };
        for (var i = 0; i < rows.Count; i++)
        {
            var depth = rows[i].Depth;
            children[last[depth - 1]].Add(i + 1);
            if (last.Count > depth) last[depth] = i + 1;
            else last.Add(i + 1);
        }

        var size = new decimal[cells.Count, width];
        var hidden = new bool[cells.Count, width];
        for (var r = 0; r < cells.Count; r++)
            for (var c = 0; c < width; c++)
            {
                size[r, c] = cells[r][c][^1].Value ?? 0;
                hidden[r, c] = size[r, c] > 0 && size[r, c] < minimum;
            }

        var lines = new List<((int R, int C) Total, List<(int R, int C)> Parts)>();
        for (var r = 0; r < cells.Count; r++)
        {
            if (children[r].Count > 0)
                for (var c = 0; c < width; c++) lines.Add(((r, c), children[r].Select(child => (child, c)).ToList()));
            // A row's total is the sum of its columns, and also of its subtotal columns, each of which is the sum of its own.
            var leaves = Enumerable.Range(1, width - 1).Where(c => !shaped.Columns[c - 1].IsSubtotal).ToList();
            var subtotals = Enumerable.Range(1, width - 1).Where(c => shaped.Columns[c - 1].IsSubtotal).ToList();
            if (leaves.Count > 0) lines.Add(((r, 0), leaves.Select(c => (r, c)).ToList()));
            if (subtotals.Count > 0) lines.Add(((r, 0), subtotals.Select(c => (r, c)).ToList()));
            foreach (var s in subtotals)
                lines.Add(((r, s), leaves.Where(c => shaped.Columns[c - 1].Path[0].Key == shaped.Columns[s - 1].Path[0].Key).Select(c => (r, c)).ToList()));
        }

        // Only ever hides more, so it ends.
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var (total, parts) in lines)
            {
                var present = parts.Where(p => size[p.R, p.C] > 0).ToList();
                var gone = present.Where(p => hidden[p.R, p.C]).ToList();
                // A hidden total with every part shown is only their sum; a shown total gives away a lone hidden part, or a few hidden parts that add to little.
                var leaks = hidden[total.R, total.C]
                    ? present.Count > 0 && gone.Count == 0
                    : gone.Count == 1 || (gone.Count > 1 && gone.Sum(p => size[p.R, p.C]) < minimum);
                if (!leaks) continue;
                var shown = present.Where(p => !hidden[p.R, p.C]).OrderBy(p => size[p.R, p.C]).ThenBy(p => p.R).ThenBy(p => p.C).ToList();
                var next = shown.Count > 0 ? shown[0] : total;
                hidden[next.R, next.C] = true;
                changed = true;
            }
        }

        IReadOnlyList<Cell> Answer(int r, int c) => cells[r][c].Take(cells[r][c].Count - 1)
            // A ratio over only a few rows says as much about them as a small group would.
            .Select(cell => hidden[r, c] || (cell.Denominator > 0 && cell.Denominator < minimum) ? new Cell(null, Reason: SmallGroup) : cell).ToList();

        // Hidden rows go last among their siblings, so their place in the order says nothing about them.
        var ordered = new List<ResultRow>();
        void Walk(int parent)
        {
            foreach (var i in children[parent].OrderBy(i => hidden[i, 0]).ThenBy(i => hidden[i, 0] ? rows[i - 1].Path[^1].Key : "", StringComparer.Ordinal))
            {
                ordered.Add(rows[i - 1] with { Cells = Enumerable.Range(1, width - 1).Select(c => Answer(i, c)).ToList(), Total = Answer(i, 0) });
                Walk(i);
            }
        }
        Walk(0);

        return shaped with { Rows = ordered, ColumnTotals = Enumerable.Range(1, width - 1).Select(c => Answer(0, c)).ToList(), GrandTotal = Answer(0, 0) };
    }
}
