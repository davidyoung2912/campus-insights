using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>A published floor plan of a property: the public page's own figures. Rent is per bed a month, and null where none is in force.</summary>
public sealed record LeasingPlanPick(Guid PropertyId, string PropertyName, string Code, string Name, int Beds, decimal? Rate, DateOnly? RateAsOf, IReadOnlyList<int> LeaseMonths)
{
    /// <summary>What a chooser sends back for this plan.</summary>
    public string Value => $"{PropertyId:N}:{Code}";
    public string Label => $"{PropertyName}: {Name}";
}

/// <summary>
/// The arithmetic and words of Campus Leasing's search, plan and tour tools (docs/tool-expansion-plan.md, TA4). Pure, over what the public pages publish. An estimate is never a quote or a
/// judgement about what anyone can afford, a missing figure is Unavailable, and nothing is booked or sent.
/// </summary>
public static partial class ToolCalculators
{
    /// <summary>The most plans, places or times a result lists. Untuned.</summary>
    public const int LsgListLimit = 12;

    private const string LsgEstimateBasis = "Published rent and fees only. An estimate, not a quote and not a judgement about what anyone can afford. A deposit is shown beside it, never inside it.";

    public static IReadOnlyList<LeasingPlanPick> LsgPlans(LeasingPropertyDetail d) => [.. d.FloorPlans.Select(f =>
    {
        var a = d.Availability.Plans.FirstOrDefault(p => p.FloorPlanCode == f.Code);
        return new LeasingPlanPick(d.Id, d.Name, f.Code, f.Name, f.BedsPerUnit, a?.MonthlyRatePerBed, a?.RateAsOf, f.LeaseMonths);
    })];

    private static ToolChooserData LsgPropertyChooser(IReadOnlyList<PublicPropertySummary> properties, Guid? selected) =>
        new("property", "Property", selected?.ToString("N"), [.. properties.Select(p => new ToolOptionData(p.Id.ToString("N"), p.Name))]);

    private static ToolChooserData LsgPlanChooser(string key, string label, IReadOnlyList<LeasingPlanPick> plans, LeasingPlanPick? picked) =>
        new(key, label, picked?.Value, [.. plans.Select(p => new ToolOptionData(p.Value, p.Name))]);

    private static ToolResultData LsgResult(string code, IReadOnlyList<ToolFactData> facts, IReadOnlyList<string> working, string basis, string? summary = null, string? draft = null,
        ToolTableData? table = null, ToolChooserData[]? choosers = null) =>
        Living(code, facts, working, basis, summary, draft, table: table) with { Choosers = choosers };

    /// <summary>The months asked for if the plan offers them, else the longest it offers.</summary>
    private static int? LsgMonths(LeasingPlanPick? plan, int? asked) =>
        plan is null || plan.LeaseMonths.Count == 0 ? null : asked is { } m && plan.LeaseMonths.Contains(m) ? m : plan.LeaseMonths.Max();

    private static string LsgOffered(LeasingPlanPick plan) => plan.LeaseMonths.Count == 0 ? "No lease length is published for this plan." : $"Lease lengths offered: {string.Join(", ", plan.LeaseMonths)} months.";

