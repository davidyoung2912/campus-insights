using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>CRW2: the pure rules of the Campus Crew work queue (docs/kpi-fixtures.md section 54b).</summary>
public class CrewJobRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("OFFERED", "2026-12-13", "EXPIRED")]
    [InlineData("OFFERED", "2026-12-14", "OFFERED")]
    [InlineData("OFFERED", "2026-12-18", "OFFERED")]
    [InlineData("ACCEPTED", "2026-12-01", "ACCEPTED")]
    [InlineData("DECLINED", "2026-12-01", "DECLINED")]
    public void An_offer_past_its_last_day_is_expired_and_nothing_else_changes(string stored, string until, string expected) =>
        Assert.Equal(expected, CrewJobRules.State(stored, DateOnly.Parse(until), Today));

    [Theory]
    [InlineData("ADMIN", false, true)]
    [InlineData("DISPATCHER", false, true)]
    [InlineData("SUPERVISOR", false, true)]
    [InlineData("TECHNICIAN", true, true)]
    [InlineData("TECHNICIAN", false, false)]
    [InlineData("INVOICE_SUBMITTER", true, false)]
    public void A_manager_sees_every_job_and_a_technician_only_their_own(string role, bool assignedToYou, bool expected) =>
        Assert.Equal(expected, CrewJobRules.CanSee(role, assignedToYou));

    [Fact]
    public void Accepting_needs_an_open_offer_an_offerable_person_and_an_approved_property()
    {
        Assert.Null(CrewJobRules.AcceptBlock("DISPATCHER", false, "OFFERED", null, true));
        Assert.Null(CrewJobRules.AcceptBlock("TECHNICIAN", true, "OFFERED", null, true));
        Assert.NotNull(CrewJobRules.AcceptBlock("TECHNICIAN", false, "OFFERED", null, true));
        Assert.Contains("ended", CrewJobRules.AcceptBlock("DISPATCHER", false, "EXPIRED", null, true));
        Assert.Contains("already accepted", CrewJobRules.AcceptBlock("DISPATCHER", false, "ACCEPTED", null, true));
        Assert.Contains("already declined", CrewJobRules.AcceptBlock("DISPATCHER", false, "DECLINED", null, true));
        Assert.Equal("Your company is suspended, so no new work is offered.", CrewJobRules.AcceptBlock("DISPATCHER", false, "OFFERED", "Your company is suspended, so no new work is offered.", true));
        Assert.Contains("not approved", CrewJobRules.AcceptBlock("DISPATCHER", false, "OFFERED", null, false));
    }

    [Fact]
    public void Declining_is_allowed_while_suspended_but_not_once_the_offer_is_closed()
    {
        Assert.Null(CrewJobRules.DeclineBlock("DISPATCHER", false, "OFFERED"));
        Assert.NotNull(CrewJobRules.DeclineBlock("DISPATCHER", false, "EXPIRED"));
        Assert.NotNull(CrewJobRules.DeclineBlock("DISPATCHER", false, "ACCEPTED"));
        Assert.NotNull(CrewJobRules.DeclineBlock("TECHNICIAN", false, "OFFERED"));
    }

    [Fact]
    public void Only_a_manager_assigns_an_open_job_at_an_approved_property()
    {
        Assert.Null(CrewJobRules.AssignBlock("ADMIN", "OFFERED", true));
        Assert.Null(CrewJobRules.AssignBlock("SUPERVISOR", "ACCEPTED", true));
        Assert.NotNull(CrewJobRules.AssignBlock("TECHNICIAN", "OFFERED", true));
        Assert.NotNull(CrewJobRules.AssignBlock("ADMIN", "DECLINED", true));
        Assert.NotNull(CrewJobRules.AssignBlock("ADMIN", "EXPIRED", true));
        Assert.NotNull(CrewJobRules.AssignBlock("ADMIN", "OFFERED", false));
    }

    [Fact]
    public void A_worker_takes_jobs_unless_an_invoice_submitter_or_blocked()
    {
        Assert.True(CrewJobRules.WorkerCanTakeJobs("TECHNICIAN", true));
        Assert.False(CrewJobRules.WorkerCanTakeJobs("TECHNICIAN", false));
        Assert.False(CrewJobRules.WorkerCanTakeJobs("INVOICE_SUBMITTER", true));
    }

    [Fact]
    public void A_question_is_open_while_the_job_is_offered_or_accepted()
    {
        Assert.Null(CrewJobRules.AskBlock("TECHNICIAN", true, "ACCEPTED"));
        Assert.Null(CrewJobRules.AskBlock("ADMIN", false, "OFFERED"));
        Assert.NotNull(CrewJobRules.AskBlock("ADMIN", false, "DECLINED"));
        Assert.NotNull(CrewJobRules.AskBlock("ADMIN", false, "EXPIRED"));
        Assert.NotNull(CrewJobRules.AskBlock("TECHNICIAN", false, "ACCEPTED"));
    }

    [Theory]
    [InlineData("ACCESS", null, true)]
    [InlineData("PARTS", "Need two replacement valves", true)]
    [InlineData("OTHER", null, false)]
    [InlineData("OTHER", "   ", false)]
    [InlineData("OTHER", "Is there a lift?", true)]
    [InlineData(null, "hello", false)]
    [InlineData("NOPE", "hello", false)]
    [InlineData("ACCESS", "email me at a@b.co", false)]
    [InlineData("ACCESS", "ring 0712 345 6789", false)]
    [InlineData("ACCESS", "Unit 204, floor 2, 6 beds", true)]
    public void A_question_needs_a_topic_and_holds_no_contact(string? topic, string? note, bool valid) =>
        Assert.Equal(valid, CrewJobRules.CheckQuestion(topic, note).Count == 0);

    [Fact]
    public void A_note_longer_than_the_limit_is_refused()
    {
        Assert.Empty(CrewJobRules.CheckQuestion("SCOPE", new string('a', CrewJobRules.MaxNoteLength)));
        Assert.True(CrewJobRules.CheckQuestion("SCOPE", new string('a', CrewJobRules.MaxNoteLength + 1)).ContainsKey("note"));
    }

    [Fact]
    public void Decline_reasons_and_topics_are_fixed_lists()
    {
        Assert.All(CrewJobRules.DeclineReasons, r => Assert.NotEqual(r, CrewJobRules.DeclineReasonTitle(r)));
        Assert.All(CrewJobRules.Questions, q => Assert.NotEqual(q, CrewJobRules.QuestionTitle(q)));
        Assert.False(CrewJobRules.IsDeclineReason("BECAUSE"));
        Assert.False(CrewJobRules.IsQuestion(null));
        Assert.Null(CrewJobRules.CleanNote("  "));
        Assert.Equal("hi", CrewJobRules.CleanNote(" hi "));
    }
}
