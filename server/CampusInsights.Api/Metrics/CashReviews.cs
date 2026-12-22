using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>A projected week: the closing balance and the range around it.</summary>
public sealed record CashWeekAhead(DateOnly Week, decimal Balance, decimal Low, decimal High);

/// <summary>Cash, reserves and rate hedges (E10). Nothing here moves money or talks to a bank: a draw or a transfer is a record of a decision.</summary>
public static class CashReviews
{
    /// <summary>Starting values, untuned.</summary>
    public const int HorizonWeeks = 13;
    public const int HistoryWeeks = 13;
    public const int HedgeWarnDays = 90;
    public const decimal MissShare = 0.25m;

    /// <summary>
    /// The next weeks: each adds the average weekly net of the weeks given and takes off the payments already known to fall due. The range is one standard deviation of the weekly net,
    /// widening with the square root of the weeks ahead. No history gives no projection.
    /// </summary>
    public static IReadOnlyList<CashWeekAhead> Project(DateOnly lastWeek, decimal balance, IReadOnlyList<decimal> nets, IReadOnlyList<(DateOnly Due, decimal Amount)> known, int weeks)
    {
        if (nets.Count == 0) return [];
        var mean = nets.Sum() / nets.Count;
        var spread = (decimal)Math.Sqrt(nets.Sum(n => (double)((n - mean) * (n - mean))) / nets.Count);
        var result = new List<CashWeekAhead>();
        var running = balance;
        for (var k = 1; k <= weeks; k++)
        {
            var week = lastWeek.AddDays(7 * k);
            running += mean - known.Where(p => p.Due >= week && p.Due < week.AddDays(7)).Sum(p => p.Amount);
            var wide = spread * (decimal)Math.Sqrt(k);
            result.Add(new CashWeekAhead(week, Math.Round(running, 0), Math.Round(running - wide, 0), Math.Round(running + wide, 0)));
        }
        return result;
    }

    /// <summary>A year's interest if rates move by the shift, capped at the hedge's strike while it lasts.</summary>
    public static decimal Interest(decimal balance, decimal ratePercent, decimal shiftPercent, decimal? strikePercent)
    {
        var rate = ratePercent + shiftPercent;
        if (strikePercent is { } strike) rate = Math.Min(rate, strike);
        return Math.Round(balance * rate / 100, 0, MidpointRounding.AwayFromZero);
    }

    private static string Day(DateOnly d) => d.ToString("d MMM", CultureInfo.InvariantCulture);

