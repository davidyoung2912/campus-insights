namespace CampusInsights.Api.Metrics;

public sealed record BenefitFact(Guid ProjectId, decimal BaselineAnnualNoi, decimal MeasuredAnnualNoi, DateOnly MeasuredThrough);

/// <summary>One project's underwriting against its actual and updated forecast (DEV-005), and the basis for the cross-project comparison (DEV-007).</summary>
public sealed record ProjectComparison(ProjectResult Result, bool IsComplete, DateOnly? ForecastFinish, int? FinishSlipDays, BenefitFact? Benefit, decimal? NoiChangeRatio);

/// <summary>
/// Compares each project's approved budget, baseline finish and baseline NOI with what has happened. Pure. Forecast at completion stays a floor (spent plus commitments); the forecast finish is the
/// latest actual or forecast milestone date; the NOI change is measured against baseline NOI and has no value without a benefit measurement or with a zero baseline. Amounts are never combined across projects here.
/// </summary>
public static class DevelopmentComparison
{
    public static ProjectComparison Compare(ProjectResult r, IEnumerable<BenefitFact> benefits)
    {
        var finish = r.Milestones.Count == 0 ? (DateOnly?)null : r.Milestones.Max(m => m.Actual ?? m.Forecast);
        int? slip = finish is { } f && r.Project.BaselineEnd is { } b ? f.DayNumber - b.DayNumber : null;
        var benefit = benefits.Where(x => x.ProjectId == r.Project.ProjectId).OrderByDescending(x => x.MeasuredThrough).FirstOrDefault();
        decimal? change = benefit is { BaselineAnnualNoi: not 0 } ? (benefit.MeasuredAnnualNoi - benefit.BaselineAnnualNoi) / Math.Abs(benefit.BaselineAnnualNoi) : null;
        return new ProjectComparison(r, r.Project.StatusCode == "COMPLETE", finish, slip, benefit, change);
    }

    /// <summary>Completed projects first (what was delivered), then the rest; within each, the largest cost overrun ratio first, projects with no ratio last, then by code.</summary>
    public static IReadOnlyList<ProjectComparison> Compare(IEnumerable<ProjectResult> projects, IReadOnlyList<BenefitFact> benefits) =>
        projects.Select(p => Compare(p, benefits))
            .OrderByDescending(c => c.IsComplete)
            .ThenByDescending(c => c.Result.CostVarianceRatio.HasValue)
            .ThenByDescending(c => c.Result.CostVarianceRatio ?? 0m)
            .ThenBy(c => c.Result.Project.ProjectCode, StringComparer.Ordinal).ToList();
}
