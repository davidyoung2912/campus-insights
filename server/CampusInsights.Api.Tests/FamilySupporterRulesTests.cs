using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>FAM7 pure rules; fixtures in docs/kpi-fixtures.md section 53f.</summary>
public class FamilySupporterRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void A_task_is_from_the_list_and_due_within_the_window()
    {
        Assert.Empty(FamilySupporterRules.CheckAssign("PLAN_TRAVEL", Today, Today));
        Assert.True(FamilySupporterRules.CheckAssign("SIGN_LEASE", Today, Today).ContainsKey("taskCode"));
        Assert.True(FamilySupporterRules.CheckAssign("PLAN_TRAVEL", Today.AddDays(-1), Today).ContainsKey("dueDate"));
        Assert.True(FamilySupporterRules.CheckAssign("PLAN_TRAVEL", Today.AddDays(FamilySupporterRules.MaxTaskDays + 1), Today).ContainsKey("dueDate"));
    }

    [Theory]
    [InlineData("Where can the car wait?", false)]
    [InlineData("Unit 4 on floor 12 at 10:30", false)]
    [InlineData("My card is 4111 1111 1111 1111", true)]
    [InlineData("Account 123456-789012", true)]
    public void A_question_cannot_carry_a_long_number(string message, bool refused) =>
        Assert.Equal(refused, FamilySupporterRules.CheckCase("OTHER", message).ContainsKey("message"));

    [Fact]
    public void Progress_names_no_checklist_item()
    {
        var p = FamilySupporterRules.Progress(false, new Dictionary<string, string> { ["lease-signature"] = "SUBMITTED", ["payment-setup"] = "STARTED" });
        Assert.Equal(["Not booked yet", "1 of 7 steps done"], p.Select(m => m.State).ToArray());
    }

    [Fact]
    public void An_answer_about_what_is_not_shared_says_so()
    {
        var a = FamilySupporterRules.Answers(new FamilySupporterRules.Facts(null, false, null, null, null, [], "Until stopped."));
        Assert.Equal(["APPOINTMENT", "PROGRESS", "TASKS"], a.Where(x => x.Basis.Contains("not shared")).Select(x => x.Code).ToArray());
        Assert.All(a.Where(x => x.Basis.Contains("not shared")), x => Assert.False(x.Available));
    }
}
