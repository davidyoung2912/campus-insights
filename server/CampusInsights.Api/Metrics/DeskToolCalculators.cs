using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the tools over the V2 reviews, all untuned (docs/kpi-fixtures.md section 90).</summary>
public static class DeskToolParameters
{
    public const decimal FollowUpsADay = 10m;
    public const decimal RecoverPercent = 80m;
    public const decimal ChecksADay = 8m;
    public const decimal ReletPercent = 50m;
    public const decimal ReletMonths = 6m;
    public const decimal StatementsADay = 5m;
    public const int DeadlineDays = 14;
    public const int CashWeeks = 13;
    public const decimal CollectPercent = 60m;
    public const decimal BlockBeds = 40m;
    public const decimal BlockNights = 14m;
    public const decimal ArrivalsAStaffHour = 6m;
}

/// <summary>The tools over leasing follow-up, renewals, billing, screening, lease changes, rooms, deposits, cash, add-ons, summer stays and move-in days. Arithmetic over records the scoped readers returned; nothing is written.</summary>
public static partial class ToolCalculators
{
    private const string Usd = ExpansionToolParameters.Currency;

    private static decimal? DaysFor(int items, decimal perDay) => perDay <= 0m ? null : Math.Ceiling(items / perDay);

    private static ToolResultData Desk(string code, IReadOnlyDictionary<string, decimal> inputs, ToolInputValueData[] used, ToolFactData[] facts, IReadOnlyList<string> working, string basis, string? summary,
        IReadOnlyList<ToolChooserData>? choosers = null) =>
        new(code, inputs.Count > 0, Usd, used, facts, null, null, working, basis, summary, Choosers: choosers);

    public static ToolResultData LeadFollowUp(IReadOnlyList<WaitingLeadRow> waiting, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perDay = Typed(inputs, "perDay") ?? DeskToolParameters.FollowUpsADay;
        var overdueFrom = asOf.AddDays(-LeasingWorkParameters.ReplyTargetHours / 24);
        var overdue = waiting.Where(w => w.InquiryDate <= overdueFrom).ToList();
        var days = DaysFor(overdue.Count, perDay);
        int? oldest = overdue.Count == 0 ? null : asOf.DayNumber - overdue.Min(w => w.InquiryDate).DayNumber;
        return Desk("lead-plan", inputs, [Used("perDay", perDay, inputs)],
            [Fact("waiting", "Waiting past target", "COUNT", overdue.Count), Fact("days", "Working days to clear", "COUNT", days), Fact("oldest", "Days the oldest has waited", "COUNT", oldest)],
            [], "Leads with no reply past the target, from the sales records. New inquiries arriving while you work are not counted.",
            overdue.Count == 0 ? "No lead is waiting past target." : days is { } d ? $"At {N1(perDay)} a day the {N0(overdue.Count)} waiting leads take {N0(d)} days." : null);
    }

    public static ToolResultData RenewalOffer(IReadOnlyList<RenewalLeaseRow> leases, IReadOnlyDictionary<string, decimal> inputs)
    {
        var uplift = Typed(inputs, "upliftPercent") ?? LeasingWorkParameters.RenewalUplift * 100m;
        var open = leases.Where(l => l.IsCurrent && l.OfferDate is null).ToList();
        decimal Offer(RenewalLeaseRow l) => Math.Round(l.MonthlyRent * (1m + uplift / 100m), 0, MidpointRounding.AwayFromZero);
        decimal? yearly = open.Count == 0 ? null : open.Sum(l => (Offer(l) - l.MonthlyRent) * l.Beds * 12m);
        decimal? rent = open.Count == 0 ? null : open.Sum(l => Offer(l) * l.Beds * 12m);
        return Desk("renewal-offer", inputs, [Used("upliftPercent", uplift, inputs)],
            [Fact("leases", "Leases with no offer", "COUNT", open.Count), Fact("beds", "Beds", "COUNT", open.Sum(l => l.Beds)), Fact("change", "Rent change a year, all accepting", "CURRENCY", yearly),
             Fact("rent", "Rent a year at the new price", "CURRENCY", rent)],
            [], "This year's fall leases with no offer yet, each priced at the same uplift on the rent now. It says nothing about how many would accept. A price other than the offer rule is proposed on the review and approved by a second person.",
            open.Count == 0 ? "Every expiring lease has an offer." : $"At {N1(uplift)}% the {N0(open.Count)} offers still to send are worth {Money(yearly!.Value, Usd)} more a year if all accept.");
    }

