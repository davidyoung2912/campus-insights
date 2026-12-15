using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>CRW3: the pure rules of Campus Crew field execution (docs/kpi-fixtures.md section 54c).</summary>
public class CrewFieldRulesTests
{
    private static readonly string[] AllChecks = ["SAFE", "SCOPE", "DONE", "TESTED", "CLEAN"];

    [Theory]
    [InlineData("ACCEPTED", true, null, null)]
    [InlineData("OFFERED", true, null, "Work starts once the job is accepted.")]
    [InlineData("EXPIRED", true, null, "Work starts once the job is accepted.")]
    [InlineData("ACCEPTED", false, null, "Only the person this job is assigned to works on it.")]
    [InlineData("ACCEPTED", true, "Your company is suspended, so no new work is offered.", "Your company is suspended, so no new work is offered.")]
    public void Only_the_assigned_person_works_an_accepted_job_that_can_take_work(string state, bool yours, string? vendorBlock, string? expected) =>
        Assert.Equal(expected, CrewFieldRules.WorkBlock(state, yours, vendorBlock));

    [Theory]
    [InlineData("NOT_STARTED", true)]
    [InlineData("BLOCKED", true)]
    [InlineData("ARRIVED", false)]
    [InlineData("COMPLETED", false)]
    public void Arrival_is_recorded_from_not_started_or_blocked(string visit, bool allowed) =>
        Assert.Equal(allowed, CrewFieldRules.ArriveBlock(null, visit) is null);

    [Theory]
    [InlineData("ARRIVED", true)]
    [InlineData("NOT_STARTED", false)]
    [InlineData("BLOCKED", false)]
    [InlineData("COMPLETED", false)]
    public void The_checklist_lines_pictures_and_exceptions_change_only_while_on_site(string visit, bool allowed) =>
        Assert.Equal(allowed, CrewFieldRules.EditBlock(null, visit) is null);

    [Fact]
    public void A_work_block_comes_before_the_state_of_the_visit()
    {
        Assert.Equal("Only the person this job is assigned to works on it.", CrewFieldRules.EditBlock("Only the person this job is assigned to works on it.", "ARRIVED"));
        Assert.Equal("Only the person this job is assigned to works on it.", CrewFieldRules.ArriveBlock("Only the person this job is assigned to works on it.", "NOT_STARTED"));
    }

    [Fact]
    public void A_job_is_ready_only_with_every_item_labour_a_before_and_an_after_picture()
    {
        Assert.Empty(CrewFieldRules.CompleteMissing(AllChecks, ["LABOUR"], ["BEFORE_CLOSE", "AFTER_WIDE"]));
        Assert.Equal(["One checklist item is not done."], CrewFieldRules.CompleteMissing(AllChecks[..4], ["LABOUR"], ["BEFORE_WIDE", "AFTER_WIDE"]));
        Assert.Equal(["5 checklist items are not done.", "Add your labour time.", "Add a before picture.", "Add an after picture."], CrewFieldRules.CompleteMissing([], ["MATERIAL"], ["PART_LABEL"]));
        Assert.Contains("Add an after picture.", CrewFieldRules.CompleteMissing(AllChecks, ["LABOUR"], ["BEFORE_WIDE"]));
    }

    [Fact]
    public void Handing_over_names_what_is_missing()
    {
        Assert.Null(CrewFieldRules.CompleteBlock(null, []));
        Assert.Equal("Not ready yet: Add your labour time.", CrewFieldRules.CompleteBlock(null, ["Add your labour time."]));
        Assert.Equal("Record your arrival first.", CrewFieldRules.CompleteBlock("Record your arrival first.", ["Add your labour time."]));
    }

    [Theory]
    [InlineData("MATERIAL", "FILTER", 2, true)]
    [InlineData("MATERIAL", "FILTER", 99, true)]
    [InlineData("MATERIAL", "FILTER", 100, false)]
    [InlineData("MATERIAL", "FILTER", 0, false)]
    [InlineData("MATERIAL", "FILTER", 1.5, false)]
    [InlineData("MATERIAL", "GOLD", 1, false)]
    [InlineData("MATERIAL", null, 1, false)]
    [InlineData("LABOUR", null, 0.25, true)]
    [InlineData("LABOUR", null, 1.75, true)]
    [InlineData("LABOUR", null, 12, true)]
    [InlineData("LABOUR", null, 12.25, false)]
    [InlineData("LABOUR", null, 0.1, false)]
    [InlineData("LABOUR", null, 0.3, false)]
    [InlineData("LABOUR", "FILTER", 1, false)]
    [InlineData("TRAVEL", null, 1, false)]
    [InlineData(null, null, 1, false)]
    public void A_line_is_a_fixed_material_in_whole_units_or_labour_in_quarter_hours(string? kind, string? item, double quantity, bool valid) =>
        Assert.Equal(valid, CrewFieldRules.CheckLine(kind, item, (decimal)quantity).Count == 0);

    [Fact]
    public void A_line_without_a_quantity_is_invalid() =>
        Assert.True(CrewFieldRules.CheckLine("LABOUR", null, null).ContainsKey("quantity"));

    [Fact]
    public void The_fixed_lists_are_complete_and_each_has_a_plain_title()
    {
        foreach (var c in CrewFieldRules.ChecklistItems) Assert.NotEqual(c, CrewFieldRules.ChecklistTitle(c));
        foreach (var c in CrewFieldRules.ExceptionReasons) Assert.NotEqual(c, CrewFieldRules.ExceptionTitle(c));
        foreach (var c in CrewFieldRules.Materials) Assert.NotEqual(c, CrewFieldRules.MaterialTitle(c));
        foreach (var c in CrewFieldRules.Samples) Assert.NotEqual(c, CrewFieldRules.SampleTitle(c));
    }

    [Fact]
    public void A_blocked_visit_says_why()
    {
        Assert.Equal("Blocked: no access to the place", CrewFieldRules.FieldLabel("BLOCKED", "NO_ACCESS"));
        Assert.Equal("On site", CrewFieldRules.FieldLabel("ARRIVED", null));
        Assert.Equal("Not started", CrewFieldRules.FieldLabel(CrewFieldRules.VisitState(null), null));
    }

    [Fact]
    public void Reassigning_stops_once_work_has_started()
    {
        Assert.Null(CrewJobRules.AssignBlock("DISPATCHER", "ACCEPTED", true));
        Assert.Contains("Work has started", CrewJobRules.AssignBlock("DISPATCHER", "ACCEPTED", true, workStarted: true));
    }
}
