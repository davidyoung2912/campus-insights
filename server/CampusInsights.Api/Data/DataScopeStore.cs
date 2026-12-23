using System.Globalization;
using CampusInsights.Api.Domain.DataScope;
using Dapper;

namespace CampusInsights.Api.Data;

public interface IDataScopeStore
{
    /// <summary>Runs a compiled query. Scope is inside the dataset's SQL function, so the caller's key and the two clocks are bound here and nowhere else.</summary>
    Task<IReadOnlyList<GroupRow>> QueryAsync(CompiledQuery query, long userKey, DateTime nowUtc, CancellationToken ct);
    Task<int> PropertiesInScopeAsync(long userKey, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperDataScopeStore(IDbConnectionFactory db) : IDataScopeStore
{
    public async Task<IReadOnlyList<GroupRow>> QueryAsync(CompiledQuery query, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        var p = new DynamicParameters();
        p.Add("userKey", userKey);
        p.Add("utc", nowUtc);
        p.Add("asOf", query.Spec.AsOfDate.ToDateTime(TimeOnly.MinValue));
        foreach (var (name, value) in query.Parameters)
            p.Add(name, value is DateOnly d ? d.ToDateTime(TimeOnly.MinValue) : value);

        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync(new CommandDefinition(query.Sql, p, commandTimeout: DataScopeLimits.QueryTimeoutSeconds, cancellationToken: ct));
        return rows.Select(r => Read((IDictionary<string, object?>)r, query)).ToList();
    }

    public async Task<int> PropertiesInScopeAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.fnAllowedProperty(@userKey, @nowUtc) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.IsActive = 1
            """, new { userKey, nowUtc }, cancellationToken: ct));
    }

    private static GroupRow Read(IDictionary<string, object?> row, CompiledQuery query)
    {
        var n = query.Keys.Count;
        var keys = new string?[n];
        var labels = new string?[n];
        var rolled = new bool[n];
        for (var i = 0; i < n; i++)
        {
            keys[i] = row[$"k{i}"] as string;
            labels[i] = row[$"l{i}"] as string;
            rolled[i] = Convert.ToInt32(row[$"g{i}"], CultureInfo.InvariantCulture) == 1;
        }
        var parts = query.Parts.ToDictionary(p => p, p =>
        {
            var column = query.Spec.Dataset.Snapshot ? QueryCompiler.LatestColumn(query.Keys, rolled, p) : p;
            return row[column] is { } v and not DBNull ? Convert.ToDecimal(v, CultureInfo.InvariantCulture) : 0;
        }, StringComparer.Ordinal);
        var min = query.Money ? row[QueryCompiler.CurrencyMin] as string : null;
        var max = query.Money ? row[QueryCompiler.CurrencyMax] as string : null;
        // NULL on the budget or forecast side means there is no line there, so the part is left out rather than read as 0.
        var compare = query.CompareParts.Count == 0 ? null : query.CompareParts
            .Where(p => row[QueryCompiler.ComparePrefix + p] is not (null or DBNull))
            .ToDictionary(p => p, p => Convert.ToDecimal(row[QueryCompiler.ComparePrefix + p], CultureInfo.InvariantCulture), StringComparer.Ordinal);
        return new(keys, labels, rolled, parts, min != max, min, compare);
    }
}
