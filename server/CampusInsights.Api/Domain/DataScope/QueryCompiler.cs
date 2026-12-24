using System.Text;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>SQL text built only from registry fragments, with every value a parameter. The store adds <c>@userKey</c>, <c>@utc</c> and <c>@asOf</c>.</summary>
public sealed record CompiledQuery(string Sql, IReadOnlyDictionary<string, object> Parameters, ValidSpec Spec, IReadOnlyList<DimensionDef> Keys, IReadOnlyList<string> Parts, bool Money)
{
    /// <summary>Parts also summed from the budget or forecast amounts, in columns named <c>cmp_…</c>.</summary>
    public IReadOnlyList<string> CompareParts { get; init; } = [];
}

/// <summary>How many rows of each member hold each value. Columns: <c>k0</c>, <c>l0</c>, <c>Value</c>, <c>Total</c>.</summary>
public sealed record CompiledSpread(string Sql, IReadOnlyDictionary<string, object> Parameters, ValidSpec Spec);

public sealed record CompiledRecords(string Sql, IReadOnlyDictionary<string, object> Parameters, ValidSpec Spec, IReadOnlyList<RecordColumnDef> Columns);

/// <summary>
/// ADR-020: assembles hand-written fragments chosen by registry code. Rows roll up at every level and each level is taken with and without the columns
/// (<c>GROUPING SETS</c>), so subtotals are summed by the database from the same rows. Ratios are left to C#.
/// Column names in the result: <c>k0…</c> keys, <c>l0…</c> labels, <c>g0…</c> (1 where that field is rolled up), then one column per part.
/// </summary>
public static class QueryCompiler
{
    public const string CurrencyMin = "CurrencyMin";
    public const string CurrencyMax = "CurrencyMax";
    public const string ComparePrefix = "cmp_";
    private const string Amount = "{amount}";
    /// <summary>In a snapshot part: the row is of the latest snapshot of its property within the group.</summary>
    public const string Latest = "{latest}";

    /// <summary>
    /// The result column of a snapshot part for one group. "Latest" depends on which time fields the group keeps, so each is summed once over the whole period
    /// (the part's own name) and once within each time field (<c>part@i</c>); the finest time field not rolled up decides.
    /// </summary>
    public static string LatestColumn(IReadOnlyList<DimensionDef> keys, IReadOnlyList<bool> rolled, string part)
    {
        var finest = -1;
        for (var i = 0; i < keys.Count; i++)
            if (keys[i].Kind == DimensionKind.Time && !rolled[i] && (finest < 0 || Fineness(keys[i]) > Fineness(keys[finest]))) finest = i;
        return finest < 0 ? part : $"{part}@{finest}";

        static int Fineness(DimensionDef d) => d.Code == "MONTH" ? 3 : d.Code == "QUARTER" ? 2 : 1;
    }

    public static CompiledQuery Compile(ValidSpec spec) => Build(spec, spec.From, spec.To, 0, 0);

    /// <summary>The same question of the earlier period. Its dates are moved forward before they are grouped or filtered, so its members line up with this period's.</summary>
    public static CompiledQuery CompileEarlier(ValidSpec spec)
    {
        var (from, to, months, days) = spec.Earlier();
        return Build(spec, from, to, months, days);
    }

    private static CompiledQuery Build(ValidSpec spec, DateOnly from, DateOnly to, int shiftMonths, int shiftDays)
    {
        var dataset = spec.Dataset;
        var keys = spec.Rows.Concat(spec.Columns).ToList();
        var parts = spec.Measures.SelectMany(m => new[] { m.Part, m.Over, m.Gap }).Where(p => p is not null).Select(p => p!).Distinct(StringComparer.Ordinal).ToList();
        var compareParts = spec.Compare is DataScopeLens.Budget or DataScopeLens.Forecast ? parts : [];
        var money = dataset.CurrencyColumn is not null && spec.Measures.Any(m => m.Unit == DataScopeRegistry.Currency);

        var timeKeys = dataset.Snapshot ? Enumerable.Range(0, keys.Count).Where(i => keys[i].Kind == DimensionKind.Time).ToList() : [];
        var columns = dataset.Snapshot
            ? parts.SelectMany(p => timeKeys.Select(i => $"{dataset.Parts[p].Replace(Latest, $"x.{dataset.DateColumns[spec.Basis]} = x.m{i}")} AS [{p}@{i}]")
                .Prepend($"{dataset.Parts[p].Replace(Latest, $"x.{dataset.DateColumns[spec.Basis]} = x.mall")} AS [{p}]")).ToList()
            : parts.Select(p => $"{Part(dataset, p, DataScopeLens.Actual)} AS [{p}]")
                .Concat(compareParts.Select(p => $"{Part(dataset, p, spec.Compare!)} AS [{ComparePrefix}{p}]")).ToList();
        if (money) columns.Add($"MIN(x.{dataset.CurrencyColumn}) AS {CurrencyMin}, MAX(x.{dataset.CurrencyColumn}) AS {CurrencyMax}");

        var sets = new List<IReadOnlyList<int>>();
        for (var depth = 0; depth <= spec.Rows.Count; depth++)
        {
            var row = Enumerable.Range(0, depth).ToList();
            sets.Add(row);
            // With two column fields, also by the first alone: its subtotal column.
            for (var across = 1; across <= spec.Columns.Count; across++) sets.Add(row.Concat(Enumerable.Range(spec.Rows.Count, across)).ToList());
        }

        var (sql, parameters) = Assemble(dataset, spec.Basis, keys, columns, spec.Filters, from, to, shiftMonths, shiftDays, sets);
        if (parts.Contains("OnTime"))
        {
            parameters["slaCritical"] = FacilitiesParameters.CriticalSlaDays;
            parameters["slaHigh"] = FacilitiesParameters.HighSlaDays;
            parameters["slaMedium"] = FacilitiesParameters.MediumSlaDays;
            parameters["slaLow"] = FacilitiesParameters.LowSlaDays;
        }
        return new(sql, parameters, spec, keys, parts, money) { CompareParts = compareParts };
    }

