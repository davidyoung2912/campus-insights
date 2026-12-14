namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the maintenance-age read (Phase 27 C8c). <b>Untuned</b> (docs/kpi-fixtures.md section 28i): a property with fewer open work orders than this is left out of the
/// comparison, because a share of a handful says nothing; the same number is the monitor's floor.
/// </summary>
public static class BacklogAgeDefaults
{
    public const int MinimumOpen = 20;
    /// <summary>The most properties named as contributors.</summary>
    public const int MaxContributors = 3;
    public const string Basis = "A work order is aged when it has been open more than 30 days on the as-of date (the oldest age band). Every open work order stays in the total, on hold or not. Age is in whole days: the data holds the day a work order opened, not the time.";
}

/// <summary>One property and priority's open work orders, reduced to counts. No work order, unit or person.</summary>
public sealed record BacklogCase(Guid PropertyId, string PropertyCode, string PropertyName, string PriorityCode, int Open, int Aged, int OnHold);

/// <summary>
/// One property's part of the aged backlog. <c>ExcessAged</c> is how many more of its open work orders are aged than the scope's share would give the same number of open work orders
/// (<c>aged - open x scope share</c>); it is a measured difference from the scope, not a cause. <c>WorstPriority</c> is the priority holding most of its aged work orders.
/// </summary>
public sealed record BacklogAgeContributor(Guid PropertyId, string PropertyCode, string PropertyName, int Open, int Aged, decimal Share, decimal ExcessAged, string? WorstPriority, int WorstPriorityCount, int OnHold);

/// <summary>
/// <c>ScopeShare</c> is a ratio of sums over every counted property (never an average of shares). <c>Contributors</c> are the counted properties above it, most aged work orders in excess first.
/// <c>Excluded</c> lists properties with open work orders but too few to compare (unknown, never zero).
/// </summary>
public sealed record BacklogAgeResult(decimal? ScopeShare, int Open, int Aged, int Counted, IReadOnlyList<BacklogAgeContributor> Contributors, IReadOnlyList<string> Excluded)
{
    /// <summary>Excess of every counted property added up: zero up to rounding, because each is measured against the same ratio of sums.</summary>
    public decimal Unexplained { get; init; }
}

/// <summary>Splits the aged open work orders by property against the scope's own share, and by priority. Pure.</summary>
public static class BacklogAgeCalculator
{
    public static BacklogAgeResult Calculate(IEnumerable<BacklogCase> cases, int minimumOpen = BacklogAgeDefaults.MinimumOpen)
    {
        var byProperty = cases.GroupBy(c => c.PropertyId).Select(g => (Id: g.Key, Code: g.First().PropertyCode, Name: g.First().PropertyName, Rows: g.ToList())).Where(p => p.Rows.Sum(r => r.Open) > 0).ToList();
        var excluded = byProperty.Where(p => p.Rows.Sum(r => r.Open) < minimumOpen).Select(p => p.Code).Order(StringComparer.Ordinal).ToList();
        var counted = byProperty.Where(p => p.Rows.Sum(r => r.Open) >= minimumOpen).ToList();
        int open = counted.Sum(p => p.Rows.Sum(r => r.Open)), aged = counted.Sum(p => p.Rows.Sum(r => r.Aged));
        if (counted.Count == 0 || open <= 0) return new BacklogAgeResult(null, open, aged, counted.Count, [], excluded);

        var scope = (decimal)aged / open;
        var list = counted.Select(p =>
        {
            int po = p.Rows.Sum(r => r.Open), pa = p.Rows.Sum(r => r.Aged);
            var worst = p.Rows.GroupBy(r => r.PriorityCode).Select(g => (Priority: g.Key, Count: g.Sum(r => r.Aged))).Where(x => x.Count > 0)
                .OrderByDescending(x => x.Count).ThenBy(x => x.Priority, StringComparer.Ordinal).FirstOrDefault();
            return new BacklogAgeContributor(p.Id, p.Code, p.Name, po, pa, (decimal)pa / po, pa - po * scope, worst.Count > 0 ? worst.Priority : null, worst.Count, p.Rows.Sum(r => r.OnHold));
        }).ToList();
        var above = list.Where(c => c.ExcessAged > 0).OrderByDescending(c => c.ExcessAged).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).ToList();
        return new BacklogAgeResult(scope, open, aged, counted.Count, above, excluded) { Unexplained = Math.Round(list.Sum(c => c.ExcessAged), 8) };
    }
}
