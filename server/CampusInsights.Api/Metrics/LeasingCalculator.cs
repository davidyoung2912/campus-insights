namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the leasing windows. All are untuned (flagged in docs/kpi-fixtures.md): a different business rule changes the constant, not the code.
/// </summary>
public static class LeasingParameters
{
    /// <summary>LEA-004: a prospect converts if an application is created within this many days of the first inquiry.</summary>
    public const int LeadToApplicationWindowDays = 30;

    /// <summary>LEA-005: an application converts if its EXECUTED outcome falls within this many days of creation.</summary>
    public const int ApplicationToLeaseWindowDays = 60;

    /// <summary>LEA-015: a cancellation counts if it falls within this many days of execution; a lease executed more recently than this is not yet mature.</summary>
    public const int CancellationWindowDays = 30;

    /// <summary>The funnel and stage-aging default cohort period when no dates are given: this many days ending on the as-of date.</summary>
    public const int DefaultCohortDays = 90;

    /// <summary>
    /// Pace snapshots are weekly up to the term start and stop there, so a term already under way ages past the monthly 35-day rule while its last figure still stands.
    /// A latest pace snapshot older than this many days before the as-of date is stale.
    /// </summary>
    public const int MaxPaceSnapshotAgeDays = 100;

    /// <summary>LEA-010 denominator: the property's target rentable beds for the term. Stated in every response.</summary>
    public const string PaceBasis = "TARGET_RENTABLE_BEDS";
}

/// <summary>
/// One in-scope property's term (of the requested academic year and type) with its latest pace snapshot on or before the as-of date, and the prior-year snapshot at
/// the SAME days-before-term-start. Counts are null (not 0) where the property has no snapshot, or no prior-year snapshot at that milestone.
/// </summary>
public sealed record LeasingPaceRow(Guid PropertyId, string PropertyCode, string PropertyName, DateOnly TermStartDate, DateOnly? PaceSnapshotDate, int? DaysBeforeTermStart,
    int? TargetBeds, int? BasisBeds, int? GrossLeasedBeds, int? CancelledBeds, int? NetLeasedBeds, int? ExecutedLeaseCount,
    DateOnly? PriorSnapshotDate, int? PriorNetLeasedBeds, int? PriorTargetBeds)
{
    public bool HasData => PaceSnapshotDate.HasValue && GrossLeasedBeds.HasValue && CancelledBeds.HasValue && TargetBeds.HasValue && BasisBeds.HasValue;

    /// <summary>The comparison needs a current snapshot and a prior-year snapshot at the matched milestone.</summary>
    public bool HasPrior => HasData && PriorSnapshotDate.HasValue && PriorNetLeasedBeds.HasValue;

    /// <summary>LEA-009 by its definition: gross less cancelled. The stored net column is checked against this by the service.</summary>
    public int Net => GrossLeasedBeds.GetValueOrDefault() - CancelledBeds.GetValueOrDefault();
}

/// <summary>One pace snapshot of one property, for the pace curve (current and prior academic year).</summary>
public sealed record PaceCurveRow(Guid PropertyId, DateOnly SnapshotDate, int DaysBeforeTermStart, int TargetBeds, int BasisBeds, int GrossLeasedBeds, int CancelledBeds, int NetLeasedBeds)
{
    public int Net => GrossLeasedBeds - CancelledBeds;
}

public sealed record PaceCurveData(IReadOnlyList<PaceCurveRow> Current, IReadOnlyList<PaceCurveRow> Prior);

/// <summary>Current pace, prior-year pace and their difference over one matched property cohort, so the delta compares like with like.</summary>
public sealed record PaceComparison(MetricValue CurrentPace, MetricValue PriorYearPace, MetricValue Delta, int MatchedProperties);

public sealed record LeasingMetricSet(MetricValue ExecutedLeaseAgreements, MetricValue GrossLeasedBeds, MetricValue CancelledLeasedBeds, MetricValue NetLeasedBeds,
    MetricValue LeasingPace, MetricValue TargetAttainment, PaceComparison PriorYear);

public sealed record PacePoint(int DaysBeforeTermStart, int PropertiesWithData, MetricValue CurrentPace, PaceComparison PriorYear);

/// <summary>Per-property funnel counts over the cohort period and the windows in <see cref="LeasingParameters"/>.</summary>
public sealed record FunnelRow(Guid PropertyId, string PropertyCode, string PropertyName, int UniqueProspects, int InquiryEvents, int EligibleProspects,
    int ProspectsWithApplication, int EligibleApplications, int ApplicationsWithLease, int ToursCompleted = 0);

public sealed record FunnelMetricSet(MetricValue UniqueProspects, MetricValue InquiryEvents, MetricValue LeadToApplication, MetricValue ApplicationToLease, MetricValue? ToursCompleted = null);

