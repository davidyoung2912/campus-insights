using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The totals row of a table, declared by the server. Only the columns the builder names are summed, and only over every row of the table: a table cut short (more rows than it carries) gets no
/// totals, and a column with any blank row has no total for it (a blank is not zero). Rates, averages and targets are never named, so they are never summed.
/// </summary>
public static class TableTotals
{
    /// <summary>Marks the columns that are exactly one registry measure, so the client can offer its definition. A code that is not in the registry is a programming error and throws.</summary>
    public static DataTableWidget WithMetrics(DataTableWidget table, params (string Key, string Code)[] codes)
    {
        foreach (var (_, code) in codes) if (!Metrics.MetricRegistry.TryGet(code, out _)) throw new ArgumentException($"{code} is not a registry metric.", nameof(codes));
        var map = codes.ToDictionary(c => c.Key, c => c.Code, StringComparer.Ordinal);
        return table with { Columns = table.Columns.Select(c => map.TryGetValue(c.Key, out var code) ? c with { MetricCode = code } : c).ToList() };
    }

    public static DataTableWidget WithSums(DataTableWidget table, params string[] sumKeys)
    {
        if (table.Rows.Count == 0 || (table.TotalRows is { } n && n != table.Rows.Count)) return table;
        var keys = sumKeys.Where(k => table.Columns.Any(c => c.Key == k)).ToHashSet(StringComparer.Ordinal);
        if (keys.Count == 0) return table;
        var totals = new Dictionary<string, object?>();
        foreach (var key in keys)
        {
            decimal sum = 0m;
            var complete = true;
            foreach (var row in table.Rows)
            {
                if (!row.TryGetValue(key, out var v) || v is null) { complete = false; break; }
                try { sum += Convert.ToDecimal(v, System.Globalization.CultureInfo.InvariantCulture); } catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException) { complete = false; break; }
            }
            totals[key] = complete ? sum : null;
        }
        var columns = table.Columns.Select(c => keys.Contains(c.Key) ? c with { Aggregation = "SUM" } : c).ToList();
        return table with { Columns = columns, Totals = totals };
    }
}
