namespace CampusInsights.Api.Domain.DataScope;

/// <summary>How "Explain this number" ranks. Starting values, untuned.</summary>
public static class ExplainLimits
{
    public const int MembersShown = 5;
    public const int DimensionsShown = 6;
    /// <summary>A cut where the change is spread no more unevenly than this is not worth showing first.</summary>
    public const decimal Spread = 0.05m;
}

/// <summary>One member's part of the change. The parts of all members add to the change. <c>Mix</c> and <c>Rate</c> are set for a ratio only.</summary>
public sealed record ExplainMember(string Key, string Label, decimal? Value, decimal? Compare, decimal Change, decimal? Mix = null, decimal? Rate = null, bool IsOther = false);

/// <summary>One cut of the data: how concentrated the change is in it (0 even, up to 1), and its members, largest part first.</summary>
public sealed record ExplainCut(string Field, string Label, decimal Score, IReadOnlyList<ExplainMember> Members, decimal? Mix = null, decimal? Rate = null);

/// <summary>
/// Ranks the cuts of the data by how concentrated a change is. It says where a change is, never why. For a count or amount each member's part is its own change. For a ratio
/// each part is split into mix and rate: with weight w (the member's share of the denominator) and ratio r, and R0 the earlier overall ratio, mix = (w1 - w0)(r0 - R0) and
/// rate = w1(r1 - r0); over all members the two add to the change exactly. A member present in one period only counts as mix.
/// </summary>
public static class Explainer
{
    public static ExplainCut? Cut(MeasureDef measure, DimensionDef dimension, IReadOnlyList<ResultRow> rows)
    {
        var members = Members(measure, rows);
        // One member says nothing about where a change is.
        if (members is null || members.Count < 2) return null;
        var total = members.Sum(m => m.Change);
        var gross = members.Sum(m => Math.Abs(m.Change));
        if (gross == 0) return null;

        var sign = total < 0 ? -1 : 1;
        var ordered = members.OrderByDescending(m => m.Change * sign).ThenBy(m => m.Key, StringComparer.Ordinal).ToList();
        // The share of all movement held by the largest member moving the way the total did, over what an even spread would give it.
        var score = Math.Max(0, Math.Max(0, ordered[0].Change * sign) / gross - 1m / members.Count);

        var shown = ordered.Take(ExplainLimits.MembersShown).ToList();
        var rest = ordered.Skip(ExplainLimits.MembersShown).ToList();
        if (rest.Count > 0)
            shown.Add(new(ResultShaper.OtherKey, $"{rest.Count} others", null, null, rest.Sum(m => m.Change),
                measure.AddsUp ? null : rest.Sum(m => m.Mix ?? 0), measure.AddsUp ? null : rest.Sum(m => m.Rate ?? 0), true));
        return new(dimension.Code, dimension.Label, score, shown, measure.AddsUp ? null : members.Sum(m => m.Mix ?? 0), measure.AddsUp ? null : members.Sum(m => m.Rate ?? 0));
    }

    /// <summary>Each row's own part of a change. Null for a ratio with nothing to weigh by.</summary>
    public static IReadOnlyList<ExplainMember>? Members(MeasureDef measure, IReadOnlyList<ResultRow> rows) => measure.AddsUp ? Amounts(rows) : Ratios(rows);

    public static IReadOnlyList<ExplainCut> Rank(IEnumerable<ExplainCut?> cuts) =>
        cuts.Where(c => c is not null).Select(c => c!).Where(c => c.Score >= ExplainLimits.Spread)
            .OrderByDescending(c => c.Score).ThenBy(c => c.Field, StringComparer.Ordinal).Take(ExplainLimits.DimensionsShown).ToList();

    /// <summary>A member with nothing on the other side has no known change, so it is left out; the screen says so where the total then differs.</summary>
    private static List<ExplainMember> Amounts(IReadOnlyList<ResultRow> rows) => rows
        .Where(r => r.Total[0].Change is not null)
        .Select(r => new ExplainMember(r.Path[0].Key, r.Path[0].Label, r.Total[0].Value, r.Total[0].Compare, r.Total[0].Change!.Value, IsOther: r.IsOther))
        .ToList();

    private static List<ExplainMember>? Ratios(IReadOnlyList<ResultRow> rows)
    {
        var parts = rows.Select(r => (Row: r, Cell: r.Total[0], N1: r.Total[0].Numerator ?? 0, D1: r.Total[0].Denominator ?? 0,
            N0: r.Total[0].CompareNumerator ?? 0, D0: r.Total[0].CompareDenominator ?? 0)).Where(x => x.D0 != 0 || x.D1 != 0).ToList();
        var all0 = parts.Sum(x => x.D0);
        var all1 = parts.Sum(x => x.D1);
        if (all0 == 0 || all1 == 0) return null;
        var overall0 = parts.Sum(x => x.N0) / all0;
        return parts.Select(x =>
        {
            var w0 = x.D0 / all0;
            var w1 = x.D1 / all1;
            var r0 = x.D0 != 0 ? x.N0 / x.D0 : x.N1 / x.D1;
            var r1 = x.D1 != 0 ? x.N1 / x.D1 : r0;
            var mix = (w1 - w0) * (r0 - overall0);
            var rate = w1 * (r1 - r0);
            return new ExplainMember(x.Row.Path[0].Key, x.Row.Path[0].Label, x.Cell.Value, x.Cell.Compare, mix + rate, mix, rate, x.Row.IsOther);
        }).ToList();
    }
}
