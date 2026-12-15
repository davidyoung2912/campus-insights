using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class ConnectRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("ACTIVE", null, null, "2027-06-01", "ACTIVE")]
    [InlineData("ACTIVE", null, null, "2027-01-13", "REVIEW_DUE")]
    [InlineData("ACTIVE", null, null, "2026-12-14", "REVIEW_DUE")]
    [InlineData("ACTIVE", null, null, "2026-12-13", "REVIEW_OVERDUE")]
    [InlineData("ACTIVE", "2026-12-13", null, "2027-06-01", "ENDED")]
    [InlineData("ACTIVE", null, "2026-12-13", "2027-06-01", "ENDED")]
    [InlineData("ACTIVE", "2026-12-14", "2027-12-31", "2027-06-01", "ACTIVE")]
    [InlineData("SUSPENDED", "2026-01-01", null, "2020-01-01", "SUSPENDED")]
    public void State_follows_the_hand_set_status_then_the_dates(string stored, string? entEnd, string? agrEnd, string review, string expected) =>
        Assert.Equal(expected, ConnectRules.State(stored, entEnd is null ? null : DateOnly.Parse(entEnd), agrEnd is null ? null : DateOnly.Parse(agrEnd), DateOnly.Parse(review), Today));

    [Theory]
    [InlineData("ACTIVE", true)]
    [InlineData("REVIEW_DUE", true)]
    [InlineData("REVIEW_OVERDUE", false)]
    [InlineData("SUSPENDED", false)]
    [InlineData("ENDED", false)]
    public void Only_active_and_review_due_are_in_force(string state, bool expected)
    {
        Assert.Equal(expected, ConnectRules.InForce(state));
        Assert.Equal(!expected, ConnectRules.Reason(state) is not null);
    }

    [Fact]
    public void An_agreement_permits_only_a_listed_product_and_action_while_in_force()
    {
        (string, string)[] ents = [("SCORECARD", "VIEW"), ("OBLIGATIONS", "SUBMIT_EVIDENCE")];
        Assert.True(ConnectRules.Permits("ACTIVE", ents, "SCORECARD", "VIEW"));
        Assert.True(ConnectRules.Permits("REVIEW_DUE", ents, "OBLIGATIONS", "SUBMIT_EVIDENCE"));
        Assert.False(ConnectRules.Permits("ACTIVE", ents, "SCORECARD", "COMMENT"));
        Assert.False(ConnectRules.Permits("ACTIVE", ents, "EVIDENCE_ROOM", "VIEW"));
        Assert.False(ConnectRules.Permits("REVIEW_OVERDUE", ents, "SCORECARD", "VIEW"));
        Assert.False(ConnectRules.Permits("SUSPENDED", ents, "SCORECARD", "VIEW"));
    }

    [Fact]
    public void Only_sensible_product_and_action_pairs_exist()
    {
        foreach (var p in ConnectRules.DataProducts) Assert.True(ConnectRules.IsValidPair(p, "VIEW"));
        Assert.False(ConnectRules.IsValidPair("EMERGENCY_RELAY", "COMMENT"));
        Assert.False(ConnectRules.IsValidPair("SCORECARD", "SUBMIT_EVIDENCE"));
        Assert.True(ConnectRules.IsValidPair("OBLIGATIONS", "SUBMIT_EVIDENCE"));
        Assert.False(ConnectRules.IsValidPair("NOPE", "VIEW"));
        Assert.False(ConnectRules.IsValidPair("SCORECARD", "NOPE"));
    }

    [Fact]
    public void Each_partner_role_sees_only_its_own_products()
    {
        foreach (var p in ConnectRules.DataProducts) Assert.True(ConnectRules.RoleCanSee("DIRECTOR", p));
        Assert.True(ConnectRules.RoleCanSee("FACILITIES", "MILESTONES"));
        Assert.False(ConnectRules.RoleCanSee("FACILITIES", "SCORECARD"));
        Assert.False(ConnectRules.RoleCanSee("FACILITIES", "REPORT_PACKAGE"));
        Assert.False(ConnectRules.RoleCanSee("STRANGER", "MILESTONES"));
    }

    [Fact]
    public void Only_active_and_suspended_can_be_set_by_hand()
    {
        Assert.True(ConnectRules.IsSettable("ACTIVE")); Assert.True(ConnectRules.IsSettable("SUSPENDED"));
        Assert.False(ConnectRules.IsSettable("ENDED")); Assert.False(ConnectRules.IsSettable("REVIEW_OVERDUE")); Assert.False(ConnectRules.IsSettable(null));
    }

    [Fact]
    public void A_review_sets_the_next_one_a_fixed_interval_ahead() =>
        Assert.Equal(Today.AddDays(ConnectRules.ReviewIntervalDays), ConnectRules.NextReviewAfter(Today));

    [Fact]
    public void The_excluded_data_list_names_what_is_never_shared()
    {
        Assert.Equal(7, ConnectRules.ExcludedData.Count);
        Assert.Contains("Resident rosters", ConnectRules.ExcludedData);
    }

    [Fact]
    public void Every_connect_role_in_the_catalogue_is_known_to_the_rules()
    {
        foreach (var r in ConstituentCatalog.All.Where(x => x.Product == "connect"))
            Assert.Contains(ConnectRules.DataProducts, p => ConnectRules.RoleCanSee(r.Code, p));
    }
}
