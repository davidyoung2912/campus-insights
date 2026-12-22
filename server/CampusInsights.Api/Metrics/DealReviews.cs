using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Acquisitions and disposals (E11): the pipeline, what a price implies, what a change in the assumptions does and what is still to be checked before a vote.</summary>
public static class DealReviews
{
    /// <summary>Starting values, untuned.</summary>
    public const decimal IncomeShift = 0.05m, CapShift = 0.005m;
    public const decimal ConcentrationLimit = 0.25m;
    public const int DueSoonDays = 14;

    public static readonly string[] Stages = ["SCREENING", "UNDERWRITING", "DILIGENCE", "COMMITTEE", "CLOSED"];

    public static decimal? PerBed(decimal price, int beds) => GrowthReviews.Ratio(price, beds, 0);

    /// <summary>Value of the same income at another cap rate, and of another income at the same cap rate. No cap rate, no value.</summary>
    public static decimal? Value(decimal price, decimal capRate, decimal incomeShift, decimal capShift) =>
        capRate + capShift > 0 ? Math.Round(price * capRate * (1 + incomeShift) / (capRate + capShift), 0, MidpointRounding.AwayFromZero) : null;

    /// <summary>A target's measure against the portfolio's, where 100 is the portfolio.</summary>
    public static decimal? Index(decimal? target, decimal? portfolio) => target is { } t && portfolio is { } p && p > 0 ? Math.Round(100 * t / p, 0, MidpointRounding.AwayFromZero) : null;

    /// <summary>The share of all beds a campus would hold with these targets added.</summary>
    public static decimal? Share(int heldOnCampus, int targetBeds, int heldAll) => GrowthReviews.Ratio(heldOnCampus + targetBeds, heldAll + targetBeds, 4);

