namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the facilities measures. All are UNTUNED: they are named here so they can change in one place, and listed in docs/kpi-fixtures.md section 14.
/// </summary>
public static class FacilitiesParameters
{
    /// <summary>Target days to complete a work order, by priority (MNT-003, and the "past target" count of MNT-002).</summary>
    public const int CriticalSlaDays = 1;
    public const int HighSlaDays = 3;
    public const int MediumSlaDays = 7;
    public const int LowSlaDays = 14;

    /// <summary>The default period for completed work orders and ready turns, in days ending on the as-of date, and the longest a request may ask for.</summary>
    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 1100;

    /// <summary>An open turn whose required-ready date falls within this many days after the as-of date counts as due soon (OCC-012).</summary>
    public const int ExposureHorizonDays = 14;

    /// <summary>The facilities dashboard ranking lists at most this many properties; the table has them all.</summary>
    public const int RankingLimit = 10;

    /// <summary>Priorities from most to least urgent, the order every priority table uses.</summary>
    public static readonly IReadOnlyList<string> Priorities = ["CRITICAL", "HIGH", "MEDIUM", "LOW"];

    public static int TargetDays(string priority) => priority switch
    {
        "CRITICAL" => CriticalSlaDays,
        "HIGH" => HighSlaDays,
        "MEDIUM" => MediumSlaDays,
        _ => LowSlaDays,
    };

    public static string Label(string priority) => priority switch
    {
        "CRITICAL" => "Critical",
        "HIGH" => "High",
        "MEDIUM" => "Medium",
        _ => "Low",
    };
}

public sealed record FacilitiesProperty(Guid PropertyId, string PropertyCode, string PropertyName);

/// <summary>Open work orders at the as-of date for one property and priority: counts and age sums only.</summary>
public sealed record BacklogRow(Guid PropertyId, string PriorityCode, int OpenCount, int TotalAgeDays, int OverdueCount, int Age0To7, int Age8To14, int Age15To30, int Age31Plus, int OnHoldCount);

/// <summary>Work orders completed in the period for one property and priority.</summary>
public sealed record CompletionRow(Guid PropertyId, string PriorityCode, int CompletedCount, int OnTimeCount, int TotalResolutionDays);

/// <summary>Unit-turn counts for one property (every in-scope active property has a row; one with no turns has zeros).</summary>
public sealed record TurnRow(Guid PropertyId, int ReadyTurns, int TotalCycleDays, int ReadyOnTime, decimal TotalTurnCost, int OpenTurns, int OpenTurnBeds, int OverdueOpenTurns,
    int OverdueOpenBeds, int DueSoonTurns, int DueSoonBeds);

/// <summary>Median and 90th percentile of the cycle days of the ready turns in scope; null when there are none.</summary>
public sealed record TurnPercentiles(decimal? Median, decimal? P90);

/// <summary>Everything the facilities store reads for one request.</summary>
/// <summary>Completed work orders that took one number of days, for one vendor (null where none is recorded).</summary>
public sealed record CompletionDaysRow(string? VendorName, int Days, int Orders);

/// <summary>Ready turns of one property that took one number of days.</summary>
public sealed record TurnDaysRow(Guid PropertyId, int Days, int Turns);

/// <summary>Work orders of one category opened in one month.</summary>
public sealed record OpenedRow(DateOnly MonthStart, string CategoryCode, int Orders);

/// <summary>The counts behind the facilities views of spread and timing (industry expansion V1).</summary>
public sealed record WorkShapes(IReadOnlyList<CompletionDaysRow> Completions, IReadOnlyList<TurnDaysRow> Turns, IReadOnlyList<OpenedRow> Opened);

public sealed record FacilitiesFacts(IReadOnlyList<FacilitiesProperty> Properties, IReadOnlyList<BacklogRow> Backlog, IReadOnlyList<CompletionRow> Completions, IReadOnlyList<TurnRow> Turns,
    TurnPercentiles Percentiles, WorkShapes? Shapes = null);

public sealed record FacilitiesMetricSet(MetricValue OpenWorkOrders, MetricValue BacklogAge, MetricValue SlaCompliance, MetricValue ResolutionTime, MetricValue TurnCycleTime,
    MetricValue TurnCostPerUnit, MetricValue ReadyByDateRate, MetricValue FutureAvailabilityExposure);

/// <summary>The open work orders by age (the four buckets add up to the open count).</summary>
public sealed record AgeBuckets(int Age0To7, int Age8To14, int Age15To30, int Age31Plus);

/// <summary>One priority's backlog and SLA: its target, the open and overdue counts, and the completed-in-period on-time rate (a ratio of sums).</summary>
public sealed record PriorityResult(string PriorityCode, int TargetDays, int Open, int Overdue, MetricValue BacklogAge, int Completed, MetricValue SlaCompliance);

public sealed record FacilitiesPropertyResult(FacilitiesProperty Property, bool HasData, int Open, int Overdue, MetricValue BacklogAge, MetricValue SlaCompliance, MetricValue ReadyByDateRate,
    int OverdueOpenTurns, int DueSoonTurns, AgeBuckets? Ages = null);

/// <summary>The exposure behind OCC-012: open turns, and how many are already late or due within the horizon, with their beds.</summary>
public sealed record TurnExposure(int OpenTurns, int OpenTurnBeds, int OverdueTurns, int OverdueBeds, int DueSoonTurns, int DueSoonBeds)
{
    public int ExposedTurns => OverdueTurns + DueSoonTurns;
    public int ExposedBeds => OverdueBeds + DueSoonBeds;
}

