namespace CampusInsights.Api.Domain.DataScope;

/// <summary>One group as the database returned it: a key and label per field (null where rolled up), and its summed parts.</summary>
/// <summary><c>CompareParts</c> are the same parts on what the result is set against; a part with no line there is absent.</summary>
public sealed record GroupRow(IReadOnlyList<string?> Keys, IReadOnlyList<string?> Labels, IReadOnlyList<bool> Rolled, IReadOnlyDictionary<string, decimal> Parts, bool MixedCurrency = false, string? CurrencyCode = null,
    IReadOnlyDictionary<string, decimal>? CompareParts = null);

public sealed record Member(string Key, string Label);
/// <summary>A figure in one cell. Null value with a reason is UNAVAILABLE, never 0; the parts are kept so a ratio can be explained.</summary>
public sealed record Cell(decimal? Value, decimal? Numerator = null, decimal? Denominator = null, string? Reason = null,
    decimal? Compare = null, decimal? CompareNumerator = null, decimal? CompareDenominator = null, decimal? Change = null, decimal? ChangePercent = null);
/// <summary>A row of the tree, in display order. <c>Depth</c> 1 is the first row field. <c>Cells</c> is one list of figures per column.</summary>
public sealed record ResultRow(int Depth, IReadOnlyList<Member> Path, bool IsOther, IReadOnlyList<IReadOnlyList<Cell>> Cells, IReadOnlyList<Cell> Total);
/// <summary>A subtotal column is one member of the first column field across all of the second; its path holds that member only.</summary>
public sealed record ResultColumn(IReadOnlyList<Member> Path, bool IsOther, bool IsSubtotal = false);
public sealed record ShapedResult(IReadOnlyList<ResultColumn> Columns, IReadOnlyList<ResultRow> Rows, IReadOnlyList<IReadOnlyList<Cell>> ColumnTotals,
    IReadOnlyList<Cell> GrandTotal, bool RowsTruncated, bool ColumnsTruncated, bool HasData, string? CurrencyCode, int RowsLeftOut = 0);

/// <summary>Turns groups into a row tree and columns. Ratios are computed here, once, from summed parts; "Other" sums the parts of what it folds.</summary>
public static class ResultShaper
{
    public const string OtherKey = "other";
    public const string NoValue = "ZeroDenominator";
    public const string NoData = "NoData";
    public const string MixedCurrency = "MixedCurrency";

    private sealed class Sums
    {
        public readonly Dictionary<string, decimal> Parts = new(StringComparer.Ordinal);
        public readonly Dictionary<string, decimal> Compare = new(StringComparer.Ordinal);
        public bool Mixed;
        public string? Currency;
        public void Add(Sums other)
        {
            foreach (var (k, v) in other.Parts) Parts[k] = Parts.GetValueOrDefault(k) + v;
            foreach (var (k, v) in other.Compare) Compare[k] = Compare.GetValueOrDefault(k) + v;
            Mixed |= other.Mixed || (Currency is not null && other.Currency is not null && Currency != other.Currency);
            Currency ??= other.Currency;
        }
    }

    private sealed class Node(Member? member, int depth)
    {
        public readonly Member? Member = member;
        public readonly int Depth = depth;
        public readonly Dictionary<string, Node> Children = new(StringComparer.Ordinal);
        /// <summary>By column id; "" is the total across columns.</summary>
        public readonly Dictionary<string, Sums> ByColumn = new(StringComparer.Ordinal);
        public bool IsOther;
        public int Count => 1 + Children.Values.Sum(c => c.Count);
    }

    /// <summary>Puts the earlier period's groups beside this period's. A group found in only one of them is kept.</summary>
    public static IReadOnlyList<GroupRow> Merge(IEnumerable<GroupRow> current, IEnumerable<GroupRow> earlier)
    {
        static string Id(GroupRow g) => string.Join('\x1f', g.Rolled.Select((rolled, i) => rolled ? "\x1e" : g.Keys[i] ?? DataScopeRegistry.Unassigned));
        var merged = current.ToDictionary(Id, StringComparer.Ordinal);
        foreach (var e in earlier)
        {
            var id = Id(e);
            merged[id] = merged.TryGetValue(id, out var now)
                ? now with { CompareParts = e.Parts, MixedCurrency = now.MixedCurrency || e.MixedCurrency || (now.CurrencyCode is not null && e.CurrencyCode is not null && now.CurrencyCode != e.CurrencyCode) }
                : e with { Parts = new Dictionary<string, decimal>(), CompareParts = e.Parts };
        }
        return merged.Values.ToList();
    }

