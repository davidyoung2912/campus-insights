using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

public class LeasingFunnelTests
{
    private static readonly Guid P = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    private static FunnelLeadFact Lead(double createdHoursAgo, double? contactedAfterHours = null, int repeat = 0, bool tour = false, bool app = false) =>
        new(P, "S-001", "Alpha", Now.AddHours(-createdHoursAgo), contactedAfterHours is null ? null : Now.AddHours(-createdHoursAgo + contactedAfterHours.Value), repeat, tour, app);

    private static FunnelTourFact Tour(string status, bool app = false) => new(P, "S-001", "Alpha", status, app);

    [Fact]
    public void Lead_response_counts_answers_in_time_over_leads_answered_or_past_their_time()
    {
        var m = LeasingFunnel.LeadResponse([
            Lead(48, 2),     // answered in 2 hours
            Lead(100, 30),   // answered after 30 hours: late
            Lead(48),        // not answered and past 24 hours: late
            Lead(2)],        // not answered, still inside 24 hours: left out
            Now);
        Assert.Equal((1, 3), (m.Numerator, m.Denominator));
        Assert.Equal(33.3m, m.Value);
        Assert.Equal(LeasingFunnel.Available, m.Status);
    }

    [Fact]
    public void Lead_response_exactly_at_the_limit_is_in_time()
    {
        var m = LeasingFunnel.LeadResponse([Lead(60, LeasingFunnelParameters.ResponseHours)], Now);
        Assert.Equal((1, 1), (m.Numerator, m.Denominator));
    }

    [Fact]
    public void Lead_to_tour_and_lead_to_application_are_ratios_of_leads()
    {
        var leads = new[] { Lead(10, tour: true, app: true), Lead(10, tour: true), Lead(10), Lead(10) };
        Assert.Equal((2, 4), (LeasingFunnel.LeadToTour(leads).Numerator, LeasingFunnel.LeadToTour(leads).Denominator));
        Assert.Equal(50.0m, LeasingFunnel.LeadToTour(leads).Value);
        Assert.Equal(25.0m, LeasingFunnel.LeadToApplication(leads).Value);
    }

    [Fact]
    public void Tour_to_application_counts_only_attended_tours()
    {
        var m = LeasingFunnel.TourToApplication([Tour("ATTENDED", app: true), Tour("ATTENDED"), Tour("NO_SHOW", app: true), Tour("BOOKED")]);
        Assert.Equal((1, 2), (m.Numerator, m.Denominator));
        Assert.Equal(50.0m, m.Value);
    }

    [Fact]
    public void No_show_is_over_tours_with_an_outcome_recorded_and_ignores_unrecorded_ones()
    {
        var m = LeasingFunnel.NoShow([Tour("ATTENDED"), Tour("ATTENDED"), Tour("NO_SHOW"), Tour("BOOKED")]);
        Assert.Equal((1, 3), (m.Numerator, m.Denominator));
        Assert.Equal(33.3m, m.Value);
    }

    [Fact]
    public void Duplicate_rate_is_repeats_over_every_submission()
    {
        var m = LeasingFunnel.Duplicates([Lead(10), Lead(10, repeat: 1), Lead(10, repeat: 2)]);
        Assert.Equal((3, 6), (m.Numerator, m.Denominator));
        Assert.Equal(50.0m, m.Value);
    }

    [Fact]
    public void Availability_freshness_is_recent_counts_over_published_properties()
    {
        var m = LeasingFunnel.AvailabilityFreshness([new(P, "S-001", "A", true), new(P, "S-002", "B", true), new(P, "S-003", "C", false)]);
        Assert.Equal((2, 3), (m.Numerator, m.Denominator));
        Assert.Equal(66.7m, m.Value);
        Assert.Contains("freshness, not accuracy", m.Basis);
    }

    [Fact]
    public void A_measure_with_nothing_to_divide_is_unavailable_never_zero()
    {
        foreach (var m in LeasingFunnel.All([], [], [], [], Now))
        {
            Assert.Null(m.Value);
            Assert.Equal(LeasingFunnel.Unavailable, m.Status);
            Assert.Equal(0, m.Denominator);
        }
    }

    [Fact]
    public void Question_response_counts_answers_in_time_over_questions_answered_or_past_their_time()
    {
        FunnelQuestionFact Q(double hoursAgo, double? answeredAfter = null) => new(P, "S-001", "Alpha", Now.AddHours(-hoursAgo), answeredAfter is null ? null : Now.AddHours(-hoursAgo + answeredAfter.Value));
        var m = LeasingFunnel.QuestionResponse([Q(48, 3), Q(100, 30), Q(48), Q(2)], Now);
        Assert.Equal((1, 3), (m.Numerator, m.Denominator));
        Assert.Equal(33.3m, m.Value);
        Assert.Equal("LPF-008", m.Code);
    }

    [Fact]
    public void All_lists_the_eight_measures_in_code_order()
    {
        Assert.Equal(["LPF-001", "LPF-002", "LPF-003", "LPF-004", "LPF-005", "LPF-006", "LPF-007", "LPF-008"], LeasingFunnel.All([], [], [], [], Now).Select(m => m.Code));
    }

    [Fact]
    public void A_property_with_few_leads_is_a_small_sample()
    {
        Assert.True(LeasingFunnel.IsSmallSample(LeasingFunnelParameters.SmallSample - 1));
        Assert.False(LeasingFunnel.IsSmallSample(LeasingFunnelParameters.SmallSample));
    }

    [Fact]
    public void An_outcome_is_recorded_only_for_a_booked_tour_whose_day_has_come()
    {
        var today = new DateOnly(2026, 12, 14);
        Assert.True(LeasingFunnelRules.CanRecordOutcome("BOOKED", today, today));
        Assert.True(LeasingFunnelRules.CanRecordOutcome("BOOKED", today.AddDays(-3), today));
        Assert.False(LeasingFunnelRules.CanRecordOutcome("BOOKED", today.AddDays(1), today));
        Assert.False(LeasingFunnelRules.CanRecordOutcome("ATTENDED", today.AddDays(-1), today));
        Assert.False(LeasingFunnelRules.CanRecordOutcome("CANCELLED", today.AddDays(-1), today));
    }

    [Fact]
    public void Only_a_new_lead_can_be_marked_contacted_and_only_two_outcomes_exist()
    {
        Assert.True(LeasingFunnelRules.CanMarkContacted("NEW"));
        Assert.False(LeasingFunnelRules.CanMarkContacted("CONTACTED"));
        Assert.False(LeasingFunnelRules.CanMarkContacted("CLOSED"));
        Assert.True(LeasingFunnelRules.IsOutcome("ATTENDED"));
        Assert.True(LeasingFunnelRules.IsOutcome("NO_SHOW"));
        Assert.False(LeasingFunnelRules.IsOutcome("BOOKED"));
        Assert.False(LeasingFunnelRules.IsOutcome(null));
    }

    [Fact]
    public void A_lead_is_overdue_once_the_response_time_has_passed()
    {
        Assert.False(LeasingFunnelRules.Overdue(Now.AddHours(-23), Now, 24));
        Assert.True(LeasingFunnelRules.Overdue(Now.AddHours(-24), Now, 24));
    }
}
