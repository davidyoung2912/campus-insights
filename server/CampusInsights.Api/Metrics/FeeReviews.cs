using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Fees and price disclosure (E17): what is paid beyond rent, whether listings say so and what is waived. It states what listings showed; it gives no legal view.</summary>
public static class FeeReviews
{
    public static readonly string[] Channels = ["WEBSITE", "PARTNER_SITE", "SOCIAL", "PRINT"];

    /// <summary>The latest check of each property and channel.</summary>
    public static List<ListingCheckRow> Latest(IEnumerable<ListingCheckRow> checks) =>
        checks.GroupBy(c => (c.PropertyCode, c.ChannelCode)).Select(g => g.OrderByDescending(c => c.CheckedDate).First()).ToList();

    /// <summary>How many mandatory fees a listing left out; never below nothing.</summary>
    public static int Missing(ListingCheckRow c, IReadOnlyList<PropertyFeeRow> fees) => Math.Max(0, fees.Count(f => f.PropertyCode == c.PropertyCode && f.IsMandatory) - c.MandatoryShown);

    private static string Words(string code) => ReviewCatalog.Words(code);

    public static BuiltReview Fee(ReviewPage page, FeeFacts f)
    {
        var latest = Latest(f.Checks);
        var missing = latest.Where(c => Missing(c, f.Fees) > 0).ToList();
        var unapproved = f.Fees.Where(x => x.ApprovedDate is null).ToList();

        page.Figure("income", "Fee income a year", "CURRENCY", f.Fees.Sum(x => x.YearIncome));
        page.Figure("missing", "Listings leaving out a mandatory fee", "COUNT", missing.Count, "Latest check of each channel");
        page.Figure("unapproved", "Fees with no approval record", "COUNT", unapproved.Count);
        page.Figure("waived", "Charges waived", "PERCENT", GrowthReviews.Ratio(f.Fees.Sum(x => x.WaivedCount), f.Fees.Sum(x => x.BilledCount), 4));
        page.Figure("waivedAmount", "Waived a month", "CURRENCY", f.Fees.Sum(x => x.WaivedAmount));

        // The average property's bridge from advertised rent to what is paid each month.
        var rent = latest.GroupBy(c => c.PropertyCode).Select(g => g.Average(c => c.AdvertisedRent)).DefaultIfEmpty().Average();
        var count = Math.Max(1, f.Fees.Select(x => x.PropertyCode).Distinct().Count());
        page.Shape("WATERFALL", "Advertised rent to total monthly cost, average property", "No listing has been checked.", "CURRENCY",
            latest.Count == 0 ? [] : ReviewPage.Bridge(("Advertised rent", rent),
                f.Fees.Where(x => x.IsMandatory).GroupBy(x => x.FeeTypeCode).Select(g => (Words(g.Key), g.Sum(x => x.MonthlyAmount) / count)).OrderByDescending(x => x.Item2), "Total monthly"));
        page.Chart("PARETO", "Fee income by type, a year", "No fees recorded.", ReviewPage.Series("income", "Income", "CURRENCY",
            f.Fees.GroupBy(x => x.FeeTypeCode).OrderByDescending(g => g.Sum(x => x.YearIncome)).Select(g => (Words(g.Key), (decimal?)g.Sum(x => x.YearIncome)))));
        page.Chart("GRID", "Mandatory fees left out, by channel and property", "Every listing shows its mandatory fees.",
            [.. latest.GroupBy(c => c.PropertyCode).Where(g => g.Any(c => Missing(c, f.Fees) > 0)).OrderByDescending(g => g.Sum(c => Missing(c, f.Fees))).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "COUNT", Channels.Select(ch => (Words(ch), g.Where(c => c.ChannelCode == ch).Select(c => (decimal?)Missing(c, f.Fees)).FirstOrDefault()))))]);
        page.Shape("STRIP", "Share of charges waived, across properties", "No fees recorded.", "PERCENT",
            f.Fees.GroupBy(x => x.PropertyCode).Select(g => (g.Key, Rate: GrowthReviews.Ratio(g.Sum(x => x.WaivedCount), g.Sum(x => x.BilledCount), 4)))
                .Where(x => x.Rate is not null).Select(x => new ChartPoint(page.Name(x.Key), (double)x.Rate!.Value)));
        var properties = f.Fees.Select(x => x.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("STACKED_BAR", "Monthly fees by property, mandatory and optional", "No fees recorded.",
            [.. properties.Count == 0 ? [] : new[] { ("Mandatory", true), ("Optional", false) }.Select(s => ReviewPage.Series(s.Item1, s.Item1, "CURRENCY",
                properties.Select(p => (page.Name(p), (decimal?)f.Fees.Where(x => x.PropertyCode == p && x.IsMandatory == s.Item2).Sum(x => x.MonthlyAmount)))))]);

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        string Rule(string code) => f.Rules.FirstOrDefault(r => r.PropertyCode == code && r.EffectiveDate <= page.AsOf) is { } r ? Words(r.RequirementCode) : "None yet";
        page.List("listings", "Listings leaving out a mandatory fee", [("Property", "TEXT"), ("Channel", "TEXT"), ("Checked", "DATE"), ("Left out", "COUNT"), ("Rule here", "TEXT")],
            missing.OrderByDescending(c => Missing(c, f.Fees)).ThenBy(c => c.CheckCode, StringComparer.Ordinal).Select(c => new ReviewLine(c.CheckCode,
                [page.Name(c.PropertyCode), Words(c.ChannelCode), c.CheckedDate, Missing(c, f.Fees), Rule(c.PropertyCode)], $"Correct the {Words(c.ChannelCode)} listing at {page.Name(c.PropertyCode)}",
                Property(c.PropertyCode), Actions: handled.Contains(c.CheckCode) ? [] : ["correct-listing"])),
            "Every listing shows its mandatory fees.");
        page.List("schedule", "Fees with the most waived, and any with no approval", [("Property", "TEXT"), ("Fee", "TEXT"), ("A month", "CURRENCY"), ("Waived", "COUNT"), ("Approved", "DATE")],
            f.Fees.OrderBy(x => x.ApprovedDate is null ? 0 : 1).ThenByDescending(x => x.WaivedAmount).ThenBy(x => x.FeeCode, StringComparer.Ordinal).Select(x => new ReviewLine(x.FeeCode,
                [page.Name(x.PropertyCode), Words(x.FeeTypeCode), x.MonthlyAmount, x.WaivedCount, x.ApprovedDate], $"{Words(x.FeeTypeCode)} fee at {page.Name(x.PropertyCode)}",
                Property(x.PropertyCode), Actions: x.ApprovedDate is null ? ["approve-record", "propose-retire"] : ["propose-waiver", "propose-retire"], Amount: x.MonthlyAmount)),
            "No fees recorded.");
        page.RecordList("proposals", "Fee proposals and waivers", ["FEE_PROPOSAL", "FEE_WAIVER_ASK", "FEE_RETIRE"], [("Amount", "CURRENCY", r => r.Amount)], "Nothing has been proposed.");
        page.RecordList("checks", "Checks and corrections", ["LISTING_CHECK", "LISTING_FIX"], [], "None recorded.");
        page.Command("propose-fee");
        page.Command("record-check");
        return page.Build("The fee schedule and the listing checks made by the as-of date. Disclosure rules are fictional and this is not legal advice. What is recorded here changes no charge or listing.");
    }
}
