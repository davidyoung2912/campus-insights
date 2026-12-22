using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>FAM10: the authority's end, payment next steps, autopay and case checks, and reminders that hold no amount.</summary>
public class FamilyPayerRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);

    [Fact]
    public void The_last_day_is_covered_and_the_next_is_closed()
    {
        Assert.Null(FamilyPayerRules.ClosedReason(Today.ToDateTime(TimeOnly.MinValue), Today));
        Assert.Null(FamilyPayerRules.ClosedReason(null, Today));
        Assert.Contains("ended", FamilyPayerRules.ClosedReason(Today.AddDays(-1).ToDateTime(TimeOnly.MinValue), Today));
    }

    [Fact]
    public void Autopay_stays_within_the_authority()
    {
        Assert.Empty(FamilyPayerRules.CheckAutopay(500m, Today, Today, Today.AddDays(30)));
        Assert.Contains("endDate", FamilyPayerRules.CheckAutopay(500m, Today.AddDays(31), Today, Today.AddDays(30)).Keys);
        Assert.Contains("limitAmount", FamilyPayerRules.CheckAutopay(10000.01m, Today, Today, Today).Keys);
        Assert.Contains("limitAmount", FamilyPayerRules.CheckAutopay(1.001m, Today, Today, Today).Keys);
    }

    [Fact]
    public void A_case_refuses_a_card_number_and_another_persons_payment()
    {
        var own = new[] { "TXN-AAAAAA" };
        Assert.Empty(FamilyPayerRules.CheckCase("DISPUTE", "I did not expect this.", "TXN-AAAAAA", own));
        Assert.Contains("message", FamilyPayerRules.CheckCase("PAYMENT", "My card 4111 1111 1111 1111 failed", null, own).Keys);
        Assert.Contains("transactionReference", FamilyPayerRules.CheckCase("REFUND", "Where is my refund?", null, own).Keys);
        Assert.Contains("transactionReference", FamilyPayerRules.CheckCase("PAYMENT", "About this payment", "TXN-BBBBBB", own).Keys);
    }

    [Theory]
    [InlineData("PAY_DUE")]
    [InlineData("PAY_FAILED")]
    [InlineData("PAY_CONFIRMED")]
    public void A_reminder_states_no_amount(string category) =>
        Assert.DoesNotContain(FamilyPayerRules.ReminderText(category, "PARKING_PERMIT"), c => char.IsDigit(c) || c == '$');

    [Fact]
    public void Only_a_failure_that_still_matters_asks_for_action()
    {
        Assert.NotNull(FamilyPayerRules.NextStep("REVERSED", true));
        Assert.Null(FamilyPayerRules.NextStep("REVERSED", false));
        Assert.Null(FamilyPayerRules.NextStep("APPLIED", false));
    }
}
