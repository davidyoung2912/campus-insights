using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The TE2 review tools' fixtures (docs/tool-fixtures.md).</summary>
public class ReviewToolTests
{
    private static readonly DateOnly AsOf = new(2026, 3, 20);
    private static readonly Dictionary<string, decimal> None = [];
    private static readonly Dictionary<string, string> NoChoice = [];

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static string Name(string code) => code;

    private static ReviewItem Item(string review, string status, bool mine, DateOnly? due) =>
        new(review, new ReviewRecordRow { Title = "x", PropertyName = "P", StatusCode = status, IsMine = mine, TargetDate = due, RequestedDate = AsOf });

    [Fact]
    public void A_finished_record_is_neither_waiting_nor_late()
    {
        var items = new[]
        {
            Item("Lead desk", ReviewStatus.Pending, false, AsOf.AddDays(-1)),
            Item("Lead desk", ReviewStatus.Done, true, AsOf.AddDays(-9)),
            Item("Renewal desk", ReviewStatus.Open, true, AsOf),
        };
        var first = ToolCalculators.WhereFirst(items, AsOf);
        Assert.Equal(1m, Fact(first, "waiting"));
        Assert.Equal(1m, Fact(first, "late"));
        var queue = ToolCalculators.ReviewQueue(items, AsOf);
        Assert.Equal(1m, Fact(queue, "mine"));
        Assert.Equal(1m, Fact(queue, "others"));
    }

    [Fact]
    public void Inquiries_outside_the_cover_hours_are_a_share_of_all()
    {
        var hours = new[] { (8, 1), (9, 2), (16, 4), (17, 1) }.Select(h => new LeadHourRow { Hour = h.Item1, Leads = h.Item2 }).ToList();
        var r = ToolCalculators.ReplyCover(hours, None);
        Assert.Equal(2m, Fact(r, "outside"));
        Assert.Equal(0.25m, Fact(r, "share"));
    }

    [Fact]
    public void Signed_per_hundred_is_a_ratio_of_sums()
    {
        var cohorts = new[] { new LeadCohortRow { PropertyCode = "A", Inquired = 10, Signed = 5 }, new LeadCohortRow { PropertyCode = "B", Inquired = 90, Signed = 5 } };
        Assert.Equal(10m, Fact(ToolCalculators.SignedPerHundred(cohorts, Name), "per"));
        Assert.Null(Fact(ToolCalculators.SignedPerHundred([], Name), "per"));
    }

    [Fact]
    public void A_higher_offer_breaks_even_after_so_many_empty_months()
    {
        // 1000 up 20% is 1200: 2400 a year more, which is two months at 1200.
        var leases = new[] { new RenewalLeaseRow { LeaseCode = "L", IsCurrent = true, Beds = 1, MonthlyRent = 1000m } };
        var r = ToolCalculators.OfferBreakeven(leases, Name, new Dictionary<string, decimal> { ["upliftPercent"] = 20m }, NoChoice);
        Assert.Equal(2400m, Fact(r, "yearly"));
        Assert.Equal(2m, Fact(r, "months"));
    }

    [Fact]
    public void A_target_is_counted_against_the_beds_still_open()
    {
        var leases = new[]
        {
            new RenewalLeaseRow { IsCurrent = true, Beds = 4, OfferDate = AsOf, ResponseCode = "ACCEPTED" },
            new RenewalLeaseRow { IsCurrent = true, Beds = 2, OfferDate = AsOf, ResponseCode = "DECLINED" },
            new RenewalLeaseRow { IsCurrent = true, Beds = 4 },
        };
        var r = ToolCalculators.AcceptanceNeeded(leases, AsOf, new Dictionary<string, decimal> { ["targetPercent"] = 60m });
        Assert.Equal(2m, Fact(r, "needed"));
        Assert.Equal(0.5m, Fact(r, "rate"));
    }

    [Fact]
    public void Bed_nights_after_the_first_of_August_are_counted()
    {
        var stays = new[] { new ShortStayRow { BookingCode = "S", Beds = 10, ArrivalDate = new(2026, 7, 1), DepartureDate = new(2026, 8, 4), HeldDate = AsOf } };
        var r = ToolCalculators.StayOverlap(stays, AsOf, Name);
        Assert.Equal(30m, Fact(r, "nights"));
    }

    [Fact]
    public void A_check_with_no_finished_work_has_no_average()
    {
        var checks = new[] { new ApplicationCheckRow { ApplicationCode = "A", CheckTypeCode = "INCOME", RequestedDate = AsOf.AddDays(-3) } };
        Assert.Null(Fact(ToolCalculators.SlowestCheck(checks, AsOf), "slowest"));
        Assert.Contains("income", ToolCalculators.DocumentRequest(checks, Name, NoChoice).Draft);
    }
}
