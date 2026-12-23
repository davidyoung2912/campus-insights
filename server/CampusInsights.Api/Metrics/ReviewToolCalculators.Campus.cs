using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The review tools for campus signals, fees, resident requests, community programmes and move-in days.</summary>
public static partial class ToolCalculators
{
    private const int GapMonthsAhead = 3;

    public static ToolResultData RuleBeds(IReadOnlyList<HousingRuleRow> rules, IReadOnlyList<CampusBedYearRow> beds, IReadOnlyDictionary<string, string> choices)
    {
        var ordered = rules.OrderByDescending(r => r.StudentsAffected).ThenBy(r => r.RuleCode, StringComparer.Ordinal).ToList();
        var (rule, chooser) = Chosen(ordered, choices, "Rule", r => r.RuleCode, r => $"{r.CampusName}, from fall {r.EffectiveFallYear}");
        var latest = rule is null ? null : beds.Where(b => b.CampusName == rule.CampusName).OrderByDescending(b => b.FallYear).FirstOrDefault();
        return ReviewResult("rule-beds", new Dictionary<string, decimal>(),
            [Fact("students", "Students affected", "COUNT", rule?.StudentsAffected), Fact("private", "Private beds near that campus", "BEDS", latest?.PrivateBeds),
             Fact("share", "Affected, per private bed", "PERCENT", rule is null || latest is null ? null : Fraction(rule.StudentsAffected, latest.PrivateBeds), ZeroDenominator)],
            "The rule's own count of students, beside the latest year's private beds at that campus. It does not say how many would have rented here.",
            rule is null ? "No rule change is listed." : $"{rule.CampusName}: students would have to live on campus through year {rule.LiveOnThroughYear}, from fall {rule.EffectiveFallYear}.",
            choosers: [chooser]);
    }

    public static ToolResultData EventCover(IReadOnlyList<CampusEventRow> events, DateOnly asOf, IReadOnlyDictionary<string, string> choices)
    {
        var coming = events.Where(e => e.EventDate >= asOf).OrderBy(e => e.EventDate).ThenBy(e => e.EventCode, StringComparer.Ordinal).ToList();
        var (next, chooser) = Chosen(coming, choices, "Event", e => e.EventCode, e => $"{e.EventName}, {Day(e.EventDate)}");
        int? days = next is null ? null : next.EventDate.DayNumber - asOf.DayNumber;
        return ReviewResult("event-cover", new Dictionary<string, decimal>(),
            [Fact("days", "Days away", "COUNT", days), Fact("crowd", "Expected crowd", "COUNT", next?.ExpectedCrowd), Fact("parking", "Parking level", "NUMBER", next?.ParkingLevel), Fact("noise", "Noise level", "NUMBER", next?.NoiseLevel)],
            "A starting list from the event's own entry. Levels are as recorded. It is not a safety plan; in an emergency call emergency services.",
            next is null ? "No event is coming." : CampusSignalReviews.Large(next) ? "This is a large event." : null,
            draft: next is null ? null : $"Cover for {next.EventName} at {next.CampusName} on {Day(next.EventDate)}, expected crowd {N0(next.ExpectedCrowd)}.\n- Who is on duty:\n- Parking and guest passes:\n- Quiet hours and noise reminders:\n- Doors, lights and patrol:\n- Message to residents:",
            choosers: [chooser]);
    }

