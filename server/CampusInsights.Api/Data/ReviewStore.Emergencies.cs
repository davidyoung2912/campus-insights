namespace CampusInsights.Api.Data;

// Emergencies and continuity (E13): events that had started by the as-of date, beds out day by day up to it, hazard levels, buildings and the plan and drill dates known by then.

public sealed class EmergencyEventRow
{
    public string EventCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string HazardCode { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int BedsOutNow { get; set; }
    public decimal DamageEstimate { get; set; }
    public string AffectedBuildings { get; set; } = "";
}

public sealed class EventDayRow
{
    public string EventCode { get; set; } = "";
    public DateOnly Day { get; set; }
    public int BedsOut { get; set; }
}

public sealed class HazardRow
{
    public string PropertyCode { get; set; } = "";
    public string HazardCode { get; set; } = "";
    public int LevelNumber { get; set; }
}

public sealed class ContinuityRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly? PlanReviewedDate { get; set; }
    public DateOnly? LastDrillDate { get; set; }
    public decimal InsuredValue { get; set; }
    public decimal Deductible { get; set; }
}

public sealed class SiteBuildingRow
{
    public string PropertyCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string BuildingName { get; set; } = "";
}

public sealed record EmergencyFacts(IReadOnlyList<EmergencyEventRow> Events, IReadOnlyList<EventDayRow> Days, IReadOnlyList<HazardRow> Exposure,
    IReadOnlyList<ContinuityRow> Plans, IReadOnlyList<SiteBuildingRow> Buildings);

public sealed partial class DapperReviewStore
{
    public async Task<EmergencyFacts> EmergenciesAsync(ReviewScope scope, CancellationToken ct)
    {
        var events = await Query<EmergencyEventRow>(Scoped + """
            SELECT e.EventCode, sp.PropertyCode, e.HazardCode, e.StartDate, CASE WHEN e.EndDate <= @AsOf THEN e.EndDate END AS EndDate, e.DamageEstimate, e.AffectedBuildings,
                   COALESCE((SELECT TOP 1 d.BedsOut FROM dw.FactEventDay d WHERE d.EmergencyEventKey = e.EmergencyEventKey AND d.DayDate <= @AsOf ORDER BY d.DayDate DESC), 0) AS BedsOutNow
            FROM dw.FactEmergencyEvent e JOIN sp ON sp.PropertyKey = e.PropertyKey
            WHERE e.StartDate <= @AsOf
            """, Args(scope), ct);
        var days = await Query<EventDayRow>(Scoped + """
            SELECT e.EventCode, d.DayDate AS Day, d.BedsOut
            FROM dw.FactEventDay d JOIN dw.FactEmergencyEvent e ON e.EmergencyEventKey = d.EmergencyEventKey JOIN sp ON sp.PropertyKey = e.PropertyKey
            WHERE d.DayDate <= @AsOf
            """, Args(scope), ct);
        var exposure = await Query<HazardRow>(Scoped + "SELECT sp.PropertyCode, h.HazardCode, h.LevelNumber FROM dw.FactHazardExposure h JOIN sp ON sp.PropertyKey = h.PropertyKey", Args(scope), ct);
        var plans = await Query<ContinuityRow>(Scoped + """
            SELECT sp.PropertyCode, CASE WHEN c.PlanReviewedDate <= @AsOf THEN c.PlanReviewedDate END AS PlanReviewedDate, CASE WHEN c.LastDrillDate <= @AsOf THEN c.LastDrillDate END AS LastDrillDate,
                   c.InsuredValue, c.Deductible
            FROM dw.FactContinuityPlan c JOIN sp ON sp.PropertyKey = c.PropertyKey
            """, Args(scope), ct);
        var buildings = await Query<SiteBuildingRow>(Scoped + "SELECT sp.PropertyCode, b.BuildingCode, b.BuildingName FROM dw.DimBuilding b JOIN sp ON sp.PropertyKey = b.PropertyKey", Args(scope), ct);
        return new EmergencyFacts(events, days, exposure, plans, buildings);
    }
}
