using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Screening and guarantors (E1). The app records checks a person made. It never scores or declines an applicant.</summary>
public static class ScreeningReviews
{
    public const string Verified = "VERIFIED";
    public const string Flagged = "FLAGGED";
    /// <summary>A starting value, untuned: a box needs this many finished applications.</summary>
    public const int BoxMinimum = 5;

    /// <summary>The value a given share of the way through sorted values, between neighbours where it falls between them.</summary>
    public static decimal Quantile(IReadOnlyList<int> sorted, decimal share)
    {
        var at = (sorted.Count - 1) * share;
        var low = (int)Math.Floor(at);
        var high = Math.Min(low + 1, sorted.Count - 1);
        return sorted[low] + (sorted[high] - sorted[low]) * (at - low);
    }

    /// <summary>The expected band around an overall share for a group of this size: three standard errors, never outside 0 to 1.</summary>
    public static (decimal Low, decimal High) Band(decimal overall, int size)
    {
        var spread = 3m * (decimal)Math.Sqrt((double)(overall * (1 - overall)) / size);
        return (Math.Round(Math.Max(0, overall - spread), 4), Math.Round(Math.Min(1, overall + spread), 4));
    }

    private static string Outcome(ApplicationCheckRow c) => c.ResultCode switch { null => "Waiting", Verified => "Verified", Flagged => "Flagged", _ => "Needs more" };

    public static BuiltReview Screening(ReviewPage page, ScreeningFacts f)
    {
        var applications = f.Checks.GroupBy(c => c.ApplicationCode, StringComparer.Ordinal).Select(g => new
        {
            Code = g.Key,
            Property = g.First().PropertyCode,
            Asked = g.Min(c => c.RequestedDate),
            Open = g.Where(c => c.CompletedDate is null).Select(c => c.CheckTypeCode).ToList(),
            Flags = g.Where(c => c.ResultCode == Flagged).ToList(),
            Days = g.All(c => c.CompletedDate is not null) ? g.Max(c => c.CompletedDate!.Value.DayNumber) - g.Min(c => c.RequestedDate.DayNumber) : (int?)null,
        }).ToList();
        var finished = applications.Where(a => a.Days is not null).Select(a => a.Days!.Value).Order().ToList();
        var done = f.Checks.Where(c => c.CompletedDate is not null).ToList();
        var flagged = done.Count(c => c.ResultCode == Flagged);

        page.Figure("applications", "Applications, 13 weeks", "COUNT", applications.Count);
        page.Figure("open", "With a check still open", "COUNT", applications.Count(a => a.Open.Count > 0));
        page.Figure("days", "Median days to clear", "SCORE", finished.Count == 0 ? null : Quantile(finished, 0.5m));
        page.Figure("flag-rate", "Checks flagged", "PERCENT", GrowthReviews.Ratio(flagged, done.Count, 4));

        var types = f.Checks.Select(c => c.CheckTypeCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("SANKEY", "Where each kind of check ends up", "No checks in the window.",
            [.. types.Count == 0 ? [] : new[] { "Verified", "Needs more", "Flagged", "Waiting" }.Select(o => ReviewPage.Series(o, o, "COUNT",
                types.Select(t => (ReviewCatalog.Words(t), (decimal?)f.Checks.Count(c => c.CheckTypeCode == t && Outcome(c) == o)))))]);

        var boxes = applications.Where(a => a.Days is not null).GroupBy(a => a.Property).Where(g => g.Count() >= BoxMinimum).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var days = g.Select(a => a.Days!.Value).Order().ToList();
            return new ChartPoint(page.Name(g.Key), (double)Quantile(days, 0.5m), $"{page.Name(g.Key)}: {days.Count} cleared", Low: days[0], High: days[^1],
                Size: days.Count, Q1: (double)Quantile(days, 0.25m), Q3: (double)Quantile(days, 0.75m));
        }).ToList();
        page.Shape("BOXPLOT", "Days to clear every check, by property", $"Fewer than {BoxMinimum} cleared applications at every property.", "DAYS", boxes);