    public static ToolResultData DepositLag(IReadOnlyList<AdmissionSignalRow> signals)
    {
        var rows = signals.GroupBy(s => s.CampusName).Select(g =>
        {
            var latest = g.OrderByDescending(s => s.FallYear).ThenByDescending(s => s.AsOfDate).First();
            var before = g.FirstOrDefault(s => s.FallYear == latest.FallYear - 1 && s.AsOfDate == latest.AsOfDate.AddYears(-1));
            decimal? lag = before is null || before.Admitted == 0 ? null : Math.Round((decimal)before.Deposited / before.Admitted * latest.Admitted - latest.Deposited, 0, MidpointRounding.AwayFromZero);
            return (Campus: g.Key, Now: latest.Deposited, Lag: lag);
        }).OrderByDescending(r => r.Lag ?? decimal.MinValue).ThenBy(r => r.Campus, StringComparer.Ordinal).ToList();
        var known = rows.Where(r => r.Lag is not null).ToList();
        decimal? total = known.Count == 0 ? null : known.Sum(r => Math.Max(0m, r.Lag!.Value));
        return ReviewResult("deposit-lag", new Dictionary<string, decimal>(),
            [Fact("behind", "Deposits behind last year's rate", "COUNT", total)],
            "Last year's deposit rate on the same day, applied to this year's admitted, less deposits so far. A positive figure is behind. Campuses with no like day are left out, and it says nothing about why.",
            total is null ? "No campus has the same day last year to compare." : total == 0m ? "No campus is behind last year's rate." : $"About {N0(total.Value)} students behind, which is demand to plan marketing around.",
            Rows("By campus", ["Deposited", "Behind"], rows.Select(r => new ToolTableRowData(r.Campus, r.Campus, "COUNT", [r.Now, r.Lag]))));
    }

    public static ToolResultData FeeDisclosure(IReadOnlyList<ListingCheckRow> checks, IReadOnlyList<PropertyFeeRow> fees, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var wrong = checks.GroupBy(c => (c.PropertyCode, c.ChannelCode)).Select(g => g.OrderByDescending(c => c.CheckedDate).First()).Where(c => FeeReviews.Missing(c, fees) > 0)
            .OrderByDescending(c => FeeReviews.Missing(c, fees)).ThenBy(c => c.CheckCode, StringComparer.Ordinal).ToList();
        var (check, chooser) = Chosen(wrong, choices, "Listing", c => c.CheckCode, c => $"{name(c.PropertyCode)}, {ReviewCatalog.Words(c.ChannelCode)}");
        var mandatory = check is null ? [] : fees.Where(f => f.PropertyCode == check.PropertyCode && f.IsMandatory).OrderBy(f => f.FeeTypeCode, StringComparer.Ordinal).ToList();
        decimal? monthly = check is null ? null : mandatory.Sum(f => f.MonthlyAmount);
        return ReviewResult("fee-disclosure", new Dictionary<string, decimal>(),
            [Fact("listings", "Listings leaving a fee out", "COUNT", wrong.Count), Fact("fees", "Mandatory fees a month", "CURRENCY", monthly),
             Fact("total", "Advertised rent with fees", "CURRENCY", check is null ? null : check.AdvertisedRent + monthly)],
            "The latest check of each listing. The check counts how many mandatory fees are shown, not which, so all are listed. Check your own rules on price disclosure. Copy the text; nothing is published.",
            check is null ? "Every listing checked shows its mandatory fees." : null,
            draft: check is null ? null : $"Please correct the {ReviewCatalog.Words(check.ChannelCode).ToLowerInvariant()} listing for {name(check.PropertyCode)}. It advertises {Money(check.AdvertisedRent, Usd)} a month. Show these mandatory monthly fees with it: {string.Join(", ", mandatory.Select(f => $"{ReviewCatalog.Words(f.FeeTypeCode).ToLowerInvariant()} {Money(f.MonthlyAmount, Usd)}"))}.",
            choosers: [chooser]);
    }

    public static ToolResultData RetireFee(IReadOnlyList<PropertyFeeRow> fees, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var ordered = fees.OrderByDescending(f => f.YearIncome).ThenBy(f => f.FeeCode, StringComparer.Ordinal).ToList();
        var (fee, chooser) = Chosen(ordered, choices, "Fee", f => f.FeeCode, f => $"{ReviewCatalog.Words(f.FeeTypeCode)}, {name(f.PropertyCode)}");
        return ReviewResult("retire-fee", new Dictionary<string, decimal>(),
            [Fact("income", "Income in the year", "CURRENCY", fee?.YearIncome), Fact("billed", "Times billed", "COUNT", fee?.BilledCount), Fact("waived", "Waived", "CURRENCY", fee?.WaivedAmount),
             Fact("share", "Waived, share of bills", "PERCENT", fee is null ? null : Fraction(fee.WaivedCount, fee.BilledCount), ZeroDenominator)],
            "What the fee billed and waived in the year. Removing it gives up about that income unless rent or another charge changes. It does not predict what residents would do.",
            fee is null ? "No fee is listed." : $"Retiring it gives up about {Money(fee.YearIncome, Usd)} a year.", choosers: [chooser]);
    }

