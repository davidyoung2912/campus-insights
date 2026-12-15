namespace CampusInsights.Api.Domain;

/// <summary>
/// Small-number suppression for what a Campus Connect partner sees (CON2, docs/campus-ecosystem-plan.md section 9). A count that describes fewer than
/// <see cref="Floor"/> beds is never shown, and neither is anything that would let it be worked out by subtraction, so a small group cannot point to a person.
/// Pure: counts in, counts or nothing out. The floor is a starting value and untuned.
/// </summary>
public static class ConnectSuppression
{
    /// <summary>A count below this is hidden. A starting value, untuned.</summary>
    public const int Floor = 5;

    /// <summary>One group of beds as a partner sees it. A null count is suppressed; Occupancy is leased over rentable, or null when it would give a small group away.</summary>
    public sealed record Group(int? Rentable, int? Leased, int? Vacant, decimal? Occupancy)
    {
        public bool AnySuppressed => Rentable is null || Leased is null || Vacant is null;
    }

    /// <summary>
    /// Rules for one group. Fewer than the floor of rentable beds hides everything. Otherwise, if either the leased or the vacant beds are fewer than the floor, both are hidden
    /// (each gives the other away from the rentable count) and so is the occupancy ratio; the rentable count is inventory and stays.
    /// </summary>
    public static Group Apply(int rentable, int leased)
    {
        if (rentable < Floor) return new Group(null, null, null, null);
        var l = Math.Clamp(leased, 0, rentable);
        var vacant = rentable - l;
        if (l < Floor || vacant < Floor) return new Group(rentable, null, null, null);
        return new Group(rentable, l, vacant, Math.Round((decimal)l / rentable, 4));
    }

    /// <summary>
    /// Rules for a list of groups that add up to a total the partner also sees. If exactly one group has its leased beds hidden, it could be worked out from the total and the
    /// others, so the visible group with the fewest leased beds is hidden too (secondary suppression). Order is kept.
    /// </summary>
    public static IReadOnlyList<Group> ApplyAll(IReadOnlyList<(int Rentable, int Leased)> groups, bool totalLeasedShown)
    {
        var result = groups.Select(g => Apply(g.Rentable, g.Leased)).ToList();
        if (!totalLeasedShown) return result;
        var hidden = result.Count(g => g.Rentable is not null && g.Leased is null);
        var tooSmall = result.Count(g => g.Rentable is null);
        if (hidden + tooSmall != 1) return result;
        var next = Enumerable.Range(0, result.Count).Where(i => result[i].Leased is not null).OrderBy(i => result[i].Leased).Select(i => (int?)i).FirstOrDefault();
        if (next is { } i2) result[i2] = new Group(result[i2].Rentable, null, null, null);
        return result;
    }

    public const string Note =
        "Counts of fewer than 5 beds are not shown, and a figure that would give one away is hidden too. Nothing here names or describes a resident.";
}
