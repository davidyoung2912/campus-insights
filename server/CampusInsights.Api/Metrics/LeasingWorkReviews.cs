using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 81).</summary>
public static class LeasingWorkParameters
{
    /// <summary>A lead with no reply this many hours after asking is past target.</summary>
    public const int ReplyTargetHours = 24;
    /// <summary>The width of one bar of the reply-time spread.</summary>
    public const int ReplyBinHours = 3;
    /// <summary>The offer rule, shown on the page: this much above the rent now, to the whole amount. Any other price needs a second person.</summary>
    public const decimal RenewalUplift = 0.03m;
    public const int SurvivalDays = 60;
    public const int SurvivalStep = 5;
}

/// <summary>The lead desk (E25). Leads are counted and ordered by age. Nobody is scored.</summary>
public static class LeasingWorkReviews
{
    private static readonly string[] Weekdays = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];

    /// <summary>The middle of hours given as (hours, how many). Null with nothing to take it from.</summary>
    public static decimal? MedianHours(IEnumerable<(int Hours, int Leads)> counts)
    {
        var sorted = counts.Where(c => c.Leads > 0).OrderBy(c => c.Hours).ToList();
        var total = sorted.Sum(c => c.Leads);
        if (total == 0) return null;
        int At(int position)
        {
            var seen = 0;
            foreach (var c in sorted)
            {
                seen += c.Leads;
                if (position < seen) return c.Hours;
            }
            return sorted[^1].Hours;
        }
        return (At((total - 1) / 2) + At(total / 2)) / 2m;
    }

    /// <summary>Equal bars of <see cref="LeasingWorkParameters.ReplyBinHours"/> from zero to the longest wait, empty ones included.</summary>
    public static IReadOnlyList<(string Label, int Leads)> ReplyBins(IReadOnlyList<(int Hours, int Leads)> counts)
    {
        const int width = LeasingWorkParameters.ReplyBinHours;
        if (counts.Count == 0) return [];
        return Enumerable.Range(0, counts.Max(c => c.Hours) / width + 1)
            .Select(i => ($"{i * width} to {(i + 1) * width} h", counts.Where(c => c.Hours / width == i).Sum(c => c.Leads))).ToList();
    }

    public static decimal RulePrice(decimal rent) => Math.Round(rent * (1 + LeasingWorkParameters.RenewalUplift), 0, MidpointRounding.AwayFromZero);

    /// <summary>Of offers made at least so many days before <paramref name="seenTo"/>, the share unanswered after each step. Followed only as far as every offer has had.</summary>
    public static IReadOnlyList<(int Day, decimal Share)> Undecided(IReadOnlyList<(DateOnly Offered, DateOnly? Answered)> offers, DateOnly seenTo,
        int days = LeasingWorkParameters.SurvivalDays, int step = LeasingWorkParameters.SurvivalStep)
    {
        var old = offers.Where(o => seenTo.DayNumber - o.Offered.DayNumber >= days).ToList();
        if (old.Count == 0) return [];
        return Enumerable.Range(0, days / step + 1).Select(i => i * step)
            .Select(day => (day, Math.Round(1 - (decimal)old.Count(o => o.Answered is { } a && a.DayNumber - o.Offered.DayNumber <= day) / old.Count, 4))).ToList();
    }

    public static BuiltReview Renewals(ReviewPage page, RenewalDeskFacts f)
    {
        var now = f.Leases.Where(l => l.IsCurrent).ToList();
        var before = f.Leases.Where(l => !l.IsCurrent).ToList();
        var expiring = now.Sum(l => l.Beds);
        var offered = now.Where(l => l.OfferDate is not null).Sum(l => l.Beds);
        var accepted = now.Where(l => l.ResponseCode == "ACCEPTED").Sum(l => l.Beds);
        var declined = now.Where(l => l.ResponseCode == "DECLINED").Sum(l => l.Beds);
        bool Lapsed(RenewalLeaseRow l) => l.ResponseCode is null && l.DeadlineDate < page.AsOf;
        var atRisk = declined + now.Where(Lapsed).Sum(l => l.Beds);

        page.Figure("expiring", "Expiring beds", "BEDS", expiring, "This year's fall leases");
        page.Figure("offered", "Offered", "PERCENT", Share(offered, expiring));
        page.Figure("accepted", "Accepted, of offered", "PERCENT", Share(accepted, offered));
        page.Figure("undecided", "Waiting for an answer", "BEDS", now.Where(l => l.OfferDate is not null && l.ResponseCode is null && !Lapsed(l)).Sum(l => l.Beds));
        page.Figure("at-risk", "Beds at risk", "BEDS", atRisk, "Declined, or the deadline passed with no answer");

        static DateOnly Week(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
        var events = now.Where(l => l.OfferDate is not null).Select(l => (Week: Week(l.OfferDate!.Value), Kind: "Offered", l.Beds))
            .Concat(now.Where(l => l.ResponseDate is not null).Select(l => (Week: Week(l.ResponseDate!.Value), Kind: l.ResponseCode == "ACCEPTED" ? "Accepted" : "Declined", l.Beds))).ToList();
        var weeks = events.Select(e => e.Week).Distinct().Order().ToList();
        page.Chart("STACKED_AREA", "Offers and answers by week", "No offers yet.",
            [.. weeks.Count == 0 ? [] : new[] { "Offered", "Accepted", "Declined" }.Select(kind => ReviewPage.Series(kind, kind, "BEDS",
                weeks.Select(w => (w.ToString("dd MMM", CultureInfo.InvariantCulture), (decimal?)events.Where(e => e.Week == w && e.Kind == kind).Sum(e => e.Beds)))))]);

        var survival = new[] { ("This year", now, page.AsOf), ("Last year", before, page.AsOf.AddYears(-1)) }.Select(c => new ChartSeries(c.Item1, c.Item1, "PERCENT",
            Undecided(c.Item2.Where(l => l.OfferDate is not null).Select(l => (l.OfferDate!.Value, l.ResponseDate)).ToList(), c.Item3)
                .Select(p => new ChartPoint($"Day {p.Day}", (double)p.Share)).ToList())).Where(s => s.Points.Count > 0).ToArray();
        page.Chart("SURVIVAL", "Offers still unanswered, by days since the offer", "No offer is old enough yet.", "Days since the offer", "Still unanswered", survival);

        var properties = now.Select(l => l.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        decimal? Acceptance(IEnumerable<RenewalLeaseRow> rows) => Share(rows.Where(l => l.ResponseCode == "ACCEPTED").Sum(l => l.Beds), rows.Where(l => l.OfferDate is not null).Sum(l => l.Beds));
        page.Chart("SCATTER", "Price change against acceptance, by property", "No offers yet.", "Average price change", "Accepted, of offered",
            new ChartSeries("price", "Properties", "PERCENT", properties.Select(code =>
            {
                var sent = now.Where(l => l.PropertyCode == code && l.OfferDate is not null).ToList();
                var change = GrowthReviews.Ratio(sent.Sum(l => (l.OfferedRent!.Value - l.MonthlyRent) * l.Beds), sent.Sum(l => l.MonthlyRent * l.Beds), 4);
                return change is { } x && Acceptance(sent) is { } y ? new ChartPoint((double)x, (double)y, page.Name(code)) : null;
            }).OfType<ChartPoint>().ToList(), "PERCENT"));

        var plans = now.Select(l => l.FloorPlanName).Distinct().Order(StringComparer.Ordinal).ToList();
        (string, Func<RenewalLeaseRow, bool>)[] states =
        [
            ("Accepted", l => l.ResponseCode == "ACCEPTED"), ("Waiting", l => l.OfferDate is not null && l.ResponseCode is null && !Lapsed(l)),
            ("At risk", l => l.ResponseCode == "DECLINED" || Lapsed(l)), ("No offer yet", l => l.OfferDate is null),
        ];
        page.Chart("STACKED_BAR", "Expiring beds by floor plan", "No expiring leases.",
            [.. plans.Count == 0 ? [] : states.Select(s => ReviewPage.Series(s.Item1, s.Item1, "BEDS",
                plans.Select(p => (p, (decimal?)now.Where(l => l.FloorPlanName == p && s.Item2(l)).Sum(l => l.Beds)))))]);

        // Last year is read as it stood a year ago, so the two are the same distance into the cycle.
        page.Chart("DUMBBELL", "Acceptance, this year against the same day last year", "No offers to compare.",
            ReviewPage.Series("last", "Last year", "PERCENT", properties.Select(c => (page.Name(c), Acceptance(before.Where(l => l.PropertyCode == c))))),
            ReviewPage.Series("this", "This year", "PERCENT", properties.Select(c => (page.Name(c), Acceptance(now.Where(l => l.PropertyCode == c))))));

        var approved = page.Of("RENEWAL_PRICE").Where(r => r.SubjectCode is not null && r.StatusCode == ReviewStatus.Approved).GroupBy(r => r.SubjectCode!)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Sequence).First().Amount, StringComparer.Ordinal);
        var sentHere = page.Of("RENEWAL_OFFER").Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        var released = page.Of("BED_RELEASE").Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        decimal Price(RenewalLeaseRow l) => approved.GetValueOrDefault(l.LeaseCode) ?? RulePrice(l.MonthlyRent);
        Guid? Property(RenewalLeaseRow l) => page.Property(l.PropertyCode)?.PropertyId;

        page.List("no-offer", "No offer yet", [("Lease", "TEXT"), ("Property", "TEXT"), ("Plan", "TEXT"), ("Rent now", "CURRENCY"), ("Offer price", "CURRENCY")],
            now.Where(l => l.OfferDate is null && !sentHere.Contains(l.LeaseCode)).OrderBy(l => l.LeaseCode, StringComparer.Ordinal).Select(l => new ReviewLine(l.LeaseCode,
                [l.LeaseCode, page.Name(l.PropertyCode), l.FloorPlanName, l.MonthlyRent, Price(l)], l.LeaseCode, Property(l), Actions: ["send-offer", "propose-price"], Amount: Price(l))),
            "Every expiring lease has an offer.");
        page.List("open", "Waiting for an answer, nearest deadline first", [("Lease", "TEXT"), ("Property", "TEXT"), ("Offered", "CURRENCY"), ("Asked for", "CURRENCY"), ("Deadline", "DATE")],
            now.Where(l => l.OfferDate is not null && l.ResponseCode is null && !Lapsed(l)).OrderBy(l => l.CounterRent is null).ThenBy(l => l.DeadlineDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode), l.OfferedRent, l.CounterRent, l.DeadlineDate], l.LeaseCode, Property(l),
                    Actions: ["note-response", "propose-price"], Amount: l.OfferedRent)),
            "No offer is waiting.");
        page.List("lost", "Declined or past the deadline", [("Lease", "TEXT"), ("Property", "TEXT"), ("Plan", "TEXT"), ("Offered", "CURRENCY"), ("Answer", "TEXT"), ("Deadline", "DATE")],
            now.Where(l => (l.ResponseCode == "DECLINED" || Lapsed(l)) && !released.Contains(l.LeaseCode)).OrderBy(l => l.DeadlineDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal)
                .Select(l => new ReviewLine(l.LeaseCode, [l.LeaseCode, page.Name(l.PropertyCode), l.FloorPlanName, l.OfferedRent, l.ResponseCode is null ? "No answer" : "Declined", l.DeadlineDate],
                    l.LeaseCode, Property(l), Actions: ["release-bed"], Amount: l.MonthlyRent)),
            "Nothing has been declined or has lapsed.");
        page.RecordList("sent", "Offers recorded here", ["RENEWAL_OFFER"], [("Rent", "CURRENCY", r => r.Amount), ("Deadline", "DATE", r => r.TargetDate), ("Answer", "TEXT", r => r.ChoiceCode is null ? null : ReviewCatalog.Words(r.ChoiceCode))], "None recorded.");
        page.RecordList("prices", "Price exceptions", ["RENEWAL_PRICE"], [("Rent", "CURRENCY", r => r.Amount)], "None proposed.");
        page.RecordList("released", "Beds released to new leasing", ["BED_RELEASE"], [], "None released.");
        return page.Build(string.Create(CultureInfo.InvariantCulture,
            $"This year's fall leases and their offers from the sales records. The offer rule is {LeasingWorkParameters.RenewalUplift:P0} above the rent now, applied alike; any other price is proposed and approved by a second person. What is recorded here is kept beside the records and does not change the published renewal measures. Sending is simulated."));
    }

    private static decimal? Share(int part, int whole) => GrowthReviews.Ratio(part, whole, 4);

    public static BuiltReview Leads(ReviewPage page, LeadDeskFacts f)
    {
        var inquired = f.Cohorts.Sum(c => c.Inquired);
        var replied = f.Cohorts.Sum(c => c.Replied);
        var applied = f.Cohorts.Sum(c => c.Applied);
        var signed = f.Cohorts.Sum(c => c.Signed);
        var overdueFrom = page.AsOf.AddDays(-LeasingWorkParameters.ReplyTargetHours / 24);
        var overdue = f.Waiting.Where(w => w.InquiryDate <= overdueFrom).ToList();

        page.Figure("inquiries", "Inquiries, 13 weeks", "COUNT", inquired);
        page.Figure("replied", "Replied to", "PERCENT", Share(replied, inquired));
        page.Figure("median", "Median hours to first reply", "SCORE", MedianHours(f.Replies.Select(r => (r.ReplyHours, r.Leads))));
        page.Figure("waiting", "Waiting past target", "COUNT", overdue.Count, $"No reply after {LeasingWorkParameters.ReplyTargetHours} hours");
        page.Figure("signed", "Signed so far", "PERCENT", Share(signed, inquired));

        page.Chart("FUNNEL", "From inquiry to signed lease", "No inquiries in the window.",
            ReviewPage.Series("funnel", "Leads", "COUNT", inquired == 0 ? [] : [("Inquired", inquired), ("Replied to", replied), ("Applied", applied), ("Signed", signed)]));

        var bins = ReplyBins(f.Replies.Select(r => (r.ReplyHours, r.Leads)).ToList());
        page.Chart("HISTOGRAM", "Hours to a first reply", "No replies recorded.", "Hours after the inquiry", "Leads",
            ReviewPage.Series("reply", "Leads", "COUNT", bins.Select(b => (b.Label, (decimal?)b.Leads))));

        var hours = f.Hours.Count == 0 ? [] : Enumerable.Range(f.Hours.Min(h => h.Hour), f.Hours.Max(h => h.Hour) - f.Hours.Min(h => h.Hour) + 1).ToList();
        page.Chart("PUNCHCARD", "When inquiries arrive", "No inquiries in the window.",
            [.. f.Hours.Count == 0 ? [] : Weekdays.Select((day, i) => ReviewPage.Series(day, day, "COUNT",
                hours.Select(h => ($"{h:00}:00", (decimal?)f.Hours.Where(x => x.Weekday == i && x.Hour == h).Sum(x => x.Leads)))))]);

        var properties = f.Cohorts.GroupBy(c => c.PropertyCode).Select(g => new
        {
            Code = g.Key,
            Inquired = g.Sum(c => c.Inquired),
            Attempts = g.Sum(c => c.Attempts),
            Signed = g.Sum(c => c.Signed),
            Waiting = overdue.Count(w => w.PropertyCode == g.Key),
            Median = MedianHours(f.Replies.Where(r => r.PropertyCode == g.Key).Select(r => (r.ReplyHours, r.Leads))),
        }).ToList();
        page.Chart("SCATTER", "Attempts against leads signed, by property", "No inquiries in the window.", "Attempts a lead", "Share signed",
            new ChartSeries("attempts", "Properties", "PERCENT", properties.Select(p =>
                GrowthReviews.Ratio(p.Attempts, p.Inquired, 2) is { } x && Share(p.Signed, p.Inquired) is { } y ? new ChartPoint((double)x, (double)y, page.Name(p.Code)) : null)
                .OfType<ChartPoint>().ToList()));
        page.Chart("PARETO", "Why leads were lost", "No lost reasons recorded.",
            ReviewPage.Series("lost", "Leads", "COUNT", f.Losses.OrderByDescending(l => l.Leads).Select(l => (ReviewCatalog.Words(l.ReasonCode), (decimal?)l.Leads))));

        page.List("properties", "By property", [("Property", "TEXT"), ("Inquiries", "NUMBER"), ("Waiting", "NUMBER"), ("Median hours", "NUMBER"), ("Attempts a lead", "NUMBER"), ("Signed", "PERCENT")],
            properties.OrderByDescending(p => p.Waiting).ThenByDescending(p => p.Median ?? 0).ThenBy(p => p.Code, StringComparer.Ordinal).Select(p => new ReviewLine(p.Code,
                [page.Name(p.Code), p.Inquired, p.Waiting, p.Median, GrowthReviews.Ratio(p.Attempts, p.Inquired, 1), Share(p.Signed, p.Inquired)],
                $"Leads waiting at {page.Name(p.Code)}", page.Property(p.Code)?.PropertyId, Actions: p.Waiting > 0 ? ["ask-follow-up"] : [])),
            "No inquiries in the window.");
        page.List("waiting", "Waiting for a reply, oldest first", [("Lead", "TEXT"), ("Property", "TEXT"), ("Source", "TEXT"), ("Asked", "DATE"), ("Days waiting", "NUMBER")],
            overdue.OrderBy(w => w.InquiryDate).ThenBy(w => w.ProspectCode, StringComparer.Ordinal).Select(w => new ReviewLine(w.ProspectCode,
                [w.ProspectCode, page.Name(w.PropertyCode), w.SourceName, w.InquiryDate, page.AsOf.DayNumber - w.InquiryDate.DayNumber],
                w.ProspectCode, page.Property(w.PropertyCode)?.PropertyId)),
            "Every lead has had a reply.");
        page.RecordList("follow-ups", "Follow-ups asked for", ["LEAD_FOLLOW_UP"], [("By", "DATE", r => r.TargetDate)], "None asked for.");
        page.RecordList("lost-here", "Reasons recorded at the leasing desk", ["LEAD_LOSS"], [], "Nothing is waiting.");
        return page.Build(string.Create(CultureInfo.InvariantCulture,
            $"Prospects who inquired in the 13 weeks to the as-of date, from the sales records. Recent weeks have had less time to apply and sign. Leads the leasing team records on its own screens are separate and are not added in. A lead is past target after {LeasingWorkParameters.ReplyTargetHours} hours. Leads are ordered by age; nobody is scored."));
    }
}
