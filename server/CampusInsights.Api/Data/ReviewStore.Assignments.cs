namespace CampusInsights.Api.Data;

// Room assignment (E3): every rentable bed and who has it for next fall, those still to be placed, and how this fall's sharing is going.

/// <summary>A bed for next fall. <c>LeaseCode</c> is who is placed in it; <c>WholeUnit</c> means the unit is leased as one.</summary>
public sealed class BedRow
{
    public string PropertyCode { get; set; } = "";
    public string BuildingName { get; set; } = "";
    public int FloorNumber { get; set; }
    public string UnitCode { get; set; } = "";
    public string BedCode { get; set; } = "";
    public string FloorPlanName { get; set; } = "";
    public string? LeaseCode { get; set; }
    public bool WholeUnit { get; set; }
    public bool? EarlyRiser { get; set; }
    public bool? PrefersQuiet { get; set; }
    public DateOnly? AssignedDate { get; set; }
}

/// <summary>A signed resident for next fall, placed or not.</summary>
public sealed class ResidentToPlaceRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string FloorPlanName { get; set; } = "";
    public DateOnly SignedDate { get; set; }
    public DateOnly? AssignedDate { get; set; }
    public bool? EarlyRiser { get; set; }
    public bool? PrefersQuiet { get; set; }
}

/// <summary>This fall's sharing at one property.</summary>
public sealed class SharingRow
{
    public string PropertyCode { get; set; } = "";
    public int SharedUnits { get; set; }
    public int MatchedUnits { get; set; }
    public int Residents { get; set; }
    public int ChangeRequests { get; set; }
}

public sealed class RoomChangeRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string BedCode { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
    public string ReasonCode { get; set; } = "";
}

public sealed record AssignmentFacts(IReadOnlyList<BedRow> Beds, IReadOnlyList<ResidentToPlaceRow> Residents, IReadOnlyList<SharingRow> Sharing, IReadOnlyList<RoomChangeRow> Changes);

public sealed partial class DapperReviewStore
{
    /// <summary>The bed leases of a fall term in scope. <c>Ahead</c> 1 is the fall not yet started, 0 the current one.</summary>
    private const string BedLeases = """
        , fl AS(SELECT l.LeaseKey, l.LeaseBusinessCode, sp.PropertyKey, sp.PropertyCode, x.DateValue AS SignedDate, b.BedKey, b.UnitKey,
                       CASE WHEN t.StartDate > @AsOf THEN 1 ELSE 0 END AS Ahead
                FROM dw.FactLeaseAgreement l
                JOIN sp ON sp.PropertyKey = l.PropertyKey
                JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL'
                     AND t.StartDate > DATEADD(YEAR, -1, @AsOf) AND t.StartDate <= DATEADD(YEAR, 1, @AsOf)
                JOIN dw.DimDate x ON x.DateKey = l.ExecutedDateKey AND x.DateValue <= @AsOf
                JOIN dw.BridgeLeaseSpaceAllocation b ON b.LeaseKey = l.LeaseKey
                WHERE l.LeaseStatusCode <> N'CANCELLED')

        """;

