namespace CampusInsights.Api.Domain.DataScope;

/// <summary>Beds by one combination of place and time members: the sum over months of each month's beds, and the number of months.</summary>
public sealed record BedSum(decimal Rentable, decimal Occupied, decimal Months);

/// <summary>
/// Re-expresses a shaped result: share of total, rank, running total, index or per bed. Every figure is worked out here from the server's own sums, and the figure it came
/// from is kept as the numerator so it can be shown. Where a lens has no meaning for a cell (a rank of a total, "Other") there is no value, never a 0.
/// </summary>
public static class Lenses
{
    public const string NotApplicable = "NotApplicable";
    public const string Number = "NUMBER";

    /// <summary>The figure as the lens shows it. It no longer is the certified metric, so it names none.</summary>
    public static MeasureDef Describe(string? lens, MeasureDef m) => lens switch
    {
        DataScopeLens.Share => m with { Label = $"{m.Label}, share of total", Unit = DataScopeRegistry.Percent, MetricCode = null },
        DataScopeLens.Rank => m with { Label = $"{m.Label}, rank", Unit = DataScopeRegistry.Count, MetricCode = null, Better = "NONE" },
        DataScopeLens.Running => m with { Label = $"{m.Label}, running total", MetricCode = null },
        DataScopeLens.Index => m with { Label = $"{m.Label}, first period = 100", Unit = Number, MetricCode = null },
        DataScopeLens.PerBed => m with { Label = $"{m.Label} per bed", MetricCode = null },
        DataScopeLens.PerOccupiedBed => m with { Label = $"{m.Label} per occupied bed", MetricCode = null },
        _ => m,
    };

    public static string BedKey(IEnumerable<(string Field, string Key)> members) => string.Join('|', members.Select(m => $"{m.Field}={m.Key}").Order(StringComparer.Ordinal));

    public static ShapedResult Apply(ValidSpec spec, ShapedResult result, IReadOnlyDictionary<string, BedSum>? beds = null) => spec.Lens switch
    {
        DataScopeLens.Share => Share(result),
        DataScopeLens.Rank => Rank(result),
        DataScopeLens.Running => Series(spec, result, running: true),
        DataScopeLens.Index => Series(spec, result, running: false),
        DataScopeLens.PerBed or DataScopeLens.PerOccupiedBed => Reorder(spec, PerBed(spec, result, beds ?? new Dictionary<string, BedSum>())),
        _ => result,
    };

    private static Cell Divided(Cell cell, decimal? by, decimal times = 1) =>
        cell.Value is not { } v ? cell : by is null or 0 ? new(null, v, by, ResultShaper.NoValue) : new(v / by.Value * times, v, by);

    private static ShapedResult Share(ShapedResult r)
    {
        IReadOnlyList<Cell> Of(IReadOnlyList<Cell> cells, IReadOnlyList<Cell> totals) => cells.Select((c, i) => Divided(c, totals[i].Value)).ToList();
        return r with
        {
            Rows = r.Rows.Select(row => row with { Cells = row.Cells.Select((cells, c) => Of(cells, r.ColumnTotals[c])).ToList(), Total = Of(row.Total, r.GrandTotal) }).ToList(),
            ColumnTotals = r.ColumnTotals.Select(t => Of(t, r.GrandTotal)).ToList(),
            GrandTotal = Of(r.GrandTotal, r.GrandTotal),
        };
    }

    private static string Parent(ResultRow row) => string.Join('\x1f', row.Path.Take(row.Depth - 1).Select(m => m.Key));