    /// <summary>
    /// The beds behind a per-bed figure: by each combination of the place and time fields in the analysis, since a cell's beds depend only on those.
    /// A filter on anything else, such as an account, does not change how many beds there are and is left out.
    /// </summary>
    public static CompiledQuery CompileBeds(ValidSpec spec)
    {
        var beds = DataScopeRegistry.Beds;
        var keys = spec.Rows.Concat(spec.Columns).Select(d => beds.Dimension(d.Code)).Where(d => d is not null).Select(d => d!).ToList();
        var filters = spec.Filters.Where(f => beds.Dimension(f.Dimension.Code) is not null).Select(f => f with { Dimension = beds.Dimension(f.Dimension.Code)! }).ToList();
        var parts = beds.Parts.Keys.ToList();
        // At most five fields, so at most 32 sets.
        var sets = Enumerable.Range(0, 1 << keys.Count)
            .Select(mask => (IReadOnlyList<int>)Enumerable.Range(0, keys.Count).Where(i => (mask & (1 << i)) != 0).ToList()).ToList();
        var (sql, parameters) = Assemble(beds, "MONTH", keys, parts.Select(p => $"{beds.Parts[p]} AS [{p}]").ToList(), filters, spec.From, spec.To, 0, 0, sets);
        return new(sql, parameters, spec, keys, parts, false);
    }

    private static void AppendFilters(StringBuilder sql, Dictionary<string, object> parameters, IReadOnlyList<ValidFilter> filters, Func<string, string> fragment)
    {
        for (var i = 0; i < filters.Count; i++)
        {
            var f = filters[i];
            // The underscore keeps the names Dapper makes when it expands a list (f1_1, f1_2) apart from another filter's (f11).
            var name = $"f{i}_";
            if (f.Dimension.Kind == DimensionKind.Id)
            {
                var column = $"v.{f.Dimension.Column}";
                var clauses = new List<string>();
                if (f.Ids.Count > 0) { clauses.Add($"{column} {(f.Exclude ? "NOT IN" : "IN")} @{name}"); parameters[name] = f.Ids; }
                if (f.IncludeUnassigned) clauses.Add($"{column} IS {(f.Exclude ? "NOT " : "")}NULL");
                var joined = string.Join(f.Exclude ? " AND " : " OR ", clauses);
                // A row with nothing in the field is not one of the members left out, but NOT IN alone would drop it.
                if (f.Exclude && !f.IncludeUnassigned) joined = $"{column} IS NULL OR {joined}";
                sql.Append($"\n    AND ({joined})");
            }
            else
            {
                var key = fragment(f.Dimension.KeySql);
                sql.Append(f.Exclude ? $"\n    AND ({key} IS NULL OR {key} NOT IN @{name})" : $"\n    AND {key} IN @{name}");
                parameters[name] = f.Values;
            }
        }
    }

    public const string ValueColumn = "Value";

    /// <summary>The spread of one figure within each member of a field: the database counts rows per value, and the quartiles are worked out in C#.</summary>
    public static CompiledSpread CompileSpread(ValidSpec spec, DimensionDef field, SpreadDef spread)
    {
        var dataset = spec.Dataset;
        var date = dataset.DateColumns[spec.Basis];
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal) { ["from"] = spec.From, ["to"] = spec.To };
        string Fragment(string text) => text.Replace("{date}", date);

