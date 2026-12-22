namespace CampusInsights.Api.Data;

// Acquisitions and disposals (E11): deals opened by the as-of date at the stage they had reached, their diligence, comparable sales and what is held today.

public sealed class DealRow
{
    public string DealCode { get; set; } = "";
    public string DealName { get; set; } = "";
    public string DirectionCode { get; set; } = "";
    public string CampusName { get; set; } = "";
    public string AnchorPropertyCode { get; set; } = "";
    public string StageCode { get; set; } = "";
    /// <summary>The furthest point of the pipeline reached, counted from 0 (screening).</summary>
    public int FurthestStage { get; set; }
    public int Beds { get; set; }
    public decimal Price { get; set; }
    public decimal CapRate { get; set; }
    public DateOnly? DecisionDate { get; set; }
    public double PlanX { get; set; }
    public double PlanY { get; set; }
}

public sealed class DiligenceRow
{
    public string DealCode { get; set; } = "";
    public string ItemCode { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
}

public sealed class ComparableSaleRow
{
    public string CampusName { get; set; } = "";
    public int Beds { get; set; }
    public decimal Price { get; set; }
    public decimal CapRate { get; set; }
}

public sealed class DealHeldRow
{
    public string CampusName { get; set; } = "";
    public int Beds { get; set; }
    public decimal Value { get; set; }
}

public sealed record DealFacts(IReadOnlyList<DealRow> Deals, IReadOnlyList<DiligenceRow> Diligence, IReadOnlyList<ComparableSaleRow> Comparables, IReadOnlyList<DealHeldRow> Held);

public sealed partial class DapperReviewStore
{
    public async Task<DealFacts> DealsAsync(ReviewScope scope, CancellationToken ct)
    {
        var deals = await Query<DealRow>(Scoped + """
            SELECT d.DealCode, d.DealName, d.DirectionCode, c.CampusName, sp.PropertyCode AS AnchorPropertyCode, s.StageCode,
                   (SELECT MAX(CASE x.StageCode WHEN N'SCREENING' THEN 0 WHEN N'UNDERWRITING' THEN 1 WHEN N'DILIGENCE' THEN 2 WHEN N'COMMITTEE' THEN 3 WHEN N'CLOSED' THEN 4 ELSE 0 END)
                      FROM dw.FactDealStage x WHERE x.DealKey = d.DealKey AND x.EnteredDate <= @AsOf) AS FurthestStage,
                   d.Beds, d.Price, d.CapRate, d.DecisionDate, d.PlanX, d.PlanY
            FROM dw.FactDeal d JOIN sp ON sp.PropertyKey = d.AnchorPropertyKey JOIN dw.DimCampus c ON c.CampusKey = d.CampusKey
            CROSS APPLY(SELECT TOP 1 x.StageCode FROM dw.FactDealStage x WHERE x.DealKey = d.DealKey AND x.EnteredDate <= @AsOf ORDER BY x.EnteredDate DESC, x.DealStageKey DESC) s
            """, Args(scope), ct);
        var diligence = await Query<DiligenceRow>(Scoped + """
            SELECT d.DealCode, i.ItemCode, i.Title, i.DueDate, CASE WHEN i.CompletedDate <= @AsOf THEN i.CompletedDate END AS CompletedDate
            FROM dw.FactDealDiligence i JOIN dw.FactDeal d ON d.DealKey = i.DealKey JOIN sp ON sp.PropertyKey = d.AnchorPropertyKey
            WHERE i.OpenedDate <= @AsOf
            """, Args(scope), ct);
        var comparables = await Query<ComparableSaleRow>(Scoped + """
            SELECT c.CampusName, x.Beds, x.Price, x.CapRate
            FROM dw.FactComparableSale x JOIN dw.DimCampus c ON c.CampusKey = x.CampusKey
            WHERE x.SaleDate <= @AsOf AND EXISTS(SELECT 1 FROM sp WHERE sp.PrimaryCampusKey = x.CampusKey)
            """, Args(scope), ct);
        var held = await Query<DealHeldRow>(Scoped + """
            SELECT c.CampusName, sp.TotalBedCapacity AS Beds, COALESCE(v.ValueAmount, 0) AS Value
            FROM sp JOIN dw.DimCampus c ON c.CampusKey = sp.PrimaryCampusKey
            OUTER APPLY(SELECT TOP 1 x.ValueAmount FROM dw.FactPropertyValuation x WHERE x.PropertyKey = sp.PropertyKey AND x.ValuationDate <= @AsOf ORDER BY x.ValuationDate DESC) v
            """, Args(scope), ct);
        return new DealFacts(deals, diligence, comparables, held);
    }
}
