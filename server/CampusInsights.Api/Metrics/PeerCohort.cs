namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the similar-properties comparison. <b>Untuned</b> (docs/kpi-fixtures.md section 28d): the bands are rentable-bed counts, and a cohort needs at least
/// <see cref="MinPeers"/> other properties with a value before a comparison is offered.
/// </summary>
public static class PeerCohortParameters
{
    /// <summary>Lower edges of the bed-count bands after the first: under 500, 500 to 799, 800 to 1,199, 1,200 or more.</summary>
    public static readonly IReadOnlyList<int> BandEdges = [500, 800, 1200];

    public const int MinPeers = 2;
}

/// <summary>One in-scope property as the cohort rule sees it. Beds are null when the property has no snapshot on the as-of date (unknown, never zero).</summary>
public sealed record PeerInput(Guid PropertyId, string Code, string Name, Guid RegionId, string? RegionName, int? RentableBeds, int? LeasedBeds);

public sealed record PeerMember(Guid PropertyId, string Code, string Name, int LeasedBeds, int RentableBeds, decimal Rate);

public static class PeerCohortStatus
{
    public const string Ok = "OK";
    public const string NoSubject = "NO_SUBJECT";
    public const string NoValue = "NO_VALUE";
    public const string TooFew = "TOO_FEW";
}

/// <summary>
/// A property beside the others in its region and bed-count band. <c>PeerRate</c> is leased beds over rentable beds summed across the peers (never an average of rates); <c>Gap</c> is the subject's rate
/// less it, as a ratio. <c>Rank</c> is 1 for the highest leased occupancy among the subject and its peers.
/// </summary>
public sealed record PeerCohortResult(string Status, string? SubjectName, string? RegionName, string? BandLabel, PeerMember? Subject, IReadOnlyList<PeerMember> Peers, decimal? PeerRate,
    decimal? Gap, int? Rank, int Size, int PeersWithoutValue);

/// <summary>The cohort rule: same region and same rentable-bed band, among the properties the person can see. Pure.</summary>
public static class PeerCohortRules
{
    public static int BandOf(int rentableBeds) => PeerCohortParameters.BandEdges.Count(e => rentableBeds >= e);

    public static string BandLabel(int band)
    {
        var edges = PeerCohortParameters.BandEdges;
        string N(int v) => v.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture);
        return band <= 0 ? $"under {N(edges[0])} rentable beds"
            : band >= edges.Count ? $"{N(edges[^1])} or more rentable beds"
            : $"{N(edges[band - 1])} to {N(edges[band] - 1)} rentable beds";
    }

    public static PeerCohortResult Compare(IReadOnlyList<PeerInput> scope, Guid subjectId)
    {
        var s = scope.FirstOrDefault(p => p.PropertyId == subjectId);
        if (s is null) return Empty(PeerCohortStatus.NoSubject, null);
        if (s.RentableBeds is not { } sb || sb <= 0 || s.LeasedBeds is not { } sl) return Empty(PeerCohortStatus.NoValue, s);

        var band = BandOf(sb);
        var sameCohort = scope.Where(p => p.PropertyId != subjectId && p.RegionId == s.RegionId && p.RentableBeds is > 0 && BandOf(p.RentableBeds.Value) == band).ToList();
        var peers = sameCohort.Where(p => p.LeasedBeds.HasValue)
            .Select(p => new PeerMember(p.PropertyId, p.Code, p.Name, p.LeasedBeds!.Value, p.RentableBeds!.Value, (decimal)p.LeasedBeds.Value / p.RentableBeds.Value))
            .OrderByDescending(p => p.Rate).ThenBy(p => p.Code, StringComparer.Ordinal).ToList();
        var subject = new PeerMember(s.PropertyId, s.Code, s.Name, sl, sb, (decimal)sl / sb);
        var missing = sameCohort.Count - peers.Count;
        if (peers.Count < PeerCohortParameters.MinPeers) return new PeerCohortResult(PeerCohortStatus.TooFew, s.Name, s.RegionName, BandLabel(band), subject, peers, null, null, null, peers.Count + 1, missing);

        var peerRate = (decimal)peers.Sum(p => (long)p.LeasedBeds) / peers.Sum(p => (long)p.RentableBeds);
        var rank = 1 + peers.Count(p => p.Rate > subject.Rate);
        return new PeerCohortResult(PeerCohortStatus.Ok, s.Name, s.RegionName, BandLabel(band), subject, peers, peerRate, subject.Rate - peerRate, rank, peers.Count + 1, missing);
    }

    private static PeerCohortResult Empty(string status, PeerInput? s) => new(status, s?.Name, s?.RegionName, null, null, [], null, null, null, 0, 0);
}