        var sql = new StringBuilder($"SELECT x.k0, x.l0, {spread.Value} AS {ValueColumn}, COUNT_BIG(*) AS {TotalColumn}");
        sql.Append($"\nFROM (\n  SELECT v.*, {Fragment(field.KeySql)} AS k0, {Fragment(field.LabelSql)} AS l0\n  FROM {dataset.FromSql} v\n  WHERE v.{date} BETWEEN @from AND @to");
        AppendFilters(sql, parameters, spec.Filters, Fragment);
        sql.Append($"\n) x\nWHERE {spread.Where}\nGROUP BY x.k0, x.l0, {spread.Value};");
        return new(sql.ToString(), parameters, spec);
    }

    public const string TotalColumn = "Total";
    public const string LinkColumn = "LinkId";

    /// <summary>
    /// The rows behind a figure: the dataset's own rows for the spec's period and filters, narrowed to those that stand behind the measure, with the
    /// count of them all. A snapshot dataset keeps each property's latest snapshot among them, as the figure does.
    /// </summary>
    public static CompiledRecords CompileRecords(ValidSpec spec, RecordsDef records, IReadOnlyList<RecordColumnDef> columns, int take)
    {
        var dataset = spec.Dataset;
        var date = dataset.DateColumns[spec.Basis];
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal) { ["from"] = spec.From, ["to"] = spec.To, ["take"] = take };

        var sql = new StringBuilder("SELECT TOP (@take) COUNT_BIG(*) OVER() AS ").Append(TotalColumn).Append($", x.{records.LinkColumn} AS {LinkColumn}");
        for (var i = 0; i < columns.Count; i++) sql.Append($", {columns[i].Sql} AS c{i}");
        sql.Append("\nFROM (\n  SELECT v.*");
        if (dataset.Snapshot) sql.Append($", MAX(v.{date}) OVER (PARTITION BY v.PropertyId) AS mall");
        sql.Append($"\n  FROM {dataset.FromSql} v\n  WHERE v.{date} BETWEEN @from AND @to");
        AppendFilters(sql, parameters, spec.Filters, text => text.Replace("{date}", date));
        sql.Append("\n) x");

        var where = new List<string>();
        if (dataset.Snapshot) where.Add($"x.{date} = x.mall");
        if (records.Where.TryGetValue(spec.Measures[0].Code, out var behind)) where.Add(behind);
        if (where.Count > 0) sql.Append("\nWHERE ").Append(string.Join(" AND ", where));
        sql.Append($"\nORDER BY {records.OrderSql};");
        return new(sql.ToString(), parameters, spec, columns);
    }

    private static string Part(DatasetDef dataset, string part, string basis) =>
        dataset.AmountColumns.Count == 0 ? dataset.Parts[part] : dataset.Parts[part].Replace(Amount, dataset.AmountColumns[basis]);

    private static (string Sql, Dictionary<string, object> Parameters) Assemble(DatasetDef dataset, string basis, IReadOnlyList<DimensionDef> keys, IReadOnlyList<string> columns,
        IReadOnlyList<ValidFilter> filters, DateOnly from, DateOnly to, int shiftMonths, int shiftDays, IReadOnlyList<IReadOnlyList<int>> sets)
    {
        var date = dataset.DateColumns[basis];
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal) { ["from"] = from, ["to"] = to };
        var shifted = shiftMonths != 0 ? $"DATEADD(MONTH, @shift, v.{date})" : shiftDays != 0 ? $"DATEADD(DAY, @shift, v.{date})" : null;
        if (shifted is not null) parameters["shift"] = shiftMonths != 0 ? shiftMonths : shiftDays;
        string Fragment(string text) => (shifted is null ? text : text.Replace("v.{date}", shifted)).Replace("{date}", date);

        var sql = new StringBuilder("SELECT ");
        for (var i = 0; i < keys.Count; i++) sql.Append($"x.k{i}, x.l{i}, GROUPING(x.k{i}) AS g{i}, ");
        sql.Append(string.Join(", ", columns));

        sql.Append("\nFROM (\n  SELECT v.*");
        for (var i = 0; i < keys.Count; i++)
            sql.Append($", {Fragment(keys[i].KeySql)} AS k{i}, {Fragment(keys[i].LabelSql)} AS l{i}");
        if (dataset.Snapshot)
        {
            // Read after the WHERE, so it is the latest of the rows asked for.
            sql.Append($", MAX(v.{date}) OVER (PARTITION BY v.PropertyId) AS mall");
            for (var i = 0; i < keys.Count; i++)
                if (keys[i].Kind == DimensionKind.Time) sql.Append($", MAX(v.{date}) OVER (PARTITION BY v.PropertyId, {Fragment(keys[i].KeySql)}) AS m{i}");
        }
        sql.Append($"\n  FROM {dataset.FromSql} v\n  WHERE v.{date} BETWEEN @from AND @to");
        AppendFilters(sql, parameters, filters, Fragment);

        sql.Append("\n) x");
        sql.Append($"\nGROUP BY GROUPING SETS ({string.Join(", ", sets.Select(Set))});");
        return (sql.ToString(), parameters);

        static string Set(IReadOnlyList<int> indexes) => "(" + string.Join(", ", indexes.Select(i => $"x.k{i}, x.l{i}")) + ")";
    }
}
