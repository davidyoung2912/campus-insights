using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Room matching (E3): the proposal rule (docs/kpi-fixtures.md section 86).</summary>
public class AssignmentReviewTests
{
    private static BedRow Bed(string unit, string bed, string? lease = null, bool early = false, string plan = "4x4") =>
        new() { PropertyCode = "P", UnitCode = unit, BedCode = bed, FloorPlanName = plan, LeaseCode = lease, EarlyRiser = lease is null ? null : early, PrefersQuiet = lease is null ? null : true };

    private static ResidentToPlaceRow Person(string code, int day, bool early) =>
        new() { LeaseCode = code, PropertyCode = "P", FloorPlanName = "4x4", SignedDate = new DateOnly(2026, 10, day), EarlyRiser = early, PrefersQuiet = true };

    [Fact]
    public void A_matching_unit_comes_before_an_empty_one_and_each_bed_is_offered_once()
    {
        var beds = new[] { Bed("1", "1A", "X", early: true), Bed("1", "1B"), Bed("2", "2A") };
        var proposals = AssignmentReviews.Propose(beds, [Person("late", 2, false), Person("early", 1, true)], new HashSet<string>(), 10);
        Assert.Equal([("early", "1B"), ("late", "2A")], proposals.Select(p => (p.LeaseCode, p.BedCode)));
        Assert.Empty(AssignmentReviews.Propose(beds, [Person("late", 2, false)], new HashSet<string> { "1B", "2A" }, 10));
    }
}