    public static ToolResultData BillingPutRight(IReadOnlyList<LeaseCheckRow> leases, IReadOnlyDictionary<string, decimal> inputs)
    {
        var share = Typed(inputs, "recoverPercent") ?? DeskToolParameters.RecoverPercent;
        var affected = leases.Count(l => RevenueReviews.Missed(l) > 0);
        var missed = leases.Sum(RevenueReviews.Missed);
        var back = Math.Round(missed * share / 100m, 2);
        return Desk("billing-fix", inputs, [Used("recoverPercent", share, inputs)],
            [Fact("leases", "Leases with a difference", "COUNT", affected), Fact("missed", "Not billed as contracted", "CURRENCY", missed), Fact("back", "Put right at this share", "CURRENCY", back),
             Fact("left", "Still unbilled", "CURRENCY", missed - back)],
            [], "Months not billed, short bills and concession past the contract, as the revenue assurance review counts them. A difference is a fact to check, not money owed.",
            affected == 0 ? "Every lease checked was billed as contracted." : $"Putting right {N1(share)}% would bring in {Money(back, Usd)}.");
    }

    public static ToolResultData ScreeningQueue(IReadOnlyList<ApplicationCheckRow> checks, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perDay = Typed(inputs, "perDay") ?? DeskToolParameters.ChecksADay;
        var open = checks.Where(c => c.CompletedDate is null).ToList();
        var days = DaysFor(open.Count, perDay);
        int? oldest = open.Count == 0 ? null : asOf.DayNumber - open.Min(c => c.RequestedDate).DayNumber;
        return Desk("screening-queue", inputs, [Used("perDay", perDay, inputs)],
            [Fact("checks", "Checks open", "COUNT", open.Count), Fact("applications", "Applications waiting", "COUNT", open.Select(c => c.ApplicationCode).Distinct().Count()),
             Fact("days", "Working days to clear", "COUNT", days), Fact("oldest", "Days the oldest has waited", "COUNT", oldest)],
            [], "Open checks on applications made in the last thirteen weeks. It orders nothing by applicant and scores nobody.",
            open.Count == 0 ? "No check is open." : days is { } d ? $"At {N1(perDay)} a day the open checks take {N0(d)} days." : null);
    }

    public static ToolResultData ReletValue(IReadOnlyList<SignedLeaseRow> leases, IReadOnlyDictionary<string, decimal> inputs)
    {
        var share = Typed(inputs, "reletPercent") ?? DeskToolParameters.ReletPercent;
        var months = Typed(inputs, "months") ?? DeskToolParameters.ReletMonths;
        var fallen = leases.Where(l => LeaseChangeReviews.Gone(l) && l.RecoveredAmount is null).ToList();
        var beds = fallen.Sum(l => l.Beds);
        var monthly = fallen.Sum(l => l.MonthlyRent * l.Beds);
        var value = Math.Round(monthly * months * share / 100m, 2);
        return Desk("relet-value", inputs, [Used("reletPercent", share, inputs), Used("months", months, inputs)],
            [Fact("beds", "Beds fallen through, not re-let", "COUNT", beds), Fact("monthly", "Rent a month on them", "CURRENCY", monthly), Fact("value", "Rent recovered", "CURRENCY", value)],
            [], "Cancellations, no-shows and early ends with nothing recovered yet, at their own rent. The share re-let and the months left are yours to set; nothing predicts them.",
            beds == 0 ? "Everything that fell through has been re-let." : $"Re-letting {N1(share)}% for {N1(months)} months would recover {Money(value, Usd)}.");
    }

    public static ToolResultData BedFill(AssignmentFacts facts, IReadOnlyDictionary<string, decimal> inputs)
    {
        var waiting = facts.Residents.Where(r => r.AssignedDate is null).ToList();
        var proposals = AssignmentReviews.Propose(facts.Beds, waiting, new HashSet<string>(StringComparer.Ordinal), int.MaxValue);
        var free = facts.Beds.Count(AssignmentReviews.Free);
        var matched = proposals.Count(p => p.Why.EndsWith("preferences match", StringComparison.Ordinal));
        return Desk("bed-fill", inputs, [],
            [Fact("waiting", "Signed, no bed yet", "COUNT", waiting.Count), Fact("free", "Beds free", "COUNT", free), Fact("placeable", "Can be placed by the rule", "COUNT", proposals.Count),
             Fact("short", "Left without a bed", "COUNT", waiting.Count - proposals.Count), Fact("matched", "Placed with matching preferences", "COUNT", matched)],
            [], "The room assignment review's own rule run over everyone waiting. Nothing is assigned: accept beds on the review.",
            waiting.Count == 0 ? "Everyone signed has a bed." : $"The rule places {N0(proposals.Count)} of {N0(waiting.Count)} waiting.");
    }