    /// <summary>
    /// How a comparison reads a group with nothing on the other side. A budget with no line is unknown. A period with no rows is a true 0, unless the whole earlier
    /// period is empty, which means the data does not reach back that far.
    /// </summary>
    private enum Against { Nothing, Basis, Period, NoPeriod }

    public static ShapedResult Shape(ValidSpec spec, IEnumerable<GroupRow> groups)
    {
        groups = groups.ToList();
        var against = spec.Compare is null ? Against.Nothing : !spec.ComparesPeriods ? Against.Basis
            : groups.Any(g => g.CompareParts?.Values.Any(v => v != 0) == true) ? Against.Period : Against.NoPeriod;
        var rowCount = spec.Rows.Count;
        var colCount = spec.Columns.Count;
        var root = new Node(null, 0);
        var columns = new Dictionary<string, IReadOnlyList<Member>>(StringComparer.Ordinal);
        var hasData = false;

        foreach (var g in groups)
        {
            var depth = 0;
            while (depth < rowCount && !g.Rolled[depth]) depth++;
            var node = root;
            for (var i = 0; i < depth; i++)
            {
                var key = g.Keys[i] ?? DataScopeRegistry.Unassigned;
                if (!node.Children.TryGetValue(key, out var child)) node.Children[key] = child = new(new(key, g.Labels[i] ?? "Unassigned"), i + 1);
                node = child;
            }
            var column = "";
            if (colCount > 0 && !g.Rolled[rowCount])
            {
                var across = 1;
                while (across < colCount && !g.Rolled[rowCount + across]) across++;
                var path = Enumerable.Range(rowCount, across).Select(i => new Member(g.Keys[i] ?? DataScopeRegistry.Unassigned, g.Labels[i] ?? "Unassigned")).ToList();
                column = string.Join('\x1f', path.Select(m => m.Key));
                columns[column] = path;
            }
            var sums = new Sums { Mixed = g.MixedCurrency, Currency = g.CurrencyCode };
            foreach (var (k, v) in g.Parts) sums.Parts[k] = v;
            foreach (var (k, v) in g.CompareParts ?? new Dictionary<string, decimal>()) sums.Compare[k] = v;
            node.ByColumn[column] = sums;
            hasData |= sums.Parts.Values.Any(v => v != 0) || sums.Compare.Values.Any(v => v != 0);
        }

        var (shownColumns, columnsTruncated) = FoldColumns(spec, root, columns);
        var (rowsTruncated, rowsLeftOut) = FoldRows(spec, root);

        var rows = new List<ResultRow>();
        Walk(spec, root, [], shownColumns, rows, against);
        var currency = root.ByColumn.GetValueOrDefault("") is { Mixed: false } total ? total.Currency : null;
        return new(
            shownColumns.Select(c => new ResultColumn(c.Path, c.Id == OtherKey, IsSubtotal(spec, c.Id, c.Path))).ToList(),
            rows,
            shownColumns.Select(c => (IReadOnlyList<Cell>)Cells(spec, root.ByColumn.GetValueOrDefault(c.Id), against)).ToList(),
            Cells(spec, root.ByColumn.GetValueOrDefault(""), against),
            rowsTruncated, columnsTruncated, hasData, currency, rowsLeftOut);
    }

    private static bool IsSubtotal(ValidSpec spec, string id, IReadOnlyList<Member> path) => id != OtherKey && path.Count < spec.Columns.Count;

