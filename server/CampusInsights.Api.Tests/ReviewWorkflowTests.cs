using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Workflow records (industry expansion V0): queues, stages, bulk and what may be added to a record.</summary>
public class ReviewWorkflowTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void A_live_record_is_in_the_queues_that_describe_it_and_a_finished_one_in_none()
    {
        Assert.Equal([ReviewWorkflow.Mine, ReviewWorkflow.Approval, ReviewWorkflow.DueWeek], ReviewWorkflow.Queues(ReviewStatus.Pending, true, Today.AddDays(7), Today));
        Assert.Empty(ReviewWorkflow.Queues(ReviewStatus.Open, false, Today.AddDays(8), Today));
        Assert.Empty(ReviewWorkflow.Queues(ReviewStatus.Done, true, Today, Today));
    }

    [Fact]
    public void No_approval_and_no_second_person_action_is_ever_bulk()
    {
        foreach (var rule in ReviewCatalog.Actions.Where(a => a.SecondPerson || a.Mode == ReviewMode.Create || a.To == ReviewStatus.Approved))
            Assert.False(ReviewWorkflow.Bulk(rule), rule.ActionCode);
        Assert.True(ReviewWorkflow.Bulk(ReviewCatalog.Rule("close", "complete-task")!));
    }

    [Fact]
    public void Stages_come_from_the_actions_of_the_kind()
    {
        var stages = ReviewWorkflow.Stages("close", "BUDGET", ReviewStatus.Reviewed);
        Assert.Equal([ReviewStatus.Pending, ReviewStatus.Reviewed, ReviewStatus.Approved, ReviewStatus.Rejected], stages.Select(s => s.Status));
        Assert.Equal(ReviewStatus.Reviewed, Assert.Single(stages, s => s.Current).Status);
    }

    [Theory]
    [InlineData("INV-204.a", true)]
    [InlineData("ab", false)]
    [InlineData("https://example.test/x", false)]
    [InlineData("has space", false)]
    public void Evidence_is_named_by_a_code_never_a_link(string code, bool ok) =>
        Assert.Equal(ok, ReviewWorkflow.CheckEvidence(new ReviewEvidenceRequest("Quote", code)).Count == 0);

    [Fact]
    public void A_line_needs_words_and_an_amount_that_is_not_zero()
    {
        Assert.Empty(ReviewWorkflow.CheckLine(new ReviewLineRequest("Paint", -120m)));
        Assert.Equal(["amount", "description"], ReviewWorkflow.CheckLine(new ReviewLineRequest(" ", 0m)).Keys.Order());
    }
}
