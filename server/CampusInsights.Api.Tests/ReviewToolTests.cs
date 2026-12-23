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

    [Fact]
    public void An_unlet_bed_costs_a_year_of_rent_over_fifty_two_weeks()
    {
        var leases = new[] { new SignedLeaseRow { LeaseCode = "L", Beds = 1, MonthlyRent = 1300m, ChangeTypeCode = "NO_SHOW" } };
        Assert.Equal(300m, Fact(ToolCalculators.EmptyWeek(leases, Name, NoChoice), "week"));
        Assert.Equal(2600m, Fact(ToolCalculators.WaiverCost(leases, Name, new Dictionary<string, decimal> { ["months"] = 2m }, NoChoice), "cost"));
    }

    [Fact]
    public void New_beds_are_a_share_of_the_latest_enrolment()
    {
        var supply = new[] { new SupplyRow { CampusName = "C", Beds = 500, DeliveryYear = 2027, StageCode = "PLANNED", DistanceKm = 1m } };
        var enrolment = new[] { new EnrolmentRow { CampusName = "C", FallYear = 2025, Enrolment = 10000 }, new EnrolmentRow { CampusName = "C", FallYear = 2024, Enrolment = 100 } };
        Assert.Equal(0.05m, Fact(ToolCalculators.SupplyShare(supply, enrolment, AsOf), "highest"));
        Assert.Equal(500m, Fact(ToolCalculators.SupplyDeliveries(supply, AsOf), "near"));
    }

    [Fact]
    public void Five_star_reviews_needed_round_up()
    {
        // Three reviews of 3 stars: (4 x 3 - 9) / 1 = 3.
        var reviews = Enumerable.Range(0, 3).Select(i => new PublicReviewRow { ReviewCode = $"R{i}", Stars = 3, PostedDate = AsOf, ThemeCode = "NOISE" }).ToList();
        Assert.Equal(3m, Fact(ToolCalculators.StarsNeeded(reviews, None), "needed"));
        Assert.Equal(1m, Fact(ToolCalculators.ReplyWorkload(reviews, AsOf, None), "days"));
    }

    [Fact]
    public void A_deposit_lag_uses_last_years_rate_on_the_same_day()
    {
        // Half deposited last year; 100 admitted now and 40 deposited is 10 behind.
        var signals = new[] { new AdmissionSignalRow { CampusName = "C", FallYear = 2026, AsOfDate = AsOf, Admitted = 100, Deposited = 40 },
            new AdmissionSignalRow { CampusName = "C", FallYear = 2025, AsOfDate = AsOf.AddYears(-1), Admitted = 80, Deposited = 40 } };
        Assert.Equal(10m, Fact(ToolCalculators.DepositLag(signals), "behind"));
        Assert.Null(Fact(ToolCalculators.DepositLag(signals.Take(1).ToList()), "behind"));
    }

    [Fact]
    public void Arrivals_over_capacity_fill_free_places_first()
    {
        var at = AsOf.AddDays(5).ToDateTime(TimeOnly.MinValue);
        var slots = new[] { new ArrivalSlotRow { PropertyCode = "A", SlotStart = at, Capacity = 4, Booked = 7 }, new ArrivalSlotRow { PropertyCode = "A", SlotStart = at.AddHours(1), Capacity = 4, Booked = 3 } };
        var r = ToolCalculators.SlotsNeeded(slots, AsOf, Name, new Dictionary<string, decimal> { ["extra"] = 3m });
        Assert.Equal(2m, Fact(r, "needed"));
        Assert.Equal(1m, Fact(ToolCalculators.SpareSlots(slots, AsOf, Name), "places"));
    }

    [Fact]
    public void Cost_per_attendee_is_a_ratio_of_sums()
    {
        var events = new[] { new ProgrammeEventRow { EventCode = "1", TypeCode = "SOCIAL", EventDate = AsOf, ActualCost = 100m, Attendance = 1 },
            new ProgrammeEventRow { EventCode = "2", TypeCode = "SOCIAL", EventDate = AsOf, ActualCost = 100m, Attendance = 99 } };
        Assert.Equal(2m, Fact(ToolCalculators.AttendeeCost(events, AsOf), "per"));
    }

    [Fact]
    public void A_unit_takes_only_residents_of_its_plan_with_no_clash()
    {
        var facts = new AssignmentFacts(
            [new BedRow { PropertyCode = "A", UnitCode = "101", BedCode = "101-A", FloorPlanName = "4x4", LeaseCode = "IN", EarlyRiser = true },
             new BedRow { PropertyCode = "A", UnitCode = "101", BedCode = "101-B", FloorPlanName = "4x4" }],
            [new ResidentToPlaceRow { LeaseCode = "Y", PropertyCode = "A", FloorPlanName = "4x4", EarlyRiser = true },
             new ResidentToPlaceRow { LeaseCode = "N", PropertyCode = "A", FloorPlanName = "4x4", EarlyRiser = false }], [], []);
        Assert.Equal(1m, Fact(ToolCalculators.WhoFits(facts, Name, NoChoice), "fits"));
        Assert.Equal(1m, Fact(ToolCalculators.UnitsNeeded(facts, Name), "short"));
    }

    [Fact]
    public void A_peer_figure_is_the_peers_sums_divided()
    {
        var month = new DateOnly(2026, 2, 1);
        BenchmarkRow Row(string code, decimal top, decimal bottom) => new() { PropertyCode = code, PropertyName = code, RegionName = "R", MonthStart = month, Numerator = top, Denominator = bottom };
        var rows = new[] { Row("A", 90m, 100m), Row("B", 9m, 10m), Row("C", 50m, 100m) };
        var properties = new[] { "A", "B", "C" }.Select(c => new ReviewPropertyRow { PropertyId = Guid.NewGuid(), PropertyCode = c, Beds = 100 }).ToList();
        var measure = BenchmarkReviews.Measures[0];
        var peers = ToolCalculators.PeerPick(rows, measure, properties, NoChoice, properties[0].PropertyId);
        Assert.Equal(0.5364m, Fact(peers, "peers"));
        Assert.Equal(0.9m, Fact(ToolCalculators.BenchmarkGap(rows, measure, properties, NoChoice, null), "median"));
    }
}
