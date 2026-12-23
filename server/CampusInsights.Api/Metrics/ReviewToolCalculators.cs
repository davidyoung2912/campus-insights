using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the TE2 review tools, all untuned (docs/tool-fixtures.md).</summary>
public static class ReviewToolParameters
{
    public const int CoverFromHour = 9;
    public const int CoverToHour = 17;
    public const decimal RenewalTargetPercent = 60m;
    public const int ListLimit = 12;
}

/// <summary>A live or finished record with the review it belongs to.</summary>
public sealed record ReviewItem(string ReviewTitle, ReviewRecordRow Record);

/// <summary>Arithmetic of the leasing, resident and market review tools, over records the scoped readers returned. Nothing is written or sent.</summary>
public static partial class ToolCalculators
{
    private static ToolResultData ReviewResult(string code, IReadOnlyDictionary<string, decimal> inputs, ToolFactData[] facts, string basis, string? summary, ToolTableData? table = null,
        string? draft = null, ToolInputValueData[]? used = null, IReadOnlyList<ToolChooserData>? choosers = null) =>
        new(code, inputs.Count > 0, Usd, used ?? [], facts, null, table, [], basis, summary, draft, choosers);

    /// <summary>The row the person chose or selected, else the first. A selected row from another list on the page is not in this one, so the first stands.</summary>
    private static (T? Item, ToolChooserData Chooser) Chosen<T>(IReadOnlyList<T> items, IReadOnlyDictionary<string, string> choices, string label, Func<T, string> value, Func<T, string> text) where T : class
    {
        var item = (choices.TryGetValue("reviewRow", out var wanted) ? items.FirstOrDefault(i => value(i) == wanted) : null) ?? (items.Count > 0 ? items[0] : null);
        return (item, new ToolChooserData("reviewRow", label, item is null ? null : value(item), items.Select(i => new ToolOptionData(value(i), text(i))).ToList()));
    }

    private static ToolTableData? Rows(string caption, string[] columns, IEnumerable<ToolTableRowData> rows)
    {
        var list = rows.ToList();
        return list.Count == 0 ? null : new ToolTableData(caption, columns, list);
    }

    private static decimal? Fraction(decimal part, decimal whole) => whole == 0m ? null : Math.Round(part / whole, 4, MidpointRounding.AwayFromZero);

    public static ToolResultData WhereFirst(IReadOnlyList<ReviewItem> items, DateOnly asOf)
    {
        static bool Waiting(ReviewItem i) => i.Record.StatusCode is ReviewStatus.Pending or ReviewStatus.Reviewed;
        bool Late(ReviewItem i) => ReviewStatus.IsLive(i.Record.StatusCode) && i.Record.TargetDate < asOf;
        var by = items.GroupBy(i => i.ReviewTitle).Select(g => (Title: g.Key, Waiting: g.Count(Waiting), Late: g.Count(Late)))
            .Where(r => r.Waiting + r.Late > 0).OrderByDescending(r => r.Late).ThenByDescending(r => r.Waiting).ThenBy(r => r.Title, StringComparer.Ordinal).ToList();
        return ReviewResult("where-first", new Dictionary<string, decimal>(),
            [Fact("waiting", "Waiting for approval", "COUNT", items.Count(Waiting)), Fact("late", "Past their date", "COUNT", items.Count(Late)), Fact("reviews", "Reviews with either", "COUNT", by.Count)],
            "Records on the reviews you may read. Findings nobody has raised yet are not counted.",
            by.Count == 0 ? "Nothing is waiting or past its date." : $"Start with {by[0].Title}: {N0(by[0].Late)} past date, {N0(by[0].Waiting)} waiting.",
            Rows("By review", ["Past date", "Waiting"], by.Take(ReviewToolParameters.ListLimit).Select(r => new ToolTableRowData(r.Title, r.Title, "COUNT", [r.Late, r.Waiting]))));
    }

