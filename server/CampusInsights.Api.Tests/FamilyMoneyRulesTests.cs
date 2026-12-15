using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class FamilyMoneyRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("DUE", 13, "OVERDUE")]
    [InlineData("DUE", 14, "DUE_SOON")]
    [InlineData("DUE", 21, "DUE_SOON")]
    [InlineData("DUE", 22, "DUE")]
    [InlineData("PAID", 1, "PAID")]
    public void A_due_date_has_a_state(string status, int day, string expected) =>
        Assert.Equal(expected, FamilyMoneyRules.State(status, new DateOnly(2026, 12, day), Today));

    [Fact]
    public void Days_left_counts_from_today_and_a_paid_charge_has_none()
    {
        Assert.Equal(14, FamilyMoneyRules.DaysLeft("DUE", new DateOnly(2026, 12, 28), Today));
        Assert.Equal(-4, FamilyMoneyRules.DaysLeft("DUE", new DateOnly(2026, 12, 10), Today));
        Assert.Null(FamilyMoneyRules.DaysLeft("PAID", new DateOnly(2026, 12, 10), Today));
    }

    [Theory]
    [InlineData("GUARANTOR", "DUE", true)]
    [InlineData("PAYER", "DUE", true)]
    [InlineData("EMERGENCY", "DUE", false)]
    [InlineData("PAYER", "PAID", false)]
    public void Only_a_guarantor_or_payer_pays_a_charge_that_is_due(string rel, string status, bool expected) =>
        Assert.Equal(expected, FamilyMoneyRules.CanPay(rel, status));

    [Fact]
    public void The_balance_is_what_is_unpaid()
    {
        Assert.Equal(1370.00m, FamilyMoneyRules.BalanceDue([(1150.00m, "DUE"), (220.00m, "DUE"), (35.00m, "PAID")]));
        Assert.Equal(0m, FamilyMoneyRules.BalanceDue([]));
    }

    [Fact]
    public void The_payment_reference_comes_from_the_charge_and_repeats()
    {
        var id = Guid.Parse("a1b2c3d4-0000-0000-0000-000000000000");
        Assert.Equal("PAY-A1B2C3D4", FamilyMoneyRules.PaymentReference(id));
        Assert.Equal(FamilyMoneyRules.PaymentReference(id), FamilyMoneyRules.PaymentReference(id));
    }

    [Fact]
    public void Every_charge_code_has_words()
    {
        foreach (var code in new[] { "SECURITY_DEPOSIT", "FIRST_MONTH_RENT", "PARKING_PERMIT", "UTILITY_SETUP" })
        {
            Assert.NotEqual(code, FamilyMoneyRules.ChargeTitle(code));
            Assert.NotEmpty(FamilyMoneyRules.ChargeExplanation(code));
        }
    }
}
