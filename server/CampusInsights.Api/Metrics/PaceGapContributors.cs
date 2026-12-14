namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the pace-gap read. <b>Untuned</b> (docs/kpi-fixtures.md section 28b): a property whose target rentable beds changed by more than this share since the comparison year is flagged
/// as not like for like, because its gap then mixes a change in the target with a change in leasing.
/// </summary>
public static class PaceGapParameters
{
    public const decimal LikeForLikeTargetShift = 0.15m;
    /// <summary>The most properties whose funnel stages are read alongside the gap.</summary>
    public const int MaxStageProperties = 3;
}

/// <summary>One property's part of the portfolio's pace gap. <c>Contribution</c> is a ratio (0.01 is one percentage point of the portfolio's gap).</summary>
public sealed record PaceGapContributor(Guid PropertyId, string PropertyCode, string PropertyName, int NetLeasedBeds, int PriorNetLeasedBeds, int BasisBeds, int TargetBeds, int? PriorTargetBeds,
    decimal Contribution, bool LikeForLike);

/// <summary>
/// The pace gap against the same point last year, split by property. <c>Gap</c> is LEA-012 as a ratio (current pace less prior-year pace over the matched cohort's rentable basis); the contributions add up to it.
/// <c>Excluded</c> lists properties left out because they have no snapshot now or none at the matched day last year (unknown, never zero).
/// </summary>
public sealed record PaceGapResult(decimal? CurrentPace, decimal? PriorPace, decimal? Gap, long Basis, int Matched, IReadOnlyList<PaceGapContributor> Contributors, IReadOnlyList<string> Excluded)
{
    /// <summary>Gap less the sum of the contributions: zero up to decimal rounding. A non-zero value would mean the split does not reconcile.</summary>
    public decimal Unexplained => Gap is { } g ? Math.Round(g - Contributors.Sum(c => c.Contribution), 8) : 0m;
}

/// <summary>
/// Splits the portfolio pace gap by property. Pure. Every property is measured on the cohort's total rentable basis, so the property terms
/// <c>(net - prior net) / total basis</c> add up exactly to the ratio-of-sums gap and never an average of ratios. Properties are ranked toward the gap's direction:
/// most behind first when the gap is negative, most ahead first otherwise. A rank is a measured contribution, not a cause.
/// </summary>
public static class PaceGapCalculator
{
    public static PaceGapResult Calculate(IEnumerable<LeasingPaceRow> rows)
    {
        var all = rows.ToList();
        var excluded = all.Where(r => !r.HasPrior).Select(r => r.PropertyCode).Order(StringComparer.Ordinal).ToList();
        var matched = all.Where(r => r.HasPrior).ToList();
        long basis = matched.Sum(r => (long)r.BasisBeds!.Value);
        if (matched.Count == 0 || basis <= 0) return new PaceGapResult(null, null, null, basis, matched.Count, [], excluded);

        long net = matched.Sum(r => (long)r.Net), prior = matched.Sum(r => (long)r.PriorNetLeasedBeds!.Value);
        var list = matched.Select(r =>
        {
            var priorTarget = r.PriorTargetBeds;
            var like = priorTarget is > 0 && Math.Abs((decimal)(r.TargetBeds!.Value - priorTarget.Value)) / priorTarget.Value <= PaceGapParameters.LikeForLikeTargetShift;
            return new PaceGapContributor(r.PropertyId, r.PropertyCode, r.PropertyName, r.Net, r.PriorNetLeasedBeds!.Value, r.BasisBeds!.Value, r.TargetBeds!.Value, priorTarget,
                (decimal)(r.Net - r.PriorNetLeasedBeds!.Value) / basis, like);
        }).ToList();
        var gap = (decimal)(net - prior) / basis;
        var ranked = (gap < 0 ? list.OrderBy(c => c.Contribution) : list.OrderByDescending(c => c.Contribution)).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).ToList();
        return new PaceGapResult((decimal)net / basis, (decimal)prior / basis, gap, basis, matched.Count, ranked, excluded);
    }
}
