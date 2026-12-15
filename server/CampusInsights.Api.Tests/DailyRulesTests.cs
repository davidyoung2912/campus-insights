using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>The daily routine's pure rules (Campus Living CL9): requests, guest passes, parcels, amenity slots and the ledger.</summary>
public class DailyRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public void A_request_needs_a_known_category_and_ten_to_three_hundred_plain_characters()
    {
        Assert.Null(RequestRules.Check("PLUMBING", "The sink drains slowly.", null));
        Assert.Equal("category", RequestRules.Check("NOPE", "The sink drains slowly.", null)?.Field);
        Assert.Equal("description", RequestRules.Check("PLUMBING", "short", null)?.Field);
        Assert.Equal("description", RequestRules.Check("PLUMBING", new string('x', 301), null)?.Field);
        Assert.Equal("description", RequestRules.Check("PLUMBING", "Write to me at a@b.c please", null)?.Field);
        Assert.Equal("description", RequestRules.Check("PLUMBING", "Photo at http://x.test/p", null)?.Field);
        Assert.Equal("photoCode", RequestRules.Check("PLUMBING", "The sink drains slowly.", "UPLOAD-1")?.Field);
        Assert.Null(RequestRules.Check("PLUMBING", "The sink drains slowly.", "SAMPLE-LEAK"));
    }

    [Fact]
    public void The_estimated_window_is_the_typical_days_after_the_request_for_two_more_days()
    {
        var (from, to) = RequestRules.Window(Today, "PLUMBING"); // typical 2
        Assert.Equal(Today.AddDays(2), from);
        Assert.Equal(Today.AddDays(4), to);
        Assert.Equal(Today.AddDays(4), RequestRules.Window(Today, "NO-SUCH").From); // an unknown category falls back to 4
    }

    [Fact]
    public void Stages_run_in_order_and_stop_at_done()
    {
        Assert.Equal("SCHEDULED", RequestStages.Next("RECEIVED"));
        Assert.Equal("IN_PROGRESS", RequestStages.Next("SCHEDULED"));
        Assert.Equal("DONE", RequestStages.Next("IN_PROGRESS"));
        Assert.Null(RequestStages.Next("DONE"));
        Assert.Null(RequestStages.Next("UNKNOWN"));
    }

    [Fact]
    public void A_repair_is_rated_once_when_done_and_a_low_rating_asks_for_a_private_follow_up()
    {
        Assert.True(RequestRules.CanRate("DONE", null));
        Assert.False(RequestRules.CanRate("DONE", 4));
        Assert.False(RequestRules.CanRate("IN_PROGRESS", null));
        Assert.NotNull(RequestRules.CheckRating(0, null));
        Assert.NotNull(RequestRules.CheckRating(6, null));
        Assert.NotNull(RequestRules.CheckRating(3, "mail me at a@b.c"));
        Assert.Null(RequestRules.CheckRating(5, "Quick and tidy"));
        Assert.True(RequestRules.WantsFollowUp(2));
        Assert.False(RequestRules.WantsFollowUp(3));
    }

    [Theory]
    [InlineData("entry-door", "LOCK_KEY")]
    [InlineData("bathroom", "PLUMBING")]
    [InlineData("kitchen", "APPLIANCE")]
    [InlineData("lights-power", "ELECTRICAL")]
    [InlineData("bedroom", "OTHER")]
    public void An_inspection_defect_suggests_a_category(string area, string category) => Assert.Equal(category, RequestRules.CategoryForArea(area));

    [Fact]
    public void A_guest_pass_is_for_today_up_to_fourteen_days_ahead_one_or_two_nights_with_a_first_name()
    {
        Assert.Null(GuestRules.Check("Dana", Today, 1, Today));
        Assert.Null(GuestRules.Check("Anne-Marie", Today.AddDays(14), 2, Today));
        Assert.Equal("visitDate", GuestRules.Check("Dana", Today.AddDays(-1), 1, Today)?.Field);
        Assert.Equal("visitDate", GuestRules.Check("Dana", Today.AddDays(15), 1, Today)?.Field);
        Assert.Equal("nights", GuestRules.Check("Dana", Today, 3, Today)?.Field);
        Assert.Equal("nights", GuestRules.Check("Dana", Today, 0, Today)?.Field);
        Assert.Equal("guestName", GuestRules.Check("Dana99", Today, 1, Today)?.Field);
        Assert.Equal("guestName", GuestRules.Check("", Today, 1, Today)?.Field);
    }

    [Fact]
    public void A_pass_is_active_until_its_last_night_has_passed()
    {
        Assert.Equal("ACTIVE", GuestRules.Status(Today.AddDays(-1), 2, false, Today)); // nights: yesterday and today
        Assert.Equal("EXPIRED", GuestRules.Status(Today.AddDays(-2), 2, false, Today));
        Assert.Equal("CANCELLED", GuestRules.Status(Today, 1, true, Today));
        Assert.Matches("^GP-[A-Z2-9]{6}$", GuestRules.PassCode(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
    }

    [Fact]
    public void A_parcel_waiting_seven_days_is_flagged_and_a_collected_one_never_is()
    {
        Assert.False(PackageRules.CollectSoon(Today.AddDays(-6), null, Today));
        Assert.True(PackageRules.CollectSoon(Today.AddDays(-7), null, Today));
        Assert.False(PackageRules.CollectSoon(Today.AddDays(-20), Today.AddDays(-1), Today));
        Assert.Equal(0, PackageRules.DaysWaiting(Today.AddDays(1), Today));
        Assert.Matches("^PK-[A-Z2-9]{6}$", PackageRules.PickupCode(new byte[] { 9, 8, 7, 6, 5, 4, 3, 2 }));
    }

    [Fact]
    public void Slots_start_at_opening_and_a_whole_slot_must_fit_before_closing()
    {
        Assert.Equal([480, 540, 600], AmenityRules.SlotStarts(480, 660, 60));
        Assert.Equal([480, 540], AmenityRules.SlotStarts(480, 630, 60)); // 600 to 660 would run past 630
        Assert.Empty(AmenityRules.SlotStarts(480, 500, 60));
        Assert.Empty(AmenityRules.SlotStarts(480, 660, 0));
        Assert.Equal(0, AmenityRules.Remaining(1, 3));
    }

    [Fact]
    public void A_booking_not_checked_in_is_released_fifteen_minutes_after_its_start()
    {
        Assert.False(AmenityRules.Released(Today, 600, false, Today, 615));
        Assert.True(AmenityRules.Released(Today, 600, false, Today, 616));
        Assert.False(AmenityRules.Released(Today, 600, true, Today, 900));
        Assert.True(AmenityRules.Released(Today.AddDays(-1), 600, false, Today, 0));
        Assert.False(AmenityRules.Released(Today.AddDays(1), 600, false, Today, 1400));
        Assert.Equal("CANCELLED", AmenityRules.Status(true, false, Today, 600, Today, 0));
        Assert.Equal("CHECKED_IN", AmenityRules.Status(false, true, Today, 600, Today, 900));
        Assert.Equal("RELEASED", AmenityRules.Status(false, false, Today, 600, Today, 700));
        Assert.Equal("BOOKED", AmenityRules.Status(false, false, Today.AddDays(1), 600, Today, 700));
    }

    [Fact]
    public void A_charge_line_is_paid_overdue_due_or_upcoming_from_what_is_open()
    {
        Assert.Equal(0m, BalanceRules.Open(100m, 100m, 0m));
        Assert.Equal(0m, BalanceRules.Open(100m, 60m, 40m));
        Assert.Equal(25m, BalanceRules.Open(100m, 50m, 25m));
        Assert.Equal("PAID", BalanceRules.Status(Today.AddDays(-5), 0m, Today));
        Assert.Equal("OVERDUE", BalanceRules.Status(Today.AddDays(-1), 1m, Today));
        Assert.Equal("DUE", BalanceRules.Status(Today, 1m, Today));
        Assert.Equal("UPCOMING", BalanceRules.Status(Today.AddDays(1), 1m, Today));
        Assert.Contains("is paid in full", BalanceRules.Explain("RENT", Today, 100m, 100m, 0m, "PAID"));
        Assert.Contains("is still open", BalanceRules.Explain("RENT", Today.AddDays(-3), 100m, 40m, 0m, "OVERDUE"));
    }
}
