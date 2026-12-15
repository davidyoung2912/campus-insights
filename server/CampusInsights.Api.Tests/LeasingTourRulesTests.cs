using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>LSG4 staffed tour rules, hand-calculated in docs/kpi-fixtures.md section 58. The limits are untuned starting values.</summary>
public class LeasingTourRulesTests
{
    // Monday 1 Feb 2027 is the clock's date in these cases.
    private static readonly DateOnly Today = new(2027, 2, 1);
    private static readonly TimeSpan Ten = TimeSpan.FromHours(10);

    [Fact]
    public void Weekday_counts_from_Monday_one_to_Sunday_seven()
    {
        Assert.Equal(1, LeasingTourRules.Weekday(new DateOnly(2027, 2, 1)));
        Assert.Equal(6, LeasingTourRules.Weekday(new DateOnly(2027, 2, 6)));
        Assert.Equal(7, LeasingTourRules.Weekday(new DateOnly(2027, 2, 7)));
    }

    [Fact]
    public void The_offer_starts_tomorrow_and_ends_at_the_horizon()
    {
        var all = Enumerable.Range(1, 7).Select(d => new TourWindow(d, Ten, 1)).ToList();
        var offer = LeasingTourRules.Offer(all, [], Today);
        Assert.Equal(LeasingTourRules.HorizonDays - LeasingTourRules.EarliestDaysAhead + 1, offer.Count);
        Assert.Equal(new DateOnly(2027, 2, 2), offer.First().Date);
        Assert.Equal(new DateOnly(2027, 2, 15), offer.Last().Date);
        Assert.DoesNotContain(offer, s => s.Date == Today);
    }

    [Fact]
    public void A_window_offers_only_its_weekday_in_time_order()
    {
        var windows = new[] { new TourWindow(2, TimeSpan.FromHours(14), 1), new TourWindow(2, Ten, 1) };
        var offer = LeasingTourRules.Offer(windows, [], Today);
        Assert.All(offer, s => Assert.Equal(2, LeasingTourRules.Weekday(s.Date)));
        Assert.Equal(new[] { Ten, TimeSpan.FromHours(14) }, offer.Take(2).Select(s => s.Start).ToArray());
    }

    [Fact]
    public void Booked_tours_use_up_places_and_a_full_time_is_not_offered()
    {
        var windows = new[] { new TourWindow(2, Ten, 2) };
        var tue = new DateOnly(2027, 2, 2);
        var one = LeasingTourRules.Offer(windows, [new TourTaken(tue, Ten, 1)], Today).First();
        Assert.Equal((tue, 1), (one.Date, one.PlacesLeft));
        var full = LeasingTourRules.Offer(windows, [new TourTaken(tue, Ten, 2)], Today);
        Assert.DoesNotContain(full, s => s.Date == tue);
        Assert.Equal(new DateOnly(2027, 2, 9), full.First().Date);
    }

    [Fact]
    public void A_property_with_no_window_offers_nothing()
    {
        Assert.Empty(LeasingTourRules.Offer([], [], Today));
    }

