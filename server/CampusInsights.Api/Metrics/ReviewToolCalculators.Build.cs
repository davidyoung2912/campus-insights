using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Arithmetic of the deal, agreement, opening and stores review tools (TE3). Nothing is written, ordered or sent.</summary>
public static partial class ToolCalculators
{
    private static List<DealRow> LiveDeals(DealFacts f) => f.Deals.Where(d => d.StageCode is not ("CLOSED" or "DROPPED"))
        .OrderByDescending(d => d.FurthestStage).ThenBy(d => d.DealCode, StringComparer.Ordinal).ToList();

    public static ToolResultData DealComps(DealFacts facts, IReadOnlyDictionary<string, string> choices)
    {
        var (deal, chooser) = Chosen(LiveDeals(facts), choices, "Deal", d => d.DealCode, d => $"{d.DealName}, {d.CampusName}");
        var sales = deal is null ? [] : facts.Comparables.Where(c => c.CampusName == deal.CampusName).ToList();
        decimal? own = deal is null ? null : DealReviews.PerBed(deal.Price, deal.Beds);
        decimal? comps = DealReviews.PerBed(sales.Sum(c => c.Price), sales.Sum(c => c.Beds));
        // Cap rates are weighted by price, as the review weighs them.
        var cap = sales.Sum(c => c.Price) == 0m ? (decimal?)null : Math.Round(sales.Sum(c => c.Price * c.CapRate) / sales.Sum(c => c.Price), 6, MidpointRounding.AwayFromZero);
        return ReviewResult("deal-comps", new Dictionary<string, decimal>(),
            [Fact("own", "Asking a bed", "CURRENCY", own), Fact("comps", "Sales near the campus, a bed", "CURRENCY", comps), Fact("gap", "Difference at this size", "CURRENCY", own is null || comps is null ? null : (own - comps) * deal!.Beds),
                Fact("cap", "Cap rate asked", "PERCENT", deal?.CapRate), Fact("compcap", "Cap rate of the sales", "PERCENT", cap)],
            "Comparable sales near the same campus, as sums of price over sums of beds. Age, condition and terms may differ.",
            deal is null ? "No deal is in progress." : sales.Count == 0 ? "No comparable sale is recorded near this campus." : $"{N0(sales.Count)} sales are compared.",
            choosers: [chooser]);
    }

