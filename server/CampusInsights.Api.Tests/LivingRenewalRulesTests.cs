using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL11, the pure renewal rules (docs/kpi-fixtures.md section 44e).</summary>
public class LivingRenewalRulesTests
{
    private static readonly DateOnly Offered = new(2026, 12, 1);
    private static readonly RenewalTerms Terms = new(800m, 816m, 836m, 824m, 912m, Offered.AddDays(14), Offered.AddDays(45));

    [Theory]
    [InlineData("STAY", 14, 816)]
    [InlineData("STAY", 15, 836)]
    [InlineData("TRANSFER", 15, 824)]
    [InlineData("UPGRADE", 1, 912)]
    public void The_rent_follows_the_answer_and_the_day(string answer, int day, int rent) =>
        Assert.Equal(rent, LivingRenewalRules.Rent(answer, Terms, Offered.AddDays(day)));

    [Fact]
    public void Leaving_has_no_rent() => Assert.Null(LivingRenewalRules.Rent("LEAVE", Terms, Offered));

    [Theory]
    [InlineData(45, false, "OPEN")]
    [InlineData(45, true, "DECIDED")]
    [InlineData(46, true, "CLOSED")]
    [InlineData(46, false, "CLOSED")]
    public void The_offer_closes_after_its_last_day(int day, bool answered, string status) =>
        Assert.Equal(status, LivingRenewalRules.Status(Terms.ClosesOn, Offered.AddDays(day), answered));

    [Fact]
    public void An_answer_needs_a_tick_the_shown_wording_and_a_reason_only_for_leaving()
    {
        Assert.Null(LivingRenewalRules.Check("STAY", null, true, "1"));
        Assert.Null(LivingRenewalRules.Check("LEAVE", "PRICE", true, "1"));
        Assert.Equal("confirmed", LivingRenewalRules.Check("STAY", null, false, "1")!.Value.Field);
        Assert.Equal("confirmed", LivingRenewalRules.Check("STAY", null, true, "0")!.Value.Field);
        Assert.Equal("reason", LivingRenewalRules.Check("STAY", "PRICE", true, "1")!.Value.Field);
        Assert.Equal("reason", LivingRenewalRules.Check("LEAVE", "NOPE", true, "1")!.Value.Field);
        Assert.Equal("answer", LivingRenewalRules.Check("MAYBE", null, true, "1")!.Value.Field);
    }
}
