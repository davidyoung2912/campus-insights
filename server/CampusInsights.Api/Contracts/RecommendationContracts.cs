using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

public sealed record RecommendationEvidenceData(string Label, string Text, string? MetricCode, string? Route);

public sealed record RecommendationHypothesisData(string Label, string Text);

/// <summary>A step from a playbook. <c>OwnerRoleCode</c> is a role, never a person; <c>DraftDetails</c> is the text a drafted action opens with.</summary>
public sealed record RecommendedStepData(string PlaybookCode, string Title, string StepText, string OwnerRoleCode, DateOnly DueDate, string DueReason, string ExpectedMetricCode, bool ApprovalRequired, string DraftDetails, string? PlaybookText = null);

/// <summary>The recommendation contract. <c>ExpectedOutcome</c> is null unless a supported rule estimates one; none does today.</summary>
public sealed record RecommendationData(string ConditionKind, string MetricCode, string Observation, string SignificanceType, decimal? SignificanceValue, string SignificanceUnit, DateOnly AsOfDate,
    IReadOnlyList<RecommendationEvidenceData> Evidence, IReadOnlyList<RecommendationHypothesisData> Hypotheses, IReadOnlyList<RecommendedStepData> Steps, string? ExpectedOutcome,
    IReadOnlyList<string> Limitations, string Status, string Wording = "PLAYBOOK");

public static class RecommendationMapper
{
    public static RecommendationData Map(string metricCode, Recommendation r) => new(r.ConditionKind, metricCode, r.Observation, r.SignificanceType, r.SignificanceValue, r.SignificanceUnit, r.AsOf,
        r.Evidence.Select(e => new RecommendationEvidenceData(e.Label, e.Text, e.MetricCode, e.Route)).ToList(),
        r.Hypotheses.Select(h => new RecommendationHypothesisData(h.Label, h.Text)).ToList(),
        r.Steps.Select(s => new RecommendedStepData(s.PlaybookCode, s.Title, s.StepText, s.OwnerRoleCode, s.DueDate, s.DueReason, s.ExpectedMetricCode, s.ApprovalRequired, RecommendationRules.ActionDetails(r, s), s.PlaybookText)).ToList(),
        r.ExpectedOutcome, r.Limitations, r.Status, r.Wording);
}
