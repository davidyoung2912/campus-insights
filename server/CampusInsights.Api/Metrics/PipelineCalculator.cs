namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the Phase 12.5 occupancy and lead measures. All are UNTUNED and listed in docs/kpi-fixtures.md section 20.</summary>
public static class PipelineParameters
{
    /// <summary>OCC-008: leases ending within this many days after the as-of date are expected vacancy.</summary>
    public const int ExpectedVacancyHorizonDays = 60;

    /// <summary>LEA-014: an open application whose latest stage event is older than this many days counts as aging.</summary>
    public const int ApplicationAgingDays = 30;

    /// <summary>LEA-020: a prospect converts when a lease is executed within this many days of its first inquiry; the cohort is the prospects whose window ended in the period.</summary>
    public const int LeadWindowDays = 120;

    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 1100;

    public const string VacancyBasis = "Projected lease expiration only: no move-out notices are recorded, so confirmed notice is not separated and renewals are not netted off.";
    public const string UtilizationBasis = "Monthly operating snapshots stand in for bed-days: occupied bed-months over rentable bed-months.";
    public const string LeadBasis = "Calendar time only (no business-hours variant). Lead-to-lease counts mature prospects only; a prospect still inside its window is reported apart, never as a loss.";
}

/// <summary>A property in the caller's scope (public id, code and name only).</summary>
public sealed record ScopedProperty(Guid PropertyId, string PropertyCode, string PropertyName);

public sealed record ExpectedVacancyRow(Guid PropertyId, int ExpiringLeases, int ExpiringBeds);

public sealed record ReadinessRow(Guid PropertyId, int DueTurns, int DueBeds, int ReadyOnTimeTurns, int ReadyOnTimeBeds, int ReadyTurns, int TotalCycleDays);

public sealed record UtilizationRow(Guid PropertyId, int Snapshots, long OccupiedBeds, long RentableBeds);

public sealed record OpenApplicationRow(Guid PropertyId, int OpenApplications, long TotalAgeDays, int OverAgingCount);

public sealed record LeadResponseRow(Guid PropertyId, int Responses, long TotalMinutes);

public sealed record LeadToLeaseRow(Guid PropertyId, int MatureProspects, int ConvertedProspects, int ImmatureProspects);

/// <summary>Median and 90th percentile of the response minutes in scope; null when there are none.</summary>
public sealed record ResponsePercentiles(decimal? Median, decimal? P90);

public sealed record ReadinessFacts(IReadOnlyList<ScopedProperty> Properties, IReadOnlyList<ExpectedVacancyRow> Vacancy, IReadOnlyList<ReadinessRow> Readiness, IReadOnlyList<UtilizationRow> Utilization);

public sealed record LeadFacts(IReadOnlyList<ScopedProperty> Properties, IReadOnlyList<OpenApplicationRow> Applications, IReadOnlyList<LeadResponseRow> Responses, IReadOnlyList<LeadToLeaseRow> ToLease,
    ResponsePercentiles Percentiles);

public sealed record ReadinessMetricSet(MetricValue ExpectedVacancy, MetricValue ReadinessRate, MetricValue DaysToReady, MetricValue Utilization);

public sealed record LeadMetricSet(MetricValue ApplicationAge, MetricValue ResponseTime, MetricValue LeadToLease);

public sealed record ReadinessPropertyResult(ScopedProperty Property, bool HasData, int ExpiringLeases, MetricValue ExpectedVacancy, MetricValue ReadinessRate, MetricValue Utilization);

public sealed record LeadPropertyResult(ScopedProperty Property, bool HasData, int OpenApplications, int AgingApplications, MetricValue ApplicationAge, MetricValue ResponseTime, MetricValue LeadToLease);

/// <summary>Occupancy-readiness and lead arithmetic, in one place and pure. Every ratio is a ratio of sums; a ratio of nothing is UNAVAILABLE, never 0.</summary>
public static class PipelineCalculator
{
    public static ReadinessMetricSet Readiness(IReadOnlyCollection<ExpectedVacancyRow> v, IReadOnlyCollection<ReadinessRow> r, IReadOnlyCollection<UtilizationRow> u) =>
        new(MetricValue.Count(MetricRegistry.ExpectedVacancyBeds, v.Sum(x => (decimal)x.ExpiringBeds)),
            MetricValue.Ratio(MetricRegistry.TurnReadinessRate, r.Sum(x => (decimal)x.ReadyOnTimeBeds), r.Sum(x => (decimal)x.DueBeds)),
            MetricValue.Ratio(MetricRegistry.AverageDaysToReady, r.Sum(x => (decimal)x.TotalCycleDays), r.Sum(x => (decimal)x.ReadyTurns)),
            MetricValue.Ratio(MetricRegistry.InventoryUtilization, u.Sum(x => (decimal)x.OccupiedBeds), u.Sum(x => (decimal)x.RentableBeds)));

    public static ReadinessPropertyResult ReadinessProperty(ScopedProperty p, IEnumerable<ExpectedVacancyRow> v, IEnumerable<ReadinessRow> r, IEnumerable<UtilizationRow> u)
    {
        var vs = v.Where(x => x.PropertyId == p.PropertyId).ToList();
        var rs = r.Where(x => x.PropertyId == p.PropertyId).ToList();
        var us = u.Where(x => x.PropertyId == p.PropertyId).ToList();
        var m = Readiness(vs, rs, us);
        return new ReadinessPropertyResult(p, vs.Any(x => x.ExpiringLeases > 0) || rs.Any(x => x.DueTurns + x.ReadyTurns > 0) || us.Any(x => x.Snapshots > 0), vs.Sum(x => x.ExpiringLeases),
            m.ExpectedVacancy, m.ReadinessRate, m.Utilization);
    }

    public static LeadMetricSet Leads(IReadOnlyCollection<OpenApplicationRow> a, IReadOnlyCollection<LeadResponseRow> r, IReadOnlyCollection<LeadToLeaseRow> t) =>
        new(MetricValue.Ratio(MetricRegistry.OpenApplicationAge, a.Sum(x => (decimal)x.TotalAgeDays), a.Sum(x => (decimal)x.OpenApplications)),
            MetricValue.Ratio(MetricRegistry.LeadResponseTime, r.Sum(x => (decimal)x.TotalMinutes) / 60m, r.Sum(x => (decimal)x.Responses)),
            MetricValue.Ratio(MetricRegistry.LeadToLeaseConversion, t.Sum(x => (decimal)x.ConvertedProspects), t.Sum(x => (decimal)x.MatureProspects)));

    public static LeadPropertyResult LeadProperty(ScopedProperty p, IEnumerable<OpenApplicationRow> a, IEnumerable<LeadResponseRow> r, IEnumerable<LeadToLeaseRow> t)
    {
        var aps = a.Where(x => x.PropertyId == p.PropertyId).ToList();
        var rs = r.Where(x => x.PropertyId == p.PropertyId).ToList();
        var ts = t.Where(x => x.PropertyId == p.PropertyId).ToList();
        var m = Leads(aps, rs, ts);
        return new LeadPropertyResult(p, aps.Any(x => x.OpenApplications > 0) || rs.Any(x => x.Responses > 0) || ts.Any(x => x.MatureProspects + x.ImmatureProspects > 0), aps.Sum(x => x.OpenApplications),
            aps.Sum(x => x.OverAgingCount), m.ApplicationAge, m.ResponseTime, m.LeadToLease);
    }
}
