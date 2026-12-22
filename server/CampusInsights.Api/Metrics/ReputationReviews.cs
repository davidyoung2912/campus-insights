using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Reputation (E20): ratings by channel, what reviews praise and criticise and what has had no reply. The ratings are invented and there is no review text.</summary>
public static class ReputationReviews
{
    /// <summary>Starting values, untuned: a review of this many stars or fewer is low, and a rating falling this many months running is a warning.</summary>
    public const int LowStars = 2;
    public const int PraiseStars = 4;
    public const int FallingMonths = 3;
    public static readonly string[] Themes = ["MAINTENANCE", "STAFF", "NOISE", "INTERNET", "VALUE", "CLEANLINESS"];

    public static decimal? Rating(IEnumerable<PublicReviewRow> reviews)
    {
        var list = reviews.ToList();
        return GrowthReviews.Ratio(list.Sum(r => r.Stars), list.Count, 2);
    }

    /// <summary>Whether the last whole months each rated below the one before.</summary>
    public static bool Falling(IReadOnlyList<PublicReviewRow> reviews, DateOnly asOf)
    {
        var start = new DateOnly(asOf.Year, asOf.Month, 1);
        var ratings = Enumerable.Range(0, FallingMonths + 1).Select(i => start.AddMonths(i - FallingMonths - 1))
            .Select(m => Rating(reviews.Where(r => r.PostedDate >= m && r.PostedDate < m.AddMonths(1)))).ToList();
        return ratings.All(r => r is not null) && ratings.Zip(ratings.Skip(1)).All(p => p.Second < p.First);
    }

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static string Month(DateOnly m) => m.ToString("MMM yy", CultureInfo.InvariantCulture);

    public static BuiltReview Reputation(ReviewPage page, ReputationFacts f)
    {
        var year = f.Reviews.Where(r => r.PostedDate > page.AsOf.AddYears(-1)).ToList();
        var unanswered = year.Where(r => r.RespondedDate is null && r.Stars <= LowStars).ToList();
        var properties = year.Select(r => r.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        var falling = properties.Where(p => Falling(f.Reviews.Where(r => r.PropertyCode == p).ToList(), page.AsOf)).ToList();

        page.Figure("rating", "Average rating, twelve months", "NUMBER", Rating(year));
        page.Figure("count", "Reviews", "COUNT", year.Count);
        page.Figure("unanswered", "Low reviews unanswered", "COUNT", unanswered.Count);
        page.Figure("replied", "Reviews replied to", "PERCENT", GrowthReviews.Ratio(year.Count(r => r.RespondedDate is not null), year.Count, 4));
        page.Figure("falling", $"Ratings falling {FallingMonths} months running", "COUNT", falling.Count);

        page.Chart("DIVERGING", "Themes praised and criticised, twelve months", "No reviews in the year.",
            [.. year.Count == 0 ? [] : new[] { ("Praised", true), ("Criticised", false) }.Select(side => ReviewPage.Series(side.Item1, side.Item1, "COUNT",
                Themes.Select(t => (Words(t), (decimal?)year.Count(r => r.ThemeCode == t && (side.Item2 ? r.Stars >= PraiseStars : r.Stars < PraiseStars))))))]);
        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i - 11)).ToList();
        var ranks = months.ToDictionary(m => m, m => properties.Select(p => (p, Score: Rating(year.Where(r => r.PropertyCode == p && r.PostedDate.Year == m.Year && r.PostedDate.Month == m.Month))))
            .Where(x => x.Score is not null).OrderByDescending(x => x.Score).ThenBy(x => x.p, StringComparer.Ordinal).Select((x, i) => (x.p, Rank: i + 1)).ToDictionary(x => x.p, x => x.Rank, StringComparer.Ordinal));
        page.Chart("BUMP", "Rank by monthly rating", "No reviews in the year.",
            [.. properties.Select(p => ReviewPage.Series(p, page.Name(p), "COUNT", months.Select(m => (Month(m), ranks[m].TryGetValue(p, out var rank) ? (decimal?)rank : null))))]);
        page.Chart("SCATTER", "Rating beside conversion, by property (association only)", "No campaigns to compare.", "Average rating", "Leases per lead",
            new ChartSeries("properties", "Properties", "PERCENT", f.Conversion.Select(c =>
                Rating(year.Where(r => r.PropertyCode == c.PropertyCode)) is { } x && GrowthReviews.Ratio(c.Leases, c.Leads, 4) is { } y
                    ? new ChartPoint((double)x, (double)y, page.Name(c.PropertyCode)) : null).OfType<ChartPoint>().ToList(), "COUNT"));
        var quarters = f.Reviews.Select(r => new DateOnly(r.PostedDate.Year, (r.PostedDate.Month - 1) / 3 * 3 + 1, 1)).Distinct().Order().ToList();
        page.Chart("HEATMAP", "Rating by theme, two years by quarter", "No reviews recorded.",
            [.. f.Reviews.Count == 0 ? [] : Themes.Select(t => ReviewPage.Series(t, Words(t), "COUNT",
                quarters.Select(q => (Month(q), Rating(f.Reviews.Where(r => r.ThemeCode == t && r.PostedDate >= q && r.PostedDate < q.AddMonths(3)))))))]);
        page.Chart("HBAR", "Days to reply, by property", "No replies recorded.", ReviewPage.Series("days", "Days", "DAYS",
            properties.Select(p => (page.Name(p), GrowthReviews.Ratio(year.Where(r => r.PropertyCode == p && r.RespondedDate is not null).Sum(r => r.RespondedDate!.Value.DayNumber - r.PostedDate.DayNumber),
                year.Count(r => r.PropertyCode == p && r.RespondedDate is not null), 1))).Where(x => x.Item2 is not null).OrderByDescending(x => x.Item2)));

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("unanswered", "Low reviews with no reply, oldest first", [("Property", "TEXT"), ("Channel", "TEXT"), ("Posted", "DATE"), ("Stars", "COUNT"), ("Theme", "TEXT")],
            unanswered.OrderBy(r => r.PostedDate).ThenBy(r => r.ReviewCode, StringComparer.Ordinal).Select(r => new ReviewLine(r.ReviewCode,
                [page.Name(r.PropertyCode), Words(r.ChannelCode), r.PostedDate, r.Stars, Words(r.ThemeCode)], $"{r.Stars} star review of {page.Name(r.PropertyCode)}", Property(r.PropertyCode),
                Actions: handled.Contains(r.ReviewCode) ? [] : ["assign-response"])),
            "Every low review has a reply.");
        page.List("falling", "Ratings falling", [("Property", "TEXT"), ("Rating", "NUMBER")],
            falling.Select(p => new ReviewLine(p, [page.Name(p), Rating(year.Where(r => r.PropertyCode == p))], $"Recovery plan for {page.Name(p)}", Property(p), Actions: ["open-recovery", "resolve-theme"])),
            "No property's rating is falling.");
        page.RecordList("replies", "Responses", ["REVIEW_RESPONSE"], [("By", "DATE", r => r.TargetDate)], "No response has been assigned.");
        page.RecordList("plans", "Recovery plans and resolved themes", ["REPUTATION_PLAN", "THEME_RESOLVED"], [], "None recorded.");
        return page.Build("Invented public ratings posted by the as-of date. Rating beside conversion is an association only. Nothing is posted to any site.");
    }
}