    public static ToolResultData LsgCost(IReadOnlyList<PublicPropertySummary> properties, LeasingPropertyDetail? detail, string? wantedPlan, int? asked, bool parking, bool pet)
    {
        var plans = detail is null ? [] : LsgPlans(detail);
        var plan = plans.FirstOrDefault(p => p.Value == wantedPlan) ?? plans.FirstOrDefault();
        var months = LsgMonths(plan, asked);
        var choosers = new[] { LsgPropertyChooser(properties, detail?.Id), LsgPlanChooser("plan", "Floor plan", plans, plan) };
        if (detail is null || plan?.Rate is not { } rate || months is not { } m)
            return LsgResult("lease-cost", [Fact("total", "Estimate", "CURRENCY", null)], plan is null ? [] : [LsgOffered(plan)], LsgEstimateBasis, "No published rent for this plan. Ask a person.", choosers: choosers);
        var (lines, total) = LeasingSupportRules.Published(detail.Facts, rate, m, parking, pet);
        var deposit = detail.Facts.FirstOrDefault(f => f.Topic == "DEPOSIT")?.Amount;
        var working = lines.Select(l => $"{l.Label}: {Money(l.Amount)} ({l.Basis})")
            .Concat(LeasingSupportRules.BilledSeparately(detail.Facts).Select(x => "Not included. " + x)).ToList();
        if (asked is { } a && a != m) working.Insert(0, $"This plan does not offer {a} months. {LsgOffered(plan)}");
        return LsgResult("lease-cost",
        [
            Fact("total", $"Estimate over {m} months", "CURRENCY", total),
            Fact("month", "Average a month", "CURRENCY", total / m),
            Fact("deposit", "Deposit, held apart", "CURRENCY", deposit),
        ], working, LsgEstimateBasis, $"{plan.Label}. Rent checked {(plan.RateAsOf is { } d ? Day(d) : "on an unknown date")}.", choosers: choosers);
    }

    public static ToolResultData LsgPlanCosts(IReadOnlyList<LeasingPlanPick> all, IReadOnlyDictionary<Guid, LeasingPropertyDetail> details, IReadOnlyList<string?> wanted, int? asked)
    {
        var months = asked ?? 12;
        var chosen = wanted.Select((w, i) => all.FirstOrDefault(p => p.Value == w) ?? all.ElementAtOrDefault(i)).ToList();
        var choosers = chosen.Select((c, i) => new ToolChooserData($"plan{i + 1}", $"Plan {i + 1}", c?.Value, [.. all.Select(p => new ToolOptionData(p.Value, p.Label))])).ToArray();
        var rows = chosen.OfType<LeasingPlanPick>().DistinctBy(p => p.Value).Select(p =>
        {
            decimal? total = p.Rate is { } r && p.LeaseMonths.Contains(months) ? LeasingSupportRules.Published(details[p.PropertyId].Facts, r, months, false, false).Total : null;
            return new ToolTableRowData(p.Value, p.Label, "CURRENCY", [p.Rate, total]);
        }).ToList();
        return LsgResult("lease-plan-costs", [],
            [$"Every plan is counted over {months} months. A plan that does not offer that length, or has no published rent, has no total.", "Parking and pet fees are left out."],
            LsgEstimateBasis, rows.Count == 0 ? "No plan is published." : null, table: new ToolTableData("Plans side by side", ["Rent a month", $"Total over {months} months"], rows), choosers: choosers);
    }

    public static ToolResultData LsgRoommateSplit(IReadOnlyList<PublicPropertySummary> properties, LeasingPropertyDetail? detail, string? wantedPlan, int? people, decimal? bills)
    {
        var plans = detail is null ? [] : LsgPlans(detail);
        var plan = plans.FirstOrDefault(p => p.Value == wantedPlan) ?? plans.FirstOrDefault();
        var count = Math.Max(1, people ?? plan?.Beds ?? 1);
        var share = bills / count;
        return LsgResult("lease-roommate-split",
        [
            Fact("rent", "Rent per bed a month", "CURRENCY", plan?.Rate),
            Fact("bills", "Each share of the bills", "CURRENCY", share),
            Fact("each", "Each person a month", "CURRENCY", plan?.Rate + (share ?? 0m)),
        ], [$"Rent is published per bed, so each person pays their own. Bills are split {count} ways."], "Published rent and the bills you type. Fees, deposits and billed utilities you do not type are not in it.",
            bills is null ? "Type the shared bills to include them." : null, choosers: [LsgPropertyChooser(properties, detail?.Id), LsgPlanChooser("plan", "Floor plan", plans, plan)]);
    }

