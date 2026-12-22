using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The tools over the V2 reviews, by hand (docs/kpi-fixtures.md section 90).</summary>
public class DeskToolTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 1);
    private static readonly Dictionary<string, decimal> None = [];

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void Waiting_leads_take_whole_days()
    {
        // Three leads past a day, one asked today. 3 at 2 a day is 2 days; the oldest has waited 5.
        var waiting = new[] { 5, 3, 1, 0 }.Select(d => new WaitingLeadRow { InquiryDate = AsOf.AddDays(-d) }).ToList();
        var r = ToolCalculators.LeadFollowUp(waiting, AsOf, new Dictionary<string, decimal> { ["perDay"] = 2m });
        Assert.Equal(3m, Fact(r, "waiting"));
        Assert.Equal(2m, Fact(r, "days"));
        Assert.Equal(5m, Fact(r, "oldest"));
    }

    [Fact]
    public void Offers_still_to_send_take_the_same_uplift()
    {
        // 1,000 a bed on 2 beds and 800 on 1 bed, with no offer, at 5%: (50 x 2 + 40 x 1) x 12 = 1,680.
        var leases = new[]
        {
            new RenewalLeaseRow { IsCurrent = true, Beds = 2, MonthlyRent = 1000m },
            new RenewalLeaseRow { IsCurrent = true, Beds = 1, MonthlyRent = 800m },
            new RenewalLeaseRow { IsCurrent = true, Beds = 1, MonthlyRent = 900m, OfferDate = AsOf },
        };
        var r = ToolCalculators.RenewalOffer(leases, new Dictionary<string, decimal> { ["upliftPercent"] = 5m });
        Assert.Equal(2m, Fact(r, "leases"));
        Assert.Equal(1680m, Fact(r, "change"));
        Assert.True(r.Hypothetical);
    }

    [Fact]
    public void A_block_is_beds_by_nights_by_rate_and_needs_a_rate()
    {
        var typed = ToolCalculators.SummerBlock([], AsOf, new Dictionary<string, decimal> { ["beds"] = 10m, ["nights"] = 7m, ["nightlyRate"] = 30m });
        Assert.Equal(2100m, Fact(typed, "block"));
        Assert.Null(Fact(ToolCalculators.SummerBlock([], AsOf, None), "block"));
    }

    [Fact]
    public void Staff_needed_is_rounded_up_for_each_hour()
    {
        // 13 arrivals at 6 a person needs 3; 2 are planned.
        var slots = new[] { new ArrivalSlotRow { SlotStart = AsOf.ToDateTime(new TimeOnly(9, 0)), Capacity = 20, StaffCount = 2, Booked = 13 } };
        var r = ToolCalculators.MoveWeekend(slots, AsOf, None);
        Assert.Equal(1m, Fact(r, "short"));
        Assert.Equal(1m, Fact(r, "hours"));
        Assert.Equal(3m, Fact(r, "peak"));
    }

    [Fact]
    public void Cash_with_no_receipts_has_no_outlook()
    {
        var r = ToolCalculators.CashOutlook(new PaymentFacts([], [], [], [], []), AsOf, None);
        Assert.Null(Fact(r, "outlook"));
        Assert.Null(Fact(r, "weekly"));
    }
}