/// <summary>Facilities arithmetic, in one place and pure. Every ratio is a ratio of sums; a ratio of nothing is UNAVAILABLE, never 0.</summary>
public static class FacilitiesCalculator
{
    public static MetricValue OpenWorkOrders(IEnumerable<BacklogRow> rows) => MetricValue.Count(MetricRegistry.OpenWorkOrders, rows.Sum(r => r.OpenCount));

    public static MetricValue BacklogAge(IReadOnlyCollection<BacklogRow> rows) =>
        MetricValue.Ratio(MetricRegistry.WorkOrderBacklogAge, rows.Sum(r => (decimal)r.TotalAgeDays), rows.Sum(r => (decimal)r.OpenCount));

    public static MetricValue SlaCompliance(IReadOnlyCollection<CompletionRow> rows) =>
        MetricValue.Ratio(MetricRegistry.WorkOrderSlaCompliance, rows.Sum(r => (decimal)r.OnTimeCount), rows.Sum(r => (decimal)r.CompletedCount));

    public static MetricValue ResolutionTime(IReadOnlyCollection<CompletionRow> rows) =>
        MetricValue.Ratio(MetricRegistry.AverageResolutionTime, rows.Sum(r => (decimal)r.TotalResolutionDays), rows.Sum(r => (decimal)r.CompletedCount));

    public static MetricValue TurnCycleTime(IReadOnlyCollection<TurnRow> rows) =>
        MetricValue.Ratio(MetricRegistry.TurnCycleTime, rows.Sum(r => (decimal)r.TotalCycleDays), rows.Sum(r => (decimal)r.ReadyTurns));

    public static MetricValue TurnCostPerUnit(IReadOnlyCollection<TurnRow> rows) =>
        MetricValue.Ratio(MetricRegistry.TurnCostPerUnit, rows.Sum(r => r.TotalTurnCost), rows.Sum(r => (decimal)r.ReadyTurns));

    public static MetricValue ReadyByDateRate(IReadOnlyCollection<TurnRow> rows) =>
        MetricValue.Ratio(MetricRegistry.ReadyByDateRate, rows.Sum(r => (decimal)r.ReadyOnTime), rows.Sum(r => (decimal)r.ReadyTurns));

    public static TurnExposure Exposure(IReadOnlyCollection<TurnRow> rows) =>
        new(rows.Sum(r => r.OpenTurns), rows.Sum(r => r.OpenTurnBeds), rows.Sum(r => r.OverdueOpenTurns), rows.Sum(r => r.OverdueOpenBeds), rows.Sum(r => r.DueSoonTurns), rows.Sum(r => r.DueSoonBeds));

    public static MetricValue FutureAvailabilityExposure(TurnExposure e) => MetricValue.Count(MetricRegistry.FutureAvailabilityExposure, e.ExposedTurns);

    public static AgeBuckets Ages(IReadOnlyCollection<BacklogRow> rows) =>
        new(rows.Sum(r => r.Age0To7), rows.Sum(r => r.Age8To14), rows.Sum(r => r.Age15To30), rows.Sum(r => r.Age31Plus));

    public static FacilitiesMetricSet Metrics(IReadOnlyCollection<BacklogRow> backlog, IReadOnlyCollection<CompletionRow> completions, IReadOnlyCollection<TurnRow> turns) =>
        new(OpenWorkOrders(backlog), BacklogAge(backlog), SlaCompliance(completions), ResolutionTime(completions), TurnCycleTime(turns), TurnCostPerUnit(turns), ReadyByDateRate(turns),
            FutureAvailabilityExposure(Exposure(turns)));

    public static IReadOnlyList<PriorityResult> Priorities(IReadOnlyCollection<BacklogRow> backlog, IReadOnlyCollection<CompletionRow> completions) =>
        FacilitiesParameters.Priorities.Select(p =>
        {
            var b = backlog.Where(r => r.PriorityCode == p).ToList();
            var c = completions.Where(r => r.PriorityCode == p).ToList();
            return new PriorityResult(p, FacilitiesParameters.TargetDays(p), b.Sum(r => r.OpenCount), b.Sum(r => r.OverdueCount), BacklogAge(b), c.Sum(r => r.CompletedCount), SlaCompliance(c));
        }).ToList();

    /// <summary>A property has data when it has any work order (open now or completed in the period) or any turn activity. One without is counted as missing, not as a perfect score.</summary>
    public static FacilitiesPropertyResult PropertyResult(FacilitiesProperty p, IEnumerable<BacklogRow> backlog, IEnumerable<CompletionRow> completions, IEnumerable<TurnRow> turns)
    {
        var b = backlog.Where(r => r.PropertyId == p.PropertyId).ToList();
        var c = completions.Where(r => r.PropertyId == p.PropertyId).ToList();
        var t = turns.Where(r => r.PropertyId == p.PropertyId).ToList();
        var hasData = b.Count > 0 || c.Count > 0 || t.Any(r => r.ReadyTurns + r.OpenTurns > 0);
        return new FacilitiesPropertyResult(p, hasData, b.Sum(r => r.OpenCount), b.Sum(r => r.OverdueCount), BacklogAge(b), SlaCompliance(c), ReadyByDateRate(t),
            t.Sum(r => r.OverdueOpenTurns), t.Sum(r => r.DueSoonTurns), Ages(b));
    }
}