    public static ToolResultData LsgBudget(IReadOnlyList<LeasingPlanPick> plans, decimal? budget)
    {
        const string basis = "Published rent per bed a month. Fees, billed utilities and deposits are not in it. Save a place on Compare and shortlist.";
        if (budget is not { } limit)
            return LsgResult("lease-budget", [Fact("lowest", "Lowest published rent", "CURRENCY", plans.Min(p => p.Rate))], [], basis, "Type a monthly budget.");
        var fits = plans.Where(p => p.Rate <= limit).OrderBy(p => p.Rate).ThenBy(p => p.Label, StringComparer.Ordinal).ToList();
        return LsgResult("lease-budget", [Fact("count", "Plans within it", "COUNT", fits.Count), Fact("properties", "Properties", "COUNT", fits.Select(p => p.PropertyId).Distinct().Count())],
            fits.Count > LsgListLimit ? [$"The {LsgListLimit} cheapest are listed."] : [], basis, fits.Count == 0 ? "No published rent is at or under that." : null,
            table: new ToolTableData("Cheapest first", ["Rent a month"], [.. fits.Take(LsgListLimit).Select(p => new ToolTableRowData(p.Value, p.Label, "CURRENCY", [p.Rate]))]));
    }

    public static ToolResultData LsgTermCompare(IReadOnlyList<PublicPropertySummary> properties, LeasingPropertyDetail? detail, string? wantedPlan)
    {
        var plans = detail is null ? [] : LsgPlans(detail);
        var plan = plans.FirstOrDefault(p => p.Value == wantedPlan) ?? plans.FirstOrDefault();
        var rows = plan?.Rate is { } rate && detail is not null
            ? plan.LeaseMonths.Order().Select(m =>
            {
                var total = LeasingSupportRules.Published(detail.Facts, rate, m, false, false).Total;
                return new ToolTableRowData($"m{m}", $"{m} months", "CURRENCY", [total, total / m]);
            }).ToList()
            : [];
        return LsgResult("lease-term-compare", [], ["The published rent does not change with the lease length. No separate summer rent is published.", .. plan is null ? Array.Empty<string>() : new[] { LsgOffered(plan) }],
            LsgEstimateBasis, rows.Count == 0 ? "There is no published rent and length to compare." : null,
            table: new ToolTableData("By lease length", ["Total", "Average a month"], rows), choosers: [LsgPropertyChooser(properties, detail?.Id), LsgPlanChooser("plan", "Floor plan", plans, plan)]);
    }

    public static ToolResultData LsgWalk(IReadOnlyCollection<LeasingPropertyDetail> details, string? wantedKind)
    {
        var kinds = details.SelectMany(d => d.Nearby).Select(n => n.Kind).Distinct().Order(StringComparer.Ordinal).ToList();
        var kind = kinds.Contains(wantedKind ?? "") ? wantedKind : kinds.Contains("CAMPUS") ? "CAMPUS" : kinds.FirstOrDefault();
        static string Words(string k) => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(k.Replace('_', ' ').ToLowerInvariant());
        var rows = details.Select(d => (d, Near: d.Nearby.Where(n => n.Kind == kind).OrderBy(n => n.WalkMinutes ?? int.MaxValue).FirstOrDefault()))
            .Where(x => x.Near is not null).OrderBy(x => x.Near!.WalkMinutes ?? int.MaxValue).ThenBy(x => x.Near!.TransitMinutes ?? int.MaxValue).ThenBy(x => x.d.Name, StringComparer.Ordinal)
            .Take(LsgListLimit).Select(x => new ToolTableRowData(x.d.Id.ToString("N"), $"{x.d.Name}: {x.Near!.Name}", "COUNT", [x.Near.WalkMinutes, x.Near.TransitMinutes])).ToList();
        return LsgResult("lease-walk", [], ["Shortest published walk first. A property with no published place of this kind is not listed.", "Minutes are estimates with a source and a review date on the property page."],
            "Published nearby places. No safety or quality score.", rows.Count == 0 ? "No nearby place is published." : null,
            table: new ToolTableData("Minutes to the nearest", ["Walk", "Transit"], rows),
            choosers: [new ToolChooserData("kind", "Kind of place", kind, [.. kinds.Select(k => new ToolOptionData(k, Words(k)))])]);
    }