        static DateOnly Week(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
        var overall = done.Count == 0 ? 0 : (decimal)flagged / done.Count;
        page.Shape("CONTROL", "Share of checks flagged, by week finished", "No checks finished.", "PERCENT",
            done.GroupBy(c => Week(c.CompletedDate!.Value)).OrderBy(g => g.Key).Select(g =>
            {
                var band = Band(overall, g.Count());
                return new ChartPoint(g.Key.ToString("dd MMM", CultureInfo.InvariantCulture), (double)Math.Round((decimal)g.Count(c => c.ResultCode == Flagged) / g.Count(), 4),
                    Low: (double)band.Low, High: (double)band.High);
            }));
        page.Chart("PARETO", "What is wrong, when something is", "Nothing flagged.", ReviewPage.Series("flags", "Checks", "COUNT",
            done.Where(c => c.FlagCode is not null).GroupBy(c => c.FlagCode!).OrderByDescending(g => g.Count()).Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Count()))));

        var guarantors = f.Checks.Where(c => c.CheckTypeCode == "GUARANTOR").ToList();
        var properties = guarantors.Select(c => c.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("STACKED_BAR", "Guarantor status by property", "No guarantors asked for.",
            [.. properties.Count == 0 ? [] : new[] { "Verified", "Needs more", "Flagged", "Waiting" }.Select(o => ReviewPage.Series(o, o, "COUNT",
                properties.Select(p => (page.Name(p), (decimal?)guarantors.Count(c => c.PropertyCode == p && Outcome(c) == o)))))]);

        var raised = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("open", "Checks still open, oldest first", [("Application", "TEXT"), ("Property", "TEXT"), ("Waiting on", "TEXT"), ("Asked", "DATE"), ("Days", "NUMBER")],
            applications.Where(a => a.Open.Count > 0).OrderBy(a => a.Asked).ThenBy(a => a.Code, StringComparer.Ordinal).Select(a => new ReviewLine(a.Code,
                [a.Code, page.Name(a.Property), string.Join(", ", a.Open.Select(ReviewCatalog.Words)), a.Asked, page.AsOf.DayNumber - a.Asked.DayNumber],
                a.Code, Property(a.Property), Actions: ["request-document", "record-result", "request-guarantor-exception"])),
            "No check is open.");
        page.List("flagged", "Flagged, newest first", [("Application", "TEXT"), ("Property", "TEXT"), ("Check", "TEXT"), ("What", "TEXT"), ("Finished", "DATE")],
            applications.Where(a => a.Flags.Count > 0).OrderByDescending(a => a.Flags.Max(c => c.CompletedDate)).ThenBy(a => a.Code, StringComparer.Ordinal).Select(a => new ReviewLine(a.Code,
                [a.Code, page.Name(a.Property), string.Join(", ", a.Flags.Select(c => ReviewCatalog.Words(c.CheckTypeCode))),
                 string.Join(", ", a.Flags.Where(c => c.FlagCode is not null).Select(c => ReviewCatalog.Words(c.FlagCode!)).Distinct()), a.Flags.Max(c => c.CompletedDate)],
                a.Code, Property(a.Property), Actions: raised.Contains(a.Code) ? [] : ["escalate-check"])),
            "Nothing is flagged.");
        page.RecordList("requests", "Documents asked for", ["DOCUMENT_REQUEST"], [("Document", "TEXT", r => r.ChoiceCode is null ? null : ReviewCatalog.Words(r.ChoiceCode))], "None asked for.");
        page.RecordList("escalations", "Escalated", ["CHECK_ESCALATION"], [], "Nothing escalated.");
        page.RecordList("exceptions", "Guarantor exceptions", ["GUARANTOR_EXCEPTION"], [], "None asked for.");
        page.RecordList("results", "Results recorded here", ["CHECK_RESULT"], [("Result", "TEXT", r => r.ChoiceCode is null ? null : ReviewCatalog.Words(r.ChoiceCode))], "None recorded.");
        return page.Build("Applications made in the 13 weeks to the as-of date and the checks a person made on them, as codes. The app never scores, ranks or declines an applicant. A flag is a reason to look, not a finding of wrongdoing. The band is three standard errors around the overall share.");
    }
}