    public static ToolResultData DepositClock(IReadOnlyList<DepositReviewRow> deposits, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perDay = Typed(inputs, "perDay") ?? DeskToolParameters.StatementsADay;
        var open = deposits.Where(d => d.ReturnedDate is null).ToList();
        var overdue = open.Count(d => d.DeadlineDate < asOf);
        var soon = open.Count(d => d.DeadlineDate >= asOf && d.DeadlineDate <= asOf.AddDays(DeskToolParameters.DeadlineDays));
        var days = DaysFor(open.Count, perDay);
        return Desk("deposit-clock", inputs, [Used("perDay", perDay, inputs)],
            [Fact("open", "Not yet returned", "COUNT", open.Count), Fact("overdue", "Past the deadline", "COUNT", overdue), Fact("soon", $"Due in {DeskToolParameters.DeadlineDays} days", "COUNT", soon),
             Fact("held", "Held on open deposits", "CURRENCY", open.Sum(d => d.HeldAmount)), Fact("days", "Working days to clear", "COUNT", days)],
            [], "Move-outs in the last twelve months with nothing returned. Deadlines are demonstration values on each record, not legal advice.",
            open.Count == 0 ? "Every deposit has been returned." : days is { } d ? $"At {N1(perDay)} statements a day the open deposits take {N0(d)} days; {N0(overdue)} are already late." : null);
    }

    public static ToolResultData CashOutlook(PaymentFacts facts, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var share = Typed(inputs, "collectPercent") ?? DeskToolParameters.CollectPercent;
        var from = asOf.AddDays(-7 * DeskToolParameters.CashWeeks);
        var recent = facts.Days.Where(d => d.PaidDate > from && d.PaidDate <= asOf).Sum(d => d.Amount);
        var unpaid = facts.Unpaid.Sum(u => u.Amount);
        var back = Math.Round(unpaid * share / 100m, 2);
        decimal? outlook = recent == 0m ? null : recent + back;
        return Desk("cash-outlook", inputs, [Used("collectPercent", share, inputs)],
            [Fact("recent", "Received in the last 13 weeks", "CURRENCY", recent == 0m ? null : recent), Fact("weekly", "Average a week", "CURRENCY", recent == 0m ? null : Math.Round(recent / DeskToolParameters.CashWeeks, 2)),
             Fact("unpaid", "Unpaid past the grace days", "CURRENCY", unpaid), Fact("back", "Collected at this share", "CURRENCY", back), Fact("outlook", "Next 13 weeks if repeated", "CURRENCY", outlook)],
            [], "The last thirteen weeks of receipts repeated, plus the chosen share of what is unpaid. It is not a forecast: term dates and aid days move cash from week to week.",
            outlook is { } o ? $"Repeating the last quarter and collecting {N1(share)}% of arrears gives {Money(o, Usd)}." : "No payments were recorded in the last thirteen weeks.");
    }

    public static ToolResultData AddOnPrice(IReadOnlyList<AddOnStockRow> stock, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<ToolChooserData> choosers)
    {
        var capacity = stock.Sum(s => s.Capacity);
        var inUse = stock.Sum(s => s.InUse);
        decimal? listed = capacity == 0 ? null : Math.Round(stock.Sum(s => s.MonthlyPrice * s.Capacity) / capacity, 2);
        var price = Typed(inputs, "monthlyPrice") ?? listed;
        decimal? yearly = price is null ? null : inUse * price.Value * 12m;
        decimal? change = price is null || listed is null ? null : inUse * (price.Value - listed.Value) * 12m;
        decimal? unbilled = listed is null ? null : stock.Sum(s => Math.Max(0, s.InUse - s.Billed) * s.MonthlyPrice * 12m);
        return Desk("addon-price", inputs, [Used("monthlyPrice", price, inputs)],
            [Fact("inUse", "In use", "COUNT", inUse), Fact("capacity", "Capacity", "COUNT", capacity), Fact("waiting", "Waiting", "COUNT", stock.Sum(s => s.Waiting)),
             Fact("yearly", "A year at this price, as used now", "CURRENCY", yearly), Fact("change", "Change from the listed price", "CURRENCY", change), Fact("unbilled", "In use and unbilled, a year", "CURRENCY", unbilled)],
            [], "The same number stays in use at the new price; how demand would respond is not known. A price is proposed on the review and approved by a second person.",
            yearly is null ? "There is no stock of this kind." : $"{N0(inUse)} of {N0(capacity)} in use would bring {Money(yearly.Value, Usd)} a year.", choosers);
    }

