namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the renewal and rent measures. All are UNTUNED and listed in docs/kpi-fixtures.md section 19.</summary>
public static class RenewalParameters
{
    /// <summary>A renewal cohort snapshot is mature once it is at least this many days old (REN-009).</summary>
    public const int MaturityDays = 90;

    /// <summary>Default and longest period, in days ending on the as-of date, for the scheduled-rent measures.</summary>
    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 1100;

    public const string CohortBasis = "Each property's latest renewal cohort on or before the as-of date, at bed grain. A conversion rate is PROVISIONAL until every cohort in scope is at least 90 days past its snapshot (untuned).";

    public const string RentBasis = "Contractual rent from lease charge schedules and in-force leases. It is not recognised revenue. One-time concessions are measured in the month they are scheduled. One currency per answer.";
}

public sealed record RenewalProperty(Guid PropertyId, string PropertyCode, string PropertyName);

/// <summary>One property's latest renewal cohort snapshot (counts only; a property with no cohort has HasCohort false and zeros).</summary>
public sealed record RenewalRow(Guid PropertyId, bool HasCohort, bool IsMature, int EligibleBeds, int OffersSentBeds, int AcceptedBeds, int ExecutedRenewalBeds, int DeclinedBeds, int PendingBeds);

/// <summary>One property's contractual rent: leases in force at the as-of date, and the charges scheduled in the period.</summary>
public sealed record RentRow(Guid PropertyId, string CurrencyCode, int InForceLeases, int InForceBeds, decimal InForceMonthlyRent, decimal ScheduledRent, decimal Concessions, int BedMonths);

public sealed record RenewalFacts(IReadOnlyList<RenewalProperty> Properties, IReadOnlyList<RenewalRow> Cohorts);

public sealed record RentFacts(IReadOnlyList<RenewalProperty> Properties, IReadOnlyList<RentRow> Rows);

public sealed record RenewalMetricSet(MetricValue Eligible, MetricValue Offers, MetricValue Accepted, MetricValue Executed, MetricValue ConversionRate, MetricValue OfferRate, MetricValue Maturity);

public sealed record RenewalPropertyResult(RenewalProperty Property, bool HasCohort, bool IsMature, int Eligible, int Executed, int Pending, int Declined, MetricValue ConversionRate, MetricValue OfferRate);

public sealed record RentMetricSet(MetricValue AverageRent, MetricValue EffectiveRent, MetricValue ConcessionRate, MetricValue ScheduledRent, MetricValue Concessions, MetricValue EffectiveContractualRent);

public sealed record RentPropertyResult(RenewalProperty Property, bool HasData, int InForceBeds, MetricValue AverageRent, MetricValue EffectiveRent, MetricValue ConcessionRate, decimal ScheduledRent, decimal Concessions);

/// <summary>Renewal and rent arithmetic, in one place and pure. Every ratio is a ratio of sums; a ratio of nothing is UNAVAILABLE, never 0.</summary>
public static class RenewalCalculator
{
    public static RenewalMetricSet Metrics(IReadOnlyCollection<RenewalRow> rows)
    {
        var cohorts = rows.Where(r => r.HasCohort).ToList();
        var eligible = cohorts.Sum(r => (decimal)r.EligibleBeds);
        return new RenewalMetricSet(
            MetricValue.Count(MetricRegistry.RenewalEligibleBeds, eligible),
            MetricValue.Count(MetricRegistry.RenewalOffersIssued, cohorts.Sum(r => (decimal)r.OffersSentBeds)),
            MetricValue.Count(MetricRegistry.RenewalAcceptedBeds, cohorts.Sum(r => (decimal)r.AcceptedBeds)),
            MetricValue.Count(MetricRegistry.RenewalExecutedBeds, cohorts.Sum(r => (decimal)r.ExecutedRenewalBeds)),
            MetricValue.Ratio(MetricRegistry.RenewalConversionRate, cohorts.Sum(r => (decimal)r.ExecutedRenewalBeds), eligible),
            MetricValue.Ratio(MetricRegistry.RenewalOfferRate, cohorts.Sum(r => (decimal)r.OffersSentBeds), eligible),
            MetricValue.Ratio(MetricRegistry.RenewalCohortMaturity, cohorts.Count(r => r.IsMature), cohorts.Count));
    }

    public static RenewalPropertyResult Property(RenewalProperty p, IEnumerable<RenewalRow> rows)
    {
        var r = rows.FirstOrDefault(x => x.PropertyId == p.PropertyId);
        if (r is null || !r.HasCohort)
            return new RenewalPropertyResult(p, false, false, 0, 0, 0, 0, MetricValue.Unavailable(MetricRegistry.RenewalConversionRate, UnavailableReason.NoData), MetricValue.Unavailable(MetricRegistry.RenewalOfferRate, UnavailableReason.NoData));
        return new RenewalPropertyResult(p, true, r.IsMature, r.EligibleBeds, r.ExecutedRenewalBeds, r.PendingBeds, r.DeclinedBeds,
            MetricValue.Ratio(MetricRegistry.RenewalConversionRate, r.ExecutedRenewalBeds, r.EligibleBeds), MetricValue.Ratio(MetricRegistry.RenewalOfferRate, r.OffersSentBeds, r.EligibleBeds));
    }

    public static bool HasRentData(RentRow r) => r.InForceLeases > 0 || r.ScheduledRent != 0m || r.Concessions != 0m;

    public static RentMetricSet Rent(IReadOnlyCollection<RentRow> rows)
    {
        var scheduled = rows.Sum(r => r.ScheduledRent);
        var concessions = rows.Sum(r => r.Concessions);
        return new RentMetricSet(
            MetricValue.Ratio(MetricRegistry.AverageContractualRent, rows.Sum(r => r.InForceMonthlyRent), rows.Sum(r => (decimal)r.InForceBeds)),
            MetricValue.Ratio(MetricRegistry.EffectiveRentPerBedMonth, scheduled - concessions, rows.Sum(r => (decimal)r.BedMonths)),
            MetricValue.Ratio(MetricRegistry.ConcessionRate, concessions, scheduled),
            MetricValue.Count(MetricRegistry.ContractualScheduledRent, scheduled),
            MetricValue.Count(MetricRegistry.ScheduledConcessions, concessions),
            MetricValue.Count(MetricRegistry.EffectiveContractualRent, scheduled - concessions));
    }

    public static RentPropertyResult RentProperty(RenewalProperty p, IEnumerable<RentRow> rows)
    {
        var mine = rows.Where(r => r.PropertyId == p.PropertyId).ToList();
        var m = Rent(mine);
        return new RentPropertyResult(p, mine.Any(HasRentData), mine.Sum(r => r.InForceBeds), m.AverageRent, m.EffectiveRent, m.ConcessionRate, mine.Sum(r => r.ScheduledRent), mine.Sum(r => r.Concessions));
    }
}
