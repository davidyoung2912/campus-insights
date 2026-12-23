namespace CampusInsights.Api.Metrics;

/// <summary>What a finding came to. The three bases are never added together.</summary>
public static class ValueBasis
{
    public const string Measured = "MEASURED";
    public const string Estimated = "ESTIMATED";
    public const string Unknown = "UNKNOWN";
}

public sealed record ValueVerdict(string Basis, decimal? Amount, string Text);

public sealed record ValueFindingInput(DateOnly FoundDate, decimal FoundAmount, DateOnly? ActedDate, string Basis, decimal? Value);

public sealed record ValueQuarter(string Quarter, int Found, int Acted, int MeasuredCount, decimal MeasuredAmount, int EstimatedCount, decimal EstimatedAmount, int NotKnown);

/// <summary>What the app was worth (industry expansion V6e). Stated rules, so every figure says what it rests on. Pure.</summary>
public static class ValueRules
{
    /// <summary>
    /// Nothing is claimed for a finding nobody acted on, or that the source still shows. Money owed or earned monthly that stopped showing after action is measured; a saving that was
    /// only ever an estimate, or a loss avoided by meeting a date, is estimated at the amount found.
    /// </summary>
    public static ValueVerdict Judge(OpportunityGroup group, bool acted, bool stillShown, decimal found)
    {
        if (!acted) return new(ValueBasis.Unknown, null, stillShown ? "Not acted on yet" : "Gone without recorded action, so nothing is claimed");
        if (stillShown) return new(ValueBasis.Unknown, null, "Acted on; the source still shows it");
        return group switch
        {
            OpportunityGroup.Once => new(ValueBasis.Measured, found, "No longer shown by the source after action"),
            OpportunityGroup.Monthly => new(ValueBasis.Measured, found, "No longer shown after action; one month counted"),
            OpportunityGroup.Estimate => new(ValueBasis.Estimated, found, "An appeal saving as estimated when found"),
            _ => new(ValueBasis.Estimated, found, "An amount that was at risk and is no longer, as found"),
        };
    }

    public static string QuarterOf(DateOnly date) => $"{date.Year} Q{(date.Month - 1) / 3 + 1}";

    /// <summary>By the quarter the finding was first seen, newest first.</summary>
    public static IReadOnlyList<ValueQuarter> Quarters(IReadOnlyCollection<ValueFindingInput> findings) => findings.GroupBy(f => QuarterOf(f.FoundDate))
        .OrderByDescending(g => g.Key, StringComparer.Ordinal)
        .Select(g => new ValueQuarter(g.Key, g.Count(), g.Count(f => f.ActedDate is not null),
            g.Count(f => f.Basis == ValueBasis.Measured), g.Where(f => f.Basis == ValueBasis.Measured).Sum(f => f.Value ?? 0),
            g.Count(f => f.Basis == ValueBasis.Estimated), g.Where(f => f.Basis == ValueBasis.Estimated).Sum(f => f.Value ?? 0),
            g.Count(f => f.Basis == ValueBasis.Unknown))).ToList();
}
