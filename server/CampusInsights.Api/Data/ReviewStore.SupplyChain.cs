namespace CampusInsights.Api.Data;

// Stores, turn materials and warranties (E31). Orders, waiting work and outages are those begun by the as-of date; turn kit weeks are the plan ahead.

public sealed class StockItemRow
{
    public string ItemCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public string GroupCode { get; set; } = "";
    public int OnHand { get; set; }
    public int ReorderLevel { get; set; }
    public decimal UnitCost { get; set; }
    public decimal WeeklyUse { get; set; }
    public int CountedQuantity { get; set; }
}

public sealed class SupplierOrderRow
{
    public string OrderCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string SupplierName { get; set; } = "";
    public string PartCode { get; set; } = "";
    public string GroupCode { get; set; } = "";
    public DateOnly OrderedDate { get; set; }
    public DateOnly PromisedDate { get; set; }
    public DateOnly? DeliveredDate { get; set; }
    public int OrderedQuantity { get; set; }
    public int? ReceivedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class TurnKitRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly WeekStartDate { get; set; }
    public string KitCode { get; set; } = "";
    public int NeededCount { get; set; }
    public int HeldCount { get; set; }
}

public sealed class WarrantyCoverRow
{
    public string CoverCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string ItemName { get; set; } = "";
    public DateOnly EndDate { get; set; }
    public DateOnly? RecallDate { get; set; }
    public decimal RepairPaid { get; set; }
    public decimal ClaimedAmount { get; set; }
}

public sealed class ToolAssetRow
{
    public string AssetCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string AssetName { get; set; } = "";
    public DateOnly ServiceDueDate { get; set; }
}

public sealed class ToolOutageRow
{
    public string AssetCode { get; set; } = "";
    public DateOnly FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class WaitingWorkRow
{
    public string WaitCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CauseCode { get; set; } = "";
    public string? PartCode { get; set; }
    public bool IsUrgent { get; set; }
    public DateOnly SinceDate { get; set; }
    public DateOnly? ResolvedDate { get; set; }
}

public sealed record SupplyChainFacts(IReadOnlyList<StockItemRow> Stock, IReadOnlyList<SupplierOrderRow> Orders, IReadOnlyList<TurnKitRow> Kits, IReadOnlyList<WarrantyCoverRow> Warranties,
    IReadOnlyList<ToolAssetRow> Tools, IReadOnlyList<ToolOutageRow> Outages, IReadOnlyList<WaitingWorkRow> Waiting);

public sealed partial class DapperReviewStore
{
    public async Task<SupplyChainFacts> SupplyChainAsync(ReviewScope scope, CancellationToken ct)
    {
        var stock = await Query<StockItemRow>(Scoped + """
            SELECT s.ItemCode, sp.PropertyCode, s.PartCode, s.PartName, s.GroupCode, s.OnHand, s.ReorderLevel, s.UnitCost, s.WeeklyUse, s.CountedQuantity
            FROM dw.FactStockItem s JOIN sp ON sp.PropertyKey = s.PropertyKey
            """, Args(scope), ct);
        var orders = await Query<SupplierOrderRow>(Scoped + """
            SELECT o.OrderCode, sp.PropertyCode, o.SupplierName, o.PartCode, o.GroupCode, o.OrderedDate, o.PromisedDate, CASE WHEN o.DeliveredDate <= @AsOf THEN o.DeliveredDate END AS DeliveredDate,
                   o.OrderedQuantity, CASE WHEN o.DeliveredDate <= @AsOf THEN o.ReceivedQuantity END AS ReceivedQuantity, o.UnitPrice
            FROM dw.FactSupplierOrder o JOIN sp ON sp.PropertyKey = o.PropertyKey
            WHERE o.OrderedDate <= @AsOf AND o.OrderedDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        var kits = await Query<TurnKitRow>(Scoped + """
            SELECT sp.PropertyCode, k.WeekStartDate, k.KitCode, k.NeededCount, k.HeldCount FROM dw.FactTurnKit k JOIN sp ON sp.PropertyKey = k.PropertyKey
            WHERE k.WeekStartDate > @AsOf AND k.WeekStartDate <= DATEADD(YEAR, 1, @AsOf)
            """, Args(scope), ct);
        var warranties = await Query<WarrantyCoverRow>(Scoped + """
            SELECT w.CoverCode, sp.PropertyCode, w.ItemName, w.EndDate, CASE WHEN w.RecallDate <= @AsOf THEN w.RecallDate END AS RecallDate, w.RepairPaid, w.ClaimedAmount
            FROM dw.FactWarrantyCover w JOIN sp ON sp.PropertyKey = w.PropertyKey
            """, Args(scope), ct);
        var tools = await Query<ToolAssetRow>(Scoped + """
            SELECT a.AssetCode, sp.PropertyCode, a.AssetName, a.ServiceDueDate FROM dw.FactToolAsset a JOIN sp ON sp.PropertyKey = a.PropertyKey
            """, Args(scope), ct);
        var outages = await Query<ToolOutageRow>(Scoped + """
            SELECT a.AssetCode, o.FromDate, CASE WHEN o.ToDate <= @AsOf THEN o.ToDate END AS ToDate
            FROM dw.FactToolOutage o JOIN dw.FactToolAsset a ON a.ToolAssetKey = o.ToolAssetKey JOIN sp ON sp.PropertyKey = a.PropertyKey
            WHERE o.FromDate <= @AsOf AND o.FromDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        var waiting = await Query<WaitingWorkRow>(Scoped + """
            SELECT w.WaitCode, sp.PropertyCode, w.CauseCode, w.PartCode, w.IsUrgent, w.SinceDate, CASE WHEN w.ResolvedDate <= @AsOf THEN w.ResolvedDate END AS ResolvedDate
            FROM dw.FactWaitingWork w JOIN sp ON sp.PropertyKey = w.PropertyKey
            WHERE w.SinceDate <= @AsOf AND w.SinceDate > DATEADD(YEAR, -1, @AsOf)
            """, Args(scope), ct);
        return new SupplyChainFacts(stock, orders, kits, warranties, tools, outages, waiting);
    }
}
