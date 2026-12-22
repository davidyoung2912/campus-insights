using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Payments and when cash arrives (E5). No card or bank detail is held, and nothing is charged or sent.</summary>
public static class PaymentReviews
{
    /// <summary>Starting values, untuned. The loader's late test uses the same grace.</summary>
    public const int GraceDays = 5;
    public const decimal AutopayTarget = 0.60m;

    private static readonly string[] Weekdays = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
    private static readonly string[] Methods = ["BANK", "CARD", "CHECK", "MONEY_ORDER"];

    public static int Weekday(DateTime at) => ((int)at.DayOfWeek + 6) % 7;

    public static BuiltReview Payments(ReviewPage page, PaymentFacts f)
    {
        var due = f.Mix.Sum(m => m.Due);
        page.Figure("autopay", "On autopay", "PERCENT", GrowthReviews.Ratio(f.Mix.Sum(m => m.Autopay), due, 4), $"Target {AutopayTarget.ToString("P0", CultureInfo.InvariantCulture)}");
        page.Figure("late", "Paid late or unpaid", "PERCENT", GrowthReviews.Ratio(f.Mix.Sum(m => m.Late), due, 4), $"More than {GraceDays} days after due");
        page.Figure("returned", "Payments returned", "COUNT", f.Returns.Count);
        page.Figure("cost", "Processing cost", "CURRENCY", f.Mix.Sum(m => m.Cost));

        var aid = f.AidDates.ToHashSet();
        page.Chart("LINE", "Cash by day, with aid days marked", "Nothing received in the last 120 days.",
            ReviewPage.Series("cash", "Received", "CURRENCY", f.Days.OrderBy(d => d.PaidDate)
                .Select(d => (d.PaidDate.ToString("dd MMM", CultureInfo.InvariantCulture) + (aid.Contains(d.PaidDate) ? " (aid)" : ""), (decimal?)d.Amount))));

        var properties = f.Mix.GroupBy(m => m.PropertyCode).Select(g => new
        {
            Code = g.Key,
            Due = g.Sum(m => m.Due),
            Autopay = g.Sum(m => m.Autopay),
            Late = g.Sum(m => m.Late),
            Returned = g.Sum(m => m.Returned),
            Amount = g.Sum(m => m.Amount),
        }).OrderBy(p => p.Code, StringComparer.Ordinal).ToList();
        page.Chart("BUBBLE", "Autopay against late payment, by property", "No payments due.", "On autopay", "Paid late or unpaid",
            new ChartSeries("autopay", "Properties", "PERCENT", properties.Select(p =>
                GrowthReviews.Ratio(p.Autopay, p.Due, 4) is { } x && GrowthReviews.Ratio(p.Late, p.Due, 4) is { } y
                    ? new ChartPoint((double)x, (double)y, page.Name(p.Code), Size: (double)p.Amount) : null).OfType<ChartPoint>().ToList(), "PERCENT"));
        page.Chart("MARIMEKKO", "How rent is paid, by property", "Nothing received.",
            [.. properties.Count == 0 ? [] : Methods.Select(m => ReviewPage.Series(m, ReviewCatalog.Words(m), "CURRENCY",
                properties.Select(p => (page.Name(p.Code), (decimal?)f.Mix.Where(x => x.PropertyCode == p.Code && x.MethodCode == m).Sum(x => x.Amount)))))]);
        var hours = f.Returns.Count == 0 ? [] : Enumerable.Range(f.Returns.Min(r => r.ReturnedAtUtc.Hour), f.Returns.Max(r => r.ReturnedAtUtc.Hour) - f.Returns.Min(r => r.ReturnedAtUtc.Hour) + 1).ToList();
        page.Chart("PUNCHCARD", "When payments come back", "Nothing has been returned.",
            [.. hours.Count == 0 ? [] : Weekdays.Select((day, i) => ReviewPage.Series(day, day, "COUNT",
                hours.Select(h => ($"{h:00}:00", (decimal?)f.Returns.Count(r => Weekday(r.ReturnedAtUtc) == i && r.ReturnedAtUtc.Hour == h)))))]);
        page.Shape("BULLET", "Autopay against target", "No payments due.", "PERCENT",
            properties.Where(p => p.Due > 0).Select(p => new ChartPoint(page.Name(p.Code), (double)GrowthReviews.Ratio(p.Autopay, p.Due, 4)!.Value, Target: (double)AutopayTarget)));

        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("autopay", "Properties below the autopay target", [("Property", "TEXT"), ("On autopay", "PERCENT"), ("Late", "PERCENT"), ("Returned", "NUMBER")],
            properties.Where(p => p.Due > 0 && (decimal)p.Autopay / p.Due < AutopayTarget).OrderBy(p => (decimal)p.Autopay / p.Due).Select(p => new ReviewLine(p.Code,
                [page.Name(p.Code), GrowthReviews.Ratio(p.Autopay, p.Due, 4), GrowthReviews.Ratio(p.Late, p.Due, 4), p.Returned], $"Autopay drive at {page.Name(p.Code)}",
                Property(p.Code), Actions: ["start-drive"])),
            "Every property is at target.");
        page.List("returned", "Returned payments, newest first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Method", "TEXT"), ("Amount", "CURRENCY"), ("Returned", "DATE")],
            f.Returns.Where(r => !handled.Contains(r.LeaseCode)).OrderByDescending(r => r.ReturnedAtUtc).ThenBy(r => r.LeaseCode, StringComparer.Ordinal).DistinctBy(r => r.LeaseCode).Select(r => new ReviewLine(r.LeaseCode,
                [r.LeaseCode, page.Name(r.PropertyCode), ReviewCatalog.Words(r.MethodCode), r.Amount, DateOnly.FromDateTime(r.ReturnedAtUtc)], r.LeaseCode, Property(r.PropertyCode),
                Actions: ["apply-fee", "waive-fee", "block-method"], Amount: r.Amount)),
            "Nothing is waiting.");
        page.List("unpaid", "Unpaid past the grace days, oldest first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Due", "DATE"), ("Amount", "CURRENCY"), ("Next aid day", "DATE")],
            f.Unpaid.Where(u => !handled.Contains(u.LeaseCode)).DistinctBy(u => u.LeaseCode).Select(u => new ReviewLine(u.LeaseCode,
                [u.LeaseCode, page.Name(u.PropertyCode), u.DueDate, u.Amount, u.NextAidDate], u.LeaseCode, Property(u.PropertyCode), Actions: ["propose-plan"], Amount: u.Amount)),
            "Nothing is unpaid past the grace days.");
        page.RecordList("drives", "Autopay drives", ["AUTOPAY_DRIVE"], [("Ends", "DATE", r => r.TargetDate)], "None started.");
        page.RecordList("plans", "Payment plans", ["AID_PLAN"], [("Amount", "CURRENCY", r => r.Amount), ("Pay by", "DATE", r => r.TargetDate)], "None proposed.");
        page.RecordList("returns", "Returned payments decided", ["RETURN_FEE", "RETURN_WAIVER", "METHOD_BLOCK"], [], "None yet.");
        return page.Build("This fall's rent payments up to the as-of date. Aid days are each campus's disbursement dates. No card or bank detail is held; a fee, block or plan is a record only and nothing is charged.");
    }
}
