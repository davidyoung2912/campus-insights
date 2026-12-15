using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class CrewBatchRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("REPAIR", "REPAIR", "READY")]
    [InlineData("PAINT", "INSPECT", "WAITING")]
    [InlineData("PAINT", "REPAIR", "WAITING")]
    [InlineData("PAINT", "CLEAN", "PAST")]
    [InlineData("FURNISH", "READY", "PAST")]
    public void Readiness_compares_the_turn_stage_with_the_phase(string phase, string stage, string expected) =>
        Assert.Equal(expected, CrewBatchRules.Readiness(phase, stage));

    [Fact]
    public void A_unit_can_join_a_batch_only_up_to_the_phase_it_has_reached()
    {
        Assert.True(CrewBatchRules.CanJoin("PAINT", "PAINT"));
        Assert.True(CrewBatchRules.CanJoin("PAINT", "INSPECT"));
        Assert.False(CrewBatchRules.CanJoin("PAINT", "CLEAN"));
        Assert.False(CrewBatchRules.CanJoin("PAINT", "READY"));
        Assert.False(CrewBatchRules.CanJoin("SIGN_OFF", "INSPECT"));
        Assert.DoesNotContain("READY", CrewBatchRules.JoinableStages("FURNISH"));
    }

    [Theory]
    [InlineData(4, 4, 0, "2026-12-10", "COMPLETE")]
    [InlineData(4, 2, 1, "2026-12-20", "REWORK")]
    [InlineData(4, 1, 0, "2026-12-10", "LATE")]
    [InlineData(4, 0, 0, "2026-12-14", "TODAY")]
    [InlineData(4, 0, 0, "2026-12-16", "PLANNED")]
    [InlineData(0, 0, 0, "2026-12-16", "PLANNED")]
    public void State_is_worked_out_from_the_units_and_the_day(int total, int done, int rework, string day, string expected) =>
        Assert.Equal(expected, CrewBatchRules.State(total, done, rework, DateOnly.Parse(day), Today));

    [Fact]
    public void Progress_is_done_over_all_units()
    {
        Assert.Equal(0, CrewBatchRules.ProgressPercent(0, 0));
        Assert.Equal(33, CrewBatchRules.ProgressPercent(3, 1));
        Assert.Equal(67, CrewBatchRules.ProgressPercent(3, 2));
        Assert.Equal(100, CrewBatchRules.ProgressPercent(5, 5));
    }

    [Fact]
    public void Only_a_manager_plans_and_a_blocked_company_cannot()
    {
        Assert.Null(CrewBatchRules.PlanBlock("DISPATCHER", null, true));
        Assert.NotNull(CrewBatchRules.PlanBlock("TECHNICIAN", null, true));
        Assert.NotNull(CrewBatchRules.PlanBlock("INVOICE_SUBMITTER", null, true));
        Assert.Equal("The company is suspended.", CrewBatchRules.PlanBlock("ADMIN", "The company is suspended.", true));
        Assert.NotNull(CrewBatchRules.PlanBlock("ADMIN", null, false));
    }

    [Fact]
    public void A_technician_sees_and_marks_only_the_batch_they_lead()
    {
        Assert.True(CrewBatchRules.CanSee("TECHNICIAN", true));
        Assert.False(CrewBatchRules.CanSee("TECHNICIAN", false));
        Assert.True(CrewBatchRules.CanSee("SUPERVISOR", false));
        Assert.False(CrewBatchRules.CanSee("INVOICE_SUBMITTER", true));
        Assert.Null(CrewBatchRules.MarkBlock("TECHNICIAN", true, null, Today, Today, "DONE"));
        Assert.NotNull(CrewBatchRules.MarkBlock("TECHNICIAN", false, null, Today, Today, "DONE"));
    }

    [Fact]
    public void A_unit_cannot_be_done_before_the_day_of_its_batch_but_can_be_sent_back()
    {
        var later = Today.AddDays(2);
        Assert.NotNull(CrewBatchRules.MarkBlock("ADMIN", false, null, later, Today, "DONE"));
        Assert.Null(CrewBatchRules.MarkBlock("ADMIN", false, null, later, Today, "REWORK"));
        Assert.NotNull(CrewBatchRules.MarkBlock("ADMIN", false, "Insurance has ended.", Today, Today, "DONE"));
    }

    [Fact]
    public void A_plan_needs_a_phase_a_day_in_range_a_lead_and_one_to_twelve_units()
    {
        Assert.Empty(CrewBatchRules.CheckPlan("PAINT", Today, Today, 3, true));
        Assert.Contains("phaseCode", CrewBatchRules.CheckPlan("SIGN_OFF", Today, Today, 3, true).Keys);
        Assert.Contains("workDate", CrewBatchRules.CheckPlan("PAINT", Today.AddDays(-1), Today, 3, true).Keys);
        Assert.Contains("workDate", CrewBatchRules.CheckPlan("PAINT", Today.AddDays(CrewBatchRules.PlanHorizonDays + 1), Today, 3, true).Keys);
        Assert.Contains("workDate", CrewBatchRules.CheckPlan("PAINT", null, Today, 3, true).Keys);
        Assert.Contains("leadId", CrewBatchRules.CheckPlan("PAINT", Today, Today, 3, false).Keys);
        Assert.Contains("turnIds", CrewBatchRules.CheckPlan("PAINT", Today, Today, 0, true).Keys);
        Assert.Contains("turnIds", CrewBatchRules.CheckPlan("PAINT", Today, Today, CrewBatchRules.MaxUnits + 1, true).Keys);
    }

    [Fact]
    public void A_lead_takes_at_most_the_day_capacity()
    {
        Assert.Null(CrewBatchRules.LeadCapacityBlock(5, 3));
        Assert.NotNull(CrewBatchRules.LeadCapacityBlock(5, 4));
    }

    [Fact]
    public void A_rework_mark_needs_a_fixed_reason_and_no_other_mark_has_one()
    {
        Assert.Empty(CrewBatchRules.CheckMark("DONE", null));
        Assert.Empty(CrewBatchRules.CheckMark("PENDING", null));
        Assert.Empty(CrewBatchRules.CheckMark("REWORK", "QUALITY"));
        Assert.Contains("reasonCode", CrewBatchRules.CheckMark("REWORK", null).Keys);
        Assert.Contains("reasonCode", CrewBatchRules.CheckMark("REWORK", "BORED").Keys);
        Assert.Contains("reasonCode", CrewBatchRules.CheckMark("DONE", "QUALITY").Keys);
        Assert.Contains("status", CrewBatchRules.CheckMark("SHRUG", null).Keys);
    }

    [Fact]
    public void Every_reason_phase_and_stage_has_a_title()
    {
        foreach (var r in CrewBatchRules.ReworkReasons) Assert.NotEqual(r, CrewBatchRules.ReasonTitle(r));
        foreach (var p in CrewBatchRules.Phases) Assert.NotEqual(p, CrewBatchRules.PhaseTitle(p));
        foreach (var s in new[] { "INSPECT", "REPAIR", "PAINT", "CLEAN", "FURNISH", "SIGN_OFF", "READY" }) Assert.NotEqual(s, CrewBatchRules.StageTitle(s));
    }

    [Fact]
    public void The_crew_phases_are_stages_of_the_turn_board()
    {
        foreach (var p in CrewBatchRules.Phases) Assert.Contains(p, CampusInsights.Api.Metrics.TurnRisk.Stages);
    }
}