    public static ToolResultData ReviewQueue(IReadOnlyList<ReviewItem> items, DateOnly asOf)
    {
        var queued = items.Select(i => (Item: i, Queues: ReviewWorkflow.Queues(i.Record.StatusCode, i.Record.IsMine, i.Record.TargetDate, asOf)))
            .Where(x => x.Queues.Contains(ReviewWorkflow.Mine) || x.Queues.Contains(ReviewWorkflow.Approval))
            .OrderBy(x => x.Item.Record.TargetDate ?? DateOnly.MaxValue).ThenBy(x => x.Item.Record.RequestedDate).ThenBy(x => x.Item.Record.Sequence).ToList();
        var lines = queued.Take(ReviewToolParameters.ListLimit).Select(x =>
        {
            var r = x.Item.Record;
            var due = r.TargetDate is { } d ? $", due {Day(d)}" : "";
            return $"- {r.Title} ({x.Item.ReviewTitle}, {r.PropertyName ?? r.ProjectName}{due}){(r.IsMine ? ", yours" : ", waiting for approval")}";
        }).ToList();
        if (queued.Count > lines.Count) lines.Add($"and {N0(queued.Count - lines.Count)} more.");
        return ReviewResult("review-queue", new Dictionary<string, decimal>(),
            [Fact("mine", "Yours", "COUNT", queued.Count(x => x.Item.Record.IsMine)), Fact("others", "Others waiting for approval", "COUNT", queued.Count(x => !x.Item.Record.IsMine))],
            "Open records on the reviews you may read, soonest date first. Whether you may approve one is checked on its review.",
            queued.Count == 0 ? "Nothing is yours or waiting for approval." : null, draft: queued.Count == 0 ? null : string.Join("\n", lines));
    }

    public static ToolResultData ReplyCover(IReadOnlyList<LeadHourRow> hours, IReadOnlyDictionary<string, decimal> inputs)
    {
        var from = (int)(Typed(inputs, "fromHour") ?? ReviewToolParameters.CoverFromHour);
        var to = (int)(Typed(inputs, "toHour") ?? ReviewToolParameters.CoverToHour);
        var total = hours.Sum(h => h.Leads);
        var outside = hours.Where(h => h.Hour < from || h.Hour >= to).Sum(h => h.Leads);
        var busiest = hours.GroupBy(h => h.Hour).Select(g => (Hour: g.Key, Leads: g.Sum(h => h.Leads))).OrderByDescending(x => x.Leads).ThenBy(x => x.Hour).FirstOrDefault();
        var share = Fraction(outside, total);
        return ReviewResult("reply-cover", inputs,
            [Fact("leads", "Inquiries with a time", "COUNT", total), Fact("outside", "Outside cover", "COUNT", outside), Fact("share", "Share outside cover", "PERCENT", share)],
            "Inquiries by the hour they were asked, every day of the week, from the sales records. It does not say who was on duty.",
            share is { } s ? $"{N1(s * 100m)}% of inquiries arrive outside {from}:00 to {to}:00; the busiest hour starts {busiest.Hour}:00." : null,
            Rows("Inquiries by time of day", ["Inquiries"], Enumerable.Range(0, 8).Select(b => new ToolTableRowData($"h{b * 3}", $"{b * 3}:00 to {b * 3 + 3}:00", "COUNT", [hours.Where(h => h.Hour / 3 == b).Sum(h => h.Leads)]))
                .Where(r => r.Values[0] > 0m)),
            used: [Used("fromHour", from, inputs), Used("toHour", to, inputs)]);
    }

    public static ToolResultData LostReasons(IReadOnlyList<LeadLossRow> losses)
    {
        var total = losses.Sum(l => l.Leads);
        var ordered = losses.OrderByDescending(l => l.Leads).ThenBy(l => l.ReasonCode, StringComparer.Ordinal).ToList();
        var top = ordered.Count == 0 ? null : ReviewCatalog.Words(ordered[0].ReasonCode).ToLowerInvariant();
        return ReviewResult("lost-reasons", new Dictionary<string, decimal>(),
            [Fact("lost", "Leads lost", "COUNT", total), Fact("top", "Share of the most common reason", "PERCENT", ordered.Count == 0 ? null : Fraction(ordered[0].Leads, total))],
            "Reasons recorded on lost leads by the as-of date. A recorded reason is what was written down, not a proven cause.",
            top is null ? "No lead has a recorded loss." : $"The most common recorded reason is {top}.",
            Rows("Recorded reasons", ["Leads"], ordered.Select(l => new ToolTableRowData(l.ReasonCode, ReviewCatalog.Words(l.ReasonCode), "COUNT", [l.Leads]))),
            top is null ? null : $"Thank you for looking at living with us. Our notes say the reason you did not go ahead was {top}. Is that right, and is there anything that would change it?");
    }