    public static ToolResultData ArrivalCover(IReadOnlyList<ServiceRequestRow> requests, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var from = (int)(Typed(inputs, "fromHour") ?? ReviewToolParameters.CoverFromHour);
        var to = (int)(Typed(inputs, "toHour") ?? ReviewToolParameters.CoverToHour);
        bool Late(ServiceRequestRow r) => RequestReviews.Waited(r, asOf) > RequestReviews.ReplyTargetHours;
        var outside = requests.Count(r => r.OpenedAtUtc.Hour < from || r.OpenedAtUtc.Hour >= to);
        return ReviewResult("arrival-cover", inputs,
            [Fact("requests", "Requests", "COUNT", requests.Count), Fact("share", "Share arriving outside cover", "PERCENT", Fraction(outside, requests.Count)),
             Fact("late", "Share replied to late", "PERCENT", Fraction(requests.Count(Late), requests.Count))],
            $"Requests by the hour they were opened, in UTC. Late is more than {RequestReviews.ReplyTargetHours} hours to a first reply. It does not say who was on duty.",
            requests.Count == 0 ? "No request is recorded." : null,
            Rows("By arrival time", ["Requests", "Late"], Enumerable.Range(0, 8).Select(b =>
            {
                var these = requests.Where(r => r.OpenedAtUtc.Hour / 3 == b).ToList();
                return new ToolTableRowData($"h{b * 3}", $"{b * 3}:00 to {b * 3 + 3}:00", "COUNT", [these.Count, these.Count(Late)]);
            }).Where(r => r.Values[0] > 0m)),
            used: [Used("fromHour", from, inputs), Used("toHour", to, inputs)]);
    }

    public static ToolResultData ClearDown(IReadOnlyList<ServiceRequestRow> requests, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perDay = Typed(inputs, "perDay") ?? 10m;
        var open = requests.Where(r => r.ClosedAtUtc is null).ToList();
        decimal? days = DaysFor(open.Count, perDay);
        int? oldest = open.Count == 0 ? null : asOf.DayNumber - DateOnly.FromDateTime(open.Min(r => r.OpenedAtUtc)).DayNumber;
        return ReviewResult("clear-down", inputs,
            [Fact("open", "Requests open", "COUNT", open.Count), Fact("days", "Working days to clear", "COUNT", days), Fact("oldest", "Days the oldest has been open", "COUNT", oldest)],
            "Open requests at the pace you set. New requests arriving while you work are not counted.",
            open.Count == 0 ? "No request is open." : null, used: [Used("perDay", perDay, inputs)]);
    }

    public static ToolResultData TopicUsual(IReadOnlyList<ServiceRequestRow> requests, DateOnly asOf)
    {
        var cut = asOf.AddDays(-30).ToDateTime(TimeOnly.MinValue);
        var start = asOf.AddDays(-360).ToDateTime(TimeOnly.MinValue);
        var rows = requests.Where(r => r.OpenedAtUtc > start).GroupBy(r => r.TopicCode).Select(g =>
        {
            var recent = g.Count(r => r.OpenedAtUtc > cut);
            var usual = Math.Round((g.Count() - recent) / 11m, 1, MidpointRounding.AwayFromZero);
            return (Code: g.Key, Recent: recent, Usual: usual);
        }).OrderByDescending(r => r.Recent - r.Usual).ThenBy(r => r.Code, StringComparer.Ordinal).ToList();
        return ReviewResult("topic-usual", new Dictionary<string, decimal>(),
            [Fact("recent", "Requests, last 30 days", "COUNT", rows.Sum(r => r.Recent)), Fact("usual", "Usual for 30 days", "NUMBER", rows.Count == 0 ? null : rows.Sum(r => r.Usual))],
            "The last 30 days against the average of the eleven 30-day spans before. A rise is not explained here.",
            rows.Count > 0 && rows[0].Recent > rows[0].Usual ? $"{ReviewCatalog.Words(rows[0].Code)} is furthest above usual." : null,
            Rows("By topic", ["Last 30 days", "Usual"], rows.Select(r => new ToolTableRowData(r.Code, ReviewCatalog.Words(r.Code), "NUMBER", [r.Recent, r.Usual]))));
    }

