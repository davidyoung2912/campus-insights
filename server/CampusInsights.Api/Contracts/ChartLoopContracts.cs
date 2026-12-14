using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

public sealed record ChartLoopMeasureData(string Code, int Total);

public sealed record ChartLoopGapData(string Measure, string Reason);

public sealed record ChartLoopData(int Days, DateOnly Since, int RecommendationsShown, int WatchesStarted, double? WatchesPerRecommendation, IReadOnlyList<ChartLoopMeasureData> Verdicts,
    double? RecoveryRate, double? AverageDaysToRecovery, IReadOnlyList<ChartLoopMeasureData> Feedback, double? UsefulRate, IReadOnlyList<ChartLoopGapData> NotMeasured, string Notice);

public static class ChartLoopMapper
{
    public static ChartLoopData Map(int days, DateOnly since, LoopReport r) => new(days, since, r.Shown, r.Watched, r.WatchesPerRecommendation,
        r.Verdicts.Select(v => new ChartLoopMeasureData(v.Code, v.Total)).ToList(), r.RecoveryRate, r.AverageDaysToRecovery, r.Feedback.Select(v => new ChartLoopMeasureData(v.Code, v.Total)).ToList(),
        r.UsefulRate, r.NotMeasured.Select(g => new ChartLoopGapData(g.Measure, g.Reason)).ToList(),
        "Counts and reason codes only: no recommendation text, action, finding, property or person is stored. Watches per recommendation is a ratio of two counts, not of the same people. A recovery says the measure came back, not that an action caused it.");
}