    public static BuiltReview Cash(ReviewPage page, CashFacts f)
    {
        var last = f.Weeks.Count == 0 ? (DateOnly?)null : f.Weeks.Max(w => w.WeekStart);
        var now = f.Weeks.Where(w => w.WeekStart == last).ToList();
        var ahead = f.Weeks.GroupBy(w => w.PropertyCode).ToDictionary(g => g.Key, g =>
        {
            var ordered = g.OrderBy(w => w.WeekStart).ToList();
            return Project(ordered[^1].WeekStart, ordered[^1].ClosingBalance, ordered.TakeLast(HistoryWeeks).Select(w => w.Receipts - w.Payments).ToList(),
                f.Due.Where(d => d.PropertyCode == g.Key).Select(d => (d.DueDate, d.Amount)).ToList(), HorizonWeeks);
        }, StringComparer.Ordinal);
        var floors = now.ToDictionary(w => w.PropertyCode, w => w.FloorBalance, StringComparer.Ordinal);
        DateOnly? FirstBelow(string code) => ahead[code].Where(a => a.Balance < floors.GetValueOrDefault(code)).Select(a => (DateOnly?)a.Week).FirstOrDefault();
        var below = now.Where(w => FirstBelow(w.PropertyCode) is not null).ToList();
        var uncovered = f.Hedges.Where(h => h.ExpiryDate is { } e && e.DayNumber - page.AsOf.DayNumber <= HedgeWarnDays || h.ExpiryDate is null).ToList();

        page.Figure("cash", "Cash now", "CURRENCY", now.Count == 0 ? null : now.Sum(w => w.ClosingBalance), last is { } l ? $"Week of {Day(l)}" : null);
        page.Figure("below", $"Below the floor within {HorizonWeeks} weeks", "COUNT", below.Count, "Properties");
        page.Figure("short", "Reserves short of requirement", "CURRENCY", f.Reserves.Sum(r => Math.Max(0, r.RequiredAmount - r.BalanceAmount)));
        page.Figure("hedges", "Floating loans without cover", "COUNT", uncovered.Count, $"Or expiring within {HedgeWarnDays} days");

        // The portfolio's range adds each property's, which is wider than their spreads combined: it errs towards caution.
        var total = ahead.Values.SelectMany(v => v).GroupBy(a => a.Week).OrderBy(g => g.Key).Select(g => new ChartPoint(Day(g.Key), (double)g.Sum(a => a.Balance),
            Low: (double)g.Sum(a => a.Low), High: (double)g.Sum(a => a.High))).ToList();
        page.Shape("CONTROL", $"Cash, the next {HorizonWeeks} weeks", "No weeks of cash recorded.", "CURRENCY", total);

        var weeks = f.Weeks.Select(w => w.WeekStart).Distinct().Order().TakeLast(26).ToList();
        page.Chart("STACKED_AREA", "Cash by owning entity", "No weeks of cash recorded.",
            [.. f.Weeks.GroupBy(w => w.EntityName).OrderByDescending(g => g.Where(w => w.WeekStart == last).Sum(w => w.ClosingBalance)).Select(g => ReviewPage.Series(g.Key, g.Key, "CURRENCY",
                weeks.Select(k => (Day(k), (decimal?)g.Where(w => w.WeekStart == k).Sum(w => w.ClosingBalance)))))]);

        page.Shape("BULLET", "Reserves against requirement", "No reserves recorded.", "CURRENCY",
            f.Reserves.GroupBy(r => r.ReserveCode).OrderBy(g => g.Key).Select(g => new ChartPoint(ReviewCatalog.Words(g.Key), (double)g.Sum(r => r.BalanceAmount), Target: (double)g.Sum(r => r.RequiredAmount))));

        page.Shape("TIMELINE", "Hedges and loan maturities", "No floating loans.", "DAYS",
            f.Hedges.OrderBy(h => h.ExpiryDate ?? page.AsOf).Select(h => new ChartPoint($"{page.Name(h.PropertyCode)} {(h.ExpiryDate is null ? "no cover" : "cap")}",
                (h.ExpiryDate ?? h.MaturityDate).DayNumber - page.AsOf.DayNumber, Low: ReviewPage.Day(page.AsOf), High: ReviewPage.Day(h.ExpiryDate ?? h.MaturityDate))));

        page.Chart("TORNADO", "A year's interest on floating loans if rates move", "No floating loans.",
            [.. f.Hedges.Count == 0 ? [] : new[] { (Id: "low", Name: "One point lower", Shift: -1m), (Id: "high", Name: "Two points higher", Shift: 2m) }.Select(side => new ChartSeries(side.Id, side.Name, "CURRENCY",
                f.Hedges.Select(h => new ChartPoint(page.Name(h.PropertyCode), (double)Interest(h.LoanBalance, h.RatePercent, side.Shift, h.StrikePercent),
                    Target: (double)Interest(h.LoanBalance, h.RatePercent, 0, h.StrikePercent))).ToList()))]);

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("accounts", "Cash by property, lowest against its floor first", [("Property", "TEXT"), ("Entity", "TEXT"), ("Cash", "CURRENCY"), ("Floor", "CURRENCY"), ("Below floor from", "DATE")],
            now.OrderBy(w => w.ClosingBalance - w.FloorBalance).ThenBy(w => w.PropertyCode, StringComparer.Ordinal).Select(w => new ReviewLine(w.PropertyCode,
                [page.Name(w.PropertyCode), w.EntityName, w.ClosingBalance, w.FloorBalance, FirstBelow(w.PropertyCode)], $"Cash at {page.Name(w.PropertyCode)}", Property(w.PropertyCode),
                Actions: ["propose-transfer"])),
            "No cash recorded.");
        page.List("reserves", "Reserves", [("Property", "TEXT"), ("Reserve", "TEXT"), ("Held", "CURRENCY"), ("Required", "CURRENCY")],
            f.Reserves.OrderBy(r => r.BalanceAmount - r.RequiredAmount).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).Select(r => new ReviewLine($"{r.PropertyCode}-{r.ReserveCode}",
                [page.Name(r.PropertyCode), ReviewCatalog.Words(r.ReserveCode), r.BalanceAmount, r.RequiredAmount], $"{ReviewCatalog.Words(r.ReserveCode)} reserve at {page.Name(r.PropertyCode)}",
                Property(r.PropertyCode), Actions: ["request-draw"])),
            "No reserves recorded.");
        page.List("hedges", "Floating loans and their cover", [("Property", "TEXT"), ("Loan", "CURRENCY"), ("Cap", "PERCENT"), ("Cover ends", "DATE")],
            uncovered.Concat(f.Hedges.Except(uncovered)).Select(h => new ReviewLine(h.LoanCode, [page.Name(h.PropertyCode), h.LoanBalance, h.StrikePercent / 100, h.ExpiryDate],
                $"Rate cover at {page.Name(h.PropertyCode)}", Property(h.PropertyCode), Actions: handled.Contains(h.LoanCode) ? [] : ["start-hedge"])),
            "No floating loans.");
        page.List("misses", "Weeks well below plan, newest first", [("Property", "TEXT"), ("Week of", "DATE"), ("Planned", "CURRENCY"), ("Actual", "CURRENCY")],
            f.Weeks.Where(w => w.PlannedNet > 0 && w.Receipts - w.Payments < w.PlannedNet * (1 - MissShare) && w.WeekStart > page.AsOf.AddDays(-56))
                .OrderByDescending(w => w.WeekStart).ThenBy(w => w.PropertyCode, StringComparer.Ordinal).Select(w => new ReviewLine($"{w.PropertyCode}-{w.WeekStart:yyyyMMdd}",
                    [page.Name(w.PropertyCode), w.WeekStart, w.PlannedNet, w.Receipts - w.Payments], $"{page.Name(w.PropertyCode)}, week of {Day(w.WeekStart)}", Property(w.PropertyCode), Actions: ["explain-week"])),
            "No week in the last eight was well below plan.");
        page.RecordList("draws", "Reserve draws and transfers", ["RESERVE_DRAW", "CASH_TRANSFER"], [], "None asked for.");
        page.RecordList("cover", "Hedge renewals and explanations", ["HEDGE_RENEWAL", "CASH_MISS"], [], "Nothing recorded.");
        return page.Build("Weekly cash, reserves and loans as of the as-of date. The weeks ahead repeat the average of the last thirteen weeks less the tax bills known to fall due, with a range of one standard deviation: a projection, not a forecast to rely on. Nothing here connects to a bank or moves money.");
    }
}