    private static List<ProgrammeEventRow> LastYear(IReadOnlyList<ProgrammeEventRow> events, DateOnly asOf) => events.Where(e => e.EventDate <= asOf && e.EventDate > asOf.AddYears(-1)).ToList();

    public static ToolResultData AttendeeCost(IReadOnlyList<ProgrammeEventRow> events, DateOnly asOf)
    {
        var held = LastYear(events, asOf).Where(e => e.ActualCost is not null && e.Attendance is not null).ToList();
        static decimal? Per(IEnumerable<ProgrammeEventRow> these) { var list = these.ToList(); var people = list.Sum(e => e.Attendance!.Value); return people == 0 ? null : Math.Round(list.Sum(e => e.ActualCost!.Value) / people, 2, MidpointRounding.AwayFromZero); }
        return ReviewResult("attendee-cost", new Dictionary<string, decimal>(),
            [Fact("events", "Events costed", "COUNT", held.Count), Fact("per", "Cost per attendee", "CURRENCY", Per(held), ZeroDenominator)],
            $"Events in the last year with both a cost and a count. A thinly attended one has under {ProgrammeReviews.FewAttendees} people. Cost says nothing about worth.",
            held.Count == 0 ? "No event in the last year has both a cost and a count." : null,
            Rows("By kind", ["Per attendee"], held.GroupBy(e => e.TypeCode).Select(g => (Code: g.Key, Per: Per(g), Thin: g.Count(ProgrammeReviews.ThinlyAttended)))
                .OrderByDescending(x => x.Per ?? -1m).ThenBy(x => x.Code, StringComparer.Ordinal)
                .Select(x => new ToolTableRowData(x.Code, x.Thin > 0 ? $"{ReviewCatalog.Words(x.Code)}, {N0(x.Thin)} thin" : ReviewCatalog.Words(x.Code), "CURRENCY", [x.Per]))));
    }

    public static ToolResultData GapMonths(IReadOnlyList<ProgrammeEventRow> events, DateOnly asOf, Func<string, string> name)
    {
        var months = Enumerable.Range(1, GapMonthsAhead).Select(i => new DateOnly(asOf.Year, asOf.Month, 1).AddMonths(i)).ToList();
        var gaps = events.Select(e => e.PropertyCode).Distinct().Order(StringComparer.Ordinal)
            .SelectMany(p => months.Where(m => !events.Any(e => e.PropertyCode == p && e.EventDate.Year == m.Year && e.EventDate.Month == m.Month)).Select(m => (Property: p, Month: m))).ToList();
        var lines = gaps.Take(ReviewToolParameters.ListLimit).Select(g => $"- {name(g.Property)}, {g.Month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)}: ").ToList();
        if (gaps.Count > lines.Count) lines.Add($"and {N0(gaps.Count - lines.Count)} more.");
        return ReviewResult("gap-months", new Dictionary<string, decimal>(),
            [Fact("gaps", "Property months with nothing planned", "COUNT", gaps.Count), Fact("properties", "Properties with a gap", "COUNT", gaps.Select(g => g.Property).Distinct().Count())],
            $"The {GapMonthsAhead} months after this one, for properties that have run events. Events a resident sees are planned in Campus Living.",
            gaps.Count == 0 ? "Every property has something in each month ahead." : null,
            draft: gaps.Count == 0 ? null : "Events to plan:\n" + string.Join("\n", lines));
    }

