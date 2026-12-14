namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the turn-readiness read (Phase 27 C8b). <b>Untuned</b> (docs/kpi-fixtures.md section 28h): a property with fewer turns than this is left out of the comparison,
/// because a share of a handful of turns says nothing; the same number is the monitor's floor.
/// </summary>
public static class TurnReadinessDefaults
{
    public const int MinimumTurns = 10;
    /// <summary>The most properties named as contributors.</summary>
    public const int MaxContributors = 3;
    public const string Basis = "A turn counts when it is late (move-in has passed and it is not ready) or at risk (its remaining stages, at two days each, need more days than are left). Ready turns stay in the total. This reads the turn board, a separate record from the dashboards' readiness rate.";
}

/// <summary>One turn on a property's board, reduced to what the read needs. No unit, building or person.</summary>
public sealed record TurnCase(Guid PropertyId, string PropertyCode, string PropertyName, string StageCode, string RiskCode, int FailedInspections, bool HasVendor);

/// <summary>
/// One property's part of the not-on-track turns. <c>ExcessTurns</c> is how many more of its turns are late or at risk than the scope's share would give the same number of turns
/// (<c>not on track - turns x scope share</c>); it is a measured difference from the scope, not a cause. <c>WorstStage</c> is the stage holding most of its late or at-risk turns.
/// </summary>
public sealed record TurnReadinessContributor(Guid PropertyId, string PropertyCode, string PropertyName, int Turns, int NotOnTrack, int Late, decimal Share, decimal ExcessTurns, string? WorstStage,
    int WorstStageCount, int FailedInspectionTurns, int NoVendorTurns);

/// <summary>
/// <c>ScopeShare</c> is a ratio of sums over every counted property (never an average of shares). <c>Contributors</c> are the counted properties above it, most turns in excess first.
/// <c>Excluded</c> lists properties with too few turns (unknown, never zero).
/// </summary>
public sealed record TurnReadinessResult(decimal? ScopeShare, int Turns, int NotOnTrack, int Counted, IReadOnlyList<TurnReadinessContributor> Contributors, IReadOnlyList<string> Excluded)
{
    /// <summary>Excess of every counted property added up: zero up to rounding, because each is measured against the same ratio of sums.</summary>
    public decimal Unexplained { get; init; }
}

/// <summary>Splits the late and at-risk turns by property against the scope's own share, and by stage. Pure.</summary>
public static class TurnReadinessCalculator
{
    public static bool NotOnTrack(string risk) => risk is TurnRisk.Late or TurnRisk.AtRisk;

    /// <summary>The stages a turn can still be waiting in: every stage before ready, in board order.</summary>
    public static IReadOnlyList<string> OpenStages { get; } = TurnRisk.Stages.Where(s => s != TurnRisk.Ready).ToList();

    public static TurnReadinessResult Calculate(IEnumerable<TurnCase> turns, int minimumTurns = TurnReadinessDefaults.MinimumTurns)
    {
        var byProperty = turns.GroupBy(t => t.PropertyId).Select(g => (Id: g.Key, Code: g.First().PropertyCode, Name: g.First().PropertyName, Cases: g.ToList())).ToList();
        var excluded = byProperty.Where(p => p.Cases.Count < minimumTurns).Select(p => p.Code).Order(StringComparer.Ordinal).ToList();
        var counted = byProperty.Where(p => p.Cases.Count >= minimumTurns).ToList();
        int total = counted.Sum(p => p.Cases.Count), bad = counted.Sum(p => p.Cases.Count(c => NotOnTrack(c.RiskCode)));
        if (counted.Count == 0 || total <= 0) return new TurnReadinessResult(null, total, bad, counted.Count, [], excluded);

        var scope = (decimal)bad / total;
        var list = counted.Select(p =>
        {
            var off = p.Cases.Where(c => NotOnTrack(c.RiskCode)).ToList();
            var worst = OpenStages.Select(s => (Stage: s, Count: off.Count(c => c.StageCode == s))).Where(x => x.Count > 0).OrderByDescending(x => x.Count).FirstOrDefault();
            return new TurnReadinessContributor(p.Id, p.Code, p.Name, p.Cases.Count, off.Count, off.Count(c => c.RiskCode == TurnRisk.Late), (decimal)off.Count / p.Cases.Count, off.Count - p.Cases.Count * scope,
                worst.Count > 0 ? worst.Stage : null, worst.Count, off.Count(c => c.FailedInspections > 0), off.Count(c => !c.HasVendor));
        }).ToList();
        var above = list.Where(c => c.ExcessTurns > 0).OrderByDescending(c => c.ExcessTurns).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).ToList();
        return new TurnReadinessResult(scope, total, bad, counted.Count, above, excluded) { Unexplained = Math.Round(list.Sum(c => c.ExcessTurns), 8) };
    }
}
