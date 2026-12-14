using System.Text.Json;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Ai;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Winston's wording and ranking of recommendation steps (Phase 27 C5 follow-up). Code selects the steps; a proposal may only reorder and reword them. These are the evaluation cases for that rule,
/// run without a model: they check the guard that every model reply must pass, and that the offline path gives the playbook's own order and words in the same shape.
/// </summary>
public class RecommendationWordingTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 14);
    private const string Original = "Compare the net leased beds at each of the three largest contributors with last year at the same days before term start.";

    private static RecommendedStep Step(string code, string text = Original) => new(code, $"Title {code}", text, "REGIONAL_MANAGER", AsOf.AddDays(14), "Re-measure LEA-012.", "LEA-012", true);

    private static Recommendation Rec(params RecommendedStep[] steps) => new(ConditionKinds.PaceGap, "Leasing pace is -1.0 points against the same point last year.", "COMPARISON_GAP", -1m, "POINTS", AsOf,
        [new EvidenceLine(EvidenceLabels.Known, "A measured figure."), new EvidenceLine(EvidenceLabels.Possible, "Never sent to the model.")],
        [new Hypothesis(EvidenceLabels.Possible, "A possible reason.")], steps, null, ["A limit."], RecommendationRules.Ready);

    private static WordingProposal Words(params (string Code, string Text)[] steps) => new(steps.Select(s => new WordedStep(s.Code, s.Text)).ToList(), RecommendationWording.Model);

    private static readonly RecommendedStep[] Two = [Step("A"), Step("B", "Open the funnel for each of those properties and read the lead to application and application to lease rates against the scope's own rates.")];

    [Fact]
    public void Reordering_alone_is_accepted_and_applied()
    {
        var p = Words(("B", Two[1].StepText), ("A", Two[0].StepText));
        Assert.Empty(RecommendationWording.Problems(Two, p));
        var r = RecommendationWording.Apply(Rec(Two), p);
        Assert.Equal(new[] { "B", "A" }, r.Steps.Select(s => s.PlaybookCode));
        Assert.All(r.Steps, s => Assert.Null(s.PlaybookText));
        Assert.Equal(RecommendationWording.Model, r.Wording);
    }

    [Fact]
    public void A_paraphrase_is_accepted_and_keeps_the_playbook_text_beside_it()
    {
        const string reworded = "At each of the three largest contributors, compare the net leased beds with last year at the same days before term start.";
        var p = Words(("A", reworded), ("B", Two[1].StepText));
        Assert.Empty(RecommendationWording.Problems(Two, p));
        var r = RecommendationWording.Apply(Rec(Two), p);
        Assert.Equal(reworded, r.Steps[0].StepText);
        Assert.Equal(Original, r.Steps[0].PlaybookText);
        Assert.Null(r.Steps[1].PlaybookText);
    }

    [Fact]
    public void A_step_cannot_be_added_dropped_or_repeated()
    {
        Assert.NotEmpty(RecommendationWording.Problems(Two, Words(("A", Original), ("B", Two[1].StepText), ("C", Original))));
        Assert.NotEmpty(RecommendationWording.Problems(Two, Words(("A", Original))));
        Assert.NotEmpty(RecommendationWording.Problems(Two, Words(("A", Original), ("A", Original))));
        Assert.NotEmpty(RecommendationWording.Problems(Two, Words(("A", Original), ("Z", Two[1].StepText))));
    }

    [Theory]
    [InlineData("Compare the net leased beds at each of the three largest contributors with last year at the same days before term start, because tours fell.")]
    [InlineData("Compare the net leased beds at each of the three largest contributors with last year, due to weaker marketing, at the same days before term start.")]
    [InlineData("Compare the net leased beds at each of the three largest contributors with last year at the same days before term start; this will improve pace.")]
    [InlineData("Compare the net leased beds at each of the three largest contributors with last year at the same days before term start, 15 days earlier.")]
    [InlineData("Phone every resident to ask whether they plan to renew, and send each of them the new rent schedule for next academic year.")]
    [InlineData("Compare the net leased beds at each of the three largest contributors with last year at the same days before term start, then rewrite the whole pricing plan, set new targets, and brief the regional team on the findings.")]
    [InlineData("Too short to be a step.")]
    public void A_reworded_step_that_claims_a_cause_promises_a_result_adds_a_figure_or_a_new_idea_is_refused(string text) =>
        Assert.NotEmpty(RecommendationWording.Problems(Two, Words(("A", text), ("B", Two[1].StepText))));

    [Fact]
    public void A_cause_or_promise_phrase_already_in_the_playbook_is_not_an_addition()
    {
        var steps = new[] { Step("A", "Check whether the gap is because a target changed, by comparing this year's target beds with last year's at the same property before anything else.") };
        const string reworded = "Check whether the gap is because a target changed, by comparing this year's target beds with last year's at the same property before anything else, first.";
        Assert.Empty(RecommendationWording.Problems(steps, Words(("A", reworded))));
    }

    [Fact]
    public void A_refused_proposal_leaves_the_recommendation_as_the_playbook_wrote_it()
    {
        // The service applies a proposal only when there are no problems; the offline words are the identity.
        var rec = Rec(Two);
        var applied = RecommendationWording.Apply(rec, RecommendationWording.Identity(rec.Steps) with { Mode = RecommendationWording.Playbook });
        Assert.Equal(rec.Steps, applied.Steps);
        Assert.Equal(RecommendationWording.Playbook, applied.Wording);
        Assert.Equal(rec.Evidence, applied.Evidence);
        Assert.Equal(rec.Hypotheses, applied.Hypotheses);
    }

    [Fact]
    public async Task The_offline_path_returns_the_playbook_order_and_words_in_the_models_shape()
    {
        var rec = Rec(Two);
        var offline = await new OfflineRecommendationWording().ProposeAsync(1, rec, CancellationToken.None);
        Assert.NotNull(offline);
        Assert.Equal(RecommendationWording.Playbook, offline!.Mode);
        Assert.Equal(rec.Steps.Select(s => (s.PlaybookCode, s.StepText)), offline.Steps.Select(s => (s.PlaybookCode, s.StepText)));
        Assert.Empty(RecommendationWording.Problems(rec.Steps, offline));
        Assert.Null(await new OfflineRecommendationWording().ProposeAsync(1, Rec(), CancellationToken.None));
    }

    [Theory]
    [InlineData("{\"steps\":[{\"code\":\"A\",\"text\":\"x\"}]}", true)]
    [InlineData("Here you go:\n{\"steps\":[{\"code\":\"A\",\"text\":\"x\"}]}\nDone.", true)]
    [InlineData("{\"steps\":[]}", false)]
    [InlineData("{\"steps\":[{\"code\":\"A\"}]}", false)]
    [InlineData("{\"steps\":[{\"code\":1,\"text\":\"x\"}]}", false)]
    [InlineData("not json at all", false)]
    [InlineData("", false)]
    public void Only_a_list_of_code_and_text_pairs_is_a_proposal(string reply, bool parsed) => Assert.Equal(parsed, RecommendationWording.TryParse(reply) is not null);

    [Fact]
    public void The_model_is_sent_the_observation_the_measured_evidence_and_the_steps_and_nothing_else()
    {
        using var doc = JsonDocument.Parse(ModelRecommendationWording.Request(Rec(Two)));
        var keys = doc.RootElement.EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(new[] { "observation", "evidence", "steps" }, keys);
        var json = doc.RootElement.GetRawText();
        Assert.DoesNotContain("Never sent to the model", json);
        Assert.DoesNotContain("A possible reason", json);
    }

    [Fact]
    public void The_system_prompt_forbids_adding_steps_causes_and_promises()
    {
        var s = ModelRecommendationWording.SystemPrompt;
        Assert.Contains("may not add, remove, merge or split", s);
        Assert.Contains("Never say or imply why", s);
        Assert.Contains("never promise an improvement", s);
    }
}
