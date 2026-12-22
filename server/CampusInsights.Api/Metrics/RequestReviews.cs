using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Resident requests (E18): when they arrive, how long a first reply takes and what is still open. Text of a message is never held.</summary>
public static class RequestReviews
{
    /// <summary>Starting values, untuned: a first reply is due within this many hours, in bins of this width; a topic spikes at this multiple of its usual month.</summary>
    public const int ReplyTargetHours = 8;
    public const int ReplyBinHours = 4;
    public const int ReplyBins = 8;
    public const decimal SpikeFactor = 2m;
    private static readonly string[] Weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    /// <summary>Hours to the first reply, or to the end of the as-of date while none has been sent.</summary>
    public static double Waited(ServiceRequestRow r, DateOnly asOf) => ((r.FirstReplyAtUtc ?? asOf.AddDays(1).ToDateTime(TimeOnly.MinValue)) - r.OpenedAtUtc).TotalHours;
    public static bool Overdue(ServiceRequestRow r, DateOnly asOf) => r.FirstReplyAtUtc is null && Waited(r, asOf) > ReplyTargetHours;

    private static string Words(string code) => ReviewCatalog.Words(code);

    public static BuiltReview Request(ReviewPage page, RequestFacts f)
    {
        var open = f.Requests.Where(r => r.ClosedAtUtc is null).ToList();
        var replied = f.Requests.Where(r => r.FirstReplyAtUtc is not null).ToList();
        var overdue = f.Requests.Where(r => Overdue(r, page.AsOf)).ToList();

        page.Figure("open", "Open requests", "COUNT", open.Count);
        page.Figure("overdue", $"No reply after {ReplyTargetHours} hours", "COUNT", overdue.Count);
        page.Figure("within", "First replies inside target", "PERCENT", GrowthReviews.Ratio(replied.Count(r => Waited(r, page.AsOf) <= ReplyTargetHours), replied.Count, 4));
        page.Figure("year", "Requests in twelve months", "COUNT", f.Requests.Count);

        var hours = f.Requests.Select(r => r.OpenedAtUtc.Hour).Distinct().Order().ToList();
        page.Chart("PUNCHCARD", "When requests arrive", "No requests in the year.",
            [.. f.Requests.Count == 0 ? [] : Weekdays.Select((day, i) => ReviewPage.Series(day, day, "COUNT",
                hours.Select(h => ($"{h:00}:00", (decimal?)f.Requests.Count(r => ((int)r.OpenedAtUtc.DayOfWeek + 6) % 7 == i && r.OpenedAtUtc.Hour == h)))))]);
        page.Chart("HISTOGRAM", "Hours to the first reply", "No replies recorded.", "Hours", "Requests", ReviewPage.Series("hours", "Requests", "COUNT",
            replied.Count == 0 ? [] : Enumerable.Range(0, ReplyBins).Select(i => (i == ReplyBins - 1 ? $"{i * ReplyBinHours} or more" : $"{i * ReplyBinHours} to {(i + 1) * ReplyBinHours}",
                (decimal?)replied.Count(r => Math.Min((int)(Waited(r, page.AsOf) / ReplyBinHours), ReplyBins - 1) == i)))));
        var topics = f.Requests.GroupBy(r => r.TopicCode).OrderByDescending(g => g.Count(r => r.ClosedAtUtc is null)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        page.Chart("HBAR", "Open requests by topic", "Nothing is open.", ReviewPage.Series("open", "Open", "COUNT",
            topics.Select(t => (Words(t), (decimal?)open.Count(r => r.TopicCode == t))).Where(x => x.Item2 > 0)));
        var outcomes = f.Requests.Select(r => r.OutcomeCode ?? "OPEN").Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("SANKEY", "Where each topic ends up", "No requests in the year.",
            [.. outcomes.Select(o => ReviewPage.Series(o, Words(o), "COUNT", topics.Select(t => (Words(t), (decimal?)f.Requests.Count(r => r.TopicCode == t && (r.OutcomeCode ?? "OPEN") == o)))))]);
        page.Shape("CONTROL", "Replies inside target, week by week", "No replies recorded.", "PERCENT",
            replied.GroupBy(r => DateOnly.FromDateTime(r.OpenedAtUtc).AddDays(-(((int)r.OpenedAtUtc.DayOfWeek + 6) % 7))).OrderBy(g => g.Key).TakeLast(16)
                .Select(g => new ChartPoint(g.Key.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture),
                    (double)GrowthReviews.Ratio(g.Count(r => Waited(r, page.AsOf) <= ReplyTargetHours), g.Count(), 4)!.Value, Low: 0.8, High: 1.0)));

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("waiting", "Waiting for a first reply, oldest first", [("Request", "TEXT"), ("Property", "TEXT"), ("Topic", "TEXT"), ("Channel", "TEXT"), ("Hours", "COUNT")],
            f.Requests.Where(r => r.FirstReplyAtUtc is null).OrderBy(r => r.OpenedAtUtc).ThenBy(r => r.RequestCode, StringComparer.Ordinal).Select(r => new ReviewLine(r.RequestCode,
                [r.RequestCode, page.Name(r.PropertyCode), Words(r.TopicCode), Words(r.ChannelCode), (int)Waited(r, page.AsOf)], $"{Words(r.TopicCode)} request {r.RequestCode}", Property(r.PropertyCode),
                Actions: handled.Contains(r.RequestCode) ? ["escalate-request", "link-work-order"] : ["claim-request", "escalate-request", "link-work-order"])),
            "Every request has had a reply.");

        var month = f.Requests.Where(r => DateOnly.FromDateTime(r.OpenedAtUtc) > page.AsOf.AddDays(-30)).ToList();
        page.List("spikes", "Topics running above their usual month", [("Property", "TEXT"), ("Topic", "TEXT"), ("Last 30 days", "COUNT"), ("Usual month", "NUMBER")],
            month.GroupBy(r => (r.PropertyCode, r.TopicCode))
                .Select(g => (g.Key, Now: g.Count(), Usual: (f.Requests.Count(r => r.PropertyCode == g.Key.PropertyCode && r.TopicCode == g.Key.TopicCode) - g.Count()) / 11m))
                .Where(x => x.Now >= 5 && x.Now > x.Usual * SpikeFactor).OrderByDescending(x => x.Now - x.Usual).Select(x => new ReviewLine($"{x.Key.PropertyCode}-{x.Key.TopicCode}",
                    [page.Name(x.Key.PropertyCode), Words(x.Key.TopicCode), x.Now, Math.Round(x.Usual, 1)], $"{Words(x.Key.TopicCode)} at {page.Name(x.Key.PropertyCode)}", Property(x.Key.PropertyCode))),
            "No topic is running well above its usual level.");
        page.RecordList("work", "Claims, escalations and links", ["REQUEST_CLAIM", "REQUEST_ESCALATION", "REQUEST_WORK_ORDER"], [], "Nothing is in hand.");
        page.RecordList("cover", "After-hours cover", ["AFTER_HOURS_COVER"], [("From", "DATE", r => r.TargetDate)], "No cover has been set.");
        page.Command("set-cover");
        return page.Build($"A year of requests opened by the as-of date. A first reply is due within {ReplyTargetHours} hours, an untuned value. Claims made here do not message the resident.");
    }
}
