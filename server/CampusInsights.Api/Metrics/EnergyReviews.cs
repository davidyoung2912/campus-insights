using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Energy performance and sustainability (E14). Local limits are fictional and every penalty figure is an estimate.</summary>
public static class EnergyReviews
{
    /// <summary>Starting values, untuned: a charge for each unit of intensity over the limit, per square foot a year, and how far ahead a coming limit counts.</summary>
    public const decimal PenaltyPerUnit = 0.25m;
    public const int WarnYears = 2;

    /// <summary>Energy a square foot; no floor area, no figure.</summary>
    public static decimal? Intensity(decimal energyKbtu, decimal areaSqFt) => GrowthReviews.Ratio(energyKbtu, areaSqFt, 1);

    public static decimal Penalty(decimal? intensity, decimal? limit, decimal areaSqFt) =>
        intensity is { } i && limit is { } l && i > l ? Math.Round((i - l) * areaSqFt * PenaltyPerUnit, 0, MidpointRounding.AwayFromZero) : 0;

    public static BuiltReview Energy(ReviewPage page, EnergyFacts f)
    {
        var latestYear = f.Years.Count == 0 ? 0 : f.Years.Max(y => y.CalendarYear);
        var latest = f.Years.Where(y => y.CalendarYear == latestYear).ToList();
        var limited = latest.Where(y => y.LimitIntensity is not null).ToList();
        bool Over(EnergyYearRow y) => Intensity(y.EnergyKbtu, y.FloorAreaSqFt) is { } i && y.LimitIntensity is { } l && i > l && y.LimitFromYear <= page.AsOf.Year + WarnYears;
        var over = limited.Where(Over).ToList();
        var due = f.Years.Where(y => y.FilingDueDate is { } d && y.FiledDate is null && d >= page.AsOf.AddDays(-30)).ToList();

        page.Figure("intensity", "Energy a square foot", "COUNT", Intensity(latest.Sum(y => y.EnergyKbtu), latest.Sum(y => y.FloorAreaSqFt)), latestYear == 0 ? null : $"{latestYear}, kBtu");
        page.Figure("over", $"Over a limit within {WarnYears} years", "COUNT", over.Count, "Properties");
        page.Figure("penalty", "Estimated penalty a year", "CURRENCY", over.Sum(y => Penalty(Intensity(y.EnergyKbtu, y.FloorAreaSqFt), y.LimitIntensity, y.FloorAreaSqFt)));
        page.Figure("filings", "Filings not yet made", "COUNT", due.Count);
        page.Figure("diverted", "Waste diverted", "PERCENT", GrowthReviews.Ratio(f.Waste.Where(w => w.CalendarYear == latestYear && w.StreamCode != "LANDFILL").Sum(w => w.Tonnes),
            f.Waste.Where(w => w.CalendarYear == latestYear).Sum(w => w.Tonnes), 4));

        var years = f.Years.Select(y => y.CalendarYear).Distinct().Order().ToList();
        page.Chart("LINE", "Intensity against limit, properties with a limit", "No property has a limit.",
            [.. limited.Count == 0 ? [] : new[]
            {
                ReviewPage.Series("actual", "Actual", "COUNT", years.Select(y => ($"{y}", Intensity(f.Years.Where(r => r.CalendarYear == y && r.LimitIntensity is not null).Sum(r => r.EnergyKbtu),
                    f.Years.Where(r => r.CalendarYear == y && r.LimitIntensity is not null).Sum(r => r.FloorAreaSqFt))))),
                ReviewPage.Series("limit", "Limit", "COUNT", years.Select(y => ($"{y}", GrowthReviews.Ratio(limited.Sum(r => r.LimitIntensity!.Value * r.FloorAreaSqFt), limited.Sum(r => r.FloorAreaSqFt), 1)))),
            }]);

        page.Chart("DUMBBELL", "Properties against their limit", "No property has a limit.",
            [.. limited.Count == 0 ? [] : new[]
            {
                ReviewPage.Series("actual", "Actual", "COUNT", limited.OrderByDescending(y => Intensity(y.EnergyKbtu, y.FloorAreaSqFt)).Select(y => (page.Name(y.PropertyCode), Intensity(y.EnergyKbtu, y.FloorAreaSqFt)))),
                ReviewPage.Series("limit", "Limit", "COUNT", limited.OrderByDescending(y => Intensity(y.EnergyKbtu, y.FloorAreaSqFt)).Select(y => (page.Name(y.PropertyCode), y.LimitIntensity))),
            }]);

        var months = f.Readings.Select(r => r.MonthStartDate).Distinct().Order().TakeLast(24).ToList();
        page.Chart("HORIZON", "Electricity by property, month by month", "No meter readings.",
            [.. f.Readings.GroupBy(r => r.PropertyCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "COUNT",
                months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture), g.Where(r => r.MonthStartDate == m).Select(r => (decimal?)r.Consumption).FirstOrDefault()))))]);

        page.Shape("DONUT", "Waste by stream, latest year", "No waste recorded.", "COUNT",
            f.Waste.Where(w => w.CalendarYear == latestYear).GroupBy(w => w.StreamCode).OrderByDescending(g => g.Sum(w => w.Tonnes)).Select(g => new ChartPoint(ReviewCatalog.Words(g.Key), (double)g.Sum(w => w.Tonnes))));

        page.Chart("BUBBLE", "Reduction projects by saving and cost", "No projects proposed.", "Cost", "Saving of energy",
            new ChartSeries("saving", "Saving of energy", "PERCENT", f.Projects.Select(p => new ChartPoint((double)p.Cost, (double)p.SavingShare, Label: $"{page.Name(p.PropertyCode)}: {p.Title}",
                Size: page.Property(p.PropertyCode)?.Beds)).ToList(), XUnit: "CURRENCY"));

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("limits", "Properties with a limit, furthest over first", [("Property", "TEXT"), ("Intensity", "COUNT"), ("Limit", "COUNT"), ("Applies from", "TEXT"), ("Estimated penalty", "CURRENCY")],
            limited.OrderByDescending(y => Intensity(y.EnergyKbtu, y.FloorAreaSqFt) - y.LimitIntensity).Select(y =>
            {
                var intensity = Intensity(y.EnergyKbtu, y.FloorAreaSqFt);
                var penalty = Penalty(intensity, y.LimitIntensity, y.FloorAreaSqFt);
                return new ReviewLine(y.PropertyCode, [page.Name(y.PropertyCode), intensity, y.LimitIntensity, $"{y.LimitFromYear}", penalty], $"Energy limit at {page.Name(y.PropertyCode)}",
                    Property(y.PropertyCode), Actions: Over(y) && !handled.Contains(y.PropertyCode) ? ["plan-reduction"] : [], Amount: penalty);
            }),
            "No property has a limit.");
        page.List("filings", "Benchmark filings not yet made", [("Property", "TEXT"), ("For", "TEXT"), ("Due", "DATE")],
            due.Where(y => !handled.Contains($"{y.PropertyCode}-{y.CalendarYear}")).OrderBy(y => y.FilingDueDate).Select(y => new ReviewLine($"{y.PropertyCode}-{y.CalendarYear}",
                [page.Name(y.PropertyCode), $"{y.CalendarYear}", y.FilingDueDate], $"{page.Name(y.PropertyCode)} benchmark {y.CalendarYear}", Property(y.PropertyCode), Actions: ["file-benchmark"])),
            "Every filing that is due has been made.");
        page.List("projects", "Proposed reduction projects", [("Property", "TEXT"), ("Project", "TEXT"), ("Saving", "PERCENT"), ("Cost", "CURRENCY")],
            f.Projects.OrderByDescending(p => p.SavingShare).Select(p => new ReviewLine(p.ProjectCode, [page.Name(p.PropertyCode), p.Title, p.SavingShare, p.Cost], $"{page.Name(p.PropertyCode)}: {p.Title}",
                Property(p.PropertyCode), Actions: handled.Contains(p.ProjectCode) ? ["record-savings"] : ["send-to-capital"], Amount: p.Cost)),
            "No projects proposed.");
        page.RecordList("plans", "Reduction plans and capital", ["REDUCTION_PLAN", "CAPITAL_ASK"], [], "Nothing is planned.");
        page.RecordList("recorded", "Filings and savings recorded", ["BENCHMARK_FILED", "VERIFIED_SAVING"], [], "Nothing recorded.");
        return page.Build("Whole-year energy against floor area, meter readings and waste to the as-of date. Limits are fictional and a penalty is an estimate from an untuned rate, not a bill.");
    }
}
