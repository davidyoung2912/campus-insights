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

    private static readonly DateOnly TermStart = new(2027, 8, 20);

    public static IReadOnlyList<PreleasingRow> PreleasingRows =>
    [
        new(S, "FX-S", "Strong", TermStart, AsOf, 450, 500),
        new(A, "FX-A", "Average", TermStart, AsOf, 560, 800),
        new(W, "FX-W", "Weak", TermStart, AsOf, 108, 270),
        new(Z, "FX-Z", "Fully offline", TermStart, AsOf, 0, 0),
        new(N, "FX-N", "New, no data", TermStart, null, null, null),
    ];
}