/// <summary>Completed stage transitions out of one stage: how many, their summed elapsed days, and the distribution (SQL computes it over the same rows).</summary>
public sealed record StageAgingRow(string StageCode, string StageName, int StageSequence, int Transitions, decimal TotalDays, decimal? MedianDays, decimal? P90Days,
    decimal? MinDays = null, decimal? P25Days = null, decimal? P75Days = null, decimal? MaxDays = null);

/// <summary>Agreements executed on one day for one property and floor plan that were not cancelled by the as-of date. <c>IsPrior</c> marks the academic year before the selected one.</summary>
public sealed record LeaseSigningRow(Guid PropertyId, DateOnly ExecutedDate, DateOnly TermStartDate, string FloorPlanName, int Leases, bool IsPrior);

/// <summary>Per-property lease cohort for LEA-015: executed agreements split into mature (executed at least the window before the as-of date) and not yet mature.</summary>
public sealed record CancellationRow(Guid PropertyId, string PropertyCode, string PropertyName, int MatureExecuted, int MatureCancelled, int ImmatureExecuted,
    int MatureExecutedBeds, int MatureCancelledBeds);

public sealed record CancellationSet(MetricValue CancellationRate, long MatureExecuted, long MatureCancelled, long ImmatureExecuted, long MatureExecutedBeds, long MatureCancelledBeds);

/// <summary>
/// The LEA formulas, framework-free so they are tested without a database. Every ratio is a ratio of sums over the properties that have data; a group with no
/// data, or a zero denominator, returns UNAVAILABLE, never 0. Percentage-point differences are the only difference of two ratios, and they are taken over one
/// matched cohort.
/// </summary>
public static class LeasingCalculator
{
    public static LeasingMetricSet Pace(LeasingPaceRow row) => Pace([row]);

    public static LeasingMetricSet Pace(IEnumerable<LeasingPaceRow> rows)
    {
        var withData = rows.Where(r => r.HasData).ToList();
        if (withData.Count == 0) return NoPaceData();

        long executed = 0, gross = 0, cancelled = 0, target = 0, basis = 0;
        foreach (var r in withData)
        {
            executed += r.ExecutedLeaseCount.GetValueOrDefault();
            gross += r.GrossLeasedBeds!.Value;
            cancelled += r.CancelledBeds!.Value;
            target += r.TargetBeds!.Value;
            basis += r.BasisBeds!.Value;
        }
        var net = gross - cancelled;

        var matched = withData.Where(r => r.HasPrior).ToList();
        var comparison = Compare(matched.Sum(r => (long)r.Net), matched.Sum(r => (long)r.PriorNetLeasedBeds!.Value), matched.Sum(r => (long)r.BasisBeds!.Value), matched.Count);

        return new LeasingMetricSet(
            MetricValue.Count(MetricRegistry.ExecutedLeaseAgreements, executed),
            MetricValue.Count(MetricRegistry.GrossLeasedBeds, gross),
            MetricValue.Count(MetricRegistry.CancelledLeasedBeds, cancelled),
            MetricValue.Count(MetricRegistry.NetLeasedBeds, net),
            MetricValue.Ratio(MetricRegistry.LeasingPace, net, basis),
            MetricValue.Ratio(MetricRegistry.TargetAttainment, net, target),
            comparison);
    }

    /// <summary>
    /// LEA-012 over one matched cohort: current pace and prior-year pace share the cohort's rentable basis, and the delta is in percentage points (0.88 against 0.84
    /// is +4.0 pp). No matched property means N/A; a zero basis means no ratio.
    /// </summary>
    public static PaceComparison Compare(long currentNet, long priorNet, long basis, int matchedProperties)
    {
        if (matchedProperties == 0)
            return new PaceComparison(Unavailable(MetricRegistry.LeasingPace, UnavailableReason.NoData), Unavailable(MetricRegistry.LeasingPace, UnavailableReason.NoData),
                Unavailable(MetricRegistry.PriorYearPaceDelta, UnavailableReason.NoData), 0);
        if (basis == 0)
            return new PaceComparison(MetricValue.Ratio(MetricRegistry.LeasingPace, currentNet, 0), MetricValue.Ratio(MetricRegistry.LeasingPace, priorNet, 0),
                Unavailable(MetricRegistry.PriorYearPaceDelta, UnavailableReason.ZeroDenominator), matchedProperties);
        var current = MetricValue.Ratio(MetricRegistry.LeasingPace, currentNet, basis);
        var prior = MetricValue.Ratio(MetricRegistry.LeasingPace, priorNet, basis);
        var points = (current.Value!.Value - prior.Value!.Value) * 100m;
        return new PaceComparison(current, prior, new MetricValue(MetricRegistry.PriorYearPaceDelta, points), matchedProperties);
    }

