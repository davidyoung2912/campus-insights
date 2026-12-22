using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Property tax (E9): what each property is assessed at, the bill that follows, the appeal window and what an appeal might be worth. Every appeal figure is an estimate.</summary>
public static class TaxReviews
{
    /// <summary>Starting values, untuned: the share cut from an assessment if an appeal is won, the adviser's fee as a share of the saving and the years the saving lasts.</summary>
    public const decimal ReductionLow = 0.04m, ReductionBase = 0.10m, ReductionHigh = 0.16m;
    public const decimal FeeLow = 0.35m, FeeBase = 0.25m, FeeHigh = 0.15m;
    public const int YearsLow = 1, YearsBase = 2, YearsHigh = 3;
    /// <summary>Starting value, untuned: an assessment up by more than this on last year stands out.</summary>
    public const decimal SharpRise = 0.10m;

    public static decimal Bill(TaxRow r) => Math.Round(r.AssessedValue * r.TaxRate, 2, MidpointRounding.AwayFromZero);

    /// <summary>What a successful appeal would save after the fee, over the years the lower value lasts.</summary>
    public static decimal AppealValue(decimal bill, decimal reduction, decimal fee, int years) =>
        Math.Round(bill * reduction * (1 - fee) * years, 2, MidpointRounding.AwayFromZero);