    public static ToolResultData SignedPerHundred(IReadOnlyList<LeadCohortRow> cohorts, Func<string, string> name)
    {
        var inquired = cohorts.Sum(c => c.Inquired);
        var signed = cohorts.Sum(c => c.Signed);
        decimal? Per(int s, int i) => i == 0 ? null : Math.Round(s * 100m / i, 1, MidpointRounding.AwayFromZero);
        var overall = Per(signed, inquired);
        return ReviewResult("signed-per-100", new Dictionary<string, decimal>(),
            [Fact("inquired", "Inquiries", "COUNT", inquired), Fact("signed", "Signed", "COUNT", signed), Fact("per", "Signed per 100", "NUMBER", overall)],
            "Prospects who inquired in the 13 weeks to the as-of date. Recent weeks have had less time to sign. The scope figure is all signed over all inquiries.",
            overall is { } o ? $"{N1(o)} in every 100 inquiries have signed across the scope." : null,
            Rows("By property", ["Signed per 100"], cohorts.GroupBy(c => c.PropertyCode).Select(g => (Code: g.Key, Value: Per(g.Sum(c => c.Signed), g.Sum(c => c.Inquired))))
                .OrderBy(x => x.Value).ThenBy(x => x.Code, StringComparer.Ordinal).Select(x => new ToolTableRowData(x.Code, name(x.Code), "NUMBER", [x.Value]))));
    }

    public static ToolResultData OfferBreakeven(IReadOnlyList<RenewalLeaseRow> leases, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var open = leases.Where(l => l.IsCurrent && l.ResponseCode is null).OrderBy(l => l.LeaseCode, StringComparer.Ordinal).ToList();
        var (lease, chooser) = Chosen(open, choices, "Lease", l => l.LeaseCode, l => $"{l.LeaseCode}, {name(l.PropertyCode)}");
        var uplift = Typed(inputs, "upliftPercent") ?? LeasingWorkParameters.RenewalUplift * 100m;
        decimal? rent = lease?.MonthlyRent, price = lease is null ? null : Math.Round(lease.MonthlyRent * (1m + uplift / 100m), 0, MidpointRounding.AwayFromZero);
        decimal? yearly = lease is null ? null : (price - rent) * lease.Beds * 12m;
        decimal? months = price is > 0m && price > rent ? Math.Round((price.Value - rent!.Value) * 12m / price.Value, 2, MidpointRounding.AwayFromZero) : null;
        return ReviewResult("offer-breakeven", inputs,
            [Fact("rent", "Rent a month now", "CURRENCY", rent), Fact("price", "Offer a month", "CURRENCY", price), Fact("yearly", "More a year, if accepted", "CURRENCY", yearly),
             Fact("months", "Empty months that cancel it", "NUMBER", months)],
            "Twelve months of the uplift, against the offer's rent lost while a bed stands empty. It says nothing about whether the offer would be accepted. A price other than the offer rule is proposed on the review and approved by a second person.",
            lease is null ? "No lease is waiting for an offer or an answer." : months is { } m ? $"If the bed stood empty for more than {N1(m)} months, the higher price would not have paid." : "There is no uplift, so there is nothing to break even on.",
            used: [Used("upliftPercent", uplift, inputs)], choosers: [chooser]);
    }

    public static ToolResultData OfferLadder(IReadOnlyList<RenewalLeaseRow> leases, DateOnly asOf)
    {
        var waiting = leases.Where(l => l.IsCurrent && l.OfferDate is not null && l.ResponseCode is null && l.DeadlineDate is not null).ToList();
        int Left(RenewalLeaseRow l) => l.DeadlineDate!.Value.DayNumber - asOf.DayNumber;
        (string Key, string Label, Func<int, bool> In)[] steps = [("passed", "Deadline passed", d => d < 0), ("week", "Due within 7 days", d => d is >= 0 and <= 7),
            ("fortnight", "Due in 8 to 14 days", d => d is >= 8 and <= 14), ("later", "Due later", d => d > 14)];
        var soon = waiting.Count(l => Left(l) is >= 0 and <= 7);
        return ReviewResult("offer-ladder", new Dictionary<string, decimal>(),
            [Fact("offers", "Offers unanswered", "COUNT", waiting.Count), Fact("soon", "Due within 7 days", "COUNT", soon)],
            "This year's fall offers with a deadline and no answer, from the sales records.",
            waiting.Count == 0 ? "No offer is waiting for an answer." : $"{N0(soon)} of {N0(waiting.Count)} unanswered offers are due within a week.",
            waiting.Count == 0 ? null : Rows("By deadline", ["Offers", "Beds"], steps.Select(s =>
            {
                var these = waiting.Where(l => s.In(Left(l))).ToList();
                return new ToolTableRowData(s.Key, s.Label, "COUNT", [these.Count, these.Sum(l => l.Beds)]);
            })));
    }