    /// <summary>
    /// The pace curve: one point per milestone the current year has reached, earliest first. Current pace is over every property with a snapshot at the milestone;
    /// prior-year pace and the delta are over the properties that also have the prior-year snapshot at exactly that milestone.
    /// </summary>
    public static IReadOnlyList<PacePoint> Curve(PaceCurveData data)
    {
        var prior = data.Prior.ToDictionary(r => (r.DaysBeforeTermStart, r.PropertyId));
        var points = new List<PacePoint>();
        foreach (var g in data.Current.GroupBy(r => r.DaysBeforeTermStart).OrderByDescending(g => g.Key))
        {
            var rows = g.ToList();
            var matched = rows.Where(r => prior.ContainsKey((g.Key, r.PropertyId))).ToList();
            var comparison = Compare(matched.Sum(r => (long)r.Net), matched.Sum(r => (long)prior[(g.Key, r.PropertyId)].Net), matched.Sum(r => (long)r.BasisBeds), matched.Count);
            points.Add(new PacePoint(g.Key, rows.Count, MetricValue.Ratio(MetricRegistry.LeasingPace, rows.Sum(r => (long)r.Net), rows.Sum(r => (long)r.BasisBeds)), comparison));
        }
        return points;
    }

    public static FunnelMetricSet Funnel(FunnelRow row) => Funnel([row]);

    public static FunnelMetricSet Funnel(IEnumerable<FunnelRow> rows)
    {
        var list = rows.ToList();
        if (list.Count == 0)
            return new FunnelMetricSet(Unavailable(MetricRegistry.UniqueProspects, UnavailableReason.NoData), Unavailable(MetricRegistry.InquiryEvents, UnavailableReason.NoData),
                Unavailable(MetricRegistry.LeadToApplication, UnavailableReason.NoData), Unavailable(MetricRegistry.ApplicationToLease, UnavailableReason.NoData),
                Unavailable(MetricRegistry.ToursCompleted, UnavailableReason.NoData));
        return new FunnelMetricSet(
            MetricValue.Count(MetricRegistry.UniqueProspects, list.Sum(r => (long)r.UniqueProspects)),
            MetricValue.Count(MetricRegistry.InquiryEvents, list.Sum(r => (long)r.InquiryEvents)),
            MetricValue.Ratio(MetricRegistry.LeadToApplication, list.Sum(r => (long)r.ProspectsWithApplication), list.Sum(r => (long)r.EligibleProspects)),
            MetricValue.Ratio(MetricRegistry.ApplicationToLease, list.Sum(r => (long)r.ApplicationsWithLease), list.Sum(r => (long)r.EligibleApplications)),
            MetricValue.Count(MetricRegistry.ToursCompleted, list.Sum(r => (long)r.ToursCompleted)));
    }

    /// <summary>LEA-013 for one stage: summed days over completed transitions. No completed transition is unknown, not 0 days.</summary>
    public static MetricValue AverageDays(StageAgingRow row) =>
        row.Transitions == 0
            ? Unavailable(MetricRegistry.AverageDaysInStage, UnavailableReason.NoData)
            : MetricValue.Ratio(MetricRegistry.AverageDaysInStage, row.TotalDays, row.Transitions);

    public static CancellationSet Cancellations(CancellationRow row) => Cancellations([row]);

    public static CancellationSet Cancellations(IEnumerable<CancellationRow> rows)
    {
        long executed = 0, cancelled = 0, immature = 0, executedBeds = 0, cancelledBeds = 0;
        var any = false;
        foreach (var r in rows)
        {
            any = true;
            executed += r.MatureExecuted;
            cancelled += r.MatureCancelled;
            immature += r.ImmatureExecuted;
            executedBeds += r.MatureExecutedBeds;
            cancelledBeds += r.MatureCancelledBeds;
        }
        var rate = !any ? Unavailable(MetricRegistry.CancellationRate, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.CancellationRate, cancelled, executed);
        return new CancellationSet(rate, executed, cancelled, immature, executedBeds, cancelledBeds);
    }

    private static MetricValue Unavailable(string code, UnavailableReason reason) => MetricValue.Unavailable(code, reason);

    private static LeasingMetricSet NoPaceData() => new(
        Unavailable(MetricRegistry.ExecutedLeaseAgreements, UnavailableReason.NoData), Unavailable(MetricRegistry.GrossLeasedBeds, UnavailableReason.NoData),
        Unavailable(MetricRegistry.CancelledLeasedBeds, UnavailableReason.NoData), Unavailable(MetricRegistry.NetLeasedBeds, UnavailableReason.NoData),
        Unavailable(MetricRegistry.LeasingPace, UnavailableReason.NoData), Unavailable(MetricRegistry.TargetAttainment, UnavailableReason.NoData),
        Compare(0, 0, 0, 0));
}
