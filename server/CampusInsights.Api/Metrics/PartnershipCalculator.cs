namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for partnerships (listed in <c>docs/kpi-fixtures.md</c> section 17).</summary>
public static class PartnershipParameters
{
    /// <summary>The default period for "obligations due in the period", in days ending on the as-of date.</summary>
    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 730;
    /// <summary>An open obligation is "due soon" when it falls due within this many days after the as-of date.</summary>
    public const int DueSoonDays = 30;
}

public sealed record AgreementFact(Guid AgreementId, string AgreementCode, string UniversityName, Guid PropertyId, string PropertyCode, string PropertyName, string TypeCode, string StatusCode,
    DateOnly EffectiveStart, DateOnly? EffectiveEnd, int DueInPeriod, int CompletedInPeriod, int OpenCount, int OverdueCount, int DueSoonCount, int EvidenceIncompleteCount);

public sealed record ObligationFact(Guid AgreementId, string Code, string Name, DateOnly DueDate, string StatusCode, string EvidenceStatusCode, string OwnerRoleCode);

public sealed record PartnershipFacts(IReadOnlyList<AgreementFact> Agreements, IReadOnlyList<ObligationFact> Obligations);

public sealed record ObligationResult(string Code, string Name, DateOnly DueDate, string StatusCode, string EvidenceStatusCode, string OwnerRoleCode, bool IsComplete, bool IsOverdue, bool IsDueSoon);

public sealed record AgreementResult(AgreementFact Agreement, MetricValue Completion, IReadOnlyList<ObligationResult> Obligations);

public sealed record PartnershipTotals(MetricValue Completion, int AgreementCount, int OpenCount, int OverdueCount, int DueSoonCount, int EvidenceIncompleteCount);

/// <summary>
/// Partnership obligation calculations. Pure. An obligation is complete only when its status AND its evidence are complete or accepted (finished work without evidence does not count). P3-001 is a ratio
/// of sums over the obligations due in the period (and on or before the as-of date); no obligation due means no value, never 0 or 100.
/// </summary>
public static class PartnershipCalculator
{
    private static readonly string[] Done = ["COMPLETE", "ACCEPTED"];

    public static bool IsComplete(string status, string evidence) => Done.Contains(status, StringComparer.Ordinal) && Done.Contains(evidence, StringComparer.Ordinal);

    public static ObligationResult Obligation(ObligationFact o, DateOnly asOf)
    {
        var complete = IsComplete(o.StatusCode, o.EvidenceStatusCode);
        return new ObligationResult(o.Code, o.Name, o.DueDate, o.StatusCode, o.EvidenceStatusCode, o.OwnerRoleCode, complete, !complete && o.DueDate < asOf,
            !complete && o.DueDate >= asOf && o.DueDate <= asOf.AddDays(PartnershipParameters.DueSoonDays));
    }

    public static MetricValue Completion(int completed, int due) => MetricValue.Ratio(MetricRegistry.PartnershipObligationCompletion, completed, due);

    /// <summary>The agreements, those with the most overdue obligations first, then by code.</summary>
    public static IReadOnlyList<AgreementResult> Agreements(PartnershipFacts facts, DateOnly asOf) =>
        facts.Agreements
            .Select(a => new AgreementResult(a, Completion(a.CompletedInPeriod, a.DueInPeriod),
                facts.Obligations.Where(o => o.AgreementId == a.AgreementId).Select(o => Obligation(o, asOf)).OrderBy(o => o.DueDate).ThenBy(o => o.Code, StringComparer.Ordinal).ToList()))
            .OrderByDescending(r => r.Agreement.OverdueCount).ThenBy(r => r.Agreement.AgreementCode, StringComparer.Ordinal).ToList();

    public static PartnershipTotals Totals(IReadOnlyList<AgreementResult> agreements) =>
        new(Completion(agreements.Sum(a => a.Agreement.CompletedInPeriod), agreements.Sum(a => a.Agreement.DueInPeriod)), agreements.Count, agreements.Sum(a => a.Agreement.OpenCount),
            agreements.Sum(a => a.Agreement.OverdueCount), agreements.Sum(a => a.Agreement.DueSoonCount), agreements.Sum(a => a.Agreement.EvidenceIncompleteCount));
}