    private static (List<(string Id, IReadOnlyList<Member> Path)>, bool) FoldColumns(ValidSpec spec, Node root, Dictionary<string, IReadOnlyList<Member>> columns)
    {
        var chronological = spec.Columns.Count > 0 && spec.Columns[0].Kind == DimensionKind.Time;
        var all = columns.Select(c => (Id: c.Key, Path: c.Value)).ToList();
        var subtotals = all.Where(c => IsSubtotal(spec, c.Id, c.Path)).ToDictionary(c => c.Path[0].Key, StringComparer.Ordinal);
        var ordered = all.Where(c => !IsSubtotal(spec, c.Id, c.Path)).ToList();
        int ByValue(string a, string b) => Compare(Value(spec.SortMeasure, root.ByColumn.GetValueOrDefault(a)), Value(spec.SortMeasure, root.ByColumn.GetValueOrDefault(b)), true);
        ordered.Sort((a, b) =>
        {
            // With two fields the columns of one first member stay together, so its subtotal can follow them.
            if (spec.Columns.Count > 1 && a.Path[0].Key != b.Path[0].Key)
            {
                var first = chronological ? 0 : ByValue(a.Path[0].Key, b.Path[0].Key);
                return first != 0 ? first : string.CompareOrdinal(a.Path[0].Key, b.Path[0].Key);
            }
            var n = chronological || (spec.Columns.Count > 1 && spec.Columns[1].Kind == DimensionKind.Time) ? 0 : ByValue(a.Id, b.Id);
            return n != 0 ? n : string.CompareOrdinal(a.Id, b.Id);
        });
        if (ordered.Count <= DataScopeLimits.MaxColumns)
        {
            if (subtotals.Count == 0) return (ordered, false);
            return (ordered.GroupBy(c => c.Path[0].Key, StringComparer.Ordinal)
                .SelectMany(g => subtotals.TryGetValue(g.Key, out var sum) ? g.Append(sum) : g).ToList(), false);
        }

        // Cut columns get no subtotals: a subtotal would count columns that are not shown beside it.
        Drop(root, subtotals.Values.Select(c => c.Id).ToList());

        // Time keeps the latest periods; anything else keeps the largest. The rest become one "Other" column.
        var keep = DataScopeLimits.MaxColumns - 1;
        var kept = chronological ? ordered.TakeLast(keep).ToList() : ordered.Take(keep).ToList();
        var folded = ordered.Select(c => c.Id).Except(kept.Select(c => c.Id)).ToList();
        Fold(root, folded);
        // Positions at different times cannot be added up, so the columns left out of a snapshot by time are only left out.
        if (spec.Dataset.Snapshot && spec.Columns.Any(d => d.Kind == DimensionKind.Time)) return (kept, true);
        kept.Add((OtherKey, [new Member(OtherKey, "Other")]));
        return (kept, true);

        static void Drop(Node node, List<string> ids)
        {
            foreach (var id in ids) node.ByColumn.Remove(id);
            foreach (var child in node.Children.Values) Drop(child, ids);
        }

        static void Fold(Node node, List<string> ids)
        {
            var other = new Sums();
            var any = false;
            foreach (var id in ids)
                if (node.ByColumn.Remove(id, out var s)) { other.Add(s); any = true; }
            if (any) node.ByColumn[OtherKey] = other;
            foreach (var child in node.Children.Values) Fold(child, ids);
        }
    }

    /// <summary>Applies the figure filters, Top and the row limit to the first row field. What is left out is summed into one "Other" row, so the rows still add up
    /// and totals do not change. Also returns how many members the figure filters left out.</summary>
    private static (bool Truncated, int LeftOut) FoldRows(ValidSpec spec, Node root)
    {
        if (spec.Rows.Count == 0) return (false, 0);
        var all = Sorted(spec, root, 0);
        var members = spec.Keep is { Count: > 0 } keeps ? all.Where(m => keeps.All(k => k.Matches(Value(k.Measure, m.ByColumn.GetValueOrDefault(""))))).ToList() : all;
        var leftOut = all.Count - members.Count;
        var kept = new List<Node>();
        var used = 0;
        var truncated = false;
        foreach (var m in members)
        {
            if (spec.Top is { } top && kept.Count == top) break;
            if (used + m.Count > DataScopeLimits.MaxRows - 1)
            {
                // A first member larger than the limit is still shown, without its detail.
                truncated = true;
                if (kept.Count == 0) { m.Children.Clear(); kept.Add(m); }
                break;
            }
            used += m.Count;
            kept.Add(m);
        }
        if (kept.Count == all.Count) return (truncated, leftOut);

        var other = new Node(new(OtherKey, "Other"), 1) { IsOther = true };
        foreach (var m in all.Except(kept))
        {
            foreach (var (column, sums) in m.ByColumn)
            {
                if (!other.ByColumn.TryGetValue(column, out var into)) other.ByColumn[column] = into = new();
                into.Add(sums);
            }
            root.Children.Remove(m.Member!.Key);
        }
        if (!(spec.Dataset.Snapshot && spec.Rows[0].Kind == DimensionKind.Time)) root.Children[OtherKey] = other;
        // Top is what the person asked for; only the row limit counts as truncation.
        return (truncated, leftOut);
    }

