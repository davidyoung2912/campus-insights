using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Stores, turn materials and warranties (E31): what is held, what is coming, what the turn needs and what is paid for twice. Suppliers are invented.</summary>
public static class SupplyChainReviews
{
    /// <summary>Starting values, untuned: a price this much above its usual level has jumped, a count this far from the record is large, and cover is checked this many days ahead.</summary>
    public const decimal PriceJump = 0.15m;
    public const int LargeCountDifference = 4;
    public const int DaysShown = 45;

    public static decimal? CoverWeeks(StockItemRow s) => s.WeeklyUse > 0 ? Math.Round(s.OnHand / s.WeeklyUse, 1) : null;
    public static int Difference(StockItemRow s) => s.CountedQuantity - s.OnHand;
    /// <summary>A repair paid for while the item was still under warranty and not claimed back.</summary>
    public static decimal Missed(WarrantyCoverRow w, DateOnly asOf) => w.EndDate >= asOf ? Math.Max(0, w.RepairPaid - w.ClaimedAmount) : 0;

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static DateOnly MonthOf(DateOnly d) => new(d.Year, d.Month, 1);
    private static string Month(DateOnly m) => m.ToString("MMM yy", CultureInfo.InvariantCulture);

    public static BuiltReview SupplyChain(ReviewPage page, SupplyChainFacts f)
    {
        var low = f.Stock.Where(s => s.OnHand < s.ReorderLevel).ToList();
        var waiting = f.Waiting.Where(w => w.ResolvedDate is null).ToList();
        var short1 = f.Kits.Where(k => k.HeldCount < k.NeededCount).ToList();
        var delivered = f.Orders.Where(o => o.DeliveredDate is not null).ToList();

        page.Figure("low", "Stock lines under reorder level", "COUNT", low.Count);
        page.Figure("urgent", "Urgent work waiting on a part", "COUNT", waiting.Count(w => w.IsUrgent));
        page.Figure("short", "Turn kits short for the next turn", "COUNT", short1.Sum(k => k.NeededCount - k.HeldCount));
        page.Figure("onTime", "Deliveries on time, twelve months", "PERCENT", GrowthReviews.Ratio(delivered.Count(o => o.DeliveredDate <= o.PromisedDate), delivered.Count, 4));
        page.Figure("missed", "Paid for repairs still under warranty", "CURRENCY", f.Warranties.Sum(w => Missed(w, page.AsOf)));

        var parts = f.Stock.GroupBy(s => s.PartCode).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        page.Shape("BULLET", "Stock held against reorder level, by part", "No stock recorded.", "COUNT",
            parts.Select(g => new ChartPoint(g.First().PartName, g.Sum(s => s.OnHand), Target: g.Sum(s => s.ReorderLevel))));
        page.Shape("TREEMAP", "Spend by part group, twelve months", "No orders.", "CURRENCY",
            delivered.GroupBy(o => o.GroupCode).Select(g => new ChartPoint(Words(g.Key), (double)Math.Round(g.Sum(o => (o.ReceivedQuantity ?? 0) * o.UnitPrice), 0))).OrderByDescending(p => p.Y));
        var months = Enumerable.Range(0, 12).Select(i => MonthOf(page.AsOf).AddMonths(i - 11)).ToList();
        var groups = f.Orders.Select(o => o.GroupCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("MULTIPLES", "Parts received by month and group", "Nothing received.",
            [.. groups.Select(g => ReviewPage.Series(g, Words(g), "COUNT", months.Select(m => (Month(m), (decimal?)delivered.Where(o => o.GroupCode == g && MonthOf(o.DeliveredDate!.Value) == m).Sum(o => o.ReceivedQuantity ?? 0)))))]);
        page.Shape("STRIP", "Weeks of stock cover across properties", "No use recorded.", "COUNT",
            f.Stock.GroupBy(s => s.PropertyCode).Select(g => (g.Key, Weeks: GrowthReviews.Ratio(g.Sum(s => s.OnHand), g.Sum(s => s.WeeklyUse), 1))).Where(x => x.Weeks is not null)
                .Select(x => new ChartPoint(page.Name(x.Key), (double)x.Weeks!.Value)));
        page.Chart("DIVERGING", "Count differences: found less or more than the record", "Every count matched.",
            [.. f.Stock.All(s => Difference(s) == 0) ? [] : new[] { ("Missing", -1), ("Extra", 1) }.Select(side => ReviewPage.Series(side.Item1, side.Item1, "COUNT",
                f.Stock.Select(s => s.PropertyCode).Distinct().Order(StringComparer.Ordinal).Select(p => (page.Name(p), (decimal?)f.Stock.Where(s => s.PropertyCode == p && Math.Sign(Difference(s)) == side.Item2).Sum(s => Math.Abs(Difference(s)))))))]);

        var suppliers = f.Orders.Select(o => o.SupplierName).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Shape("BOXPLOT", "Days from order to delivery, by supplier", "Too few deliveries.", "DAYS", suppliers.Select(name =>
        {
            var days = delivered.Where(o => o.SupplierName == name).Select(o => o.DeliveredDate!.Value.DayNumber - o.OrderedDate.DayNumber).Order().ToList();
            return days.Count < ScreeningReviews.BoxMinimum ? null : new ChartPoint(name, (double)ScreeningReviews.Quantile(days, 0.5m), $"{name}: {days.Count} delivered",
                Low: days[0], High: days[^1], Size: days.Count, Q1: (double)ScreeningReviews.Quantile(days, 0.25m), Q3: (double)ScreeningReviews.Quantile(days, 0.75m));
        }).OfType<ChartPoint>());
        var prices = f.Orders.GroupBy(o => o.PartCode).Select(g =>
        {
            var ordered = g.OrderBy(o => o.OrderedDate).ToList();
            var latest = ordered[^1].UnitPrice;
            var usual = ordered.Where(o => o.OrderedDate <= page.AsOf.AddDays(-90)).Select(o => o.UnitPrice).DefaultIfEmpty(latest).Average();
            return (Part: g.Key, Latest: latest, Usual: Math.Round(usual, 2));
        }).ToList();
        var jumps = prices.Where(p => p.Usual > 0 && p.Latest > p.Usual * (1 + PriceJump)).ToList();
        var shownPart = jumps.Select(p => p.Part).FirstOrDefault() ?? prices.OrderByDescending(p => p.Latest).Select(p => p.Part).FirstOrDefault();
        page.Chart("LINE", shownPart is null ? "Price of a part over time" : $"Price of {f.Stock.FirstOrDefault(s => s.PartCode == shownPart)?.PartName ?? shownPart} over time", "No orders.",
            ReviewPage.Series("price", "Average unit price", "CURRENCY", months.Select(m =>
            {
                var mine = f.Orders.Where(o => o.PartCode == shownPart && MonthOf(o.OrderedDate) == m).Select(o => o.UnitPrice).ToList();
                return (Month(m), mine.Count == 0 ? (decimal?)null : Math.Round(mine.Average(), 2));
            })));
        page.Chart("DUMBBELL", "Days promised against days taken, by supplier", "No deliveries.",
            [.. delivered.Count == 0 ? [] : new[] { ("Promised", true), ("Taken", false) }.Select(side => ReviewPage.Series(side.Item1, side.Item1, "DAYS", suppliers.Select(name =>
                (name, GrowthReviews.Ratio(delivered.Where(o => o.SupplierName == name).Sum(o => (side.Item2 ? o.PromisedDate : o.DeliveredDate!.Value).DayNumber - o.OrderedDate.DayNumber),
                    delivered.Count(o => o.SupplierName == name), 1)))))]);
        page.Chart("MARIMEKKO", "Spend by supplier and part group", "No orders.",
            [.. delivered.Count == 0 ? [] : groups.Select(g => ReviewPage.Series(g, Words(g), "CURRENCY", suppliers.Select(name =>
                (name, (decimal?)Math.Round(delivered.Where(o => o.GroupCode == g && o.SupplierName == name).Sum(o => (o.ReceivedQuantity ?? 0) * o.UnitPrice), 0)))))]);
        var due = f.Orders.Where(o => o.DeliveredDate is null).OrderBy(o => o.PromisedDate).ThenBy(o => o.OrderCode, StringComparer.Ordinal).ToList();
        page.Shape("TIMELINE", "Open orders by due date", "No order is open.", "DAYS",
            due.Take(12).Select(o => new ChartPoint($"{o.PartCode} {page.Name(o.PropertyCode)}", o.PromisedDate.DayNumber - page.AsOf.DayNumber, Low: ReviewPage.Day(o.OrderedDate), High: ReviewPage.Day(o.PromisedDate))));

        var weeks = f.Kits.Select(k => k.WeekStartDate).Distinct().Order().ToList();
        page.Chart("AREA", "Turn kits needed against held, by week", "No turn is planned.",
            [.. weeks.Count == 0 ? [] : new[] { ("Needed", true), ("Held", false) }.Select(side => ReviewPage.Series(side.Item1, side.Item1, "COUNT",
                weeks.Select(w => (w.ToString("d MMM", CultureInfo.InvariantCulture), (decimal?)f.Kits.Where(k => k.WeekStartDate == w).Sum(k => side.Item2 ? k.NeededCount : k.HeldCount)))))]);
        var kitCodes = f.Kits.Select(k => k.KitCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("HEATMAP", "Kits short by property and kit", "Nothing is short.",
            [.. short1.GroupBy(k => k.PropertyCode).OrderByDescending(g => g.Sum(k => k.NeededCount - k.HeldCount)).ThenBy(g => g.Key, StringComparer.Ordinal).Take(10)
                .Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "COUNT", kitCodes.Select(c => (Words(c), (decimal?)g.Where(k => k.KitCode == c).Sum(k => k.NeededCount - k.HeldCount)))))]);
        var covered = f.Warranties.Where(w => w.RepairPaid > 0).Select(w => w.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("DIVERGING", "Warranty value claimed and missed", "No repair was paid under warranty.",
            [.. covered.Count == 0 ? [] : new[] { ("Missed", false), ("Claimed", true) }.Select(side => ReviewPage.Series(side.Item1, side.Item1, "CURRENCY",
                covered.Select(p => (page.Name(p), (decimal?)f.Warranties.Where(w => w.PropertyCode == p).Sum(w => side.Item2 ? w.ClaimedAmount : Missed(w, page.AsOf))))))]);
        var worst = f.Outages.Where(o => o.ToDate is null).Join(f.Tools, o => o.AssetCode, t => t.AssetCode, (_, t) => t.PropertyCode).GroupBy(p => p).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key
            ?? f.Tools.Select(t => t.PropertyCode).Order(StringComparer.Ordinal).FirstOrDefault();
        var days45 = Enumerable.Range(0, DaysShown).Select(i => page.AsOf.AddDays(i - DaysShown + 1)).ToList();
        page.Chart("UPTIME", worst is null ? "Tools and vehicles, day by day" : $"Tools and vehicles: {page.Name(worst)}", "No tool is recorded.",
            [.. f.Tools.Where(t => t.PropertyCode == worst).OrderBy(t => t.AssetCode, StringComparer.Ordinal).Select(t => ReviewPage.Series(t.AssetCode, t.AssetName, "COUNT",
                days45.Select(d => (d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (decimal?)(f.Outages.Any(o => o.AssetCode == t.AssetCode && o.FromDate <= d && (o.ToDate is null || o.ToDate > d)) ? 0 : 2)))))]);
        page.Chart("PARETO", "Work waiting on parts, by cause", "Nothing is waiting.", ReviewPage.Series("causes", "Jobs", "COUNT",
            waiting.GroupBy(w => w.CauseCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => (Words(g.Key), (decimal?)g.Count()))));

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        string Part(string? code) => f.Stock.FirstOrDefault(s => s.PartCode == code)?.PartName ?? code ?? "";
        page.List("waiting", "Work waiting on a part, urgent first", [("Part", "TEXT"), ("Property", "TEXT"), ("Cause", "TEXT"), ("Since", "DATE"), ("Urgent", "TEXT")],
            waiting.OrderBy(w => w.IsUrgent ? 0 : 1).ThenBy(w => w.SinceDate).ThenBy(w => w.WaitCode, StringComparer.Ordinal).Select(w => new ReviewLine(w.WaitCode,
                [Part(w.PartCode), page.Name(w.PropertyCode), Words(w.CauseCode), w.SinceDate, w.IsUrgent ? "Yes" : "No"], $"{Part(w.PartCode)} for {page.Name(w.PropertyCode)}", Property(w.PropertyCode),
                Actions: ["reorder", "transfer-part", "use-substitute"])),
            "Nothing is waiting on a part.");
        page.List("low", "Under the reorder level", [("Part", "TEXT"), ("Property", "TEXT"), ("On hand", "COUNT"), ("Reorder at", "COUNT"), ("Weeks of cover", "NUMBER")],
            low.OrderBy(s => CoverWeeks(s)).ThenBy(s => s.ItemCode, StringComparer.Ordinal).Select(s => new ReviewLine(s.ItemCode,
                [s.PartName, page.Name(s.PropertyCode), s.OnHand, s.ReorderLevel, CoverWeeks(s)], $"{s.PartName} at {page.Name(s.PropertyCode)}", Property(s.PropertyCode),
                Actions: ["reorder", "issue-part", "transfer-part", "count-stock", "propose-bulk-buy"])),
            "Every line is at or above its reorder level.");
        page.List("counts", "Large count differences", [("Part", "TEXT"), ("Property", "TEXT"), ("Record", "COUNT"), ("Counted", "COUNT")],
            f.Stock.Where(s => Math.Abs(Difference(s)) >= LargeCountDifference).OrderByDescending(s => Math.Abs(Difference(s))).ThenBy(s => s.ItemCode, StringComparer.Ordinal).Select(s => new ReviewLine(s.ItemCode,
                [s.PartName, page.Name(s.PropertyCode), s.OnHand, s.CountedQuantity], $"{s.PartName} count at {page.Name(s.PropertyCode)}", Property(s.PropertyCode), Actions: ["adjust-count"])),
            "No count is far from the record.");
        page.List("orders", "Deliveries late or short", [("Order", "TEXT"), ("Supplier", "TEXT"), ("Promised", "DATE"), ("Delivered", "DATE"), ("Short by", "COUNT")],
            f.Orders.Where(o => (o.DeliveredDate is null && o.PromisedDate < page.AsOf) || (o.DeliveredDate >= page.AsOf.AddDays(-30) && o.ReceivedQuantity < o.OrderedQuantity))
                .OrderBy(o => o.PromisedDate).ThenBy(o => o.OrderCode, StringComparer.Ordinal).Select(o => new ReviewLine(o.OrderCode,
                    [o.OrderCode, o.SupplierName, o.PromisedDate, o.DeliveredDate, o.ReceivedQuantity is { } r ? o.OrderedQuantity - r : null], $"Order {o.OrderCode}", Property(o.PropertyCode),
                    Actions: ["accept-short", "use-substitute"])),
            "Nothing is late or short.");
        page.List("warranty", "Under warranty or recalled, needing a step", [("Item", "TEXT"), ("Property", "TEXT"), ("Cover ends", "DATE"), ("Recalled", "DATE"), ("Paid, not claimed", "CURRENCY")],
            f.Warranties.Where(w => Missed(w, page.AsOf) > 0 || w.RecallDate is not null).OrderBy(w => w.RecallDate is null ? 1 : 0).ThenByDescending(w => Missed(w, page.AsOf)).ThenBy(w => w.CoverCode, StringComparer.Ordinal).Select(w => new ReviewLine(w.CoverCode,
                [w.ItemName, page.Name(w.PropertyCode), w.EndDate, w.RecallDate, Missed(w, page.AsOf)], $"{w.ItemName} at {page.Name(w.PropertyCode)}", Property(w.PropertyCode),
                Actions: w.RecallDate is null ? ["claim-warranty"] : ["claim-warranty", "act-on-recall"], Amount: Missed(w, page.AsOf))),
            "No warranty or recall needs a step.");
        page.List("tools", "Tools and vehicles out or due for service", [("Item", "TEXT"), ("Property", "TEXT"), ("Service due", "DATE"), ("State", "TEXT")],
            f.Tools.Where(t => t.ServiceDueDate <= page.AsOf.AddDays(14) || f.Outages.Any(o => o.AssetCode == t.AssetCode && o.ToDate is null)).OrderBy(t => t.ServiceDueDate).ThenBy(t => t.AssetCode, StringComparer.Ordinal).Select(t => new ReviewLine(t.AssetCode,
                [t.AssetName, page.Name(t.PropertyCode), t.ServiceDueDate, f.Outages.Any(o => o.AssetCode == t.AssetCode && o.ToDate is null) ? "Out of service" : "In service"], $"{t.AssetName} at {page.Name(t.PropertyCode)}", Property(t.PropertyCode),
                Actions: ["book-tool"])),
            "Nothing is out or due.");
        page.List("jumps", "Prices well above their usual level", [("Part", "TEXT"), ("Latest", "CURRENCY"), ("Usual", "CURRENCY")],
            jumps.Select(p => new ReviewLine(p.Part, [Part(p.Part), p.Latest, p.Usual], $"Price of {Part(p.Part)}", page.Properties.FirstOrDefault()?.PropertyId)),
            "No price has jumped.");
        page.RecordList("used", "Parts used on jobs", ["PART_USED"], [], "Nothing is waiting.");
        page.RecordList("work", "Issues, orders, transfers and claims", ["PART_ISSUE", "PART_ORDER", "PART_TRANSFER", "SUBSTITUTE_PART", "SHORT_DELIVERY", "WARRANTY_CLAIM", "RECALL_ACTION", "TOOL_BOOKING"],
            [("Quantity", "COUNT", r => r.Amount)], "Nothing recorded here.");
        page.RecordList("approvals", "Count adjustments, bulk buys and turn orders", ["COUNT_ADJUST", "BULK_BUY", "TURN_ORDER"], [("Quantity", "COUNT", r => r.Amount)], "Nothing is waiting.");
        page.Command("build-turn-order");
        return page.Build("Stock, orders and warranties to the as-of date and turn kits ahead. A price more than 15 percent above its usual level is a jump, an untuned value. Nothing here places an order or moves stock.");
    }
}
