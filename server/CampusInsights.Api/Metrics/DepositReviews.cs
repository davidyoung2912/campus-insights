using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Security deposits and their return (E4). Deadlines are demonstration values held on each record; the app tracks dates and gives no legal advice.</summary>
public static class DepositReviews
{
    /// <summary>Starting values, untuned.</summary>
    public const int DeadlineWarningDays = 7;
    public const int ReturnBinDays = 5;

    public static BuiltReview Deposits(ReviewPage page, DepositFacts f)
    {
        var deposits = f.Deposits;
        var open = deposits.Where(d => d.ReturnedDate is null).ToList();
        var overdue = open.Where(d => d.DeadlineDate < page.AsOf).ToList();
        var returned = deposits.Where(d => d.ReturnedDate is not null).ToList();
        bool Late(DepositReviewRow d) => (d.ReturnedDate ?? page.AsOf) > d.DeadlineDate;

        page.Figure("moveouts", "Move-outs, 12 months", "COUNT", deposits.Count);
        page.Figure("open", "Not yet returned", "COUNT", open.Count);
        page.Figure("due", "Due within a week", "COUNT", open.Count(d => d.DeadlineDate >= page.AsOf && d.DeadlineDate <= page.AsOf.AddDays(DeadlineWarningDays)));
        page.Figure("late", "Returned late or overdue", "PERCENT", GrowthReviews.Ratio(deposits.Count(Late), deposits.Count, 4));
        page.Figure("disputed", "Disputed", "COUNT", deposits.Count(d => d.DisputedDate is not null));

        var days = returned.Select(d => d.ReturnedDate!.Value.DayNumber - d.MoveOutDate.DayNumber).ToList();
        page.Chart("HISTOGRAM", "Days from move-out to return", "Nothing has been returned.", "Days after move-out", "Deposits",
            ReviewPage.Series("days", "Deposits", "COUNT", days.Count == 0 ? [] : Enumerable.Range(0, days.Max() / ReturnBinDays + 1)
                .Select(i => ($"{i * ReturnBinDays} to {i * ReturnBinDays + ReturnBinDays - 1}", (decimal?)days.Count(d => d / ReturnBinDays == i)))));
        page.Shape("TIMELINE", "Open statements against their deadline, nearest first", "Nothing is open.", "DAYS",
            open.OrderBy(d => d.DeadlineDate).Take(25).Select(d => new ChartPoint($"{d.LeaseCode}, {page.Name(d.PropertyCode)}", (double)d.HeldAmount,
                Low: ReviewPage.Day(d.MoveOutDate), High: ReviewPage.Day(d.DeadlineDate))));
        var held = returned.Sum(d => d.HeldAmount);
        var withheld = returned.Sum(d => Math.Min(d.Deducted, d.HeldAmount));
        page.Shape("WATERFALL", "Held to refunded, returned deposits", "Nothing has been returned.", "CURRENCY",
            returned.Count == 0 ? [] : ReviewPage.Bridge(("Held", held), [("Deducted", -withheld)], "Refunded"));
        page.Chart("DONUT", "What is deducted", "Nothing has been deducted.", ReviewPage.Series("types", "Deducted", "CURRENCY",
            f.Deductions.OrderByDescending(d => d.Amount).Select(d => (ReviewCatalog.Words(d.TypeCode), (decimal?)d.Amount))));
        var properties = deposits.Select(d => d.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        (string Label, Func<DepositReviewRow, bool> Is)[] rates = [("Disputed", d => d.DisputedDate is not null), ("Late", Late)];
        page.Chart("DUMBBELL", "Disputed and late, by property", "No move-outs.",
            [.. properties.Count == 0 ? [] : rates.Select(r => ReviewPage.Series(r.Label, r.Label, "PERCENT", properties.Select(p =>
            {
                var mine = deposits.Where(d => d.PropertyCode == p).ToList();
                return (page.Name(p), GrowthReviews.Ratio(mine.Count(r.Is), mine.Count, 4));
            })))]);

        // A statement that was turned down can be built again.
        var stated = page.Of("DEPOSIT_STATEMENT").Where(r => r.StatusCode != ReviewStatus.Rejected).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        var disputed = page.Of("DEPOSIT_DISPUTE").Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("open", "Not yet returned, nearest deadline first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Held", "CURRENCY"), ("Deducted", "CURRENCY"), ("Moved out", "DATE"), ("Deadline", "DATE")],
            open.Where(d => !stated.Contains(d.LeaseCode)).OrderBy(d => d.DeadlineDate).ThenBy(d => d.LeaseCode, StringComparer.Ordinal).Select(d => new ReviewLine(d.LeaseCode,
                [d.LeaseCode, page.Name(d.PropertyCode), d.HeldAmount, d.Deducted, d.MoveOutDate, d.DeadlineDate], d.LeaseCode, Property(d.PropertyCode), Actions: ["build-statement"], Amount: d.Deducted)),
            overdue.Count == 0 ? "Every deposit has been returned." : "Every open deposit has a statement.");
        page.List("disputes", "Disputed, newest first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Deducted", "CURRENCY"), ("Disputed", "DATE")],
            deposits.Where(d => d.DisputedDate is not null && !disputed.Contains(d.LeaseCode)).OrderByDescending(d => d.DisputedDate).ThenBy(d => d.LeaseCode, StringComparer.Ordinal)
                .Select(d => new ReviewLine(d.LeaseCode, [d.LeaseCode, page.Name(d.PropertyCode), d.Deducted, d.DisputedDate], d.LeaseCode, Property(d.PropertyCode), Actions: ["open-dispute"], Amount: d.Deducted)),
            "No disputes are waiting.");
        page.List("living", "Campus Living residents", [("Account", "TEXT"), ("Property", "TEXT"), ("Held", "CURRENCY"), ("Deducted", "CURRENCY"), ("Lines", "NUMBER")],
            f.Living.OrderBy(l => l.AccountCode, StringComparer.Ordinal).Select(l => new ReviewLine(l.AccountCode,
                [l.AccountCode, page.Name(l.PropertyCode), l.HeldAmount, l.Deducted, l.Lines], l.AccountCode, Property(l.PropertyCode))),
            "No Campus Living resident holds a deposit here.");
        page.RecordList("statements", "Statements", ["DEPOSIT_STATEMENT"], [("Deducted", "CURRENCY", r => r.Amount)], "None built.");
        page.RecordList("dispute-records", "Disputes being worked", ["DEPOSIT_DISPUTE"], [], "None open.");
        return page.Build("Move-outs in the 12 months to the as-of date. Deadlines are demonstration values on each record, not legal advice. A statement is built by one person and approved by another; recording a refund sends and pays nothing. Campus Living residents see their own lines in their app, which this page does not change.");
    }
}