    public static ToolResultData TurnoutRenewal(IReadOnlyList<ProgrammeEventRow> events, IReadOnlyList<RenewalRateRow> renewals, DateOnly asOf, Func<string, string> name)
    {
        var year = LastYear(events, asOf);
        var rows = renewals.Select(r =>
        {
            var mine = year.Where(e => e.PropertyCode == r.PropertyCode && e.Attendance is not null).ToList();
            decimal? turnout = mine.Count == 0 ? null : Math.Round((decimal)mine.Sum(e => e.Attendance!.Value) / mine.Count, 1, MidpointRounding.AwayFromZero);
            return (r.PropertyCode, Turnout: turnout, Rate: Fraction(r.Accepted, r.Answered));
        }).OrderByDescending(r => r.Turnout ?? -1m).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("turnout-renewal", new Dictionary<string, decimal>(),
            [Fact("turnout", "Average attendance", "NUMBER", year.Count(e => e.Attendance is not null) == 0 ? null : Math.Round((decimal)year.Sum(e => e.Attendance ?? 0) / year.Count(e => e.Attendance is not null), 1)),
             Fact("rate", "Renewal rate", "PERCENT", Fraction(renewals.Sum(r => r.Accepted), renewals.Sum(r => r.Answered)), ZeroDenominator)],
            "Side by side only. Properties differ in many ways, and this does not show that events change renewals.",
            null,
            Rows("By property", ["Average attendance"], rows.Select(r => new ToolTableRowData(r.PropertyCode, r.Rate is { } x ? $"{name(r.PropertyCode)}, renewal {N1(x * 100m)}%" : name(r.PropertyCode), "NUMBER", [r.Turnout]))));
    }

    public static ToolResultData SpareSlots(IReadOnlyList<ArrivalSlotRow> slots, DateOnly asOf, Func<string, string> name)
    {
        var coming = slots.Where(s => s.SlotStart >= asOf.ToDateTime(TimeOnly.MinValue)).ToList();
        var spare = coming.Where(s => s.Booked < s.Capacity).OrderBy(s => s.SlotStart).ThenBy(s => s.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("spare-slots", new Dictionary<string, decimal>(),
            [Fact("slots", "Slots with room", "COUNT", spare.Count), Fact("places", "Places free", "COUNT", spare.Sum(s => s.Capacity - s.Booked))],
            "Arrival slots from the as-of date, soonest first. Moving a booking is done on the review.",
            coming.Count == 0 ? "No arrival slot is open." : spare.Count == 0 ? "Every slot is full." : null,
            Rows("Soonest with room", ["Places free"], spare.Take(ReviewToolParameters.ListLimit).Select(s => new ToolTableRowData($"{s.PropertyCode}-{s.SlotStart:yyyyMMddHHmm}",
                $"{name(s.PropertyCode)}, {s.SlotStart.ToString("d MMM HH:mm", CultureInfo.InvariantCulture)}", "COUNT", [s.Capacity - s.Booked]))));
    }

    public static ToolResultData SlotsNeeded(IReadOnlyList<ArrivalSlotRow> slots, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs)
    {
        var extra = Typed(inputs, "extra") ?? 0m;
        var coming = slots.Where(s => s.SlotStart >= asOf.ToDateTime(TimeOnly.MinValue)).ToList();
        var over = coming.Sum(s => Math.Max(0, s.Booked - s.Capacity));
        var free = coming.Sum(s => Math.Max(0, s.Capacity - s.Booked));
        decimal? average = coming.Count == 0 ? null : (decimal)coming.Sum(s => s.Capacity) / coming.Count;
        var short_ = over + extra;
        decimal? needed = average is > 0m ? Math.Ceiling(Math.Max(0m, short_ - free) / average.Value) : null;
        return ReviewResult("slots-needed", inputs,
            [Fact("over", "Arrivals over capacity", "COUNT", over), Fact("free", "Places free elsewhere", "COUNT", free), Fact("needed", "Extra slots needed", "COUNT", needed)],
            "Arrivals over a slot's capacity, with any you add, after filling the free places. An extra slot holds the average of the slots open now. Free places may be at another property or time.",
            needed is null ? "No arrival slot is open." : needed == 0m ? "The free places cover everyone over capacity, if people will move." : null,
            Rows("Slots over capacity", ["Over"], coming.Where(s => s.Booked > s.Capacity).OrderBy(s => s.SlotStart).Take(ReviewToolParameters.ListLimit).Select(s => new ToolTableRowData($"{s.PropertyCode}-{s.SlotStart:yyyyMMddHHmm}",
                $"{name(s.PropertyCode)}, {s.SlotStart.ToString("d MMM HH:mm", CultureInfo.InvariantCulture)}", "COUNT", [s.Booked - s.Capacity]))),
            used: [Used("extra", extra, inputs)]);
    }
}
