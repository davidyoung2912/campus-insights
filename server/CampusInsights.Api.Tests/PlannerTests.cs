using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;
using Xunit;

namespace CampusInsights.Api.Tests;

public class PlannerTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void Turns_take_the_earliest_move_in_first_and_name_what_is_late()
    {
        var plan = Planners.Turns([new("B", "INSPECT", Today.AddDays(30)), new("A", "INSPECT", Today.AddDays(5))], 1, Today);
        Assert.Equal(["A", "B"], plan.Lines.Select(l => l.Key));
        // Six stages at two days each does not fit in five days.
        Assert.Equal("Unit A", Assert.Single(plan.Unmet).Label);
    }

    [Fact]
    public void Staff_round_up_and_overbooked_slots_are_named()
    {
        Assert.Equal(0, Planners.StaffNeeded(0, 6));
        Assert.Equal(2, Planners.StaffNeeded(7, 6));
        var plan = Planners.MoveDay([new(Today.ToDateTime(new TimeOnly(9, 0)), 5, 7)], 6);
        Assert.Single(plan.Unmet);
    }

    [Fact]
    public void Capital_funds_life_safety_first_and_keeps_to_the_budget()
    {
        var plan = Planners.Capital([new("r", "Return", 600, 500, "REVENUE", null), new("s", "Alarms", 500, 0, "LIFE_SAFETY", null)], 1000, null);
        Assert.Equal(["s"], plan.Lines.Select(l => l.Key));
        Assert.Equal("Return", Assert.Single(plan.Unmet).Label);
    }

    [Fact]
    public void A_vendor_with_lapsed_insurance_is_not_chosen()
    {
        var plan = Planners.Vendors(
        [
            new("W1", "Leak", "Lapsed", 100, 2, Today.AddDays(10), Today.AddDays(-1), 9),
            new("W1", "Leak", "Insured", 200, 2, Today.AddDays(10), Today.AddDays(90), 1),
            new("W2", "Door", "Closed quote", 50, 2, Today.AddDays(-1), null, 1),
        ], Today);
        Assert.Equal("Insured", Assert.Single(plan.Lines).Cells[2]);
        Assert.Equal("W2", Assert.Single(plan.Unmet).Label);
    }

    [Fact]
    public void Inputs_outside_their_range_are_refused()
    {
        var rule = PlannerCatalog.Find(PlannerCatalog.Turns)!;
        Assert.Equal(PlannerDefaults.Crews, PlannerCatalog.Read(rule, null).Values["crews"]);
        Assert.True(PlannerCatalog.Read(rule, new Dictionary<string, string?> { ["crews"] = "0" }).Errors.ContainsKey("crews"));
    }

    [Fact]
    public void Process_days_are_middles_and_the_future_has_not_happened()
    {
        var steps = new List<ProcessStepInput>
        {
            new("TURN", "a", 1, "INSPECT", "PROPERTY", Today.AddDays(-20), Today.AddDays(-16), false),
            new("TURN", "b", 1, "INSPECT", "PROPERTY", Today.AddDays(-5), Today.AddDays(3), false),
            new("TURN", "c", 1, "INSPECT", "PROPERTY", Today.AddDays(2), null, false),
        };
        var turn = Assert.Single(ProcessTime.Build(steps, [new("TURN", Today.AddDays(-10), "Change")], Today));
        Assert.Equal((2, 1), (turn.Cases, turn.FinishedCases));
        Assert.Equal(4m, turn.MedianCaseDays);
        Assert.Equal(1, turn.Steps[0].Waiting);
        Assert.Equal(1, turn.Change!.BeforeCases);
        Assert.Null(turn.Change.AfterMedianDays);
    }

    [Fact]
    public void Value_is_claimed_only_after_action_and_bases_stay_apart()
    {
        Assert.Equal(ValueBasis.Unknown, ValueRules.Judge(OpportunityGroup.Once, acted: false, stillShown: false, 100).Basis);
        Assert.Equal(ValueBasis.Unknown, ValueRules.Judge(OpportunityGroup.Once, acted: true, stillShown: true, 100).Basis);
        Assert.Equal(ValueBasis.Measured, ValueRules.Judge(OpportunityGroup.Once, true, false, 100).Basis);
        Assert.Equal(ValueBasis.Estimated, ValueRules.Judge(OpportunityGroup.Estimate, true, false, 100).Basis);
        var quarter = Assert.Single(ValueRules.Quarters([new(Today, 100, Today, ValueBasis.Measured, 100), new(Today, 50, Today, ValueBasis.Estimated, 50)]));
        Assert.Equal((100m, 50m, "2026 Q4"), (quarter.MeasuredAmount, quarter.EstimatedAmount, quarter.Quarter));
    }

    [Fact]
    public void A_refresh_keeps_new_findings_and_judges_ones_that_went()
    {
        var kept = new ValueFindingRow { ValueFindingKey = 1, KindCode = OpportunityReviews.UnpaidRent, SubjectCode = "L1", PropertyCode = "E001", ReviewCode = "payments",
            Title = "L1", FoundAmount = 900, FoundDate = Today.AddDays(-30), ActedDate = Today.AddDays(-20), BasisCode = ValueBasis.Unknown };
        var fresh = new Opportunity(OpportunityGroup.Once, OpportunityReviews.UnpaidRent, "payments", "L2", "E001", "L2", 100, "", false);
        var changes = InsightService.Changes([fresh], [kept], Today);
        Assert.Equal(ValueBasis.Measured, changes.Single(c => c.SubjectCode == "L1").Basis);
        Assert.Null(changes.Single(c => c.SubjectCode == "L2").Key);
    }
}
