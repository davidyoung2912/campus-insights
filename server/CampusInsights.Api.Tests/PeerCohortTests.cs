using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>The similar-properties cohort: same region and rentable-bed band, among the properties the person can see (Phase 27 C5 follow-up). Hand figures are in docs/kpi-fixtures.md section 28d.</summary>
public class PeerCohortTests
{
    private static readonly Guid R1 = Guid.Parse("00000000-0000-0000-0000-0000000000a1"), R2 = Guid.Parse("00000000-0000-0000-0000-0000000000a2");
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid(), E = Guid.NewGuid(), F = Guid.NewGuid();

    private static PeerInput P(Guid id, string code, Guid region, int? rentable, int? leased) => new(id, code, "Property " + code, region, region == R1 ? "East" : "West", rentable, leased);

    private static readonly PeerInput[] Scope =
    [
        P(A, "A", R1, 600, 540),   // 90.0%
        P(B, "B", R1, 650, 585),   // 90.0%
        P(C, "C", R1, 700, 560),   // 80.0%
        P(D, "D", R1, 900, 855),   // another band
        P(E, "E", R2, 620, 620),   // another region
    ];

    [Theory]
    [InlineData(0, 0)] [InlineData(499, 0)] [InlineData(500, 1)] [InlineData(799, 1)] [InlineData(800, 2)] [InlineData(1199, 2)] [InlineData(1200, 3)]
    public void A_property_falls_in_the_band_of_its_rentable_beds(int beds, int band) => Assert.Equal(band, PeerCohortRules.BandOf(beds));

    [Fact]
    public void Band_labels_read_as_ranges()
    {
        Assert.Equal("under 500 rentable beds", PeerCohortRules.BandLabel(0));
        Assert.Equal("500 to 799 rentable beds", PeerCohortRules.BandLabel(1));
        Assert.Equal("800 to 1,199 rentable beds", PeerCohortRules.BandLabel(2));
        Assert.Equal("1,200 or more rentable beds", PeerCohortRules.BandLabel(3));
    }

    [Fact]
    public void The_peers_are_the_same_region_and_band_and_the_rate_is_a_ratio_of_sums()
    {
        var r = PeerCohortRules.Compare(Scope, C);
        Assert.Equal(PeerCohortStatus.Ok, r.Status);
        Assert.Equal(new[] { "A", "B" }, r.Peers.Select(p => p.Code));          // not D (band) and not E (region)
        Assert.Equal(1125m / 1250m, r.PeerRate);                                  // (540+585)/(600+650) = 90.0%, not an average of rates
        Assert.Equal(560m / 700m - 1125m / 1250m, r.Gap);                         // 80.0% - 90.0% = -10.0 points
        Assert.Equal(3, r.Rank);
        Assert.Equal(3, r.Size);
        Assert.Equal("500 to 799 rentable beds", r.BandLabel);
        Assert.Equal("East", r.RegionName);
    }

    [Fact]
    public void A_leader_ranks_first_and_ties_share_the_better_rank()
    {
        Assert.Equal(1, PeerCohortRules.Compare(Scope, A).Rank);
        Assert.Equal(1, PeerCohortRules.Compare(Scope, B).Rank);
    }

    [Fact]
    public void Too_few_similar_properties_means_no_comparison_not_a_comparison_with_one()
    {
        var r = PeerCohortRules.Compare(Scope, D);
        Assert.Equal(PeerCohortStatus.TooFew, r.Status);
        Assert.Null(r.PeerRate);
        Assert.Null(r.Gap);
        Assert.Equal(PeerCohortStatus.TooFew, PeerCohortRules.Compare(Scope, E).Status);
    }

    [Fact]
    public void A_property_without_a_snapshot_has_no_comparison_and_a_peer_without_one_is_left_out_and_counted()
    {
        var withGap = Scope.Append(P(F, "F", R1, 640, null)).ToList();
        var r = PeerCohortRules.Compare(withGap, C);
        Assert.Equal(new[] { "A", "B" }, r.Peers.Select(p => p.Code));
        Assert.Equal(1, r.PeersWithoutValue);
        Assert.Equal(PeerCohortStatus.NoValue, PeerCohortRules.Compare(withGap, F).Status);
    }

    [Fact]
    public void A_property_outside_the_scope_is_not_found_so_peers_the_person_cannot_see_never_count()
    {
        Assert.Equal(PeerCohortStatus.NoSubject, PeerCohortRules.Compare(Scope, Guid.NewGuid()).Status);
        var narrow = Scope.Where(p => p.PropertyId != B).ToList();
        Assert.Equal(PeerCohortStatus.TooFew, PeerCohortRules.Compare(narrow, C).Status);
    }
}