    /// <summary>1 is the largest among the rows under the same parent; equal figures share a rank.</summary>
    private static ShapedResult Rank(ShapedResult r)
    {
        var groups = r.Rows.Where(x => !x.IsOther).GroupBy(x => $"{x.Depth}:{Parent(x)}", StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        Cell Ranked(ResultRow row, Cell cell, Func<ResultRow, Cell> pick)
        {
            if (row.IsOther) return new(null, cell.Value, null, NotApplicable);
            if (cell.Value is not { } v) return cell;
            var siblings = groups[$"{row.Depth}:{Parent(row)}"];
            var values = siblings.Select(x => pick(x).Value).Where(x => x is not null).ToList();
            return new(1 + values.Count(x => x > v), v, values.Count);
        }
        static List<Cell> None(IReadOnlyList<Cell> cells) => cells.Select(c => new Cell(null, c.Value, null, NotApplicable)).ToList();
        return r with
        {
            Rows = r.Rows.Select(row => row with
            {
                Cells = row.Cells.Select((cells, c) => (IReadOnlyList<Cell>)cells.Select((cell, i) => Ranked(row, cell, x => x.Cells[c][i])).ToList()).ToList(),
                Total = row.Total.Select((cell, i) => Ranked(row, cell, x => x.Total[i])).ToList(),
            }).ToList(),
            ColumnTotals = r.ColumnTotals.Select(t => (IReadOnlyList<Cell>)None(t)).ToList(),
            GrandTotal = None(r.GrandTotal),
        };
    }

    /// <summary>One series in time order: a running total, or each period against the first that has a figure.</summary>
    private static List<Cell> Walk(IReadOnlyList<Cell> series, bool running)
    {
        decimal sum = 0;
        var first = series.Select(c => c.Value).FirstOrDefault(v => v is not null and not 0);
        return series.Select(c =>
        {
            if (!running) return Divided(c, first, 100);
            sum += c.Value ?? 0;
            return new Cell(sum, c.Value);
        }).ToList();
    }

    /// <summary>Along time columns when time is the only column field; otherwise down the rows of the outermost time field.</summary>
    private static ShapedResult Series(ValidSpec spec, ShapedResult r, bool running)
    {
        if (spec.Columns.Count == 1 && spec.Columns[0].Kind == DimensionKind.Time)
        {
            // "Other" holds the periods before the ones shown, so it is read first.
            var order = Enumerable.Range(0, r.Columns.Count).OrderBy(c => r.Columns[c].IsOther ? "" : r.Columns[c].Path[0].Key, StringComparer.Ordinal).ToList();
            List<IReadOnlyList<Cell>> Across(IReadOnlyList<IReadOnlyList<Cell>> byColumn)
            {
                var done = byColumn.Select(cells => cells.ToArray()).ToList();
                for (var i = 0; i < spec.Measures.Count; i++)
                {
                    var walked = Walk(order.Select(c => byColumn[c][i]).ToList(), running);
                    for (var n = 0; n < order.Count; n++) done[order[n]][i] = walked[n];
                }
                return done.Select(x => (IReadOnlyList<Cell>)x).ToList();
            }
            return r with { Rows = r.Rows.Select(row => row with { Cells = Across(row.Cells) }).ToList(), ColumnTotals = Across(r.ColumnTotals) };
        }

        var depth = spec.Rows.Select((d, i) => (d, i)).First(x => x.d.Kind == DimensionKind.Time).i + 1;
        var rows = r.Rows.ToList();
        foreach (var group in rows.Select((row, index) => (row, index)).Where(x => x.row.Depth == depth && !x.row.IsOther).GroupBy(x => Parent(x.row), StringComparer.Ordinal).ToList())
        {
            var order = group.OrderBy(x => x.row.Path[^1].Key, StringComparer.Ordinal).ToList();
            var cells = order.Select(x => x.row.Cells.Select(c => c.ToArray()).ToArray()).ToList();
            var totals = order.Select(x => x.row.Total.ToArray()).ToList();
            for (var i = 0; i < spec.Measures.Count; i++)
            {
                for (var c = 0; c < r.Columns.Count; c++)
                {
                    var walked = Walk(cells.Select(x => x[c][i]).ToList(), running);
                    for (var n = 0; n < walked.Count; n++) cells[n][c][i] = walked[n];
                }
                var total = Walk(totals.Select(x => x[i]).ToList(), running);
                for (var n = 0; n < total.Count; n++) totals[n][i] = total[n];
            }
            for (var n = 0; n < order.Count; n++)
                rows[order[n].index] = order[n].row with { Cells = cells[n].Select(x => (IReadOnlyList<Cell>)x).ToList(), Total = totals[n] };
        }
        return r with { Rows = rows };
    }

    /// <summary>A chosen sort follows the figure as shown: per bed can order members differently from the amounts the rows were sorted by.</summary>
    private static ShapedResult Reorder(ValidSpec spec, ShapedResult r)
    {
        if (!spec.SortByMeasure || r.Rows.Count == 0) return r;
        var index = spec.Measures.ToList().FindIndex(m => m.Code == spec.SortMeasure.Code);
        var children = r.Rows.ToLookup(x => $"{x.Depth}:{Parent(x)}", StringComparer.Ordinal);
        var rows = new List<ResultRow>(r.Rows.Count);
        void Add(int depth, string parent)
        {
            var siblings = children[$"{depth}:{parent}"].OrderBy(x => x.IsOther).ThenBy(x => x.Total[index].Value is null);
            foreach (var row in spec.Descending ? siblings.ThenByDescending(x => x.Total[index].Value) : siblings.ThenBy(x => x.Total[index].Value))
            {
                rows.Add(row);
                Add(depth + 1, string.Join('\x1f', row.Path.Select(m => m.Key)));
            }
        }
        Add(1, "");
        return r with { Rows = rows };
    }

    private static ShapedResult PerBed(ValidSpec spec, ShapedResult r, IReadOnlyDictionary<string, BedSum> beds)
    {
        var occupied = spec.Lens == DataScopeLens.PerOccupiedBed;
        IReadOnlyList<Cell> Of(IReadOnlyList<Cell> cells, ResultRow? row, ResultColumn? column)
        {
            decimal? basis = null;
            if (row?.IsOther != true && column?.IsOther != true)
            {
                var members = new List<(string, string)>();
                for (var i = 0; row is not null && i < row.Depth; i++)
                    if (DataScopeRegistry.Beds.Dimension(spec.Rows[i].Code) is not null) members.Add((spec.Rows[i].Code, row.Path[i].Key));
                for (var i = 0; column is not null && i < spec.Columns.Count; i++)
                    if (DataScopeRegistry.Beds.Dimension(spec.Columns[i].Code) is not null) members.Add((spec.Columns[i].Code, column.Path[i].Key));
                // The average of the month-end beds over the months, as the per-bed metrics define it.
                if (beds.TryGetValue(BedKey(members), out var b) && b.Months > 0) basis = (occupied ? b.Occupied : b.Rentable) / b.Months;
            }
            return cells.Select(c => Divided(c, basis)).ToList();
        }
        return r with
        {
            Rows = r.Rows.Select(row => row with { Cells = row.Cells.Select((cells, c) => Of(cells, row, r.Columns[c])).ToList(), Total = Of(row.Total, row, null) }).ToList(),
            ColumnTotals = r.ColumnTotals.Select((t, c) => Of(t, null, r.Columns[c])).ToList(),
            GrandTotal = Of(r.GrandTotal, null, null),
        };
    }
}
