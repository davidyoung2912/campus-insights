using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Furniture, pests, water and mould (E16): the state of what is in each unit, what keeps coming back and whether it was cleared in time.</summary>
public static class ConditionReviews
{
    /// <summary>Starting values, untuned: furniture lasts this many years, and a unit with this many reports of one kind in a year is a repeat.</summary>
    public const int FurnitureLifeYears = 7;
    public const int RepeatReports = 2;
    public const int ClearDays = 14;

    public static readonly string[] Issues = ["PEST", "LEAK", "MOULD"];

    public static int DaysOpen(UnitIssueRow i, DateOnly asOf) => (i.ClearedDate ?? asOf).DayNumber - i.ReportedDate.DayNumber;
    public static bool Late(UnitIssueRow i, DateOnly asOf) => i.ClearedDate is null && DaysOpen(i, asOf) > ClearDays;

    /// <summary>The year a unit's furniture is due for replacement; never before the as-of year, since what is overdue falls due now.</summary>
    public static int DueYear(DateOnly installed, DateOnly asOf) => Math.Max(installed.Year + FurnitureLifeYears, asOf.Year);

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static int State(string condition) => condition == "POOR" ? 0 : condition == "FAIR" ? 1 : 2;

    public static BuiltReview Condition(ReviewPage page, UnitConditionFacts f)
    {
        var poor = f.Units.Where(u => u.ConditionCode == "POOR").ToList();
        var year = f.Issues.Where(i => i.ReportedDate > page.AsOf.AddMonths(-12)).ToList();
        var repeats = year.GroupBy(i => (i.PropertyCode, i.UnitCode, i.IssueCode)).Where(g => g.Count() >= RepeatReports).ToList();
        var late = f.Issues.Where(i => Late(i, page.AsOf)).ToList();

        page.Figure("poor", "Units with poor furniture", "COUNT", poor.Count);
        page.Figure("spend", "To replace what is due this year", "CURRENCY", f.Units.Where(u => DueYear(u.InstalledDate, page.AsOf) == page.AsOf.Year).Sum(u => u.ReplacementCost));
        page.Figure("open", "Reports not cleared", "COUNT", f.Issues.Count(i => i.ClearedDate is null));
        page.Figure("late", $"Open more than {ClearDays} days", "COUNT", late.Count);
        page.Figure("repeat", "Units reported again", "COUNT", repeats.Count, "Same kind, last twelve months");

        var worst = poor.GroupBy(u => u.PropertyCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
        var building = poor.Where(u => u.PropertyCode == worst).GroupBy(u => u.BuildingName).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
        var shown = f.Units.Where(u => u.PropertyCode == worst && u.BuildingName == building).ToList();
        page.Chart("STACK", worst is null ? "Furniture condition by floor" : $"Furniture condition: {page.Name(worst)}, {building}", "No unit is in poor condition.",
            [.. shown.GroupBy(u => u.FloorNumber).OrderByDescending(g => g.Key).Select(g => new ChartSeries($"f{g.Key}", $"Floor {g.Key}", "COUNT",
                g.OrderBy(u => u.UnitCode, StringComparer.Ordinal).Select(u => new ChartPoint(u.UnitCode, State(u.ConditionCode), Label: Words(u.ConditionCode))).ToList()))]);

        var due = f.Units.GroupBy(u => DueYear(u.InstalledDate, page.AsOf)).Where(g => g.Key <= page.AsOf.Year + 4).OrderBy(g => g.Key).ToList();
        page.Chart("STACKED_BAR", "Replacement spend by year due", "No furniture recorded.",
            [.. due.Count == 0 ? [] : new[] { "POOR", "FAIR", "GOOD" }.Select(c => ReviewPage.Series(c, Words(c), "CURRENCY",
                due.Select(g => ($"{g.Key}", (decimal?)g.Where(u => u.ConditionCode == c).Sum(u => u.ReplacementCost)))))]);

        page.Shape("BOXPLOT", "Days from report to cleared", "Too few cleared reports.", "DAYS", Issues.Select(kind =>
        {
            var days = f.Issues.Where(i => i.IssueCode == kind && i.ClearedDate is not null).Select(i => DaysOpen(i, page.AsOf)).Order().ToList();
            return days.Count < ScreeningReviews.BoxMinimum ? null : new ChartPoint(Words(kind), (double)ScreeningReviews.Quantile(days, 0.5m), $"{Words(kind)}: {days.Count} cleared",
                Low: days[0], High: days[^1], Size: days.Count, Q1: (double)ScreeningReviews.Quantile(days, 0.25m), Q3: (double)ScreeningReviews.Quantile(days, 0.75m));
        }).OfType<ChartPoint>());

        var hotspot = repeats.GroupBy(g => g.Key.PropertyCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
        var reported = year.Where(i => i.PropertyCode == hotspot).GroupBy(i => i.UnitCode).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        page.Chart("ROOMBOARD", hotspot is null ? "Units reported again" : $"Units reported: {page.Name(hotspot)}", "No unit has been reported twice.",
            [.. f.Units.Where(u => u.PropertyCode == hotspot && reported.ContainsKey(u.UnitCode)).GroupBy(u => u.FloorNumber).OrderByDescending(g => g.Key).Select(g => new ChartSeries($"f{g.Key}", $"Floor {g.Key}", "COUNT",
                g.OrderBy(u => u.UnitCode, StringComparer.Ordinal).Select(u => new ChartPoint(u.UnitCode, reported[u.UnitCode] >= RepeatReports ? 0 : 2, Label: $"{reported[u.UnitCode]}", Group: u.BuildingName)).ToList()))]);

        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i - 11)).ToList();
        page.Chart("MULTIPLES", "Reports by month and kind", "No reports in the last year.",
            [.. year.Count == 0 ? [] : Issues.Select(kind => ReviewPage.Series(kind, Words(kind), "COUNT",
                months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture), (decimal?)year.Count(i => i.IssueCode == kind && i.ReportedDate.Year == m.Year && i.ReportedDate.Month == m.Month)))))]);

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("open", "Reports not cleared, oldest first", [("Unit", "TEXT"), ("Property", "TEXT"), ("Kind", "TEXT"), ("Reported", "DATE"), ("Days", "COUNT")],
            f.Issues.Where(i => i.ClearedDate is null).OrderBy(i => i.ReportedDate).ThenBy(i => i.ReportCode, StringComparer.Ordinal).Select(i => new ReviewLine(i.ReportCode,
                [i.UnitCode, page.Name(i.PropertyCode), Words(i.IssueCode), i.ReportedDate, DaysOpen(i, page.AsOf)], $"{Words(i.IssueCode)} in {i.UnitCode}", Property(i.PropertyCode),
                Actions: handled.Contains(i.ReportCode) ? [] : ["schedule-treatment", "hold-unit", "confirm-clearance"])),
            "Everything reported has been cleared.");
        page.List("replace", "Poor furniture, oldest first", [("Unit", "TEXT"), ("Property", "TEXT"), ("Installed", "DATE"), ("To replace", "CURRENCY")],
            poor.Where(u => !handled.Contains(u.UnitCode)).OrderBy(u => u.InstalledDate).ThenBy(u => u.UnitCode, StringComparer.Ordinal).Select(u => new ReviewLine(u.UnitCode,
                [u.UnitCode, page.Name(u.PropertyCode), u.InstalledDate, u.ReplacementCost], $"Furniture for {u.UnitCode}", Property(u.PropertyCode), Actions: ["order-replacement"], Amount: u.ReplacementCost)),
            "No unit is in poor condition.");
        page.RecordList("work", "Orders, treatments and holds", ["FURNITURE_ORDER", "TREATMENT", "UNIT_HOLD"], [], "Nothing is in hand.");
        page.RecordList("cleared", "Clearances recorded", ["CLEARANCE"], [], "None recorded.");
        return page.Build("Furniture by unit and pest, leak and mould reports to the as-of date. A replacement year assumes a seven-year life, an untuned value. What is recorded here does not change the work order measures.");
    }
}