    public static ToolResultData LsgMustHaves(LeasingPublicList list, IReadOnlyList<string?> wanted)
    {
        // A property's amenities and features are matched by their words, so one list serves both.
        static IEnumerable<string> Has(PublicPropertySummary p) => p.Amenities.Select(a => a.Label).Concat(p.Features);
        var choices = list.Properties.SelectMany(Has).Distinct().Order(StringComparer.Ordinal).ToList();
        var chosen = wanted.Select(w => w is not null && choices.Contains(w) ? w : null).ToList();
        var musts = chosen.OfType<string>().Distinct().ToList();
        var fits = list.Properties.Where(p => musts.All(Has(p).Contains)).OrderBy(p => p.FromMonthlyRate ?? decimal.MaxValue).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();
        var choosers = chosen.Select((c, i) => new ToolChooserData($"must{i + 1}", $"Must have {i + 1}", c ?? "-", [new ToolOptionData("-", "Nothing"), .. choices.Select(x => new ToolOptionData(x, x))])).ToArray();
        return LsgResult("lease-must-haves", [Fact("count", "Properties with all of them", "COUNT", musts.Count == 0 ? null : fits.Count)],
            [], "What each listing states. Something not listed may still be there: ask a person.", musts.Count == 0 ? "Choose what you need." : fits.Count == 0 ? "No listing states all of them." : null,
            table: musts.Count == 0 ? null : new ToolTableData("Cheapest first", ["Rent from"], [.. fits.Take(LsgListLimit).Select(p => new ToolTableRowData(p.Id.ToString("N"), p.Name, "CURRENCY", [p.FromMonthlyRate]))]),
            choosers: choosers);
    }

    public static ToolResultData LsgFigureDates(IReadOnlyList<PublicPropertySummary> properties, LeasingPropertyDetail? d, DateOnly today)
    {
        var chooser = LsgPropertyChooser(properties, d?.Id);
        if (d is null) return LsgResult("lease-figure-dates", [], [], "Published review dates.", "No property is published.", choosers: [chooser]);
        var lines = new List<(string What, DateOnly? On)>
        {
            ("Open beds count", d.Availability.AsOf), ("Listing", d.ReviewedOn),
            ("Rent", LsgPlans(d).Min(p => p.RateAsOf)),
            ("Fees, deposit and utilities", d.Facts.Count == 0 ? (DateOnly?)null : d.Facts.Min(f => f.ReviewedOn)),
            ("Nearby places", d.Nearby.Count == 0 ? (DateOnly?)null : d.Nearby.Min(n => n.ReviewedOn)),
        };
        var oldest = lines.Min(l => l.On);
        var working = lines.Select(l => $"{l.What}: {(l.On is { } on ? Day(on) : "no date published")}").ToList();
        return LsgResult("lease-figure-dates", [Fact("oldest", "Days since the oldest check", "COUNT", oldest is { } o ? today.DayNumber - o.DayNumber : null)],
            working, "The earliest date in each group. Copy the note into Ask a question or Talk to a person.", d.Availability.ConfidenceLabel,
            Lines([$"About {d.Name}: are these still current?"], working.Select(w => "- " + w)), choosers: [chooser]);
    }

    public static ToolResultData LsgQuestionSheet(IReadOnlyList<PublicPropertySummary> properties, LeasingPropertyDetail? d)
    {
        var chooser = LsgPropertyChooser(properties, d?.Id);
        if (d is null) return LsgResult("lease-question-sheet", [], [], "What the listing states.", "No property is published.", choosers: [chooser]);
        var questions = new List<string>();
        foreach (var p in LsgPlans(d))
        {
            if (p.Rate is null) questions.Add($"What is the rent for {p.Name}?");
            if (p.LeaseMonths.Count == 0) questions.Add($"Which lease lengths does {p.Name} offer?");
        }
        if (d.Availability.Plans.Any(p => p.OpenBeds is null)) questions.Add("Which plans still have beds?");
        if (d.WalkNote is null) questions.Add("How long does it take to get to campus?");
        if (!d.Facts.Any(f => f.Topic == "DEPOSIT")) questions.Add("Is there a deposit, and when is it returned?");
        if (LeasingSupportRules.BilledSeparately(d.Facts).Count > 0) questions.Add("What do the utilities billed separately usually come to?");
        questions.Add("Which charges can change during the lease?");
        questions.Add("What happens if I need to leave before the lease ends?");
        return LsgResult("lease-question-sheet", [Fact("count", "Questions", "COUNT", questions.Count)], [], "Gaps in the published listing and two questions worth asking anywhere. Nothing is sent.",
            draft: Lines([$"Questions about {d.Name}:"], questions.Select(q => "- " + q)), choosers: [chooser]);
    }