    public static ToolResultData AcceptanceNeeded(IReadOnlyList<RenewalLeaseRow> leases, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var target = Typed(inputs, "targetPercent") ?? ReviewToolParameters.RenewalTargetPercent;
        var now = leases.Where(l => l.IsCurrent).ToList();
        bool Lapsed(RenewalLeaseRow l) => l.ResponseCode is null && l.DeadlineDate < asOf;
        var expiring = now.Sum(l => l.Beds);
        var accepted = now.Where(l => l.ResponseCode == "ACCEPTED").Sum(l => l.Beds);
        var atRisk = now.Where(l => l.ResponseCode == "DECLINED" || Lapsed(l)).Sum(l => l.Beds);
        var pool = now.Where(l => l.ResponseCode is null && !Lapsed(l)).Sum(l => l.Beds);
        var needed = Math.Max(0m, Math.Ceiling(expiring * target / 100m) - accepted);
        var rate = expiring == 0 ? null : Fraction(needed, pool);
        return ReviewResult("acceptance-needed", inputs,
            [Fact("accepted", "Beds accepted", "BEDS", accepted), Fact("at-risk", "Beds declined or lapsed", "BEDS", atRisk), Fact("open", "Beds still open", "BEDS", pool),
             Fact("needed", "Beds still needed", "BEDS", needed), Fact("rate", "Share of open beds needed", "PERCENT", rate, ZeroDenominator)],
            "This year's fall leases. Open beds are those with an offer not yet due or no offer yet. The target is yours to set; nothing predicts acceptance.",
            expiring == 0 ? "No lease is expiring." : needed == 0m ? "The target is already met." : needed > pool ? "The open beds are not enough to reach the target." : $"{N0(needed)} of the {N0(pool)} open beds must accept.",
            used: [Used("targetPercent", target, inputs)]);
    }

    public static ToolResultData StayQuote(IReadOnlyList<ShortStayRow> stays, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var open = stays.Where(s => s.EnquiryDate <= asOf && s.ArrivalDate >= asOf && !(s.ConfirmedDate <= asOf)).OrderBy(s => s.ArrivalDate).ThenBy(s => s.BookingCode, StringComparer.Ordinal).ToList();
        var (stay, chooser) = Chosen(open, choices, "Enquiry", s => s.BookingCode, s => $"{s.BookingCode}, {name(s.PropertyCode)}");
        int? nights = stay is null ? null : ResidenceReviews.Nights(stay);
        decimal? value = stay is null ? null : ResidenceReviews.Value(stay);
        return ReviewResult("stay-quote", new Dictionary<string, decimal>(),
            [Fact("beds", "Beds", "BEDS", stay?.Beds), Fact("nights", "Nights", "COUNT", nights), Fact("rate", "Rate a bed a night", "CURRENCY", stay?.NightlyRate), Fact("value", "Value", "CURRENCY", value)],
            "The enquiry's own beds, dates and rate. Taxes and extras are not in it. Copy the text; nothing is sent.",
            stay is null ? "No enquiry is open." : ResidenceReviews.Conflicts(stay) ? "This stay runs into the August turn." : null,
            draft: stay is null ? null : $"Quote {stay.BookingCode}: {N0(stay.Beds)} beds at {name(stay.PropertyCode)} from {Day(stay.ArrivalDate)} to {Day(stay.DepartureDate)}, {N0(nights!.Value)} nights at {Money(stay.NightlyRate, Usd)} a bed a night, {Money(value!.Value, Usd)} in all. The beds are not held until we confirm.",
            choosers: [chooser]);
    }

