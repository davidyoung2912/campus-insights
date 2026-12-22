using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL12 rules. Figures are in docs/kpi-fixtures.md section 44f.</summary>
public class MoveOutRulesTests
{
    [Fact]
    public void The_deposit_holds_what_was_not_agreed()
    {
        var f = MoveOutRules.Figures(600m, [(85m, "ACKNOWLEDGED"), (60m, "DISPUTED"), (20m, "SEEN"), (10m, "WITHDRAWN")]);
        Assert.Equal(new DepositFigures(600m, 85m, 80m, 435m), f);
        Assert.Equal(0m, MoveOutRules.Figures(50m, [(85m, "ACKNOWLEDGED")]).ToReturn);
    }

    [Fact]
    public void Times_are_the_last_seven_days_of_the_lease_and_never_today_or_earlier()
    {
        var today = new DateOnly(2027, 1, 1);
        Assert.Equal(7, MoveOutRules.Dates(today.AddDays(18), today).Count);
        Assert.Equal(today.AddDays(12), MoveOutRules.Dates(today.AddDays(18), today)[0]);
        Assert.Equal([today.AddDays(1), today.AddDays(2)], MoveOutRules.Dates(today.AddDays(2), today));
        Assert.Empty(MoveOutRules.Dates(today, today));
    }

    [Fact]
    public void Every_check_has_one_code_and_a_forwarding_address_is_checked()
    {
        var codes = MoveOutRules.Audit.Select(a => a.Code).Concat(MoveOutRules.Bills.Select(b => b.Code)).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
        Assert.All(codes, c => Assert.True(MoveOutRules.KnownCheck(c)));
        Assert.Null(MoveOutRules.CheckForwarding("1 Example Way", "Testville", "PA", "19104"));
        Assert.Equal("zip", MoveOutRules.CheckForwarding("1 Example Way", "Testville", "PA", "1910")?.Field);
        Assert.Equal("state", MoveOutRules.CheckForwarding("1 Example Way", "Testville", "Penn", "19104")?.Field);
    }
}