    public static BuiltReview Tax(ReviewPage page, TaxFacts f)
    {
        var latestYear = f.Assessments.Count == 0 ? 0 : f.Assessments.Max(r => r.TaxYear);
        var latest = f.Assessments.Where(r => r.TaxYear == latestYear).ToList();
        var before = f.Assessments.Where(r => r.TaxYear == latestYear - 1).ToDictionary(r => r.PropertyCode, StringComparer.Ordinal);
        decimal? Rise(TaxRow r) => before.TryGetValue(r.PropertyCode, out var p) ? GrowthReviews.Ratio(r.AssessedValue - p.AssessedValue, p.AssessedValue, 4) : null;
        var open = latest.Where(r => r.AppealDeadline >= page.AsOf && r.FiledDate is null).ToList();

        page.Figure("bill", "Expected bills", "CURRENCY", latest.Sum(Bill), latestYear == 0 ? null : $"Tax year {latestYear}");
        page.Figure("gap", "Above budget", "CURRENCY", latest.Sum(r => Bill(r) - r.BudgetTax));
        page.Figure("open", "Appeal windows open", "COUNT", open.Count);
        page.Figure("next", "Days to the next deadline", "COUNT", open.Count == 0 ? null : open.Min(r => r.AppealDeadline.DayNumber - page.AsOf.DayNumber));

        page.Shape("STRIP", "Tax per bed across properties", "No assessments.", "CURRENCY",
            latest.Where(r => (page.Property(r.PropertyCode)?.Beds ?? 0) > 0).Select(r => new ChartPoint(page.Name(r.PropertyCode),
                (double)Math.Round(Bill(r) / page.Property(r.PropertyCode)!.Beds, 2), Group: Rise(r) > SharpRise ? "SELECTED" : null)));

        var years = f.Assessments.Select(r => r.TaxYear).Distinct().Order().ToList();
        page.Chart("SLOPE", "Assessed value, first year to latest", "Not enough years to compare.",
            [.. years.Count < 2 ? [] : new[] { years[0], years[^1] }.Select(y => ReviewPage.Series($"{y}", $"{y}", "CURRENCY",
                f.Assessments.Where(r => r.TaxYear == y).OrderBy(r => r.PropertyCode, StringComparer.Ordinal).Select(r => (page.Name(r.PropertyCode), (decimal?)r.AssessedValue))))]);

        page.Shape("TIMELINE", "Appeal windows", "No appeal window is open.", "DAYS",
            open.OrderBy(r => r.AppealDeadline).Select(r => new ChartPoint(page.Name(r.PropertyCode), r.AppealDeadline.DayNumber - r.NoticeDate.DayNumber,
                Low: ReviewPage.Day(r.NoticeDate), High: ReviewPage.Day(r.AppealDeadline))));

        var gaps = latest.Select(r => (Name: page.Name(r.PropertyCode), Gap: Bill(r) - r.BudgetTax)).Where(g => g.Gap != 0).OrderByDescending(g => Math.Abs(g.Gap)).ToList();
        var shown = gaps.Take(5).Select(g => (g.Name, g.Gap)).ToList();
        if (gaps.Count > 5) shown.Add(("Others", gaps.Skip(5).Sum(g => g.Gap)));
        page.Shape("WATERFALL", "Budget to expected bills", "No assessments.", "CURRENCY",
            latest.Count == 0 ? [] : ReviewPage.Bridge(("Budget", latest.Sum(r => r.BudgetTax)), shown, "Expected"));

        var biggest = open.OrderByDescending(Bill).FirstOrDefault();
        var cases = biggest is null ? [] : new (string Label, decimal Low, decimal High)[]
        {
            ("Value cut", AppealValue(Bill(biggest), ReductionLow, FeeBase, YearsBase), AppealValue(Bill(biggest), ReductionHigh, FeeBase, YearsBase)),
            ("Adviser fee", AppealValue(Bill(biggest), ReductionBase, FeeLow, YearsBase), AppealValue(Bill(biggest), ReductionBase, FeeHigh, YearsBase)),
            ("Years it lasts", AppealValue(Bill(biggest), ReductionBase, FeeBase, YearsLow), AppealValue(Bill(biggest), ReductionBase, FeeBase, YearsHigh)),
        };
        var middle = biggest is null ? 0 : (double)AppealValue(Bill(biggest), ReductionBase, FeeBase, YearsBase);
        page.Chart("TORNADO", biggest is null ? "What an appeal might be worth" : $"What an appeal at {page.Name(biggest.PropertyCode)} might be worth", "No appeal window is open.",
            [.. biggest is null ? [] : new[] { false, true }.Select(high => new ChartSeries(high ? "high" : "low", high ? "High case" : "Low case", "CURRENCY",
                cases.Select(c => new ChartPoint(c.Label, (double)(high ? c.High : c.Low), Target: middle)).ToList()))]);

        var appealed = page.Of("TAX_APPEAL").Where(r => r.SubjectCode is not null && r.StatusCode != ReviewStatus.Rejected).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        page.List("assessments", "This year's assessments, biggest rise first",
            [("Property", "TEXT"), ("Assessed", "CURRENCY"), ("Change", "PERCENT"), ("Expected bill", "CURRENCY"), ("Above budget", "CURRENCY"), ("Appeal by", "DATE")],
            latest.OrderByDescending(r => Rise(r) ?? 0).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).Select(r => new ReviewLine($"{r.PropertyCode}-{r.TaxYear}",
                [page.Name(r.PropertyCode), r.AssessedValue, Rise(r), Bill(r), Bill(r) - r.BudgetTax, r.AppealDeadline], $"{page.Name(r.PropertyCode)} {r.TaxYear}", page.Property(r.PropertyCode)?.PropertyId,
                Actions: open.Contains(r) && !appealed.Contains($"{r.PropertyCode}-{r.TaxYear}") ? ["log-notice", "propose-appeal", "update-accrual"] : ["log-notice", "update-accrual"],
                Amount: Bill(r))),
            "No assessments.");
        page.List("history", "Appeals decided before", [("Property", "TEXT"), ("Year", "TEXT"), ("Result", "TEXT"), ("Value cut", "CURRENCY")],
            f.Assessments.Where(r => r.ResultCode is not null).OrderByDescending(r => r.TaxYear).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).Select(r => new ReviewLine(
                $"{r.PropertyCode}-{r.TaxYear}", [page.Name(r.PropertyCode), $"{r.TaxYear}", ReviewCatalog.Words(r.ResultCode!), r.ReducedValue is { } v ? r.AssessedValue - v : 0m],
                $"{page.Name(r.PropertyCode)} {r.TaxYear}", page.Property(r.PropertyCode)?.PropertyId)),
            "No appeals have been decided.");
        page.RecordList("appeals", "Appeals", ["TAX_APPEAL"], [], "No appeal has been proposed.");
        page.RecordList("notes", "Notices and accruals recorded", ["TAX_NOTICE", "TAX_ACCRUAL"], [], "Nothing recorded.");
        return page.Build("Assessment notices received by the as-of date. A bill is the assessed value times the tax rate. Appeal values are estimates from untuned assumptions, not advice. What is recorded here does not change the books or any published measure.");
    }
}
