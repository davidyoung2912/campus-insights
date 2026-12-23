using System.Text;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>SQL text built only from registry fragments, with every value a parameter. The store adds <c>@userKey</c>, <c>@utc</c> and <c>@asOf</c>.</summary>
public sealed record CompiledQuery(string Sql, IReadOnlyDictionary<string, object> Parameters, ValidSpec Spec, IReadOnlyList<DimensionDef> Keys, IReadOnlyList<string> Parts, bool Money);

/// <summary>
/// ADR-020: assembles hand-written fragments chosen by registry code. Rows roll up at every level and each level is taken with and without the columns
/// (<c>GROUPING SETS</c>), so subtotals are summed by the database from the same rows. Ratios are left to C#.
/// Column names in the result: <c>k0…</c> keys, <c>l0…</c> labels, <c>g0…</c> (1 where that field is rolled up), then one column per part.
/// </summary>
public static class QueryCompiler
{
    public const string CurrencyMin = "CurrencyMin";
    public const string CurrencyMax = "CurrencyMax";

    public static CompiledQuery Compile(ValidSpec spec)
    {
        var dataset = spec.Dataset;
        var date = dataset.DateColumns[spec.Basis];
        var keys = spec.Rows.Concat(spec.Columns).ToList();
        var parts = spec.Measures.SelectMany(m => new[] { m.Part, m.Over }).Where(p => p is not null).Select(p => p!).Distinct(StringComparer.Ordinal).ToList();
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal) { ["from"] = spec.From, ["to"] = spec.To };
        if (parts.Contains("OnTime"))
        {
            parameters["slaCritical"] = FacilitiesParameters.CriticalSlaDays;
            parameters["slaHigh"] = FacilitiesParameters.HighSlaDays;
            parameters["slaMedium"] = FacilitiesParameters.MediumSlaDays;
            parameters["slaLow"] = FacilitiesParameters.LowSlaDays;
        }

        var sql = new StringBuilder("SELECT ");
        for (var i = 0; i < keys.Count; i++) sql.Append($"x.k{i}, x.l{i}, GROUPING(x.k{i}) AS g{i}, ");
        sql.Append(string.Join(", ", parts.Select(p => $"{dataset.Parts[p]} AS [{p}]")));
        var money = dataset.CurrencyColumn is not null && spec.Measures.Any(m => m.Unit == DataScopeRegistry.Currency);
        if (money) sql.Append($", MIN(x.{dataset.CurrencyColumn}) AS {CurrencyMin}, MAX(x.{dataset.CurrencyColumn}) AS {CurrencyMax}");

        sql.Append("\nFROM (\n  SELECT v.*");
        for (var i = 0; i < keys.Count; i++)
            sql.Append($", {keys[i].KeySql.Replace("{date}", date)} AS k{i}, {keys[i].LabelSql.Replace("{date}", date)} AS l{i}");
        sql.Append($"\n  FROM {dataset.FromSql} v\n  WHERE v.{date} BETWEEN @from AND @to");

        for (var i = 0; i < spec.Filters.Count; i++)
        {
            var f = spec.Filters[i];
            // The underscore keeps the names Dapper makes when it expands a list (f1_1, f1_2) apart from another filter's (f11).
            var name = $"f{i}_";
            if (f.Dimension.Kind == DimensionKind.Id)
            {
                var clauses = new List<string>();
                if (f.Ids.Count > 0) { clauses.Add($"v.{f.Dimension.Column} IN @{name}"); parameters[name] = f.Ids; }
                if (f.IncludeUnassigned) clauses.Add($"v.{f.Dimension.Column} IS NULL");
                sql.Append($"\n    AND ({string.Join(" OR ", clauses)})");
            }
            else
            {
                sql.Append($"\n    AND {f.Dimension.KeySql.Replace("{date}", date)} IN @{name}");
                parameters[name] = f.Values;
            }
        }
        sql.Append("\n) x");

        var sets = new List<string>();
        for (var depth = 0; depth <= spec.Rows.Count; depth++)
        {
            var row = Enumerable.Range(0, depth).ToList();
            sets.Add(Set(row));
            if (spec.Columns.Count > 0) sets.Add(Set(row.Concat(Enumerable.Range(spec.Rows.Count, spec.Columns.Count))));
        }
        sql.Append($"\nGROUP BY GROUPING SETS ({string.Join(", ", sets)});");

        return new(sql.ToString(), parameters, spec, keys, parts, money);

        static string Set(IEnumerable<int> indexes) => "(" + string.Join(", ", indexes.Select(i => $"x.k{i}, x.l{i}")) + ")";
    }
}
