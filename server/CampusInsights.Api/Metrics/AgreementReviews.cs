using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Management agreements and owner services (E12): what each agreement earns, the service measures that cost money when missed, onboarding and what owners ask.</summary>
public static class AgreementReviews
{
    /// <summary>Starting values, untuned: a measure within this share of its threshold is close to a deduction; notice and request dates within these days are near.</summary>
    public const decimal NearShare = 0.02m;
    public const int NoticeWarnDays = 90;

    public static bool Missed(ServiceResultRow r) => r.HigherIsBetter ? r.Actual < r.Threshold : r.Actual > r.Threshold;

    /// <summary>Met with room to spare (2), met but close (1) or missed (0).</summary>
    public static int State(ServiceResultRow r) => Missed(r) ? 0 : Math.Abs(r.Actual - r.Threshold) <= Math.Abs(r.Threshold) * NearShare ? 1 : 2;

    /// <summary>The share of measures met; no measures, no score.</summary>
    public static decimal? Score(IReadOnlyCollection<ServiceResultRow> rows) => GrowthReviews.Ratio(rows.Count(r => !Missed(r)), rows.Count, 4);

    public static DateOnly NoticeBy(AgreementRow a) => a.EndDate.AddDays(-a.NoticeDays);

    private static string Month(DateOnly d) => d.ToString("MMM yy", CultureInfo.InvariantCulture);