    public static ToolResultData SummerBlock(IReadOnlyList<ShortStayRow> stays, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var summer = asOf.Month >= 9 ? asOf.Year + 1 : asOf.Year;
        var now = stays.Where(s => s.ArrivalDate.Year == summer && s.EnquiryDate <= asOf).ToList();
        var confirmed = now.Where(s => s.ConfirmedDate <= asOf).ToList();
        var nightsSold = confirmed.Sum(s => s.Beds * ResidenceReviews.Nights(s));
        decimal? typical = nightsSold == 0 ? null : Math.Round(confirmed.Sum(ResidenceReviews.Value) / nightsSold, 2);
        var beds = Typed(inputs, "beds") ?? DeskToolParameters.BlockBeds;
        var nights = Typed(inputs, "nights") ?? DeskToolParameters.BlockNights;
        var rate = Typed(inputs, "nightlyRate") ?? typical;
        decimal? block = rate is null ? null : beds * nights * rate.Value;
        var held = now.Where(s => s.HeldDate <= asOf && ResidenceReviews.Conflicts(s)).ToList();
        return Desk("summer-block", inputs, [Used("beds", beds, inputs), Used("nights", nights, inputs), Used("nightlyRate", rate, inputs)],
            [Fact("block", "Value of this block", "CURRENCY", block), Fact("confirmed", $"Confirmed for summer {summer}", "CURRENCY", confirmed.Sum(ResidenceReviews.Value)),
             Fact("typical", "Typical confirmed rate a bed night", "CURRENCY", typical), Fact("turn", "Beds held into the turn window", "COUNT", held.Sum(s => s.Beds))],
            [], "A block's beds times nights times the rate. Cleaning, linen and lost turn days are not taken off.",
            block is { } b ? $"{N0(beds)} beds for {N0(nights)} nights is worth {Money(b, Usd)}." : "Type a nightly rate: nothing is confirmed to take one from.");
    }

    public static ToolResultData MoveWeekend(IReadOnlyList<ArrivalSlotRow> slots, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs)
    {
        var each = Typed(inputs, "perStaffHour") ?? DeskToolParameters.ArrivalsAStaffHour;
        var from = asOf.ToDateTime(TimeOnly.MinValue);
        var coming = slots.Where(s => s.SlotStart >= from).ToList();
        int Needed(ArrivalSlotRow s) => each <= 0m ? 0 : (int)Math.Ceiling(s.Booked / each);
        var shorts = coming.Where(s => Needed(s) > s.StaffCount).ToList();
        var peak = coming.Count == 0 ? (int?)null : coming.Max(Needed);
        return Desk("move-staffing", inputs, [Used("perStaffHour", each, inputs)],
            [Fact("booked", "Arrivals booked", "COUNT", coming.Sum(s => s.Booked)), Fact("short", "Hours short of staff", "COUNT", shorts.Count),
             Fact("hours", "Staff hours missing", "COUNT", shorts.Sum(s => Needed(s) - s.StaffCount)), Fact("peak", "Most staff needed in one hour", "COUNT", peak),
             Fact("full", "Hours over slot capacity", "COUNT", coming.Count(s => s.Booked > s.Capacity))],
            [], "Booked arrivals in each hour at each property against the staff planned for it. How fast one person handles arrivals is a stand-in: type your own.",
            coming.Count == 0 ? "No arrival slots are coming up." : shorts.Count == 0 ? "Every booked hour has enough staff at this pace." : $"{N0(shorts.Count)} hours need more staff at {N1(each)} arrivals a person.");
    }
}
