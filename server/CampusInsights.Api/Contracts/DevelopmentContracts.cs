using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Capital projects (Phase 12). A project is addressed by its public id; money is amounts, never keys. A figure without a value is omitted (null), never 0.

public sealed record MilestoneData(string Code, string Name, DateOnly BaselineDate, DateOnly ForecastDate, DateOnly? ActualDate, string StatusCode, bool IsCritical, int SlipDays, bool IsOpen, bool IsOverdue);

public sealed record ProjectData(Guid ProjectId, string ProjectCode, string ProjectName, PropertyRef? Property, string TypeCode, string StatusCode, DateOnly? BaselineStartDate, DateOnly? BaselineEndDate,
    string CurrencyCode, decimal ApprovedBudget, decimal SpentCost, decimal CommittedCost, decimal PendingChange, decimal ForecastAtCompletion, decimal CostVariance, decimal? CostVarianceRatio,
    decimal? PercentSpent, MetricResult ScheduleVariance, bool AtRisk);

public sealed record ProjectDetailData(ProjectData Project, IReadOnlyList<MilestoneData> Milestones, string Basis);

public sealed record DevelopmentTotalsData(string CurrencyCode, decimal Budget, decimal Spent, decimal Committed, decimal PendingChange, decimal ForecastAtCompletion, MetricResult CostVariance,
    decimal? CostVarianceRatio, MetricResult ScheduleVariance, int ProjectCount, int AtRiskCount, int OverdueMilestones);

public sealed record DevelopmentProjectsData(DevelopmentTotalsData Totals, string Basis, int AtRiskSlipDays, IReadOnlyList<ProjectData> Projects);

public static class DevelopmentMapper
{
    public const string Basis = "Forecast at completion is the spent cost plus approved commitments, so it is a floor: no estimate to complete exists in the data. Pending change requests are shown and never counted. Schedule variance is the worst slip of a project's critical milestones in days; positive is late.";

    public static MilestoneData Map(MilestoneResult m) => new(m.Code, m.Name, m.Baseline, m.Forecast, m.Actual, m.StatusCode, m.IsCritical, m.SlipDays, m.IsOpen, m.IsOverdue);

    public static ProjectData Map(ProjectResult r) =>
        new(r.Project.ProjectId, r.Project.ProjectCode, r.Project.ProjectName, r.Project.PropertyId is { } id ? new PropertyRef(id, r.Project.PropertyCode, r.Project.PropertyName) : null, r.Project.TypeCode,
            r.Project.StatusCode, r.Project.BaselineStart, r.Project.BaselineEnd, r.Project.CurrencyCode, r.Project.ApprovedBudget, r.Project.SpentCost, r.Project.CommittedCost, r.Project.PendingChange,
            r.ForecastAtCompletion, r.CostVariance, r.CostVarianceRatio, r.PercentSpent, MetricMapper.Map(r.ScheduleVariance), r.AtRisk);

    public static DevelopmentTotalsData Map(DevelopmentTotals t) =>
        new(t.CurrencyCode, t.Budget, t.Spent, t.Committed, t.PendingChange, t.ForecastAtCompletion, MetricMapper.Map(t.CostVariance), t.CostVarianceRatio, MetricMapper.Map(t.ScheduleVariance), t.ProjectCount,
            t.AtRiskCount, t.OverdueMilestones);
}
