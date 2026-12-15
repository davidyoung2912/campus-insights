using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

public class CrewPerformanceTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid();
    private static readonly DateTime Offered = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);

    private static CrewJobFact Job(Guid co, string status = "ACCEPTED", double acceptHours = 4, string? decision = "ACCEPTED", int rework = 0, int days = 2, int checks = 5, int before = 1, int after = 1, int lateDays = 0) =>
        new(co, co == A ? "Alpha" : "Beta", status, Offered, status == "OFFERED" ? null : Offered.AddHours(acceptHours), Offered.Date.AddDays(days),
            status == "ACCEPTED" ? "COMPLETED" : null, status == "ACCEPTED" ? Offered.Date.AddDays(days + lateDays).AddHours(10) : null, checks, before, after, rework, decision);

    [Fact]
    public void Acceptance_is_average_hours_over_accepted_jobs_and_unavailable_with_none()
    {
        Assert.Equal(5m, CrewPerformance.Acceptance([Job(A, acceptHours: 4), Job(A, acceptHours: 6), Job(A, "DECLINED", decision: null)]).Value);
        var none = CrewPerformance.Acceptance([Job(A, "OFFERED", decision: null)]);
        Assert.Null(none.Value);
        Assert.Equal(CrewPerformance.Unavailable, none.Status);
    }

    [Fact]
    public void Decline_rate_counts_only_answered_offers()
    {
        var m = CrewPerformance.DeclineRate([Job(A), Job(A, "DECLINED", decision: null), Job(A, "OFFERED", decision: null), Job(A)]);
        Assert.Equal((1, 3), (m.Numerator, m.Denominator));
        Assert.Equal(33.3m, m.Value);
    }

    [Fact]
    public void First_time_fix_needs_acceptance_with_no_rework_over_closed_jobs()
    {
        var m = CrewPerformance.FirstTimeFix([Job(A), Job(A, rework: 1), Job(A, decision: "REJECTED"), Job(A, decision: "REWORK", rework: 1)]);
        Assert.Equal((1, 3), (m.Numerator, m.Denominator));
    }

    [Fact]
    public void Rework_rate_is_over_reviewed_jobs()
    {
        var m = CrewPerformance.ReworkRate([Job(A), Job(A, rework: 2), Job(A, decision: null)]);
        Assert.Equal((1, 2), (m.Numerator, m.Denominator));
        Assert.Equal(50m, m.Value);
    }

    [Fact]
    public void Late_finish_compares_the_finish_day_with_the_booked_day()
    {
        var m = CrewPerformance.LateFinish([Job(A), Job(A, lateDays: 1), Job(A, lateDays: 3), Job(A, "DECLINED", decision: null)]);
        Assert.Equal((2, 3), (m.Numerator, m.Denominator));
    }

    [Fact]
    public void Evidence_needs_every_check_and_both_pictures()
    {
        var m = CrewPerformance.EvidenceCompleteness([Job(A), Job(A, checks: 4), Job(A, after: 0), Job(A, before: 0)], 5);
        Assert.Equal((1, 4), (m.Numerator, m.Denominator));
    }

    [Fact]
    public void Compliance_counts_ended_and_soon_ending_documents()
    {
        var today = new DateOnly(2026, 12, 14);
        var docs = new[]
        {
            new CrewDocumentFact(A, "INSURANCE", new DateTime(2026, 12, 1)),
            new CrewDocumentFact(A, "LICENSE", new DateTime(2027, 1, 13)),
            new CrewDocumentFact(A, "SAFETY_TRAINING", new DateTime(2027, 1, 14)),
        };
        var m = CrewPerformance.ComplianceExpiry(docs, today);
        Assert.Equal((2, 3), (m.Numerator, m.Denominator));
    }

    [Fact]
    public void A_total_is_a_ratio_of_sums_not_an_average_of_company_ratios()
    {
        // Alpha 1 of 1 late, Beta 1 of 9 late: ratio of sums is 2 of 10 (20%), the average of ratios would be about 55.6%.
        var jobs = new List<CrewJobFact> { Job(A, lateDays: 2) };
        jobs.Add(Job(B, lateDays: 2));
        for (var i = 0; i < 8; i++) jobs.Add(Job(B));
        Assert.Equal(20m, CrewPerformance.LateFinish(jobs).Value);
    }

    [Fact]
    public void Small_samples_are_flagged()
    {
        Assert.True(CrewPerformance.IsSmallSample(CrewPerformanceParameters.SmallSample - 1));
        Assert.False(CrewPerformance.IsSmallSample(CrewPerformanceParameters.SmallSample));
    }
}
