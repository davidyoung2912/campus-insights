using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Licences, certificates, training coverage and rule changes (E15). Roles and counts only: no person's training record is held.</summary>
public static class LicenceReviews
{
    /// <summary>Starting values, untuned.</summary>
    public const int ExpiringDays = 90;
    public const decimal CoverageFloor = 0.90m;
    public const int RuleWarnDays = 90;

    public static string State(DateOnly expiry, DateOnly asOf) => expiry < asOf ? "Expired" : expiry.DayNumber - asOf.DayNumber <= ExpiringDays ? "Expiring" : "Current";

    /// <summary>Trained of those who need it; nobody needs it, no figure.</summary>
    public static decimal? Coverage(int trained, int needed) => GrowthReviews.Ratio(Math.Min(trained, needed), needed, 4);

    private static string Words(string code) => ReviewCatalog.Words(code);

    public static BuiltReview Licences(ReviewPage page, LicenceFacts f)
    {
        var expired = f.Licences.Where(l => State(l.ExpiryDate, page.AsOf) == "Expired").ToList();
        var expiring = f.Licences.Where(l => State(l.ExpiryDate, page.AsOf) == "Expiring").ToList();
        var needed = f.Training.Sum(t => t.RoleCount);
        var trained = f.Training.Sum(t => Math.Min(t.TrainedCount, t.RoleCount));
        var unassessed = f.Rules.Where(r => r.AssessedDate is null && r.EffectiveDate >= page.AsOf && r.EffectiveDate.DayNumber - page.AsOf.DayNumber <= RuleWarnDays).ToList();

        page.Figure("expired", "Expired", "COUNT", expired.Count, "Licences and certificates");
        page.Figure("expiring", $"Expiring within {ExpiringDays} days", "COUNT", expiring.Count);
        page.Figure("coverage", "Training coverage", "PERCENT", Coverage(trained, needed));
        page.Figure("short", "Courses below the floor", "COUNT", f.Training.Count(t => Coverage(t.TrainedCount, t.RoleCount) < CoverageFloor), "Property and course");
        page.Figure("rules", "Rule changes to assess", "COUNT", unassessed.Count, $"Effective within {RuleWarnDays} days");

        page.Shape("TIMELINE", "Expiry runway, next six months", "Nothing expires in the next six months.", "DAYS",
            f.Licences.Where(l => l.ExpiryDate >= page.AsOf && l.ExpiryDate <= page.AsOf.AddDays(182)).OrderBy(l => l.ExpiryDate).Take(20)
                .Select(l => new ChartPoint($"{page.Name(l.PropertyCode)}: {Words(l.TypeCode)}", l.ExpiryDate.DayNumber - page.AsOf.DayNumber, Low: ReviewPage.Day(page.AsOf), High: ReviewPage.Day(l.ExpiryDate))));

        var courses = f.Training.Select(t => t.CourseCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("HEATMAP", "Training coverage by property and course", "No training recorded.",
            [.. f.Training.GroupBy(t => t.PropertyCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "PERCENT",
                courses.Select(c => (Words(c), g.Where(t => t.CourseCode == c).Select(t => Coverage(t.TrainedCount, t.RoleCount)).FirstOrDefault()))))]);

        var types = f.Licences.Select(l => l.TypeCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("STACKED_BAR", "Certificates by state", "No licences recorded.",
            [.. f.Licences.Count == 0 ? [] : new[] { "Current", "Expiring", "Expired" }.Select(s => ReviewPage.Series(s, s, "COUNT",
                types.Select(t => (Words(t), (decimal?)f.Licences.Count(l => l.TypeCode == t && State(l.ExpiryDate, page.AsOf) == s)))))]);

        page.Chart("CALENDAR", "Rule changes by effective date", "No rule changes.", ReviewPage.Series("rules", "Rule changes", "COUNT",
            f.Rules.GroupBy(r => r.EffectiveDate).OrderBy(g => g.Key).Select(g => (g.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (decimal?)g.Count()))));

        page.Shape("WAFFLE", "Training coverage against everyone who needs it", "No training recorded.", "COUNT",
            needed == 0 ? [] : [new ChartPoint("Trained", trained), new ChartPoint("Not yet", needed - trained)]);

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        var assessed = page.Of("RULE_ASSESSMENT").Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("licences", "Expired and expiring", [("Property", "TEXT"), ("Licence", "TEXT"), ("Expires", "DATE"), ("State", "STATUS")],
            expired.Concat(expiring).OrderBy(l => l.ExpiryDate).ThenBy(l => l.LicenceCode, StringComparer.Ordinal).Select(l => new ReviewLine(l.LicenceCode,
                [page.Name(l.PropertyCode), Words(l.TypeCode), l.ExpiryDate, State(l.ExpiryDate, page.AsOf).ToUpperInvariant()], $"{Words(l.TypeCode)} at {page.Name(l.PropertyCode)}", Property(l.PropertyCode),
                Actions: handled.Contains(l.LicenceCode) ? [] : ["renew-licence"])),
            "Nothing is expired or expiring.");
        page.List("training", "Courses below the floor", [("Property", "TEXT"), ("Course", "TEXT"), ("Trained", "COUNT"), ("Need it", "COUNT"), ("Coverage", "PERCENT")],
            f.Training.Where(t => Coverage(t.TrainedCount, t.RoleCount) < CoverageFloor).OrderBy(t => Coverage(t.TrainedCount, t.RoleCount)).ThenBy(t => t.PropertyCode, StringComparer.Ordinal).Select(t =>
                new ReviewLine($"{t.PropertyCode}-{t.CourseCode}", [page.Name(t.PropertyCode), Words(t.CourseCode), t.TrainedCount, t.RoleCount, Coverage(t.TrainedCount, t.RoleCount)],
                    $"{Words(t.CourseCode)} at {page.Name(t.PropertyCode)}", Property(t.PropertyCode), Actions: handled.Contains($"{t.PropertyCode}-{t.CourseCode}") ? [] : ["assign-training"])),
            "Every course meets the floor.");
        page.List("rules", "Rule changes not yet assessed, soonest first", [("Change", "TEXT"), ("Region", "TEXT"), ("Effective", "DATE")],
            f.Rules.Where(r => r.AssessedDate is null && !assessed.Contains(r.RuleCode)).OrderBy(r => r.EffectiveDate).Select(r => new ReviewLine(r.RuleCode,
                [r.Title, r.RegionName, r.EffectiveDate], r.Title, Property(r.AnchorPropertyCode), Actions: ["assess-rule"])),
            "Every change has been assessed.");
        page.List("sites", "Sign-off by property", [("Property", "TEXT"), ("Expired", "COUNT"), ("Expiring", "COUNT"), ("Courses short", "COUNT")],
            page.Properties.OrderBy(p => p.PropertyCode, StringComparer.Ordinal).Select(p => new ReviewLine(p.PropertyCode,
                [p.PropertyName, expired.Count(l => l.PropertyCode == p.PropertyCode), expiring.Count(l => l.PropertyCode == p.PropertyCode),
                    f.Training.Count(t => t.PropertyCode == p.PropertyCode && Coverage(t.TrainedCount, t.RoleCount) < CoverageFloor)],
                $"Sign-off for {p.PropertyName}", p.PropertyId, Actions: expired.Any(l => l.PropertyCode == p.PropertyCode) ? [] : ["sign-off"])),
            "No properties.");
        page.RecordList("renewals", "Renewals and training", ["LICENCE_RENEWAL", "TRAINING_ASSIGNED"], [], "Nothing recorded.");
        page.RecordList("assessed", "Assessments and sign-offs", ["RULE_ASSESSMENT", "SITE_SIGN_OFF"], [], "Nothing recorded.");
        return page.Build("Fictional licences, training counts by role and a register of rule changes, as of the as-of date. It tracks dates and evidence; it does not give legal advice.");
    }
}
