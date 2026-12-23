using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The review tools for lease changes, the market, campaigns and public reviews.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData EmptyWeek(IReadOnlyList<SignedLeaseRow> leases, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var fallen = Fallen(leases);
        var (lease, chooser) = Chosen(fallen, choices, "Lease", l => l.LeaseCode, l => $"{l.LeaseCode}, {name(l.PropertyCode)}");
        decimal? Weekly(SignedLeaseRow l) => Math.Round(l.MonthlyRent * l.Beds * 12m / 52m, 2, MidpointRounding.AwayFromZero);
        var all = fallen.Sum(l => Weekly(l) ?? 0m);
        return ReviewResult("empty-week", new Dictionary<string, decimal>(),
            [Fact("week", "Rent a week on this lease", "CURRENCY", lease is null ? null : Weekly(lease)), Fact("all", "Rent a week on all not re-let", "CURRENCY", all), Fact("leases", "Leases not re-let", "COUNT", fallen.Count)],
            "A year's rent over 52 weeks, for cancellations, no-shows and early ends with nothing recovered yet. It does not say a bed could have been let.",
            fallen.Count == 0 ? "Everything that fell through has been re-let." : $"Each week unlet costs {Money(all, Usd)} across {N0(fallen.Count)} leases.", choosers: [chooser]);
    }

    private static List<SignedLeaseRow> Fallen(IReadOnlyList<SignedLeaseRow> leases) =>
        leases.Where(l => LeaseChangeReviews.Gone(l) && l.RecoveredAmount is null).OrderByDescending(l => l.ChangeDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal).ToList();

    public static ToolResultData NoShowWindow(IReadOnlyList<SignedLeaseRow> leases, DateOnly asOf)
    {
        var open = leases.Where(l => l.IsNext && !LeaseChangeReviews.Gone(l) && l.ConfirmedDate is null).ToList();
        int Left(SignedLeaseRow l) => l.StartDate.DayNumber - asOf.DayNumber;
        (string Key, string Label, Func<int, bool> In)[] steps = [("passed", "Move-in date passed", d => d < 0), ("fortnight", "Within 14 days", d => d is >= 0 and <= 14),
            ("month", "In 15 to 30 days", d => d is >= 15 and <= 30), ("window", "In 31 to 60 days", d => d is >= 31 and <= LeaseChangeReviews.ArrivalWindowDays)];
        var near = open.Where(l => Left(l) <= LeaseChangeReviews.ArrivalWindowDays).ToList();
        return ReviewResult("no-show-window", new Dictionary<string, decimal>(),
            [Fact("unconfirmed", "Beds not confirmed", "BEDS", near.Sum(l => l.Beds)), Fact("soon", "Of them within 14 days", "BEDS", near.Where(l => Left(l) is >= 0 and <= 14).Sum(l => l.Beds))],
            $"Next fall's signed leases with no arrival confirmation, within {LeaseChangeReviews.ArrivalWindowDays} days of move-in. Not confirmed does not mean not coming.",
            near.Count == 0 ? "Nobody due soon is unconfirmed." : null,
            near.Count == 0 ? null : Rows("By days to move-in", ["Leases", "Beds"], steps.Select(s =>
            {
                var these = near.Where(l => s.In(Left(l))).ToList();
                return new ToolTableRowData(s.Key, s.Label, "COUNT", [these.Count, these.Sum(l => l.Beds)]);
            })));
    }

    public static ToolResultData WaiverCost(IReadOnlyList<SignedLeaseRow> leases, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var (lease, chooser) = Chosen(Fallen(leases), choices, "Lease", l => l.LeaseCode, l => $"{l.LeaseCode}, {name(l.PropertyCode)}");
        var months = Typed(inputs, "months") ?? 1m;
        decimal? monthly = lease is null ? null : lease.MonthlyRent * lease.Beds, cost = monthly * months;
        return ReviewResult("waiver-cost", inputs,
            [Fact("monthly", "Rent a month", "CURRENCY", monthly), Fact("cost", "Rent given up", "CURRENCY", cost)],
            "The lease's rent over the months waived. What the lease allows, and any amount already billed, are not checked here. A waiver is asked for on the review and approved by a second person.",
            lease is null ? "Nothing fallen through is waiting to be re-let." : $"Waiving {N1(months)} months gives up {Money(cost!.Value, Usd)}.",
            used: [Used("months", months, inputs)], choosers: [chooser]);
    }

    public static ToolResultData RentGap(IReadOnlyList<RentGrowthRow> rents, Func<string, string> name)
    {
        var rows = rents.Select(r => (r.PropertyCode, r.NextRate, r.MarketNow, Gap: r.NextRate is { } n && r.MarketNow is > 0m ? Math.Round(n / r.MarketNow.Value - 1m, 4) : (decimal?)null))
            .OrderByDescending(r => r.Gap ?? decimal.MinValue).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).ToList();
        var priced = rows.Where(r => r.Gap is not null).ToList();
        return ReviewResult("rent-gap", new Dictionary<string, decimal>(),
            [Fact("above", "Properties above the market", "COUNT", priced.Count(r => r.Gap > 0m)), Fact("below", "Properties below", "COUNT", priced.Count(r => r.Gap < 0m))],
            "The average listed rent for next year against the average of the latest market survey. Surveys are of nearby buildings and may not match room for room.",
            priced.Count == 0 ? "No property has both a next-year rent and a survey." : null,
            Rows("By property", ["Listed", "Surveyed"], rows.Select(r => new ToolTableRowData(r.PropertyCode, r.Gap is { } g ? $"{name(r.PropertyCode)}, {(g >= 0m ? "+" : "")}{N1(g * 100m)}%" : name(r.PropertyCode), "CURRENCY", [r.NextRate, r.MarketNow]))));
    }

    public static ToolResultData SupplyDeliveries(IReadOnlyList<SupplyRow> supply, DateOnly asOf)
    {
        var coming = supply.Where(s => s.StageCode != "DELIVERED" && s.DeliveryYear >= asOf.Year).ToList();
        var near = coming.Where(s => s.DistanceKm <= GrowthParameters.NearSupplyKm).Sum(s => s.Beds);
        return ReviewResult("supply-deliveries", new Dictionary<string, decimal>(),
            [Fact("beds", "Beds coming", "BEDS", coming.Sum(s => s.Beds)), Fact("near", "Of them near campus", "BEDS", near)],
            $"Projects not yet delivered, from dated market sources. Near is within {N1(GrowthParameters.NearSupplyKm)} km. Announced dates and sizes can change.",
            coming.Count == 0 ? "No new supply is listed." : null,
            Rows("By delivery year", ["Near", "Farther"], coming.GroupBy(s => s.DeliveryYear).OrderBy(g => g.Key).Select(g => new ToolTableRowData(g.Key.ToString(CultureInfo.InvariantCulture), g.Key.ToString(CultureInfo.InvariantCulture), "BEDS",
                [g.Where(s => s.DistanceKm <= GrowthParameters.NearSupplyKm).Sum(s => s.Beds), g.Where(s => s.DistanceKm > GrowthParameters.NearSupplyKm).Sum(s => s.Beds)]))));
    }

    public static ToolResultData SupplyShare(IReadOnlyList<SupplyRow> supply, IReadOnlyList<EnrolmentRow> enrolment, DateOnly asOf)
    {
        var coming = supply.Where(s => s.StageCode != "DELIVERED" && s.DeliveryYear >= asOf.Year).ToList();
        var campuses = enrolment.GroupBy(e => e.CampusName).Select(g => g.OrderByDescending(e => e.FallYear).First()).Select(e =>
        {
            var beds = coming.Where(s => s.CampusName == e.CampusName).Sum(s => s.Beds);
            return (e.CampusName, e.Enrolment, Beds: beds, Share: Fraction(beds, e.Enrolment));
        }).OrderByDescending(c => c.Share ?? -1m).ThenBy(c => c.CampusName, StringComparer.Ordinal).ToList();
        var top = campuses.Count == 0 ? default : campuses[0];
        return ReviewResult("supply-share", new Dictionary<string, decimal>(),
            [Fact("highest", "Highest share", "PERCENT", top.Share)],
            "Beds in projects not yet delivered, against each campus's latest fall enrolment. It does not say how students will choose.",
            top.Share is { } s ? $"{top.CampusName} has the most coming: {N1(s * 100m)}% of its enrolment." : null,
            Rows("By campus", ["Beds coming", "Enrolment"], campuses.Select(c => new ToolTableRowData(c.CampusName, c.Share is { } x ? $"{c.CampusName}, {N1(x * 100m)}%" : c.CampusName, "COUNT", [c.Beds, c.Enrolment]))));
    }

    public static ToolResultData CampaignCost(IReadOnlyList<CampaignRow> campaigns)
    {
        static decimal? Per(decimal spend, int count) => count == 0 ? null : Math.Round(spend / count, 2, MidpointRounding.AwayFromZero);
        var spend = campaigns.Sum(c => c.Spend);
        return ReviewResult("campaign-cost", new Dictionary<string, decimal>(),
            [Fact("spend", "Spend", "CURRENCY", spend), Fact("tour", "Per tour", "CURRENCY", Per(spend, campaigns.Sum(c => c.Tours)), ZeroDenominator),
             Fact("lease", "Per lease", "CURRENCY", Per(spend, campaigns.Sum(c => c.Leases)), ZeroDenominator)],
            "Each channel's spend over its own tours and leases. A lead seen by two channels is credited as the records have it.",
            campaigns.Count == 0 ? "There is no campaign." : null,
            Rows("By channel", ["Per tour", "Per lease"], campaigns.GroupBy(c => c.ChannelCode)
                .Select(g => (Code: g.Key, Tour: Per(g.Sum(c => c.Spend), g.Sum(c => c.Tours)), Lease: Per(g.Sum(c => c.Spend), g.Sum(c => c.Leases))))
                .OrderBy(x => x.Lease ?? decimal.MaxValue).ThenBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new ToolTableRowData(x.Code, ReviewCatalog.Words(x.Code), "CURRENCY", [x.Tour, x.Lease]))));
    }

    public static ToolResultData EventLeads(IReadOnlyList<CampaignEventRow> events)
    {
        static decimal? Per(int leads, int people) => people == 0 ? null : Math.Round((decimal)leads / people, 2, MidpointRounding.AwayFromZero);
        return ReviewResult("event-leads", new Dictionary<string, decimal>(),
            [Fact("events", "Events", "COUNT", events.Count), Fact("per", "Leads per attendee", "NUMBER", Per(events.Sum(e => e.Leads), events.Sum(e => e.Attendees)), ZeroDenominator)],
            "Leads recorded against each event, over the people who came. An attendee may have been a lead already.",
            events.Count == 0 ? "No event is recorded." : null,
            Rows("By kind of event", ["Per attendee", "Attendees"], events.GroupBy(e => e.EventTypeCode)
                .Select(g => (Code: g.Key, Per: Per(g.Sum(e => e.Leads), g.Sum(e => e.Attendees)), People: g.Sum(e => e.Attendees)))
                .OrderByDescending(x => x.Per ?? -1m).ThenBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new ToolTableRowData(x.Code, ReviewCatalog.Words(x.Code), "NUMBER", [x.Per, x.People]))));
    }

    public static ToolResultData MoveOutRent(IReadOnlyList<MoveOutRow> moveOuts, IReadOnlyList<RentGrowthRow> rents, IReadOnlyDictionary<string, decimal> inputs)
    {
        var listed = rents.Where(r => r.CurrentRate is not null).Select(r => r.CurrentRate!.Value).ToList();
        decimal? rent = Typed(inputs, "rent") ?? (listed.Count == 0 ? null : Math.Round(listed.Average(), 0, MidpointRounding.AwayFromZero));
        var months = Typed(inputs, "months") ?? 12m;
        var total = moveOuts.Sum(m => m.MoveOuts);
        return ReviewResult("moveout-rent", inputs,
            [Fact("moveouts", "Move-outs", "COUNT", total), Fact("rent", "Rent they were worth", "CURRENCY", rent is null ? null : total * rent * months)],
            "Each move-out taken as one bed at the same rent for the months you set. It does not say the rent was lost, as a bed may be let again, and a recorded reason is not a proven cause.",
            total == 0 ? "No move-out is recorded." : null,
            Rows("By reason", ["Rent"], moveOuts.OrderByDescending(m => m.MoveOuts).ThenBy(m => m.ReasonCode, StringComparer.Ordinal)
                .Select(m => new ToolTableRowData(m.ReasonCode, $"{ReviewCatalog.Words(m.ReasonCode)}, {N0(m.MoveOuts)}", "CURRENCY", [rent is null ? null : m.MoveOuts * rent * months]))),
            used: [Used("rent", rent, inputs), Used("months", months, inputs)]);
    }

    public static ToolResultData StarsNeeded(IReadOnlyList<PublicReviewRow> reviews, IReadOnlyDictionary<string, decimal> inputs)
    {
        var target = Typed(inputs, "target") ?? 4m;
        var count = reviews.Count;
        var sum = reviews.Sum(r => r.Stars);
        decimal? average = count == 0 ? null : Math.Round((decimal)sum / count, 2, MidpointRounding.AwayFromZero);
        decimal? needed = count == 0 ? null : Math.Max(0m, Math.Ceiling((target * count - sum) / (5m - target)));
        return ReviewResult("stars-needed", inputs,
            [Fact("rating", "Rating now", "NUMBER", average), Fact("needed", "Five-star reviews needed", "COUNT", needed)],
            "The plain average of the reviews on the review page. Channels may weigh reviews their own way. Never ask only happy residents, or pay for a review.",
            needed is null ? "There are no reviews yet." : needed == 0m ? "The rating is already there." : $"It would take {N0(needed.Value)} five-star reviews to average {N1(target)}.",
            used: [Used("target", target, inputs)]);
    }

    public static ToolResultData ReplyWorkload(IReadOnlyList<PublicReviewRow> reviews, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perDay = Typed(inputs, "perDay") ?? 5m;
        var open = reviews.Where(r => r.RespondedDate is null).ToList();
        decimal? days = DaysFor(open.Count, perDay);
        int? oldest = open.Count == 0 ? null : asOf.DayNumber - open.Min(r => r.PostedDate).DayNumber;
        return ReviewResult("reply-workload", inputs,
            [Fact("open", "Reviews with no reply", "COUNT", open.Count), Fact("low", "Of them low", "COUNT", open.Count(r => r.Stars <= ReputationReviews.LowStars)),
             Fact("days", "Working days to clear", "COUNT", days), Fact("oldest", "Days the oldest has waited", "COUNT", oldest)],
            $"Reviews with no recorded reply. Low means {ReputationReviews.LowStars} stars or fewer.",
            open.Count == 0 ? "Every review has a reply." : null, used: [Used("perDay", perDay, inputs)]);
    }

    public static ToolResultData ResponseSkeleton(IReadOnlyList<PublicReviewRow> reviews, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var open = reviews.Where(r => r.RespondedDate is null).OrderBy(r => r.Stars > ReputationReviews.LowStars).ThenBy(r => r.PostedDate).ThenBy(r => r.ReviewCode, StringComparer.Ordinal).ToList();
        var (review, chooser) = Chosen(open, choices, "Review", r => r.ReviewCode, r => $"{r.Stars} stars, {name(r.PropertyCode)}, {Day(r.PostedDate)}");
        var theme = review is null ? "" : ReviewCatalog.Words(review.ThemeCode).ToLowerInvariant();
        var opening = review is null ? "" : review.Stars >= ReputationReviews.PraiseStars ? $"Thank you for your kind words about {theme}."
            : $"Thank you for telling us about {theme}. We are sorry it was not what you expected.";
        return ReviewResult("response-skeleton", new Dictionary<string, decimal>(),
            [Fact("open", "Reviews with no reply", "COUNT", open.Count)],
            "A starting reply built from the stars and the theme. Say only what you know, and name nobody. Copy and edit; nothing is posted.",
            review is null ? "Every review has a reply." : null,
            draft: review is null ? null : $"{opening} [Say what you have checked or changed.] If you would like to talk it through, please contact the office at {name(review.PropertyCode)}.",
            choosers: [chooser]);
    }
}