    private static List<Node> Sorted(ValidSpec spec, Node parent, int level)
    {
        var chronological = spec.Rows[level].Kind == DimensionKind.Time && !spec.SortByMeasure;
        var list = parent.Children.Values.ToList();
        list.Sort((a, b) =>
        {
            if (a.IsOther != b.IsOther) return a.IsOther ? 1 : -1;
            var n = chronological ? 0 : Compare(Value(spec.SortMeasure, a.ByColumn.GetValueOrDefault("")), Value(spec.SortMeasure, b.ByColumn.GetValueOrDefault("")), spec.Descending);
            return n != 0 ? n : string.CompareOrdinal(a.Member!.Key, b.Member!.Key);
        });
        return list;
    }

    /// <summary>Unavailable values sort last in both directions.</summary>
    private static int Compare(decimal? a, decimal? b, bool descending) =>
        a is null || b is null ? (a is null ? 1 : 0) - (b is null ? 1 : 0) : descending ? b.Value.CompareTo(a.Value) : a.Value.CompareTo(b.Value);

    private static void Walk(ValidSpec spec, Node node, List<Member> path, List<(string Id, IReadOnlyList<Member> Path)> columns, List<ResultRow> rows, Against against)
    {
        if (node.Depth >= spec.Rows.Count) return;
        foreach (var child in Sorted(spec, node, node.Depth))
        {
            var here = path.Append(child.Member!).ToList();
            rows.Add(new(child.Depth, here, child.IsOther, columns.Select(c => (IReadOnlyList<Cell>)Cells(spec, child.ByColumn.GetValueOrDefault(c.Id), against)).ToList(), Cells(spec, child.ByColumn.GetValueOrDefault(""), against)));
            Walk(spec, child, here, columns, rows, against);
        }
    }

    private static List<Cell> Cells(ValidSpec spec, Sums? sums, Against against) => spec.Measures.Select(m => Compared(m, sums, CellFor(m, sums), against)).ToList();

    private static Cell Compared(MeasureDef m, Sums? sums, Cell cell, Against against)
    {
        if (against is Against.Nothing or Against.NoPeriod || cell.Reason == MixedCurrency) return cell;
        decimal? Part(string part) => sums is not null && sums.Compare.TryGetValue(part, out var v) ? (decimal?)v : against == Against.Period ? 0m : null;
        var part = m.Gap is not null && sums?.Compare.GetValueOrDefault(m.Gap) > 0 ? null : Part(m.Part);
        var over = m.Over is null ? null : Part(m.Over);
        var compare = m.Over is null ? part : part is null || over is null or 0 ? null : part / over;
        var change = cell.Value - compare;
        return cell with
        {
            Compare = compare,
            CompareNumerator = m.Over is null ? null : part,
            CompareDenominator = over,
            Change = change,
            // A change in a percentage is read in points, not as a percentage of a percentage.
            ChangePercent = m.Unit == DataScopeRegistry.Percent || compare is null or 0 ? null : change / Math.Abs(compare.Value),
        };
    }

    private static decimal? Value(MeasureDef measure, Sums? sums) => CellFor(measure, sums).Value;

    private static Cell CellFor(MeasureDef m, Sums? sums)
    {
        // No group means nothing happened there: a count or amount is a true 0, a ratio has no value.
        if (m.Unit == DataScopeRegistry.Currency && sums is { Mixed: true }) return new(null, Reason: MixedCurrency);
        if (m.Gap is not null && sums?.Parts.GetValueOrDefault(m.Gap) > 0) return new(null, Reason: NoData);
        var part = sums?.Parts.GetValueOrDefault(m.Part) ?? 0;
        if (m.Over is null) return new(part);
        var over = sums?.Parts.GetValueOrDefault(m.Over) ?? 0;
        return over == 0 ? new(null, part, over, sums is null ? NoData : NoValue) : new(part / over, part, over);
    }
}
