using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL10b rules: events, the moderated board, clubs, the packing list and bill split.</summary>
public class CommunityLifeRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 15);

    [Fact]
    public void An_event_is_open_full_going_or_past()
    {
        Assert.Equal("PAST", CommunityLifeRules.EventStatus(Today.AddDays(-1), Today, 10, 3, false));
        Assert.Equal("OPEN", CommunityLifeRules.EventStatus(Today, Today, 10, 3, false));
        Assert.Equal("OPEN", CommunityLifeRules.EventStatus(Today, Today, null, 300, false));
        Assert.Equal("FULL", CommunityLifeRules.EventStatus(Today, Today, 10, 10, false));
        Assert.Equal("GOING", CommunityLifeRules.EventStatus(Today, Today, 10, 10, true));
        Assert.Equal(0, CommunityLifeRules.SpotsLeft(10, 12));
        Assert.Null(CommunityLifeRules.SpotsLeft(null, 5));
    }

    [Fact]
    public void Dietary_needs_come_from_the_list_once_each_and_at_most_four()
    {
        Assert.Null(CommunityLifeRules.CheckDiet(null));
        Assert.Null(CommunityLifeRules.CheckDiet(["VEGAN", "HALAL"]));
        Assert.NotNull(CommunityLifeRules.CheckDiet(["VEGAN", "VEGAN"]));
        Assert.NotNull(CommunityLifeRules.CheckDiet(["PALEO"]));
        Assert.NotNull(CommunityLifeRules.CheckDiet(["VEGAN", "HALAL", "KOSHER", "NUT_FREE", "GLUTEN_FREE"]));
    }

    [Fact]
    public void An_old_announcement_is_earlier_unless_pinned()
    {
        Assert.True(CommunityLifeRules.IsEarlier(Today.AddDays(-31), Today, false));
        Assert.False(CommunityLifeRules.IsEarlier(Today.AddDays(-30), Today, false));
        Assert.False(CommunityLifeRules.IsEarlier(Today.AddDays(-90), Today, true));
    }

    [Theory]
    [InlineData("LOST", "Blue scarf", "Left in the laundry room on Friday.", false)]
    [InlineData("NOPE", "Blue scarf", "Left in the laundry room on Friday.", true)]
    [InlineData("LOST", "Hi", "Left in the laundry room on Friday.", true)]
    [InlineData("LOST", "Blue scarf", "Hmm", true)]
    [InlineData("LOST", "Blue scarf", "Write to me at a@b.com please", true)]
    [InlineData("SWAP", "Desk lamp", "See www.example.org for a picture", true)]
    [InlineData("ASK", "Call me", "My number is 555 123 4567 anytime", true)]
    [InlineData("ASK", "Room 12", "Meet at 6 on floor 3 near room 12", false)]
    public void A_post_is_plain_words_with_no_address_or_number(string category, string title, string body, bool refused)
    {
        Assert.Equal(refused, CommunityLifeRules.CheckPost(category, title, body) is not null);
    }

    [Fact]
    public void A_post_over_the_limits_is_refused()
    {
        Assert.NotNull(CommunityLifeRules.CheckPost("ASK", new string('a', 61), "Fine body text"));
        Assert.NotNull(CommunityLifeRules.CheckPost("ASK", "Fine title", new string('a', 201)));
    }

    [Fact]
    public void Only_published_posts_can_be_reported_and_two_reports_hold_one()
    {
        Assert.True(CommunityLifeRules.BoardVisible("PUBLISHED", false));
        Assert.False(CommunityLifeRules.BoardVisible("PENDING", false));
        Assert.True(CommunityLifeRules.BoardVisible("PENDING", true));
        Assert.False(CommunityLifeRules.BoardVisible("HELD", false));
        Assert.True(CommunityLifeRules.CanReport("PUBLISHED", false, false));
        Assert.False(CommunityLifeRules.CanReport("PUBLISHED", true, false));
        Assert.False(CommunityLifeRules.CanReport("PUBLISHED", false, true));
        Assert.False(CommunityLifeRules.CanReport("PENDING", false, false));
        Assert.Equal("PUBLISHED", CommunityLifeRules.StateAfterReport("PUBLISHED", 1));
        Assert.Equal("HELD", CommunityLifeRules.StateAfterReport("PUBLISHED", CommunityLifeParameters.ReportsToHold));
        Assert.Equal("RESOLVED", CommunityLifeRules.StateAfterReport("RESOLVED", 9));
        Assert.True(CommunityLifeRules.CanResolve("PUBLISHED", true));
        Assert.False(CommunityLifeRules.CanResolve("PENDING", true));
    }

    [Fact]
    public void Clubs_have_a_limit()
    {
        Assert.True(CommunityLifeRules.CanJoinClub(CommunityLifeParameters.MaxClubs - 1));
        Assert.False(CommunityLifeRules.CanJoinClub(CommunityLifeParameters.MaxClubs));
    }

    [Fact]
    public void Every_packing_item_has_a_unique_code_and_a_group()
    {
        Assert.Equal(CommunityLifeRules.Packing.Count, CommunityLifeRules.Packing.Select(i => i.Code).Distinct().Count());
        Assert.All(CommunityLifeRules.Packing, i => Assert.False(string.IsNullOrWhiteSpace(i.Group)));
        Assert.NotNull(CommunityLifeRules.FindItem("KETTLE"));
        Assert.Null(CommunityLifeRules.FindItem("NOPE"));
    }

    [Fact]
    public void A_bill_is_a_positive_amount_in_cents_and_not_in_the_future_or_too_old()
    {
        Assert.Null(CommunityLifeRules.CheckBill("INTERNET", 59.99m, Today, Today));
        Assert.NotNull(CommunityLifeRules.CheckBill("NOPE", 10m, Today, Today));
        Assert.NotNull(CommunityLifeRules.CheckBill("INTERNET", 0m, Today, Today));
        Assert.NotNull(CommunityLifeRules.CheckBill("INTERNET", 10.005m, Today, Today));
        Assert.NotNull(CommunityLifeRules.CheckBill("INTERNET", 2000.01m, Today, Today));
        Assert.NotNull(CommunityLifeRules.CheckBill("INTERNET", 10m, Today.AddDays(1), Today));
        Assert.NotNull(CommunityLifeRules.CheckBill("INTERNET", 10m, Today.AddDays(-61), Today));
        Assert.Equal(5999, CommunityLifeRules.ToCents(59.99m));
    }

    [Theory]
    [InlineData(6000, 3, 0)]
    [InlineData(1000, 3, 0)]
    [InlineData(1000, 3, 1)]
    [InlineData(1001, 4, 3)]
    [InlineData(1, 5, 2)]
    public void Shares_always_add_up_to_the_bill_and_differ_by_at_most_a_cent(long total, int members, int turn)
    {
        var shares = CommunityLifeRules.Shares(total, members, turn);
        Assert.Equal(members, shares.Length);
        Assert.Equal(total, shares.Sum());
        Assert.True(shares.Max() - shares.Min() <= 1);
    }

    [Fact]
    public void The_extra_cent_moves_from_bill_to_bill()
    {
        Assert.Equal(new long[] { 334, 333, 333 }, CommunityLifeRules.Shares(1000, 3, 0));
        Assert.Equal(new long[] { 333, 334, 333 }, CommunityLifeRules.Shares(1000, 3, 1));
        Assert.Equal(new long[] { 333, 333, 334 }, CommunityLifeRules.Shares(1000, 3, 2));
    }

    [Fact]
    public void Balances_sum_to_zero_and_say_who_is_owed()
    {
        var net = CommunityLifeRules.Balances([(1, 6000), (0, 4500), (2, 1001)], 3);
        Assert.Equal(0, net.Sum());
        Assert.True(net[1] > 0);
        Assert.Equal(0, CommunityLifeRules.Balances([], 3).Sum());
        Assert.Equal(new long[] { 0, 0, 0 }, CommunityLifeRules.Balances([], 3));
    }

    [Fact]
    public void Settling_pays_the_biggest_debt_to_the_biggest_credit_and_clears_everyone()
    {
        var net = new long[] { -2000, 4000, -2000 };
        var plan = CommunityLifeRules.Settle(net);
        Assert.Equal(new[] { new Transfer(0, 1, 2000), new Transfer(2, 1, 2000) }, plan.ToArray());
        var left = net.ToArray();
        foreach (var t in plan) { left[t.From] += t.Cents; left[t.To] -= t.Cents; }
        Assert.All(left, x => Assert.Equal(0, x));
        Assert.Empty(CommunityLifeRules.Settle([0, 0, 0]));
    }

    [Fact]
    public void Settling_a_larger_household_uses_fewer_payments_than_pairs()
    {
        var net = new long[] { 3000, -1000, -500, -1500 };
        var plan = CommunityLifeRules.Settle(net);
        Assert.True(plan.Count <= 3);
        Assert.Equal(3000, plan.Sum(t => t.Cents));
    }
}
