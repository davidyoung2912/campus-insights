using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.FamilyDelegateRules;

namespace CampusInsights.Api.Tests;

/// <summary>FAM8 fixtures (docs/kpi-fixtures.md, section 53g).</summary>
public class FamilyDelegateRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_pickup_is_open_until_it_is_released_or_runs_out()
    {
        Assert.Equal("OPEN", R.PickupState("OPEN", Now.AddMinutes(1), Now));
        Assert.Equal("EXPIRED", R.PickupState("OPEN", Now, Now));
        Assert.Equal("RELEASED", R.PickupState("RELEASED", Now.AddDays(-1), Now));
        Assert.Equal("PU-DEMO42", R.Normalize(" pu-demo42 "));
    }

    [Theory]
    [InlineData("TRAFFIC", 0, 600, null)]
    [InlineData("TRAFFIC", 14, 0, null)]
    [InlineData("TRAFFIC", 15, 600, "expectedDate")]
    [InlineData("TRAFFIC", -1, 600, "expectedDate")]
    [InlineData("NOPE", 1, 600, "reasonCode")]
    [InlineData("WEATHER", 1, 1440, "expectedMinute")]
    public void A_delay_needs_a_reason_and_a_near_time(string reason, int days, int minute, string? bad)
    {
        var errors = R.CheckDelay(reason, Today.AddDays(days), minute, Today);
        if (bad is null) Assert.Empty(errors); else Assert.Equal(bad, Assert.Single(errors).Key);
    }

    [Theory]
    [InlineData("+1 (555) 010-2030", true)]
    [InlineData("5550102", true)]
    [InlineData("555010", false)]
    [InlineData("call me 5550102", false)]
    [InlineData(null, false)]
    public void A_phone_number_has_7_to_15_digits(string? phone, bool ok) => Assert.Equal(ok, R.CheckPhone(phone).Count == 0);

    [Fact]
    public void Emergencies_cannot_be_turned_off_and_an_emergency_contact_hears_of_nothing_else()
    {
        Assert.Contains("category", R.CheckNotice("DELEGATE", "EMERGENCY", false, "EMAIL").Keys);
        Assert.Empty(R.CheckNotice("DELEGATE", "SUPPORT_SERVICE", true, "TEXT"));
        Assert.Equal(["EMERGENCY"], R.Categories("EMERGENCY").Select(c => c.Code));
        Assert.Contains("category", R.CheckNotice("EMERGENCY", "SUPPORT_SERVICE", true, "EMAIL").Keys);
    }

    [Fact]
    public void A_pass_reference_is_stable_and_is_not_the_id() =>
        Assert.Equal("DP-ABCDEF", R.PassReference(Guid.Parse("abcdef12-3456-7890-abcd-ef1234567890")));
}
