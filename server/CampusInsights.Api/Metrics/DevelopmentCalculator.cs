namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for capital projects (listed in <c>docs/kpi-fixtures.md</c> section 16).</summary>
public static class DevelopmentParameters
{
    /// <summary>A project is at risk when its status says so, or a critical milestone is late by more than this many days.</summary>
    public const int AtRiskSlipDays = 14;
}

public sealed record ProjectFact(Guid ProjectId, string ProjectCode, string ProjectName, Guid? PropertyId, string PropertyCode, string PropertyName, string TypeCode, string StatusCode, DateOnly? BaselineStart,
    DateOnly? BaselineEnd, decimal ApprovedBudget, decimal SpentCost, decimal CommittedCost, decimal PendingChange, string CurrencyCode);

public sealed record MilestoneFact(Guid ProjectId, string Code, string Name, DateOnly Baseline, DateOnly Forecast, DateOnly? Actual, string StatusCode, bool IsCritical);

/// <summary>Everything the development store reads for one request: amounts and dates only.</summary>
public sealed record DevelopmentFacts(IReadOnlyList<ProjectFact> Projects, IReadOnlyList<MilestoneFact> Milestones);

public sealed record MilestoneResult(string Code, string Name, DateOnly Baseline, DateOnly Forecast, DateOnly? Actual, string StatusCode, bool IsCritical, int SlipDays, bool IsOpen, bool IsOverdue);

public sealed record ProjectResult(ProjectFact Project, decimal ForecastAtCompletion, decimal CostVariance, decimal? CostVarianceRatio, decimal? PercentSpent, MetricValue ScheduleVariance, bool AtRisk,
    IReadOnlyList<MilestoneResult> Milestones);

public sealed record DevelopmentTotals(string CurrencyCode, decimal Budget, decimal Spent, decimal Committed, decimal PendingChange, decimal ForecastAtCompletion, MetricValue CostVariance,
    decimal? CostVarianceRatio, MetricValue ScheduleVariance, int ProjectCount, int AtRiskCount, int OverdueMilestones);

/// <summary>
/// Capital project calculations. Pure. Forecast at completion is spent plus approved commitments (no estimate-to-complete source exists, so it is a floor), pending changes are never
/// approved, and percentages are ratios of sums. A ratio without a budget has no value. Schedule variance is the worst slip of the critical milestones; positive is late.
/// </summary>
public static class DevelopmentCalculator
{
    public static MilestoneResult Milestone(MilestoneFact m, DateOnly asOf)
    {
        var open = m.Actual is null;
        var slip = (m.Actual ?? m.Forecast).DayNumber - m.Baseline.DayNumber;
        return new MilestoneResult(m.Code, m.Name, m.Baseline, m.Forecast, m.Actual, m.StatusCode, m.IsCritical, slip, open, open && m.Forecast < asOf);
    }

    public static MetricValue ScheduleVariance(IEnumerable<MilestoneResult> milestones)
    {
        var critical = milestones.Where(m => m.IsCritical).ToList();
        return critical.Count == 0
            ? MetricValue.Unavailable(MetricRegistry.DevelopmentScheduleVariance, UnavailableReason.NoData)
            : MetricValue.Count(MetricRegistry.DevelopmentScheduleVariance, critical.Max(m => m.SlipDays));
    }

    public static ProjectResult Project(ProjectFact p, IEnumerable<MilestoneFact> milestones, DateOnly asOf)
    {
        var ms = milestones.Where(m => m.ProjectId == p.ProjectId).Select(m => Milestone(m, asOf)).OrderBy(m => m.Baseline).ThenBy(m => m.Code, StringComparer.Ordinal).ToList();
        var fac = p.SpentCost + p.CommittedCost;
        var variance = fac - p.ApprovedBudget;
        var schedule = ScheduleVariance(ms);
        var atRisk = p.StatusCode == "AT_RISK" || (schedule.Value is { } slip && slip > DevelopmentParameters.AtRiskSlipDays);
        return new ProjectResult(p, fac, variance, p.ApprovedBudget == 0 ? null : variance / p.ApprovedBudget, p.ApprovedBudget == 0 ? null : p.SpentCost / p.ApprovedBudget, schedule, atRisk, ms);
    }

    /// <summary>The projects in budget-variance order (largest overrun first), then by code.</summary>
    public static IReadOnlyList<ProjectResult> Projects(DevelopmentFacts facts, DateOnly asOf) =>
        facts.Projects.Select(p => Project(p, facts.Milestones, asOf)).OrderByDescending(r => r.CostVariance).ThenBy(r => r.Project.ProjectCode, StringComparer.Ordinal).ToList();

    /// <summary>The totals. Amounts are summed only for one currency; with several the amounts have no value (never a sum across currencies).</summary>
    public static DevelopmentTotals Totals(IReadOnlyList<ProjectResult> projects)
    {
        var currencies = projects.Select(p => p.Project.CurrencyCode).Distinct(StringComparer.Ordinal).ToList();
        var single = currencies.Count <= 1;
        var budget = single ? projects.Sum(p => p.Project.ApprovedBudget) : 0m;
        var spent = single ? projects.Sum(p => p.Project.SpentCost) : 0m;
        var committed = single ? projects.Sum(p => p.Project.CommittedCost) : 0m;
        var pending = single ? projects.Sum(p => p.Project.PendingChange) : 0m;
        var fac = spent + committed;
        var cost = projects.Count == 0 || !single
            ? MetricValue.Unavailable(MetricRegistry.DevelopmentCostVariance, UnavailableReason.NoData)
            : MetricValue.Count(MetricRegistry.DevelopmentCostVariance, fac - budget);
        var schedule = projects.Any(p => p.ScheduleVariance.HasValue)
            ? MetricValue.Count(MetricRegistry.DevelopmentScheduleVariance, projects.Where(p => p.ScheduleVariance.HasValue).Max(p => p.ScheduleVariance.Value!.Value))
            : MetricValue.Unavailable(MetricRegistry.DevelopmentScheduleVariance, UnavailableReason.NoData);
        return new DevelopmentTotals(currencies.FirstOrDefault() ?? "USD", budget, spent, committed, pending, fac, cost, single && budget != 0 ? (fac - budget) / budget : null, schedule,
            projects.Count, projects.Count(p => p.AtRisk), projects.Sum(p => p.Milestones.Count(m => m.IsOverdue)));
    }
}
