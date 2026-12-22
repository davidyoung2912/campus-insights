using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Controls (E30): invented controls, what testing found and what is still to be put right.</summary>
public static class ControlReviews
{
    /// <summary>Starting values, untuned: a control not tested within this many days is untested in the period, and findings are aged in bins of this width.</summary>
    public const int PeriodDays = 100;
    public const int AgeBinDays = 30;

    public static bool Overdue(ControlFindingRow f, DateOnly asOf) => f.ClosedDate is null && f.DueDate < asOf;

    /// <summary>0 failed, 1 exceptions, 2 clean, from the sample.</summary>
    public static int Result(ControlTestRow t) => t.ExceptionCount == 0 ? 2 : t.ExceptionCount * 10 >= t.SampleSize ? 0 : 1;

    public static BuiltReview Control(ReviewPage page, ControlFacts f)
    {
        var latest = f.Tests.GroupBy(t => (t.ControlCode, t.PropertyCode)).Select(g => g.OrderByDescending(t => t.TestedDate).First()).ToList();
        var stale = latest.Where(t => t.TestedDate < page.AsOf.AddDays(-PeriodDays)).ToList();
        var open = f.Findings.Where(x => x.ClosedDate is null).ToList();
        var names = f.Controls.ToDictionary(c => c.ControlCode, c => c.ControlName, StringComparer.Ordinal);
        string Name(string code) => names.GetValueOrDefault(code, code);

        page.Figure("open", "Findings open", "COUNT", open.Count);
        page.Figure("overdue", "Findings overdue", "COUNT", open.Count(x => Overdue(x, page.AsOf)));
        page.Figure("untested", "Controls not tested in the period", "COUNT", stale.Count);
        page.Figure("clean", "Latest tests with no exception", "PERCENT", GrowthReviews.Ratio(latest.Count(t => t.ExceptionCount == 0), latest.Count, 4));

        var properties = latest.Select(t => t.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("GRID", "Latest result by control and property (2 clean, 1 exceptions, 0 failed)", "No tests recorded.",
            [.. latest.GroupBy(t => t.ControlCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, Name(g.Key), "COUNT",
                properties.Select(p => (page.Name(p), g.Where(t => t.PropertyCode == p).Select(t => (decimal?)Result(t)).FirstOrDefault()))))]);
        var ages = open.Select(x => page.AsOf.DayNumber - x.RaisedDate.DayNumber).ToList();
        page.Chart("HISTOGRAM", "Open findings by age", "Nothing is open.", "Days since raised", "Findings", ReviewPage.Series("age", "Findings", "COUNT",
            ages.Count == 0 ? [] : Enumerable.Range(0, ages.Max() / AgeBinDays + 1).Select(i => ($"{i * AgeBinDays} to {i * AgeBinDays + AgeBinDays - 1}", (decimal?)ages.Count(a => a / AgeBinDays == i)))));
        string[] levels = ["Low", "Medium", "High"];
        page.Chart("HEATMAP", "Open findings by risk and likelihood", "Nothing is open.",
            [.. open.Count == 0 ? [] : Enumerable.Range(1, 3).Reverse().Select(r => ReviewPage.Series($"r{r}", $"{levels[r - 1]} risk", "COUNT",
                Enumerable.Range(1, 3).Select(l => ($"{levels[l - 1]} likelihood", (decimal?)open.Count(x => f.Controls.Any(c => c.ControlCode == x.ControlCode && c.RiskLevel == r && c.LikelihoodLevel == l))))))]);
        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i - 11)).ToList();
        (string Id, Func<ControlFindingRow, DateOnly?> Date)[] sides = [("Opened", x => x.RaisedDate), ("Closed", x => x.ClosedDate)];
        page.Chart("LINE", "Findings opened and closed", "No findings.",
            [.. f.Findings.Count == 0 ? [] : sides.Select(s => ReviewPage.Series(s.Id, s.Id, "COUNT", months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture),
                (decimal?)f.Findings.Count(x => s.Date(x) is { } d && d.Year == m.Year && d.Month == m.Month)))))]);
        page.Shape("TIMELINE", "Open findings against their due date", "Nothing is open.", "DAYS",
            open.OrderBy(x => x.DueDate).ThenBy(x => x.FindingCode, StringComparer.Ordinal).Take(12).Select(x => new ChartPoint($"{x.ControlCode} {page.Name(x.PropertyCode)}", x.DueDate.DayNumber - page.AsOf.DayNumber,
                Low: ReviewPage.Day(x.RaisedDate), High: ReviewPage.Day(x.DueDate))));

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("findings", "Open findings, soonest due first", [("Control", "TEXT"), ("Property", "TEXT"), ("Raised", "DATE"), ("Due", "DATE")],
            open.OrderBy(x => x.DueDate).ThenBy(x => x.FindingCode, StringComparer.Ordinal).Select(x => new ReviewLine(x.FindingCode,
                [Name(x.ControlCode), page.Name(x.PropertyCode), x.RaisedDate, x.DueDate], $"{Name(x.ControlCode)} at {page.Name(x.PropertyCode)}", Property(x.PropertyCode), Actions: ["agree-fix", "retest"])),
            "No finding is open.");
        page.List("untested", "Not tested in the period", [("Control", "TEXT"), ("Property", "TEXT"), ("Last tested", "DATE")],
            stale.OrderBy(t => t.TestedDate).ThenBy(t => t.ControlCode, StringComparer.Ordinal).Select(t => new ReviewLine($"{t.ControlCode}-{t.PropertyCode}",
                [Name(t.ControlCode), page.Name(t.PropertyCode), t.TestedDate], $"{Name(t.ControlCode)} at {page.Name(t.PropertyCode)}", Property(t.PropertyCode), Actions: ["run-test", "raise-finding"])),
            "Every control was tested in the period.");
        page.RecordList("fixes", "Fixes waiting for sign-off and signed", ["CONTROL_FIX"], [("By", "DATE", r => r.TargetDate)], "No fix has been agreed here.");
        page.RecordList("work", "Tests, findings and retests", ["CONTROL_TEST", "CONTROL_RAISED", "CONTROL_RETEST"], [], "Nothing recorded here.");
        return page.Build("Invented controls, tests and findings to the as-of date. A control untested for 100 days is out of period, an untuned value.");
    }
}
