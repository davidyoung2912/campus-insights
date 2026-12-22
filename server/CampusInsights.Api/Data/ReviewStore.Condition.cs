namespace CampusInsights.Api.Data;

// Furniture, pests, water and mould (E16): furniture by unit and the reports made by the as-of date.

public sealed class UnitConditionRow
{
    public string PropertyCode { get; set; } = "";
    public string BuildingName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public int FloorNumber { get; set; }
    public string ConditionCode { get; set; } = "";
    public DateOnly InstalledDate { get; set; }
    public decimal ReplacementCost { get; set; }
}

public sealed class UnitIssueRow
{
    public string ReportCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string IssueCode { get; set; } = "";
    public DateOnly ReportedDate { get; set; }
    public DateOnly? ClearedDate { get; set; }
}

public sealed record UnitConditionFacts(IReadOnlyList<UnitConditionRow> Units, IReadOnlyList<UnitIssueRow> Issues);

public sealed partial class DapperReviewStore
{
    public async Task<UnitConditionFacts> ConditionAsync(ReviewScope scope, CancellationToken ct)
    {
        var units = await Query<UnitConditionRow>(Scoped + """
            SELECT sp.PropertyCode, b.BuildingName, u.UnitCode, u.FloorNumber, f.ConditionCode, f.InstalledDate, f.ReplacementCost
            FROM dw.FactFurniture f JOIN sp ON sp.PropertyKey = f.PropertyKey JOIN dw.DimUnit u ON u.UnitKey = f.UnitKey JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            WHERE f.InstalledDate <= @AsOf
            """, Args(scope), ct);
        var issues = await Query<UnitIssueRow>(Scoped + """
            SELECT i.ReportCode, sp.PropertyCode, u.UnitCode, i.IssueCode, i.ReportedDate, CASE WHEN i.ClearedDate <= @AsOf THEN i.ClearedDate END AS ClearedDate
            FROM dw.FactUnitIssue i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimUnit u ON u.UnitKey = i.UnitKey
            WHERE i.ReportedDate <= @AsOf AND i.ReportedDate > @TwoYearsAgo
            """, Args(scope), ct);
        return new UnitConditionFacts(units, issues);
    }
}
