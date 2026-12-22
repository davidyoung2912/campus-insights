using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>FAM6: what a resident may share, for how long, and when an access has ended.</summary>
public class FamilySharingRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);
    private static readonly DateOnly MoveIn = new(2027, 1, 10);
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private static IReadOnlyDictionary<string, string[]> Check(string role, string[]? topics, DateOnly? lastDay, bool atMoveIn = false, DateOnly? businessToday = null) =>
        FamilySharingRules.Check(role, topics, "Help with the move", lastDay, atMoveIn, Today, businessToday ?? Today, MoveIn);

    [Fact]
    public void Sharing_nothing_private_is_allowed() => Assert.Empty(Check("SUPPORTER", [], Today.AddDays(30)));

    [Fact]
    public void Pickup_is_for_a_delegate_only()
    {
        Assert.Contains("topics", Check("SUPPORTER", ["MOVE_IN_PICKUP"], Today.AddDays(30)).Keys);
        Assert.Empty(Check("DELEGATE", ["MOVE_IN_PICKUP"], Today.AddDays(30)));
    }

    [Theory]
    [InlineData("SUPPORTER", 180, true)]
    [InlineData("SUPPORTER", 181, false)]
    [InlineData("DELEGATE", 90, true)]
    [InlineData("DELEGATE", 91, false)]
    [InlineData("SUPPORTER", -1, false)]
    public void The_last_day_has_a_limit(string role, int days, bool allowed) => Assert.Equal(allowed, !Check(role, [], Today.AddDays(days)).ContainsKey("lastDay"));

    [Fact]
    public void Ending_at_move_in_is_offered_to_a_delegate_up_to_move_in_day()
    {
        Assert.Empty(Check("DELEGATE", [], null, true, MoveIn));
        Assert.Contains("endsAtMoveIn", Check("DELEGATE", [], null, true, MoveIn.AddDays(1)).Keys);
        Assert.Contains("endsAtMoveIn", Check("SUPPORTER", [], null, true).Keys);
    }

    [Fact]
    public void An_access_ending_at_move_in_lasts_through_that_day_and_not_after()
    {
        Assert.Equal("ACTIVE", FamilySharingRules.Status("ACTIVE", null, true, MoveIn, MoveIn, Now));
        Assert.Equal("EXPIRED", FamilySharingRules.Status("ACTIVE", null, true, MoveIn, MoveIn.AddDays(1), Now));
    }

    [Fact]
    public void The_last_day_is_included()
    {
        var end = FamilySharingRules.EndUtcFor(Today);
        Assert.Equal(new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc), end);
        Assert.Equal(Today, FamilySharingRules.LastDayFor(end));
        Assert.Equal("ACTIVE", FamilySharingRules.Status("ACTIVE", end, false, MoveIn, Today, Now));
        Assert.Equal("ENDED", FamilySharingRules.Status("REVOKED", end, false, MoveIn, Today, Now));
    }
}