    public static ToolResultData StayOverlap(IReadOnlyList<ShortStayRow> stays, DateOnly asOf, Func<string, string> name)
    {
        var summer = asOf.Month >= 9 ? asOf.Year + 1 : asOf.Year;
        int Days(ShortStayRow s) => s.DepartureDate.DayNumber - new DateOnly(s.ArrivalDate.Year, ResidenceParameters.TurnStartsMonth, 1).DayNumber;
        var over = stays.Where(s => s.ArrivalDate.Year == summer && s.HeldDate <= asOf && ResidenceReviews.Conflicts(s)).OrderByDescending(s => s.DepartureDate).ThenBy(s => s.BookingCode, StringComparer.Ordinal).ToList();
        return ReviewResult("stay-overlap", new Dictionary<string, decimal>(),
            [Fact("stays", "Held stays in the turn", "COUNT", over.Count), Fact("beds", "Beds", "BEDS", over.Sum(s => s.Beds)), Fact("nights", "Bed nights after 1 August", "COUNT", over.Sum(s => s.Beds * Days(s)))],
            "Held and confirmed stays for the coming summer that leave on or after 1 August, when the turn is taken to start.",
            over.Count == 0 ? "No held stay runs into the turn." : $"{N0(over.Sum(s => s.Beds))} beds are held into the turn.",
            Rows("Latest to leave", ["Beds", "Nights after 1 August"], over.Take(ReviewToolParameters.ListLimit).Select(s => new ToolTableRowData(s.BookingCode, $"{s.BookingCode}, {name(s.PropertyCode)}", "COUNT", [s.Beds, Days(s)]))));
    }

    public static ToolResultData SlowestCheck(IReadOnlyList<ApplicationCheckRow> checks, DateOnly asOf)
    {
        var types = checks.GroupBy(c => c.CheckTypeCode).Select(g =>
        {
            var done = g.Where(c => c.CompletedDate is not null).ToList();
            var open = g.Where(c => c.CompletedDate is null).ToList();
            decimal? average = done.Count == 0 ? null : Math.Round((decimal)done.Sum(c => c.CompletedDate!.Value.DayNumber - c.RequestedDate.DayNumber) / done.Count, 1, MidpointRounding.AwayFromZero);
            decimal? oldest = open.Count == 0 ? null : asOf.DayNumber - open.Min(c => c.RequestedDate).DayNumber;
            return (Code: g.Key, Average: average, Open: open.Count, Oldest: oldest);
        }).OrderByDescending(t => t.Average ?? -1m).ThenBy(t => t.Code, StringComparer.Ordinal).ToList();
        var slowest = types.FirstOrDefault(t => t.Average is not null);
        return ReviewResult("slowest-check", new Dictionary<string, decimal>(),
            [Fact("open", "Checks open", "COUNT", types.Sum(t => t.Open)), Fact("slowest", "Average days, slowest kind", "DAYS", slowest.Average)],
            "Checks on applications made in the last thirteen weeks. It times the kind of check and scores no applicant.",
            slowest.Code is null ? "No check is finished yet." : $"{ReviewCatalog.Words(slowest.Code)} takes longest.",
            Rows("By kind of check", ["Average days", "Open", "Oldest open, days"], types.Select(t => new ToolTableRowData(t.Code, ReviewCatalog.Words(t.Code), "NUMBER", [t.Average, t.Open, t.Oldest]))));
    }

    public static ToolResultData DocumentRequest(IReadOnlyList<ApplicationCheckRow> checks, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        static bool Missing(ApplicationCheckRow c) => c.CompletedDate is null || c.ResultCode is not (ScreeningReviews.Verified or ScreeningReviews.Flagged);
        var waiting = checks.Where(Missing).GroupBy(c => c.ApplicationCode).Select(g => g.OrderBy(c => c.RequestedDate).ToList())
            .OrderBy(g => g[0].RequestedDate).ThenBy(g => g[0].ApplicationCode, StringComparer.Ordinal).ToList();
        var (application, chooser) = Chosen(waiting, choices, "Application", g => g[0].ApplicationCode, g => $"{g[0].ApplicationCode}, {name(g[0].PropertyCode)}");
        var kinds = application?.Select(c => ReviewCatalog.Words(c.CheckTypeCode).ToLowerInvariant()).Distinct().ToList();
        return ReviewResult("document-request", new Dictionary<string, decimal>(),
            [Fact("checks", "Checks still needing something", "COUNT", application?.Count ?? 0), Fact("applications", "Applications waiting", "COUNT", waiting.Count)],
            "The application's checks that are open or need more. It names no document the check does not call for and makes no decision. Copy and edit; nothing is sent.",
            application is null ? "No application is waiting on anything." : null,
            draft: application is null ? null : $"About application {application[0].ApplicationCode}: to finish it we still need what supports these checks: {string.Join(", ", kinds!)}. Please send it through the usual secure route, not by email. Tell us if you cannot, and we will say what else will do.",
            choosers: [chooser]);
    }
}
