using CampusInsights.Api.Data;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Tests;

/// <summary>One work order as <c>sem.fnDsWork</c> returns it, for the two fixture properties.</summary>
public sealed record FixtureOrder(Guid PropertyId, string Property, string Category, DateOnly Opened, int? DaysToComplete, decimal Cost);

/// <summary>
/// Stands in for the database: applies the scope and the grouping sets to a few work orders. Facilities (user key 104) sees only Alder House; everyone else both.
/// Filters are applied by the compiled SQL in the real store and are checked in the compiler tests; here only property and category are honoured.
/// </summary>
public sealed class FakeDataScopeStore : IDataScopeStore
{
    public const long FacilitiesUserKey = 104;
    public static readonly Guid Alder = Guid.Parse("a1a1a1a1-0000-0000-0000-000000000001");
    public static readonly Guid Birch = Guid.Parse("b2b2b2b2-0000-0000-0000-000000000002");

    private static readonly FixtureOrder[] Orders =
    [
        new(Alder, "Alder House", "HVAC", new(2026, 11, 1), 2, 100m),
        new(Alder, "Alder House", "HVAC", new(2026, 11, 2), 4, 300m),
        new(Alder, "Alder House", "PLUMBING", new(2026, 11, 3), null, 0m),
        new(Birch, "Birch Hall", "HVAC", new(2026, 11, 4), 12, 500m),
        new(Birch, "Birch Hall", "PLUMBING", new(2026, 11, 5), null, 0m),
    ];

    public List<CompiledQuery> Queries { get; } = [];

    private static IEnumerable<FixtureOrder> Visible(long userKey) => userKey == FacilitiesUserKey ? Orders.Where(o => o.PropertyId == Alder) : Orders;

    public Task<int> PropertiesInScopeAsync(long userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult(userKey == FacilitiesUserKey ? 1 : 2);

    public Task<IReadOnlyList<SpreadRow>> SpreadAsync(CompiledSpread q, long userKey, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SpreadRow>>(Visible(userKey)
            .Where(o => o.DaysToComplete is not null && o.Opened >= q.Spec.From && o.Opened <= q.Spec.To)
            .GroupBy(o => (o.PropertyId, o.Property, Days: o.DaysToComplete!.Value))
            .Select(g => new SpreadRow(g.Key.PropertyId.ToString(), g.Key.Property, g.Key.Days, g.Count())).ToList());

    public List<CompiledRecords> RecordQueries { get; } = [];

    /// <summary>The records behind a work figure: scope, period, property and category filters, and completed or open where the figure says so.</summary>
    public Task<RecordsRead> RecordsAsync(CompiledRecords q, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        RecordQueries.Add(q);
        var spec = q.Spec;
        var measure = spec.Measures[0].Code;
        var rows = Visible(userKey).Where(o => o.Opened >= spec.From && o.Opened <= spec.To
            && spec.Filters.All(f => f.Dimension.Code switch { "PROPERTY" => f.Ids.Contains(o.PropertyId), "CATEGORY" => f.Values.Contains(o.Category), _ => true })
            && (measure != "DAYS" || o.DaysToComplete is not null)).ToList();
        var found = rows.Select(o => new SourceRow(q.Columns.Select(c => c.Label switch
        {
            "Property" => (object?)o.Property,
            "Category" => o.Category,
            "Opened" => o.Opened.ToDateTime(TimeOnly.MinValue),
            "Cost" => o.Cost,
            _ => null,
        }).ToList(), o.PropertyId)).ToList();
        return Task.FromResult(new RecordsRead(found, found.Count));
    }

    public Task<IReadOnlyList<GroupRow>> QueryAsync(CompiledQuery q, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        Queries.Add(q);
        var spec = q.Spec;
        var rows = Visible(userKey).Where(o => o.Opened >= spec.From && o.Opened <= spec.To && spec.Filters.All(f => f.Dimension.Code switch
        {
            "PROPERTY" => f.Ids.Contains(o.PropertyId),
            "CATEGORY" => f.Values.Contains(o.Category),
            _ => true,
        })).ToList();

        var result = new List<GroupRow>();
        for (var depth = 0; depth <= spec.Rows.Count; depth++)
        {
            var rowFields = Enumerable.Range(0, depth).ToList();
            var sets = new List<List<int>> { rowFields };
            if (spec.Columns.Count > 0) sets.Add(rowFields.Concat(Enumerable.Range(spec.Rows.Count, spec.Columns.Count)).ToList());
            foreach (var set in sets)
            {
                foreach (var group in rows.GroupBy(o => string.Join('|', set.Select(i => Field(q.Keys[i], o).Key))))
                {
                    var first = group.First();
                    result.Add(new(
                        q.Keys.Select((d, i) => set.Contains(i) ? Field(d, first).Key : null).ToList(),
                        q.Keys.Select((d, i) => set.Contains(i) ? Field(d, first).Label : null).ToList(),
                        q.Keys.Select((_, i) => !set.Contains(i)).ToList(),
                        q.Parts.ToDictionary(p => p, p => Part(p, group.ToList())), false, "USD"));
                }
            }
        }
        return Task.FromResult<IReadOnlyList<GroupRow>>(result);
    }

    private static (string Key, string Label) Field(DimensionDef d, FixtureOrder o) => d.Code switch
    {
        "PROPERTY" => (o.PropertyId.ToString(), o.Property),
        "CATEGORY" => (o.Category, o.Category),
        "MONTH" => (o.Opened.ToString("yyyy-MM"), o.Opened.ToString("yyyy-MM")),
        _ => throw new NotSupportedException(d.Code),
    };

    private static decimal Part(string part, List<FixtureOrder> orders) => part switch
    {
        "Orders" => orders.Count,
        "Completed" => orders.Count(o => o.DaysToComplete is not null),
        "Open" => orders.Count(o => o.DaysToComplete is null),
        "Cost" => orders.Sum(o => o.Cost),
        "CompletionDays" => orders.Sum(o => o.DaysToComplete ?? 0),
        _ => throw new NotSupportedException(part),
    };
}
