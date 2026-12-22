using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class FamilyGuarantyRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 15);

    [Fact]
    public void The_last_day_is_still_covered()
    {
        Assert.False(FamilyGuarantyRules.HasEnded(Today, Today));
        Assert.True(FamilyGuarantyRules.HasEnded(Today.AddDays(-1), Today));
        Assert.False(FamilyGuarantyRules.HasEnded(null, Today));
        Assert.Null(FamilyGuarantyRules.ClosedReason(null, Today));
        Assert.Contains("14 December 2026", FamilyGuarantyRules.ClosedReason(new DateTime(2026, 12, 14), Today));
    }

    [Theory]
    [InlineData(null, "NOT_MATCHED")]
    [InlineData("MATCHED", "MATCHED")]
    [InlineData("REVIEW", "REVIEW")]
    [InlineData("ANYTHING", "REVIEW")]
    public void Only_a_clear_match_is_a_match(string? code, string expected) => Assert.Equal(expected, FamilyGuarantyRules.Match(code));

    [Fact]
    public void Insurance_reminds_when_ended_or_ending_soon()
    {
        Assert.Null(FamilyGuarantyRules.InsuranceReminder(Today.AddDays(FamilyGuarantyRules.RenewSoonDays + 1), Today));
        Assert.Contains("ends on", FamilyGuarantyRules.InsuranceReminder(Today.AddDays(FamilyGuarantyRules.RenewSoonDays), Today));
        Assert.Contains("ended on", FamilyGuarantyRules.InsuranceReminder(Today.AddDays(-1), Today));
    }

    [Fact]
    public void A_case_needs_a_guarantor_topic_and_words()
    {
        Assert.Empty(FamilyGuarantyRules.CheckCase("GUARANTY", "Does it cover a renewal?"));
        Assert.Equal(2, FamilyGuarantyRules.CheckCase("MOVE_IN", "short").Count);
    }
}
