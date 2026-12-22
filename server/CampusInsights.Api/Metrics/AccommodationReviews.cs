using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Accommodation requests (E22): the process only. It shows where a request is and what is due, and never suggests how one should be decided.</summary>
public static class AccommodationReviews
{
    /// <summary>Starting values, untuned: days allowed to acknowledge, to decide and to carry out an approved adjustment.</summary>
    public const int AcknowledgeDays = 3;
    public const int DecideDays = 14;
    public const int ScheduleDays = 21;
    public static readonly string[] Stages = ["RECEIVED", "ACKNOWLEDGED", "DECIDED", "DONE"];

    private static bool Approved(AccommodationRow a) => a.OutcomeCode is "APPROVED" or "ALTERNATIVE";

    /// <summary>The stage waiting to be finished, or null when nothing is left to do.</summary>
    public static string? Waiting(AccommodationRow a) =>
        a.DecidedDate is null ? (a.AcknowledgedDate is null ? "RECEIVED" : "ACKNOWLEDGED") : Approved(a) && a.DoneDate is null ? "DECIDED" : null;

    /// <summary>When the waiting step is due. An approved adjustment is due by move-in where that is sooner.</summary>
    public static DateOnly? Due(AccommodationRow a) => Waiting(a) switch
    {
        "RECEIVED" => a.ReceivedDate.AddDays(AcknowledgeDays),
        "ACKNOWLEDGED" => a.ReceivedDate.AddDays(DecideDays),
        "DECIDED" => a.MoveInDate is { } move && move < a.DecidedDate!.Value.AddDays(ScheduleDays) ? move : a.DecidedDate!.Value.AddDays(ScheduleDays),
        _ => null,
    };

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static string Step(string stage) => stage switch { "RECEIVED" => "To acknowledge", "ACKNOWLEDGED" => "To decide", _ => "To carry out" };

    public static BuiltReview Accommodation(ReviewPage page, AccommodationFacts f)
    {
        var open = f.Requests.Where(a => Waiting(a) is not null).ToList();
        var late = open.Where(a => Due(a) < page.AsOf).ToList();

        page.Figure("open", "Open requests", "COUNT", open.Count);
        page.Figure("late", "Past due", "COUNT", late.Count);
        page.Figure("unacknowledged", "Acknowledgement overdue", "COUNT", late.Count(a => Waiting(a) == "RECEIVED"));
        page.Figure("undone", "Approved, not yet done", "COUNT", open.Count(a => Waiting(a) == "DECIDED"));
        page.Figure("year", "Received in twelve months", "COUNT", f.Requests.Count(a => a.ReceivedDate > page.AsOf.AddYears(-1)));

        page.Shape("BOXPLOT", "Days in each stage", "Too few finished steps.", "DAYS", new[]
        {
            ("To acknowledge", f.Requests.Where(a => a.AcknowledgedDate is not null).Select(a => a.AcknowledgedDate!.Value.DayNumber - a.ReceivedDate.DayNumber)),
            ("To decide", f.Requests.Where(a => a.DecidedDate is not null && a.AcknowledgedDate is not null).Select(a => a.DecidedDate!.Value.DayNumber - a.AcknowledgedDate!.Value.DayNumber)),
            ("To carry out", f.Requests.Where(a => a.DoneDate is not null && a.DecidedDate is not null).Select(a => a.DoneDate!.Value.DayNumber - a.DecidedDate!.Value.DayNumber)),
        }.Select(s =>
        {
            var days = s.Item2.Order().ToList();
            return days.Count < ScreeningReviews.BoxMinimum ? null : new ChartPoint(s.Item1, (double)ScreeningReviews.Quantile(days, 0.5m), $"{s.Item1}: {days.Count}",
                Low: days[0], High: days[^1], Size: days.Count, Q1: (double)ScreeningReviews.Quantile(days, 0.25m), Q3: (double)ScreeningReviews.Quantile(days, 0.75m));
        }).OfType<ChartPoint>());
        page.Shape("FUNNEL", "Requests that reached each stage", "No requests recorded.", "COUNT",
            f.Requests.Count == 0 ? [] : [new ChartPoint("Received", f.Requests.Count), new ChartPoint("Acknowledged", f.Requests.Count(a => a.AcknowledgedDate is not null)),
                new ChartPoint("Decided", f.Requests.Count(a => a.DecidedDate is not null)), new ChartPoint("Carried out", f.Requests.Count(a => a.DoneDate is not null))]);
        page.Shape("TIMELINE", "Open requests against their due date, soonest first", "Nothing is open.", "DAYS",
            open.OrderBy(Due).ThenBy(a => a.RequestCode, StringComparer.Ordinal).Take(12).Select(a => new ChartPoint(a.RequestCode, Due(a)!.Value.DayNumber - page.AsOf.DayNumber,
                Low: ReviewPage.Day(a.ReceivedDate), High: ReviewPage.Day(Due(a)!.Value))));
        page.Chart("DONUT", "Recorded outcomes", "Nothing has been decided.", ReviewPage.Series("outcomes", "Requests", "COUNT",
            f.Requests.Where(a => a.OutcomeCode is not null).GroupBy(a => a.OutcomeCode!).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => (Words(g.Key), (decimal?)g.Count()))));
        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i - 11)).ToList();
        page.Chart("BAR", "Requests received by month", "No requests recorded.", ReviewPage.Series("received", "Received", "COUNT",
            f.Requests.Count == 0 ? [] : months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture), (decimal?)f.Requests.Count(a => a.ReceivedDate.Year == m.Year && a.ReceivedDate.Month == m.Month)))));

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("open", "Open requests, soonest due first", [("Request", "TEXT"), ("Property", "TEXT"), ("Type", "TEXT"), ("Next step", "TEXT"), ("Due", "DATE")],
            open.OrderBy(Due).ThenBy(a => a.RequestCode, StringComparer.Ordinal).Select(a => new ReviewLine(a.RequestCode,
                [a.RequestCode, page.Name(a.PropertyCode), Words(a.TypeCode), Step(Waiting(a)!), Due(a)], $"Accommodation request {a.RequestCode}", Property(a.PropertyCode),
                Actions: Waiting(a) switch { "RECEIVED" => ["acknowledge-request"], "ACKNOWLEDGED" => ["ask-information", "record-decision"], _ => ["schedule-adjustment"] })),
            "No request is open.");
        page.RecordList("asked", "Asked for by residents", ["ACCOMMODATION_ASK"], [], "Nothing is waiting.");
        page.RecordList("decisions", "Decisions waiting and recorded", ["ACCOMMODATION_DECISION"], [], "No decision has been recorded here.");
        page.RecordList("work", "Acknowledgements, questions and schedules", ["ACCOMMODATION_ACK", "ACCOMMODATION_INFO", "ADJUSTMENT_DATE"], [("By", "DATE", r => r.TargetDate)], "Nothing recorded here.");
        return page.Build("Request types, stages and dates to the as-of date. No diagnosis, document or reason is held. The limits are untuned starting values, not legal deadlines.");
    }
}