    public static ToolResultData DiligenceReady(DealFacts facts, DateOnly asOf)
    {
        var rows = LiveDeals(facts).Select(d =>
        {
            var items = facts.Diligence.Where(i => i.DealCode == d.DealCode).ToList();
            var open = items.Where(i => i.CompletedDate is null).ToList();
            return (Deal: d, Items: items.Count, Done: items.Count - open.Count, Late: open.Count(i => i.DueDate < asOf), After: open.Count(i => d.DecisionDate is { } by && i.DueDate > by));
        }).Where(x => x.Items > 0).OrderBy(x => x.Deal.DecisionDate ?? DateOnly.MaxValue).ThenBy(x => x.Deal.DealCode, StringComparer.Ordinal).ToList();
        return ReviewResult("diligence-ready", new Dictionary<string, decimal>(),
            [Fact("done", "Items done", "PERCENT", Fraction(rows.Sum(x => x.Done), rows.Sum(x => x.Items))), Fact("late", "Open and overdue", "COUNT", rows.Sum(x => x.Late)),
                Fact("after", "Due after the decide-by date", "COUNT", rows.Sum(x => x.After))],
            "Diligence items of deals in progress, soonest decision first. An item done is not an item passed.",
            rows.Count == 0 ? "No diligence is recorded on a deal in progress." : null,
            Rows("Open, late and due too late", ["Open", "Overdue", "After date"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Deal.DealCode,
                x.Deal.DecisionDate is { } by ? $"{x.Deal.DealName}, decide by {Day(by)}" : x.Deal.DealName, "COUNT", [x.Items - x.Done, x.Late, x.After]))));
    }

    public static ToolResultData NoticeStake(AgreementFacts facts, DateOnly asOf, Func<string, string> name)
    {
        var from = asOf.AddMonths(-13);
        var rows = facts.Agreements.Where(a => AgreementReviews.NoticeBy(a) >= asOf)
            .Select(a => (Agreement: a, By: AgreementReviews.NoticeBy(a), Fees: facts.Fees.Where(x => x.AgreementCode == a.AgreementCode && x.MonthStart > from).Sum(x => x.BaseFee + x.IncentiveFee - x.Deduction)))
            .OrderBy(x => x.By).ThenBy(x => x.Agreement.AgreementCode, StringComparer.Ordinal).ToList();
        var near = rows.Where(x => x.By.DayNumber - asOf.DayNumber <= AgreementReviews.NoticeWarnDays).ToList();
        return ReviewResult("notice-stake", new Dictionary<string, decimal>(),
            [Fact("near", $"Notice due within {AgreementReviews.NoticeWarnDays} days", "COUNT", near.Count), Fact("stake", "A year of their fees", "CURRENCY", near.Sum(x => x.Fees)),
                Fact("days", "Days to the next notice date", "COUNT", rows.Count == 0 ? null : rows[0].By.DayNumber - asOf.DayNumber)],
            "Notice date is the end date less the notice period. Fees are those earned in the last twelve months, after deductions. Passed notice dates are left out.",
            rows.Count == 0 ? "No notice date is ahead." : null,
            Rows("A year of fees", ["Fees"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Agreement.AgreementCode,
                $"{name(x.Agreement.PropertyCode)}, notice by {Day(x.By)}", "CURRENCY", [x.Fees]))));
    }

    public static ToolResultData PassMargin(AgreementFacts facts, Func<string, string> name)
    {
        var last = facts.Results.Count == 0 ? (DateOnly?)null : facts.Results.Max(r => r.MonthStart);
        var property = facts.Agreements.ToDictionary(a => a.AgreementCode, a => a.PropertyCode, StringComparer.Ordinal);
        var rows = facts.Results.Where(r => r.MonthStart == last && AgreementReviews.State(r) < 2)
            .OrderBy(AgreementReviews.State).ThenByDescending(r => r.Deduction).ThenBy(r => r.AgreementCode, StringComparer.Ordinal).ThenBy(r => r.MeasureCode, StringComparer.Ordinal).ToList();
        var missed = rows.Where(AgreementReviews.Missed).ToList();
        return ReviewResult("pass-margin", new Dictionary<string, decimal>(),
            [Fact("missed", "Measures missed", "COUNT", missed.Count), Fact("close", "Met but close", "COUNT", rows.Count - missed.Count), Fact("deduction", "Deductions on the missed", "CURRENCY", missed.Sum(r => r.Deduction))],
            "The latest month's results. The margin is the distance to the threshold: below zero is missed, whichever direction the measure runs.",
            last is null ? "No service results." : rows.Count == 0 ? "Every measure was met with room to spare." : null,
            Rows("Margin to the threshold", ["Margin"], rows.Take(ReviewToolParameters.ListLimit).Select(r => new ToolTableRowData($"{r.AgreementCode}-{r.MeasureCode}",
                $"{name(property.GetValueOrDefault(r.AgreementCode) ?? r.AgreementCode)}: {ReviewCatalog.Words(r.MeasureCode)}", "PERCENT", [r.HigherIsBetter ? r.Actual - r.Threshold : r.Threshold - r.Actual]))));
    }

    public static ToolResultData PunchBurn(OpeningFacts facts, DateOnly asOf)
    {
        var weeks = facts.Punch.OrderBy(w => w.WeekStart).TakeLast(MoneyToolParameters.PunchWeeks + 1).ToList();
        int? open = weeks.Count == 0 ? null : weeks[^1].OpenItems;
        decimal? pace = weeks.Count < 2 ? null : Math.Round((decimal)(weeks[0].OpenItems - weeks[^1].OpenItems) / (weeks.Count - 1), 1, MidpointRounding.AwayFromZero);
        decimal? needed = open == 0 ? 0m : pace is > 0m ? Math.Ceiling(open!.Value / pace.Value) : null;
        decimal? left = facts.Items.Count == 0 ? null : Math.Floor((facts.Items[0].OpeningDate.DayNumber - asOf.DayNumber) / 7m);
        return ReviewResult("punch-burn", new Dictionary<string, decimal>(),
            [Fact("open", "Items open", "COUNT", open), Fact("pace", "Net cleared a week", "NUMBER", pace), Fact("needed", "Weeks to clear", "COUNT", needed), Fact("left", "Weeks to the opening", "COUNT", left)],
            $"The fall in open items over the last {MoneyToolParameters.PunchWeeks} weeks recorded, which already counts new ones. The pace may not hold.",
            open is null ? "No punch list is recorded." : needed is null ? "The list is not falling, so there is no date to clear it." : needed > left ? "At this pace the list is not clear by the opening." : null,
            Rows("Open by week", ["Open"], weeks.Select(w => new ToolTableRowData($"w{w.WeekStart:yyyyMMdd}", Day(w.WeekStart), "COUNT", [w.OpenItems]))));
    }

    public static ToolResultData CriticalFloat(IReadOnlyList<OpeningItemRow> items)
    {
        var chain = OpeningReviews.CriticalChain(items).ToHashSet(StringComparer.Ordinal);
        var rows = items.Where(i => i.CompletedDate is null && chain.Contains(i.ItemCode)).Select(i => (Item: i, Float: i.OpeningDate.DayNumber - i.ForecastDate.DayNumber))
            .OrderBy(x => x.Float).ThenBy(x => x.Item.ItemCode, StringComparer.Ordinal).ToList();
        return ReviewResult("critical-float", new Dictionary<string, decimal>(),
            [Fact("open", "Open items on the chain", "COUNT", rows.Count), Fact("float", "Least days of room", "COUNT", rows.Count == 0 ? null : rows[0].Float)],
            "The chain that finishes last, as on the review. Room is the opening less each item's forecast; below zero is after the opening.",
            rows.Count == 0 ? "Nothing on the chain is open." : rows[0].Float < 0 ? "An item on the chain is forecast after the opening." : null,
            Rows("Days of room", ["Days"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Item.ItemCode, x.Item.Title, "COUNT", [x.Float]))));
    }

    public static ToolResultData FallbackCost(OpeningFacts facts, IReadOnlyDictionary<string, decimal> inputs)
    {
        DateOnly? opening = facts.Items.Count == 0 ? null : facts.Items[0].OpeningDate;
        var late = opening is not { } o ? [] : facts.Units.Where(u => u.ReadyDate is null && u.ForecastReadyDate > o && u.SignedBeds > 0)
            .OrderByDescending(u => u.ForecastReadyDate).ThenBy(u => u.UnitLabel, StringComparer.Ordinal).ToList();
        var nights = late.Sum(u => u.SignedBeds * (u.ForecastReadyDate.DayNumber - opening!.Value.DayNumber));
        var rate = Typed(inputs, "nightlyCost");
        return ReviewResult("fallback-cost", inputs,
            [Fact("beds", "Signed beds waiting", "COUNT", late.Sum(u => u.SignedBeds)), Fact("nights", "Bed nights", "COUNT", nights), Fact("cost", "Cost at your rate", "CURRENCY", rate is { } r ? nights * r : null)],
            "Signed beds in units forecast ready after the opening, for each night until then. The rate is yours: no quote is held.",
            late.Count == 0 ? "Every signed bed's unit is forecast ready." : rate is null ? "Type a nightly cost." : null,
            Rows("Latest units first", ["Bed nights"], late.Take(ReviewToolParameters.ListLimit).Select(u => new ToolTableRowData(u.UnitLabel,
                $"Unit {u.UnitLabel}, ready {Day(u.ForecastReadyDate)}", "COUNT", [u.SignedBeds * (u.ForecastReadyDate.DayNumber - opening!.Value.DayNumber)]))));
    }

    public static ToolResultData OrderTransfer(IReadOnlyList<StockItemRow> stock, string? pageProperty, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var weeks = Typed(inputs, "coverWeeks") ?? MoneyToolParameters.CoverWeeks;
        var low = stock.Where(s => (pageProperty is null || s.PropertyCode == pageProperty) && s.OnHand <= s.ReorderLevel)
            .OrderBy(s => SupplyChainReviews.CoverWeeks(s) ?? decimal.MaxValue).ThenBy(s => s.ItemCode, StringComparer.Ordinal).ToList();
        var (item, chooser) = Chosen(low, choices, "Part", s => s.ItemCode, s => $"{s.PartName}, {name(s.PropertyCode)}");
        // Up to the reorder level and the weeks of use on top.
        decimal? quantity = item is null ? null : Math.Max(0m, Math.Ceiling(item.ReorderLevel + item.WeeklyUse * weeks) - item.OnHand);
        var spare = item is null ? [] : stock.Where(s => s.PartCode == item.PartCode && s.PropertyCode != item.PropertyCode && s.OnHand > s.ReorderLevel)
            .OrderByDescending(s => s.OnHand - s.ReorderLevel).ThenBy(s => s.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("order-transfer", inputs,
            [Fact("quantity", "Quantity to reach the target", "COUNT", quantity), Fact("cost", "At the unit cost", "CURRENCY", quantity * item?.UnitCost), Fact("spare", "Spare elsewhere", "COUNT", item is null ? null : spare.Sum(s => s.OnHand - s.ReorderLevel))],
            "The reorder level plus the weeks of recent use, less what is on hand. Spare is above another property's own reorder level. Orders and transfers are asked for on the review.",
            item is null ? "No part is at or below its reorder level." : null,
            Rows("Spare by property", ["Spare"], spare.Take(ReviewToolParameters.ListLimit).Select(s => new ToolTableRowData(s.ItemCode, name(s.PropertyCode), "COUNT", [s.OnHand - s.ReorderLevel]))),
            used: [Used("coverWeeks", weeks, inputs)], choosers: [chooser]);
    }

    public static ToolResultData KitShortfall(IReadOnlyList<TurnKitRow> kits, DateOnly asOf)
    {
        var ahead = kits.Where(k => k.WeekStartDate >= asOf.AddDays(-6)).ToList();
        var short_ = ahead.GroupBy(k => (k.WeekStartDate, k.KitCode)).Select(g => (g.Key.WeekStartDate, g.Key.KitCode, Short: g.Sum(k => Math.Max(0, k.NeededCount - k.HeldCount))))
            .Where(x => x.Short > 0).OrderBy(x => x.WeekStartDate).ThenBy(x => x.KitCode, StringComparer.Ordinal).ToList();
        return ReviewResult("kit-shortfall", new Dictionary<string, decimal>(),
            [Fact("short", "Kits short", "COUNT", short_.Sum(x => x.Short)), Fact("needed", "Kits needed", "COUNT", ahead.Sum(k => k.NeededCount))],
            "Planned turn weeks from the as-of date. Kits held at one property are not counted against another's need.",
            ahead.Count == 0 ? "No turn week is planned." : short_.Count == 0 ? "Every planned week is covered." : $"The first short week starts {Day(short_[0].WeekStartDate)}.",
            Rows("Short by week", ["Short"], short_.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.WeekStartDate:yyyyMMdd}-{x.KitCode}",
                $"{ReviewCatalog.Words(x.KitCode)}, week of {Day(x.WeekStartDate)}", "COUNT", [x.Short]))));
    }

    public static ToolResultData WarrantySheet(IReadOnlyList<WarrantyCoverRow> warranties, DateOnly asOf, Func<string, string> name)
    {
        var rows = warranties.Select(w => (Cover: w, Missed: SupplyChainReviews.Missed(w, asOf))).Where(x => x.Missed > 0m)
            .OrderBy(x => x.Cover.EndDate).ThenByDescending(x => x.Missed).ThenBy(x => x.Cover.CoverCode, StringComparer.Ordinal).ToList();
        var lines = rows.Take(ReviewToolParameters.ListLimit).Select(x => $"- {x.Cover.ItemName} at {name(x.Cover.PropertyCode)}: {Money(x.Missed, Usd)}, cover ends {Day(x.Cover.EndDate)}").ToList();
        if (rows.Count > lines.Count) lines.Add($"and {N0(rows.Count - lines.Count)} more.");
        return ReviewResult("warranty-sheet", new Dictionary<string, decimal>(),
            [Fact("items", "Covers with unclaimed repairs", "COUNT", rows.Count), Fact("amount", "Paid and not claimed", "CURRENCY", rows.Sum(x => x.Missed))],
            "Repairs paid on items still under warranty, less what was claimed, ending soonest first. Whether a repair is covered depends on the warranty's terms.",
            rows.Count == 0 ? "No repair under warranty is unclaimed." : null, draft: rows.Count == 0 ? null : string.Join("\n", lines));
    }

    public static ToolResultData BulkSaving(SupplyChainFacts facts, DateOnly asOf)
    {
        var use = facts.Stock.GroupBy(s => s.PartCode).ToDictionary(g => g.Key, g => (Name: g.First().PartName, Year: g.Sum(s => s.WeeklyUse) * 52m), StringComparer.Ordinal);
        var rows = facts.Orders.Where(o => o.OrderedDate > asOf.AddYears(-1) && o.OrderedQuantity > 0).GroupBy(o => o.PartCode).Where(g => use.ContainsKey(g.Key)).Select(g =>
        {
            var average = g.Sum(o => o.UnitPrice * o.OrderedQuantity) / g.Sum(o => o.OrderedQuantity);
            return (Part: g.Key, use[g.Key].Name, Saving: Math.Round((average - g.Min(o => o.UnitPrice)) * use[g.Key].Year, 2, MidpointRounding.AwayFromZero));
        }).Where(x => x.Saving > 0m).OrderByDescending(x => x.Saving).ThenBy(x => x.Part, StringComparer.Ordinal).ToList();
        return ReviewResult("bulk-saving", new Dictionary<string, decimal>(),
            [Fact("parts", "Parts bought at more than one price", "COUNT", rows.Count), Fact("largest", "Largest saving a year, estimate", "CURRENCY", rows.Count == 0 ? null : rows[0].Saving)],
            "A year of recent use at the average price paid in the last year, less the same at the lowest. A supplier may not offer that price again, and storage is not counted.",
            rows.Count == 0 ? "No part was bought at differing prices." : null,
            Rows("Estimate a year", ["Saving"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Part, x.Name, "CURRENCY", [x.Saving]))));
    }
}