    public async Task<AssignmentFacts> AssignmentsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var beds = await Query<BedRow>(Scoped + BedLeases + """
            SELECT sp.PropertyCode, g.BuildingName, u.FloorNumber, u.UnitCode, d.BedCode, fp.FloorPlanName, held.LeaseBusinessCode AS LeaseCode,
                   CONVERT(bit, CASE WHEN EXISTS(SELECT 1 FROM fl w WHERE w.Ahead = 1 AND w.BedKey IS NULL AND w.UnitKey = u.UnitKey) THEN 1 ELSE 0 END) AS WholeUnit,
                   held.EarlyRiser, held.PrefersQuiet, held.AssignedDate
            FROM sp
            JOIN dw.DimBed d ON d.PropertyKey = sp.PropertyKey AND d.IsRentable = 1
            JOIN dw.DimUnit u ON u.UnitKey = d.UnitKey
            JOIN dw.DimBuilding g ON g.BuildingKey = u.BuildingKey
            JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = u.FloorPlanKey
            OUTER APPLY(SELECT TOP(1) f.LeaseBusinessCode, p.EarlyRiser, p.PrefersQuiet, a.AssignedDate
                        FROM dw.FactRoomAssignment a JOIN fl f ON f.LeaseKey = a.LeaseKey AND f.Ahead = 1
                        LEFT JOIN dw.FactResidentPreference p ON p.LeaseKey = a.LeaseKey
                        WHERE a.BedKey = d.BedKey AND a.AssignedDate <= @AsOf) held
            """, args, ct);
        var residents = await Query<ResidentToPlaceRow>(Scoped + BedLeases + """
            SELECT f.LeaseBusinessCode AS LeaseCode, f.PropertyCode, fp.FloorPlanName, f.SignedDate, a.AssignedDate, p.EarlyRiser, p.PrefersQuiet
            FROM fl f
            JOIN dw.DimUnit u ON u.UnitKey = f.UnitKey
            JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = u.FloorPlanKey
            LEFT JOIN dw.FactRoomAssignment a ON a.LeaseKey = f.LeaseKey AND a.AssignedDate <= @AsOf
            LEFT JOIN dw.FactResidentPreference p ON p.LeaseKey = f.LeaseKey
            WHERE f.Ahead = 1 AND f.BedKey IS NOT NULL
            """, args, ct);
        var sharing = await Query<SharingRow>(Scoped + BedLeases + """
            , placed AS(SELECT f.PropertyCode, d.UnitKey, p.EarlyRiser, p.PrefersQuiet, CASE WHEN c.LeaseKey IS NULL THEN 0 ELSE 1 END AS Asked
                        FROM fl f JOIN dw.FactRoomAssignment a ON a.LeaseKey = f.LeaseKey AND a.AssignedDate <= @AsOf
                        JOIN dw.DimBed d ON d.BedKey = a.BedKey
                        JOIN dw.FactResidentPreference p ON p.LeaseKey = f.LeaseKey
                        LEFT JOIN dw.FactRoomChangeRequest c ON c.LeaseKey = f.LeaseKey AND c.RequestedDate <= @AsOf
                        WHERE f.Ahead = 0),
            units AS(SELECT PropertyCode, UnitKey, COUNT(*) AS People, SUM(Asked) AS Asked,
                            CASE WHEN MIN(CONVERT(int, EarlyRiser)) = MAX(CONVERT(int, EarlyRiser)) AND MIN(CONVERT(int, PrefersQuiet)) = MAX(CONVERT(int, PrefersQuiet)) THEN 1 ELSE 0 END AS Matched
                     FROM placed GROUP BY PropertyCode, UnitKey)
            SELECT PropertyCode, SUM(CASE WHEN People > 1 THEN 1 ELSE 0 END) AS SharedUnits, SUM(CASE WHEN People > 1 AND Matched = 1 THEN 1 ELSE 0 END) AS MatchedUnits,
                   SUM(People) AS Residents, SUM(Asked) AS ChangeRequests
            FROM units GROUP BY PropertyCode
            """, args, ct);
        var changes = await Query<RoomChangeRow>(Scoped + BedLeases + """
            SELECT f.LeaseBusinessCode AS LeaseCode, f.PropertyCode, d.BedCode, c.RequestedDate, c.ReasonCode
            FROM fl f JOIN dw.FactRoomChangeRequest c ON c.LeaseKey = f.LeaseKey AND c.RequestedDate <= @AsOf
            JOIN dw.DimBed d ON d.BedKey = f.BedKey
            WHERE f.Ahead = 0
            """, args, ct);
        return new AssignmentFacts(beds, residents, sharing, changes);
    }
}
