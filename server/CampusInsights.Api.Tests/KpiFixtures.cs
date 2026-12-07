using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// The fixture portfolio of docs/kpi-fixtures.md, as data. The numbers are copied from the hand calculation in that document, not derived from the code under
/// test. db/fixtures/occupancy-fixture.sql loads the same rows into SQL Server.
/// </summary>
public static class KpiFixtures
{
    public static readonly DateOnly AsOf = new(2026, 10, 31);

    public static readonly Guid S = Guid.Parse("f0000000-0000-0000-0000-00000000000a");
    public static readonly Guid A = Guid.Parse("f0000000-0000-0000-0000-00000000000b");
    public static readonly Guid W = Guid.Parse("f0000000-0000-0000-0000-00000000000c");
    public static readonly Guid Z = Guid.Parse("f0000000-0000-0000-0000-00000000000d");
    public static readonly Guid N = Guid.Parse("f0000000-0000-0000-0000-00000000000e");

    public static OccupancyInventoryRow Strong => new(S, "FX-S", "Strong", AsOf, 500, 500, 0, 485, 490, 10);
    public static OccupancyInventoryRow Average => new(A, "FX-A", "Average", AsOf, 800, 800, 0, 740, 760, 40);
    public static OccupancyInventoryRow Weak => new(W, "FX-W", "Weak", AsOf, 300, 270, 30, 189, 216, 54);
    public static OccupancyInventoryRow FullyOffline => new(Z, "FX-Z", "Fully offline", AsOf, 100, 0, 100, 0, 0, 0);
    public static OccupancyInventoryRow NoData => new(N, "FX-N", "New, no data", null, null, null, null, null, null, null);

    public static IReadOnlyList<OccupancyInventoryRow> InventoryRows => [Strong, Average, Weak, FullyOffline, NoData];

    public static readonly DateOnly TermStart = new(2027, 8, 20);

    public static IReadOnlyList<PreleasingRow> PreleasingRows =>
    [
        new(S, "FX-S", "Strong", TermStart, AsOf, 450, 500),
        new(A, "FX-A", "Average", TermStart, AsOf, 560, 800),
        new(W, "FX-W", "Weak", TermStart, AsOf, 108, 270),
        new(Z, "FX-Z", "Fully offline", TermStart, AsOf, 0, 0),
        new(N, "FX-N", "New, no data", TermStart, null, null, null),
    ];

    // ---- Phase 3b: leasing (docs/kpi-fixtures.md sections 6 to 10). Term Fall 2027-28 at the 270-days-before-start milestone, as of 2026-10-31.

    public static readonly Guid LeaseAcademicYear = Guid.Parse("e0000000-0000-0000-0000-000000000001");
    public static readonly AcademicYearRef Year = new(LeaseAcademicYear, "FX-2027-28");

    //                                                           code   name      term start   snapshot  days target basis gross canc  net  exec  prior date   prior net prior target
    public static LeasingPaceRow LeaseStrong => new(S, "FX-S", "Strong", TermStart, AsOf, 270, 475, 500, 400, 10, 390, 120, new(2025, 10, 31), 330, 450);
    public static LeasingPaceRow LeaseAverage => new(A, "FX-A", "Average", TermStart, AsOf, 270, 760, 800, 520, 20, 500, 160, new(2025, 10, 31), 480, 720);
    public static LeasingPaceRow LeaseWeak => new(W, "FX-W", "Weak", TermStart, AsOf, 270, 256, 270, 90, 10, 80, 30, null, null, null);
    public static LeasingPaceRow LeaseZeroBasis => new(Z, "FX-Z", "No rentable basis", TermStart, AsOf, 270, 0, 0, 0, 0, 0, 0, new(2025, 10, 31), 0, 0);
    public static LeasingPaceRow LeaseNoData => new(N, "FX-N", "New, no data", TermStart, null, null, null, null, null, null, null, null, null, null, null);

    public static IReadOnlyList<LeasingPaceRow> LeasePaceRows => [LeaseStrong, LeaseAverage, LeaseWeak, LeaseZeroBasis, LeaseNoData];

    private static PaceCurveRow C(Guid id, int days, int basis, int gross, int cancelled) =>
        new(id, TermStart.AddDays(-days), days, 0, basis, gross, cancelled, gross - cancelled);

    public static PaceCurveData PaceCurve => new(
        [C(S, 365, 500, 150, 5), C(A, 365, 800, 200, 10), C(S, 270, 500, 400, 10), C(A, 270, 800, 520, 20), C(W, 270, 270, 90, 10)],
        [C(S, 365, 500, 100, 0), C(A, 365, 800, 150, 0), C(S, 270, 500, 330, 0), C(A, 270, 800, 480, 0)]);

    public static FunnelRow FunnelStrong => new(S, "FX-S", "Strong", 100, 220, 80, 20, 60, 30);
    public static FunnelRow FunnelAverage => new(A, "FX-A", "Average", 200, 450, 150, 30, 40, 10);
    public static FunnelRow FunnelQuiet => new(Z, "FX-Z", "No activity", 0, 0, 0, 0, 0, 0);
    public static IReadOnlyList<FunnelRow> FunnelRows => [FunnelStrong, FunnelAverage, FunnelQuiet];

    public static CancellationRow CancelStrong => new(S, "FX-S", "Strong", 400, 20, 30, 800, 40);
    public static CancellationRow CancelAverage => new(A, "FX-A", "Average", 100, 10, 0, 150, 15);
    public static CancellationRow CancelImmature => new(N, "FX-N", "All inside the window", 0, 0, 25, 0, 0);
    public static IReadOnlyList<CancellationRow> CancellationRows => [CancelStrong, CancelAverage, CancelImmature];

    // Docs section 9: 3 transitions out of APPLICATION_STARTED (2.0, 1.0, 4.0 days), 3 out of APPLICATION_SUBMITTED (3.5, 75.0, 6.0), 1 out of APPROVED (10.0).
    public static IReadOnlyList<StageAgingRow> StageRows =>
    [
        new("APPLICATION_STARTED", "Application Started", 4, 3, 7.0m, 2.0m, 3.6m),
        new("APPLICATION_SUBMITTED", "Application Submitted", 5, 3, 84.5m, 6.0m, 61.2m),
        new("APPROVED", "Application Approved", 6, 1, 10.0m, 10.0m, 10.0m),
        new("EXECUTED", "Lease Executed", 8, 0, 0m, null, null),
    ];

    private static OccupancyTrendRow T(Guid id, DateOnly d, int total, int rentable, int offline, int phys, int leased, int avail) => new(id, d, total, rentable, offline, phys, leased, avail);

    public static IReadOnlyList<OccupancyTrendRow> TrendRows =>
    [
        T(S, new(2026, 9, 30), 500, 500, 0, 470, 480, 20), T(A, new(2026, 9, 30), 800, 800, 0, 700, 720, 80),
        T(S, new(2026, 10, 31), 500, 500, 0, 485, 490, 10),
    ];
}