    public static BuiltReview Deals(ReviewPage page, DealFacts f)
    {
        var live = f.Deals.Where(d => d.StageCode is not ("CLOSED" or "DROPPED")).ToList();
        var buying = live.Where(d => d.DirectionCode == "ACQUISITION").ToList();
        var overdue = f.Diligence.Where(i => i.CompletedDate is null && i.DueDate < page.AsOf && live.Any(d => d.DealCode == i.DealCode)).ToList();
        var heldAll = f.Held.Sum(h => h.Beds);
        var crowded = buying.GroupBy(d => d.CampusName).Where(g => Share(f.Held.Where(h => h.CampusName == g.Key).Sum(h => h.Beds), g.Sum(d => d.Beds), heldAll) > ConcentrationLimit).Select(g => g.Key).ToList();

        page.Figure("live", "Deals in progress", "COUNT", live.Count);
        page.Figure("price", "Asking, acquisitions", "CURRENCY", buying.Sum(d => d.Price));
        page.Figure("perBed", "Price per bed", "CURRENCY", PerBed(buying.Sum(d => d.Price), buying.Sum(d => d.Beds)), "Acquisitions in progress");
        page.Figure("overdue", "Diligence items overdue", "COUNT", overdue.Count);
        page.Figure("crowded", "Campuses over the limit", "COUNT", crowded.Count, $"More than {ConcentrationLimit:P0} of beds if every target is bought");

        page.Shape("FUNNEL", "Deals that reached each stage", "No deals.", "COUNT",
            Stages.Select((s, i) => new ChartPoint(ReviewCatalog.Words(s), f.Deals.Count(d => d.FurthestStage >= i))));

        page.Chart("BUBBLE", "Price per bed against cap rate", "No deals or comparable sales.", "Price per bed", "Cap rate",
            new ChartSeries("cap", "Cap rate", "PERCENT", f.Comparables.Select(c => new ChartPoint((double)(PerBed(c.Price, c.Beds) ?? 0), (double)c.CapRate, Label: $"Sale near {c.CampusName}", Size: c.Beds))
                .Concat(live.Select(d => new ChartPoint((double)(PerBed(d.Price, d.Beds) ?? 0), (double)d.CapRate, Label: d.DealName, Size: d.Beds, Group: "SELECTED"))).ToList(), XUnit: "CURRENCY"));

        var chosen = buying.OrderByDescending(d => d.FurthestStage).ThenByDescending(d => d.Price).FirstOrDefault();
        var cases = chosen is null ? [] : new (string Label, decimal? Low, decimal? High)[]
        {
            ("Income", Value(chosen.Price, chosen.CapRate, -IncomeShift, 0), Value(chosen.Price, chosen.CapRate, IncomeShift, 0)),
            ("Cap rate", Value(chosen.Price, chosen.CapRate, 0, CapShift), Value(chosen.Price, chosen.CapRate, 0, -CapShift)),
            ("Both", Value(chosen.Price, chosen.CapRate, -IncomeShift, CapShift), Value(chosen.Price, chosen.CapRate, IncomeShift, -CapShift)),
        };
        page.Chart("TORNADO", chosen is null ? "Value under other assumptions" : $"Value of {chosen.DealName} under other assumptions", "No acquisition in progress.",
            [.. chosen is null ? [] : new[] { false, true }.Select(high => new ChartSeries(high ? "high" : "low", high ? "Favourable" : "Unfavourable", "CURRENCY",
                cases.Select(c => new ChartPoint(c.Label, (double?)(high ? c.High : c.Low), Target: (double)chosen.Price)).ToList()))]);

        var campus = buying.GroupBy(d => d.CampusName).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault();
        page.Shape("SITEPLAN", campus is null ? "Targets on a campus" : $"Targets around {campus.Key}", "No acquisition in progress.", "COUNT",
            campus is null ? [] : campus.Select(d => new ChartPoint(d.DealName, d.FurthestStage >= 2 ? 2 : 1, Px: d.PlanX, Py: d.PlanY)));

        var held = f.Held.Where(h => h.Value > 0).ToList();
        var portfolio = (Beds: held.Count == 0 ? (decimal?)null : (decimal)held.Sum(h => h.Beds) / held.Count, PerBed: PerBed(held.Sum(h => h.Value), held.Sum(h => h.Beds)),
            Cap: GrowthReviews.Ratio(f.Comparables.Sum(c => c.Price * c.CapRate), f.Comparables.Sum(c => c.Price), 6));
        page.Chart("RADAR", "Targets against the portfolio (100 is the portfolio)", "No acquisition in progress.",
            [.. buying.OrderByDescending(d => d.FurthestStage).ThenBy(d => d.DealCode, StringComparer.Ordinal).Take(3).Select(d => ReviewPage.Series(d.DealCode, d.DealName, "COUNT",
                [("Size", Index(d.Beds, portfolio.Beds)), ("Price per bed", Index(PerBed(d.Price, d.Beds), portfolio.PerBed)), ("Cap rate", Index(d.CapRate, portfolio.Cap))]))]);

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("deals", "Deals in progress, furthest first", [("Deal", "TEXT"), ("Kind", "TEXT"), ("Campus", "TEXT"), ("Stage", "STATUS"), ("Beds", "COUNT"), ("Price", "CURRENCY"), ("Cap rate", "PERCENT"), ("Decide by", "DATE")],
            live.OrderByDescending(d => d.FurthestStage).ThenBy(d => d.DealCode, StringComparer.Ordinal).Select(d => new ReviewLine(d.DealCode,
                [d.DealName, ReviewCatalog.Words(d.DirectionCode), d.CampusName, d.StageCode, d.Beds, d.Price, d.CapRate, d.DecisionDate], d.DealName, Property(d.AnchorPropertyCode),
                Actions: handled.Contains(d.DealCode) ? ["advance-stage"] : ["advance-stage", "submit-committee"], Amount: d.Price)),
            "No deals in progress.");
        page.List("diligence", "Diligence still open, soonest due first", [("Deal", "TEXT"), ("Item", "TEXT"), ("Due", "DATE"), ("Overdue", "TEXT")],
            f.Diligence.Where(i => i.CompletedDate is null && live.Any(d => d.DealCode == i.DealCode)).OrderBy(i => i.DueDate).ThenBy(i => i.ItemCode, StringComparer.Ordinal).Select(i =>
            {
                var deal = live.First(d => d.DealCode == i.DealCode);
                return new ReviewLine($"{i.DealCode}-{i.ItemCode}", [deal.DealName, i.Title, i.DueDate, i.DueDate < page.AsOf ? "Overdue" : i.DueDate <= page.AsOf.AddDays(DueSoonDays) ? "Soon" : ""],
                    $"{deal.DealName}: {i.Title}", Property(deal.AnchorPropertyCode), Actions: handled.Contains($"{i.DealCode}-{i.ItemCode}") ? [] : ["assign-diligence"]);
            }),
            "Nothing is open.");
        page.Command("add-deal");
        page.RecordList("committee", "Committee decisions", ["DEAL_DECISION"], [], "Nothing has gone to the committee.");
        page.RecordList("recorded", "Recorded here", ["DEAL_IDEA", "DEAL_STAGE", "DILIGENCE_TASK"], [], "Nothing recorded.");
        return page.Build("The pipeline as of the as-of date, with comparable sales. A value under other assumptions is the same income at another cap rate, or another income at the same one. Targets are fictional. A committee decision here is a record: it commits nothing.");
    }
}
