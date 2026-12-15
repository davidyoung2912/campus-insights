using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>LSG2 availability rules, hand-calculated in docs/kpi-fixtures.md section 56. The limits are untuned starting values.</summary>
public class LeasingAvailabilityRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData(0, "RECENT")]
    [InlineData(35, "RECENT")]
    [InlineData(36, "OLDER")]
    public void Confidence_follows_the_age_of_the_count(int ageDays, string expected) =>
        Assert.Equal(expected, LeasingAvailabilityRules.Confidence(Today.AddDays(-ageDays), Today));

    [Fact]
    public void No_count_or_a_count_from_the_future_is_no_count()
    {
        Assert.Equal("NO_COUNT", LeasingAvailabilityRules.Confidence(null, Today));
        Assert.Equal("NO_COUNT", LeasingAvailabilityRules.Confidence(Today.AddDays(1), Today));
    }

    [Theory]
    [InlineData(40, 31, "RECENT", 9)]
    [InlineData(40, 40, "RECENT", 0)]
    [InlineData(40, 45, "OLDER", 0)]
    [InlineData(40, 0, "OLDER", 40)]
    public void Open_beds_are_rentable_less_signed_never_below_zero(int rentable, int signed, string confidence, int expected) =>
        Assert.Equal(expected, LeasingAvailabilityRules.OpenBeds(rentable, signed, confidence));

    [Fact]
    public void No_beds_on_record_or_no_count_is_unknown_never_zero()
    {
        Assert.Null(LeasingAvailabilityRules.OpenBeds(0, 0, "RECENT"));
        Assert.Null(LeasingAvailabilityRules.OpenBeds(40, 10, "NO_COUNT"));
        Assert.Equal("UNKNOWN", LeasingAvailabilityRules.Status(null));
    }

    [Theory]
    [InlineData(0, "NONE")]
    [InlineData(1, "FEW")]
    [InlineData(3, "FEW")]
    [InlineData(4, "OPEN")]
    public void Status_bands(int open, string expected) => Assert.Equal(expected, LeasingAvailabilityRules.Status(open));

    [Fact]
    public void A_property_is_its_best_known_plan_but_an_unknown_plan_blocks_none()
    {
        Assert.Equal("OPEN", LeasingAvailabilityRules.PropertyStatus(["NONE", "OPEN", "UNKNOWN"]));
        Assert.Equal("FEW", LeasingAvailabilityRules.PropertyStatus(["NONE", "FEW"]));
        Assert.Equal("NONE", LeasingAvailabilityRules.PropertyStatus(["NONE", "NONE"]));
        Assert.Equal("UNKNOWN", LeasingAvailabilityRules.PropertyStatus(["NONE", "UNKNOWN"]));
        Assert.Equal("UNKNOWN", LeasingAvailabilityRules.PropertyStatus([]));
    }

    [Fact]
    public void Nothing_known_to_be_open_offers_the_waitlist()
    {
        Assert.Equal("ASK", LeasingAvailabilityRules.Action("FEW"));
        Assert.Equal("WAITLIST", LeasingAvailabilityRules.Action("NONE"));
        Assert.Equal("WAITLIST", LeasingAvailabilityRules.Action("UNKNOWN"));
    }

    [Fact]
    public void A_rate_is_shown_only_when_positive_and_in_force()
    {
        Assert.True(LeasingAvailabilityRules.RateShown(850m, Today.AddDays(-30), Today));
        Assert.False(LeasingAvailabilityRules.RateShown(850m, Today.AddDays(1), Today));
        Assert.False(LeasingAvailabilityRules.RateShown(0m, Today.AddDays(-30), Today));
        Assert.False(LeasingAvailabilityRules.RateShown(null, null, Today));
    }
}