    [Theory]
    [InlineData("10:00", true)]
    [InlineData("09:30", true)]
    [InlineData("24:00", false)]
    [InlineData("9:30", false)]
    [InlineData("10:00:00", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void A_time_is_hh_mm_within_a_day(string? text, bool ok) => Assert.Equal(ok, LeasingTourRules.ParseTime(text) is not null);

    [Fact]
    public void Times_and_days_read_in_words()
    {
        Assert.Equal("10:00 am", LeasingTourRules.TimeLabel(Ten));
        Assert.Equal("2:30 pm", LeasingTourRules.TimeLabel(new TimeSpan(14, 30, 0)));
        Assert.Equal("14:30", LeasingTourRules.TimeKey(new TimeSpan(14, 30, 0)));
        Assert.Equal("Tue 2 Feb", LeasingTourRules.DayLabel(new DateOnly(2027, 2, 2)));
    }

    [Fact]
    public void A_booking_needs_a_time_and_the_lead_rules()
    {
        var ok = LeasingTourRules.Check(new DateOnly(2027, 2, 2), "10:00", "Dana", "dana@example.com", null, "EMAIL", true, LeasingLeadRules.ConsentVersion);
        Assert.Empty(ok);
        Assert.Contains("slot", LeasingTourRules.Check(null, "10:00", "Dana", "dana@example.com", null, "EMAIL", true, LeasingLeadRules.ConsentVersion).Keys);
        Assert.Contains("slot", LeasingTourRules.Check(new DateOnly(2027, 2, 2), "ten", "Dana", "dana@example.com", null, "EMAIL", true, LeasingLeadRules.ConsentVersion).Keys);
        Assert.Contains("consent", LeasingTourRules.Check(new DateOnly(2027, 2, 2), "10:00", "Dana", "dana@example.com", null, "EMAIL", false, LeasingLeadRules.ConsentVersion).Keys);
        Assert.Contains("phone", LeasingTourRules.Check(new DateOnly(2027, 2, 2), "10:00", "Dana", "dana@example.com", null, "PHONE", true, LeasingLeadRules.ConsentVersion).Keys);
    }

    [Fact]
    public void Reminders_follow_the_choice_and_send_nothing()
    {
        var date = new DateOnly(2027, 2, 2);
        Assert.Empty(LeasingTourRules.Reminders(date, Ten, "NONE"));
        var email = LeasingTourRules.Reminders(date, Ten, "EMAIL");
        Assert.Equal(2, email.Count);
        Assert.Equal("The day before, Mon 1 Feb", email[0].When);
        Assert.Equal("Two hours before, at 8:00 am on Tue 2 Feb", email[1].When);
        Assert.All(email, r => Assert.Equal("by email", r.How));
        Assert.Single(LeasingTourRules.Reminders(date, TimeSpan.FromHours(1), "PHONE"));
    }

    [Fact]
    public void A_booking_changes_only_while_booked_and_before_its_day()
    {
        var d = new DateOnly(2027, 2, 2);
        Assert.True(LeasingTourRules.CanChange("BOOKED", d, Today));
        Assert.False(LeasingTourRules.CanChange("BOOKED", Today, Today));
        Assert.False(LeasingTourRules.CanChange("CANCELLED", d, Today));
        Assert.False(LeasingTourRules.CanChange("NO_SHOW", d, Today));
    }

    [Fact]
    public void A_passed_booking_waits_for_a_person_and_is_never_assumed_a_no_show()
    {
        Assert.Equal("PAST", LeasingTourRules.StatusOn("BOOKED", new DateOnly(2027, 1, 30), Today));
        Assert.Equal("BOOKED", LeasingTourRules.StatusOn("BOOKED", Today, Today));
        Assert.Equal("NO_SHOW", LeasingTourRules.StatusOn("NO_SHOW", new DateOnly(2027, 1, 30), Today));
        Assert.All(LeasingTourRules.Statuses.Append("PAST"), s => Assert.NotEqual(s, LeasingTourRules.StatusLabel(s)));
    }

    [Fact]
    public void Reschedules_are_limited()
    {
        Assert.Equal(2, LeasingTourRules.ReschedulesLeft(0));
        Assert.Equal(0, LeasingTourRules.ReschedulesLeft(2));
        Assert.Equal(0, LeasingTourRules.ReschedulesLeft(5));
    }

    [Fact]
    public void No_tour_wording_promises_a_place_or_a_price()
    {
        foreach (var w in LeasingAnswerRules.PromiseWords)
            Assert.DoesNotContain(w, LeasingTourRules.Note + LeasingTourRules.FallbackNote + LeasingTourRules.ReminderNote, StringComparison.OrdinalIgnoreCase);
    }
}