    public static BuiltReview Agreements(ReviewPage page, AgreementFacts f)
    {
        var lastMonth = f.Results.Count == 0 ? (DateOnly?)null : f.Results.Max(r => r.MonthStart);
        var latest = f.Results.Where(r => r.MonthStart == lastMonth).ToList();
        var year = f.Fees.Where(x => x.MonthStart > page.AsOf.AddMonths(-13)).ToList();
        var waiting = f.Requests.Where(r => r.AnsweredDate is null).ToList();
        var notices = f.Agreements.Where(a => NoticeBy(a) >= page.AsOf && NoticeBy(a).DayNumber - page.AsOf.DayNumber <= NoticeWarnDays).ToList();
        string Name(string code) => f.Agreements.FirstOrDefault(a => a.AgreementCode == code) is { } a ? page.Name(a.PropertyCode) : code;

        page.Figure("agreements", "Agreements", "COUNT", f.Agreements.Count);
        page.Figure("earned", "Fees earned, last twelve months", "CURRENCY", year.Sum(x => x.BaseFee + x.IncentiveFee - x.Deduction));
        page.Figure("deducted", "Deductions in that time", "CURRENCY", year.Sum(x => x.Deduction));
        page.Figure("met", "Service measures met", "PERCENT", Score(latest), lastMonth is { } m ? Month(m) : null);
        page.Figure("waiting", "Owner requests waiting", "COUNT", waiting.Count);

        page.Shape("TREEMAP", "Fees earned by agreement, last twelve months", "No fees recorded.", "CURRENCY",
            year.GroupBy(x => x.AgreementCode).Select(g => new ChartPoint(Name(g.Key), (double)g.Sum(x => x.BaseFee + x.IncentiveFee - x.Deduction))).OrderByDescending(p => p.Y));

        page.Shape("BULLET", "Service measures closest to their threshold", "No service results.", "PERCENT",
            latest.OrderBy(r => State(r)).ThenBy(r => Math.Abs(r.Actual - r.Threshold)).ThenBy(r => r.AgreementCode, StringComparer.Ordinal).Take(8)
                .Select(r => new ChartPoint($"{Name(r.AgreementCode)}: {ReviewCatalog.Words(r.MeasureCode)}", (double)r.Actual, Target: (double)r.Threshold)));

        page.Shape("WATERFALL", "Fees: base to earned, last twelve months", "No fees recorded.", "CURRENCY",
            year.Count == 0 ? [] : ReviewPage.Bridge(("Base fee", year.Sum(x => x.BaseFee)), [("Incentive", year.Sum(x => x.IncentiveFee)), ("Deductions", -year.Sum(x => x.Deduction))], "Earned"));

        page.Chart("STATUS", "Onboarding progress", "Nothing is being onboarded.",
            [.. f.Tasks.GroupBy(t => t.AgreementCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new ChartSeries(g.Key, Name(g.Key), "COUNT",
                g.OrderBy(t => t.DueDate).Select(t => new ChartPoint(t.Title, t.CompletedDate is not null ? 2 : t.DueDate < page.AsOf ? 0 : 1,
                    Label: t.CompletedDate is not null ? "Done" : t.DueDate < page.AsOf ? "Overdue" : "Open")).ToList()))]);

        var months = f.Results.Select(r => r.MonthStart).Distinct().Order().TakeLast(6).ToList();
        var ranks = months.ToDictionary(month => month, month => f.Results.Where(r => r.MonthStart == month).GroupBy(r => r.AgreementCode)
            .OrderByDescending(g => Score(g.ToList())).ThenBy(g => g.Key, StringComparer.Ordinal).Select((g, i) => (g.Key, Rank: i + 1)).ToDictionary(x => x.Key, x => x.Rank));
        page.Chart("BUMP", "Rank by service measures met, month by month", "No service results.",
            [.. f.Agreements.Where(a => ranks.Values.Any(r => r.ContainsKey(a.AgreementCode))).Select(a => ReviewPage.Series(a.AgreementCode, page.Name(a.PropertyCode), "COUNT",
                months.Select(month => (Month(month), ranks[month].TryGetValue(a.AgreementCode, out var rank) ? (decimal?)rank : null))))]);

        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => f.Agreements.FirstOrDefault(a => a.AgreementCode == code) is { } a ? page.Property(a.PropertyCode)?.PropertyId : null;
        page.List("measures", "Measures missed or close, latest month", [("Property", "TEXT"), ("Measure", "TEXT"), ("Result", "PERCENT"), ("Threshold", "PERCENT"), ("Deduction", "CURRENCY")],
            latest.Where(r => State(r) < 2).OrderBy(r => State(r)).ThenByDescending(r => r.Deduction).ThenBy(r => r.AgreementCode, StringComparer.Ordinal).Select(r =>
            {
                var key = $"{r.AgreementCode}-{r.MeasureCode}-{r.MonthStart:yyyyMM}";
                return new ReviewLine(key, [Name(r.AgreementCode), ReviewCatalog.Words(r.MeasureCode), r.Actual, r.Threshold, r.Deduction], $"{Name(r.AgreementCode)}: {ReviewCatalog.Words(r.MeasureCode)}, {Month(r.MonthStart)}",
                    Property(r.AgreementCode), Actions: handled.Contains(key) ? [] : r.Deduction > 0 ? ["accept-deduction", "contest-deduction"] : ["record-result"], Amount: r.Deduction);
            }),
            "Every measure was met with room to spare.");
        page.List("requests", "Owner requests waiting, soonest due first", [("Property", "TEXT"), ("Owner", "TEXT"), ("About", "TEXT"), ("Raised", "DATE"), ("Due", "DATE")],
            waiting.Where(r => !handled.Contains(r.RequestCode)).OrderBy(r => r.DueDate).ThenBy(r => r.RequestCode, StringComparer.Ordinal).Select(r => new ReviewLine(r.RequestCode,
                [Name(r.AgreementCode), f.Agreements.FirstOrDefault(a => a.AgreementCode == r.AgreementCode)?.OwnerName, ReviewCatalog.Words(r.TopicCode), r.RaisedDate, r.DueDate],
                $"{Name(r.AgreementCode)}: {ReviewCatalog.Words(r.TopicCode)}", Property(r.AgreementCode), Actions: ["answer-request"])),
            "No request is waiting.");
        page.List("agreements", "Agreements, notice date first", [("Property", "TEXT"), ("Owner", "TEXT"), ("Fee", "PERCENT"), ("Ends", "DATE"), ("Give notice by", "DATE")],
            f.Agreements.OrderBy(NoticeBy).ThenBy(a => a.AgreementCode, StringComparer.Ordinal).Select(a => new ReviewLine(a.AgreementCode,
                [page.Name(a.PropertyCode), a.OwnerName, a.FeePercent / 100, a.EndDate, NoticeBy(a)], $"Agreement for {page.Name(a.PropertyCode)}", page.Property(a.PropertyCode)?.PropertyId,
                Actions: notices.Contains(a) && !handled.Contains(a.AgreementCode) ? ["open-renewal"] : [])),
            "No agreements.");
        page.List("onboarding", "Onboarding still open", [("Property", "TEXT"), ("Task", "TEXT"), ("Due", "DATE")],
            f.Tasks.Where(t => t.CompletedDate is null && !handled.Contains($"{t.AgreementCode}-{t.TaskCode}")).OrderBy(t => t.DueDate).Select(t => new ReviewLine($"{t.AgreementCode}-{t.TaskCode}",
                [Name(t.AgreementCode), t.Title, t.DueDate], $"{Name(t.AgreementCode)}: {t.Title}", Property(t.AgreementCode), Actions: ["complete-task"])),
            "Nothing is open.");
        page.RecordList("disputes", "Deductions and renewals", ["DEDUCTION_DISPUTE", "DEDUCTION_ACCEPTED", "AGREEMENT_RENEWAL"], [], "Nothing recorded.");
        page.RecordList("done", "Results, answers and tasks recorded", ["SERVICE_RESULT", "OWNER_ANSWER", "ONBOARDING_DONE"], [], "Nothing recorded.");
        return page.Build("Agreements with fictional owners: monthly fees and service results to the as-of date. A deduction is the agreement's amount for a missed measure. What is recorded here changes no fee or published measure.");
    }
}
