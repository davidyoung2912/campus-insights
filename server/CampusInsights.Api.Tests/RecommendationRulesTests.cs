using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C5: playbook selection, labels and the empty expected outcome. Pure.</summary>
public class RecommendationRulesTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 14);

    private static PlaybookDef Pb(string code, string trigger = PlaybookTriggers.Always, int order = 10, string? hypothesis = "A possible reason to check.", int days = 14, string kind = ConditionKinds.PaceGap) =>
        new(code, kind, trigger, $"Title {code}", "Compare the net leased beds at each of the three largest contributors with last year at the same days before term start.", "REGIONAL_MANAGER", "LEA-012", days, hypothesis, order);

    private static ConditionFacts Facts(params string[] triggers) => new(ConditionKinds.PaceGap, "Leasing pace is -1.0 points against the same point last year.", "COMPARISON_GAP", -1m, "POINTS", AsOf,
        [new EvidenceLine(EvidenceLabels.Known, "A measured figure."), new EvidenceLine(EvidenceLabels.Possible, "Never copied to an action.")], new HashSet<string>(triggers), ["A limit."]);

    [Fact]
    public void Metric_to_condition_kind()
    {
        Assert.Equal(ConditionKinds.PaceGap, ConditionKinds.ForMetric("LEA-012"));
        Assert.Equal(ConditionKinds.PaceGap, ConditionKinds.ForMetric("LEA-010"));
        Assert.Null(ConditionKinds.ForMetric("FIN-001"));
        Assert.Null(ConditionKinds.ForMetric(null));
    }

    [Fact]
    public void A_triggered_playbook_is_chosen_only_when_the_facts_raise_it()
    {
        var all = new[] { Pb("A", order: 10), Pb("B", PlaybookTriggers.NotLikeForLike, 20), Pb("C", PlaybookTriggers.HasExcluded, 30) };
        Assert.Equal(new[] { "A" }, RecommendationRules.Select(all, Facts()).Select(p => p.PlaybookCode));
        Assert.Equal(new[] { "A", "B" }, RecommendationRules.Select(all, Facts(PlaybookTriggers.NotLikeForLike)).Select(p => p.PlaybookCode));
        Assert.Equal(new[] { "A", "B", "C" }, RecommendationRules.Select(all, Facts(PlaybookTriggers.NotLikeForLike, PlaybookTriggers.HasExcluded)).Select(p => p.PlaybookCode));
    }

    [Fact]
    public void Other_condition_kinds_are_never_chosen_and_the_list_is_capped()
    {
        var many = Enumerable.Range(1, 6).Select(i => Pb($"P{i}", order: i)).Append(Pb("OTHER", kind: "SOMETHING_ELSE")).ToList();
        var chosen = RecommendationRules.Select(many, Facts());
        Assert.Equal(RecommendationRules.MaxSteps, chosen.Count);
        Assert.DoesNotContain(chosen, p => p.PlaybookCode == "OTHER");
        Assert.Equal(new[] { "P1", "P2", "P3" }, chosen.Select(p => p.PlaybookCode));
    }

    [Fact]
    public void Build_sets_due_date_from_review_days_and_never_promises_an_outcome()
    {
        var r = RecommendationRules.Build(Facts(), [Pb("A", days: 7)]);
        var step = Assert.Single(r.Steps);
        Assert.Equal(AsOf.AddDays(7), step.DueDate);
        Assert.True(step.ApprovalRequired);
        Assert.Null(r.ExpectedOutcome);
        Assert.Equal(RecommendationRules.Ready, r.Status);
        Assert.Contains("LEA-012", step.DueReason);
    }

    [Fact]
    public void Hypotheses_are_possible_and_one_unknown_cause_is_always_present()
    {
        var r = RecommendationRules.Build(Facts(), [Pb("A"), Pb("B", order: 20, hypothesis: null)]);
        Assert.Equal(2, r.Hypotheses.Count);
        Assert.Equal(EvidenceLabels.Possible, r.Hypotheses[0].Label);
        Assert.Equal(EvidenceLabels.Unknown, r.Hypotheses[^1].Label);
        Assert.Equal(RecommendationRules.CauseUnknown, r.Hypotheses[^1].Text);
        Assert.Contains(r.Limitations, l => l.Contains("do not say what caused"));
    }

    [Fact]
    public void No_playbook_means_needs_data_not_an_invented_step()
    {
        var r = RecommendationRules.Build(Facts(), []);
        Assert.Empty(r.Steps);
        Assert.Equal(RecommendationRules.NeedsData, r.Status);
        Assert.Single(r.Hypotheses);
    }

    [Fact]
    public void Action_details_carry_only_known_and_indicated_evidence()
    {
        var r = RecommendationRules.Build(Facts(), [Pb("A")]);
        var text = RecommendationRules.ActionDetails(r, r.Steps[0]);
        Assert.Contains("Seen: Leasing pace is -1.0 points", text);
        Assert.Contains("- A measured figure.", text);
        Assert.DoesNotContain("Never copied", text);
        Assert.Contains("To do: Compare the net leased beds", text);
        Assert.Contains($"Re-measure LEA-012 on {AsOf.AddDays(14):yyyy-MM-dd}.", text);
        Assert.True(text.Length <= RecommendationRules.MaxDetailsChars);
    }

    [Theory]
    [InlineData("Look into this at the property and tell the team what you find about it please soon", true)]
    [InlineData("Improve leasing at each property over the next two weeks by working harder on the tours", true)]
    [InlineData("Too short.", true)]
    [InlineData("Compare the net leased beds at each of the three largest contributors with last year at the same days before term start.", false)]
    public void Vague_steps_are_rejected(string step, bool rejected)
    {
        var p = Pb("X") with { StepText = step };
        Assert.Equal(rejected, RecommendationRules.Problems(p).Count > 0);
    }

    [Fact]
    public void The_labels_are_the_four_in_the_design()
    {
        Assert.Equal(new[] { "KNOWN", "INDICATED", "POSSIBLE", "UNKNOWN" }, EvidenceLabels.All);
    }
}