    public static ToolResultData LsgSlotFinder(IReadOnlyList<PublicPropertySummary> properties, Guid? selected, TourOffer? offer, string? day, string? half)
    {
        var fits = (offer?.Slots ?? []).Where(s => (day is null or "ANY" || s.Date.DayOfWeek.ToString() == day)
            && (half is null or "ANY" || string.CompareOrdinal(s.StartTime, "12:00") < 0 == (half == "AM"))).ToList();
        return LsgResult("lease-slot-finder",
        [
            Fact("count", "Open times that fit", "COUNT", fits.Count),
            Fact("days", "Days with one", "COUNT", fits.Select(s => s.Date).Distinct().Count()),
        ], fits.Take(LsgListLimit).Select(s => $"{s.DayLabel}, {s.TimeLabel}: {s.PlacesLeft} {(s.PlacesLeft == 1 ? "place" : "places")}").ToList(),
            "Staffed tour times open now. A time is yours only once you book it.", fits.Count == 0 ? "No open time fits. Try another day, or ask a person." : $"The first is {fits[0].DayLabel}, {fits[0].TimeLabel}.",
            choosers: [LsgPropertyChooser(properties, selected)]);
    }

    public static ToolResultData LsgSharePreview(ProspectData me, ProspectShareList shares)
    {
        var working = new List<string> { $"Saved places you could share: {(me.Saved.Count == 0 ? "none yet" : string.Join(", ", me.Saved.Select(s => s.PropertyName)))}" };
        working.Add($"Tours you could share: {shares.Tours.Count}.");
        working.Add("A share shows: the places you pick with their public details, your labels and notes if you include them, and one tour with where and when.");
        working.Add("A share never shows: your application, lease, payments, contact details or access need.");
        var live = shares.Shares.Count(s => s.Status == LeasingSupportRules.Active);
        return LsgResult("lease-share-preview",
        [
            Fact("live", "Shares open now", "COUNT", live),
            Fact("left", "More you can open", "COUNT", Math.Max(0, shares.MaxActive - live)),
            Fact("days", "Days a share lasts unless you choose", "COUNT", shares.DefaultDays),
        ], working, "Your saved places, tours and shares. Nothing is shared by this tool.");
    }

    public static ToolResultData LsgTourDay(DateOnly today, ProspectTourList tours, TourBookingData? next, MoveInGuideData? guide)
    {
        const string basis = "Your booked tour and the property's published arrival guide. Write your notes in the text and keep a copy.";
        if (next is null)
            return LsgResult("lease-tour-day", [], [], basis, tours.Verified ? "You have no tour coming up." : "Verify your email address to see the tours booked with it.");
        var lines = new List<string> { $"Tour of {next.PropertyName}", $"{next.DayLabel}, {next.TimeLabel}, about {next.Minutes} minutes" };
        if (next.HostName is { } host) lines.Add($"Host: {host}");
        if (guide is not null) lines.AddRange([$"Arriving: {guide.Arrival}", $"Parking: {guide.Parking}"]);
        return LsgResult("lease-tour-day", [Fact("away", "Days to go", "COUNT", next.SlotDate.DayNumber - today.DayNumber)], [], basis,
            draft: Lines(lines, ["", "Notes", "Noise and light: ", "Kitchen and bathroom: ", "Getting to campus: ", "Still to ask: "]));
    }
}
