using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class FamilyMoveInRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("GUARANTOR", "FINANCIAL,DOCUMENT,MOVE_IN,EMERGENCY")]
    [InlineData("PAYER", "FINANCIAL")]
    [InlineData("EMERGENCY", "EMERGENCY")]
    [InlineData("STRANGER", "")]
    public void Each_relationship_chooses_only_about_its_own_categories(string relationship, string expected) =>
        Assert.Equal(expected, string.Join(",", FamilyMoveInRules.CategoriesFor(relationship)));

    [Fact]
    public void Only_a_guarantor_ticks_an_open_item()
    {
        Assert.True(FamilyMoveInRules.CanComplete("GUARANTOR", "OPEN"));
        Assert.False(FamilyMoveInRules.CanComplete("GUARANTOR", "DONE"));
        Assert.False(FamilyMoveInRules.CanComplete("PAYER", "OPEN"));
        Assert.False(FamilyMoveInRules.CanComplete("EMERGENCY", "OPEN"));
    }

    [Fact]
    public void A_notice_is_in_force_from_its_posting_until_it_ends()
    {
        Assert.True(FamilyMoveInRules.InForce(Now.AddDays(-1), null, Now));
        Assert.True(FamilyMoveInRules.InForce(Now.AddDays(-1), Now.AddDays(1), Now));
        Assert.False(FamilyMoveInRules.InForce(Now.AddDays(1), null, Now));
        Assert.False(FamilyMoveInRules.InForce(Now.AddDays(-2), Now.AddDays(-1), Now));
    }

    [Theory]
    [InlineData("EMERGENCY", "EMERGENCY", true)]
    [InlineData("EMERGENCY", "SERVICE", false)]
    [InlineData("EMERGENCY", "ARRIVAL", false)]
    [InlineData("GUARANTOR", "SERVICE", true)]
    [InlineData("GUARANTOR", "ARRIVAL", true)]
    public void An_emergency_contact_sees_emergency_notices_only(string relationship, string kind, bool visible) =>
        Assert.Equal(visible, FamilyMoveInRules.NoticeVisible(relationship, kind));

    [Fact]
    public void A_page_list_narrows_a_tab()
    {
        var guarantor = ConstituentCatalog.Find("family", "GUARANTOR")!;
        var emergency = ConstituentCatalog.Find("family", "EMERGENCY")!;
        var payer = ConstituentCatalog.Find("family", "PAYER")!;
        Assert.True(FamilyMoveInRules.PageOpen(guarantor, "move-in", "arrival"));
        Assert.True(FamilyMoveInRules.PageOpen(emergency, "move-in", "notices"));
        Assert.False(FamilyMoveInRules.PageOpen(emergency, "move-in", "arrival"));
        Assert.False(FamilyMoveInRules.PageOpen(emergency, "move-in", "checklist"));
        Assert.False(FamilyMoveInRules.PageOpen(payer, "move-in", "notices"));
    }

    [Fact]
    public void A_change_must_name_an_own_category_and_cannot_silence_an_emergency()
    {
        Assert.Empty(FamilyMoveInRules.CheckChange("GUARANTOR", "FINANCIAL", false));
        Assert.Empty(FamilyMoveInRules.CheckChange("EMERGENCY", "EMERGENCY", true));
        Assert.True(FamilyMoveInRules.CheckChange("GUARANTOR", "EMERGENCY", false).ContainsKey("category"));
        Assert.True(FamilyMoveInRules.CheckChange("PAYER", "DOCUMENT", true).ContainsKey("category"));
        Assert.True(FamilyMoveInRules.CheckChange("GUARANTOR", "MOVE_IN", null).ContainsKey("enabled"));
    }

    [Fact]
    public void The_log_holds_back_what_a_choice_turns_off_but_never_an_emergency()
    {
        var enabled = new Dictionary<string, bool> { ["FINANCIAL"] = false, ["EMERGENCY"] = false };
        var log = FamilyMoveInRules.BuildLog("GUARANTOR", enabled,
        [
            new("FINANCIAL", "Parking permit is overdue by 4 days."),
            new("DOCUMENT", "Sign the guaranty is due in 14 days."),
            new("EMERGENCY", "Emergency notice: storm."),
        ]);
        Assert.Collection(log,
            l => { Assert.False(l.Sent); Assert.Contains("turned this off", l.Reason); },
            l => Assert.True(l.Sent),
            l => Assert.True(l.Sent));
    }

    [Fact]
    public void The_log_never_lists_a_category_the_relationship_may_not_hear()
    {
        var log = FamilyMoveInRules.BuildLog("PAYER", new Dictionary<string, bool>(), [new("FINANCIAL", "a"), new("DOCUMENT", "b"), new("EMERGENCY", "c")]);
        Assert.Single(log);
        Assert.Equal("FINANCIAL", log[0].Category);
    }

    [Fact]
    public void Every_checklist_item_has_words()
    {
        foreach (var code in FamilyMoveInRules.ChecklistCodes)
        {
            Assert.NotEqual(code, FamilyMoveInRules.ChecklistTitle(code));
            Assert.NotEmpty(FamilyMoveInRules.ChecklistExplanation(code));
        }
        Assert.False(FamilyMoveInRules.IsChecklistCode("OTHER"));
    }
}
