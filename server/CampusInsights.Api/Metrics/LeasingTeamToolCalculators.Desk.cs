using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using K = CampusInsights.Api.Domain.LeasingTeamToolSpecs;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// The arithmetic and words of the Campus Leasing team's tools (docs/tool-expansion-plan.md, TA5). Pure, over what the team's own pages show. No email address or phone number is put in a
/// result or a draft, no person is scored, a missing figure is Unavailable, and nothing is sent, booked or changed.
/// </summary>
public static partial class ToolCalculators
{
    /// <summary>The most lines a team tool writes out. Untuned.</summary>
    public const int LtListLimit = 15;
    /// <summary>The window of "My week", in days. Untuned.</summary>
    public const int LtWeekDays = 7;

    private const string LtDeskBasis = "Your own lead desk as it stands, for your assigned properties. Contacts are recorded and never sent.";

    private static List<string> LtCapped(IReadOnlyList<string> lines)
    {
        var shown = lines.Take(LtListLimit).ToList();
        if (lines.Count > shown.Count) shown.Add($"And {lines.Count - shown.Count} more.");
        return shown;
    }

    private static string LtLeadName(DeskLeadSummary l) => $"{l.GivenName} ({l.PropertyName})";

    private static (DeskLeadSummary? Picked, ToolChooserData Chooser) LtLead(DeskInbox inbox, string? wanted) =>
        Choose(K.LeadKey, "Lead", inbox.Leads, l => l.Id.ToString("N"), LtLeadName, wanted);

    /// <summary>The lead the chooser is on: the one asked for, else the first of the inbox.</summary>
    public static Guid? LtLeadId(DeskInbox inbox, string? wanted) => LtLead(inbox, wanted).Picked?.Id;

    public static ToolResultData LtResponseClock(DeskInbox inbox, DateTime nowUtc)
    {
        var waiting = inbox.Leads.Where(l => !l.Contacted).OrderBy(l => l.FirstAtUtc).ToList();
        decimal Hours(DeskLeadSummary l) => Math.Max(0, (int)(nowUtc - l.FirstAtUtc).TotalHours);
        var late = waiting.Count(l => Hours(l) >= inbox.ResponseHours);
        return LsgResult("leasing-desk-response-clock",
        [
            Fact("waiting", "No reply yet", "COUNT", waiting.Count),
            Fact("late", $"Over {inbox.ResponseHours} hours", "COUNT", late),
            Fact("oldest", "Longest wait, in whole days", "DAYS", waiting.Count == 0 ? null : (int)(Hours(waiting[0]) / 24)),
        ], LtCapped([.. waiting.Select(l => $"{LtLeadName(l)}: {Hours(l):0} hours{(Hours(l) >= inbox.ResponseHours ? ", late" : "")}")]), LtDeskBasis,
            waiting.Count == 0 ? "Every lead in your inbox has had a reply." : null);
    }

    public static ToolResultData LtCallBrief(DeskInbox inbox, DeskLeadCard? card, string? wanted)
    {
        var (_, chooser) = LtLead(inbox, wanted);
        if (card is null) return LsgResult("leasing-desk-call-brief", [], [], LtDeskBasis, "There is no lead in your inbox.", choosers: [chooser]);
        var l = card.Lead;
        var draft = Lines(
            [$"Call brief: {l.GivenName}, {l.PropertyName}", l.NextStep is null ? "Next step: none set." : $"Next step: {l.NextStep}{(l.NextDueOn is { } d ? $", due {Day(d)}" : "")}."],
            card.AllowedChannels.Count == 0 ? ["They asked for no follow-up. Do not contact them."] : [$"May be contacted by: {string.Join(", ", card.AllowedChannels.Select(c => ChannelWords(card, c)))}."],
            card.Facts.Select(f => $"{f.Label}: {f.Value}{(f.Verified ? "" : " (not verified)")}"),
            ["Recent history:"],
            card.Timeline.OrderByDescending(t => t.AtUtc).Take(5).Select(t => $"- {Day(DateOnly.FromDateTime(t.AtUtc))}: {t.Title}"));
        return LsgResult("leasing-desk-call-brief", [], [], LtDeskBasis, null, draft, choosers: [chooser]);
    }

    private static string ChannelWords(DeskLeadCard card, string code) => card.Channels.FirstOrDefault(c => c.Code == code)?.Label.ToLowerInvariant() ?? code.ToLowerInvariant();

    public static ToolResultData LtConsent(DeskInbox inbox, DeskLeadCard? card, string? wanted)
    {
        var (_, chooser) = LtLead(inbox, wanted);
        if (card is null) return LsgResult("leasing-desk-consent", [], [], LtDeskBasis, "There is no lead in your inbox.", choosers: [chooser]);
        return LsgResult("leasing-desk-consent", [],
        [
            card.ConsentText,
            card.MarketingOptIn ? "They chose marketing messages." : "They did not choose marketing messages. Send only messages about their own enquiry.",
        ], LtDeskBasis, card.AllowedChannels.Count == 0 ? "Do not contact them: they asked for no follow-up."
            : $"You may contact them by {string.Join(" or ", card.AllowedChannels.Select(c => ChannelWords(card, c)))}.", choosers: [chooser]);
    }

    public static ToolResultData LtPriceAnswer(DeskInbox inbox, DeskShareCard? share, string? wanted)
    {
        var (lead, chooser) = LtLead(inbox, wanted);
        const string basis = "The published listing as it stands. Not a quote; nothing is sent. Record the share on the card itself.";
        if (lead is null || share is null) return LsgResult("leasing-desk-price-answer", [], [], basis, "There is no lead or published plan to answer about.", choosers: [chooser]);
        var plans = new ToolChooserData("plan", "Floor plan", share.PlanCode, [.. share.Plans.Select(p => new ToolOptionData(p.Code, p.Label))]);
        var draft = Lines(
            [$"Hello {lead.GivenName},", $"{share.PlanName} at {share.PropertyName}, {share.TermLabel}:",
             share.MonthlyRatePerBed is { } r ? $"Rent {Money(r)} a bed a month{(share.RateAsOf is { } d ? $", checked {Day(d)}" : "")}." : "No rent is published for this plan yet.",
             $"Availability: {share.AvailabilityLabel}{(share.AvailabilityAsOf is { } a ? $", as of {Day(a)}" : "")}."],
            share.CostNotes,
            ["These are published figures, not a quote or a held place."]);
        return LsgResult("leasing-desk-price-answer", [Fact("rent", "Rent a bed a month", "CURRENCY", share.MonthlyRatePerBed), Fact("open", "Open beds", "COUNT", share.OpenBeds)],
            [share.RateBasis], basis, null, draft, choosers: [chooser, plans]);
    }

    /// <summary>Published properties with open beds, other than the one picked. Public figures only.</summary>
    public static ToolResultData LtAlternatives(IReadOnlyList<PublicPropertySummary> all, Guid? picked)
    {
        var chooser = LsgPropertyChooser(all, picked);
        var own = all.FirstOrDefault(p => p.Id == picked);
        var others = all.Where(p => p.Id != picked && p.AvailabilityStatus is not (LeasingAvailabilityRules.None or LeasingAvailabilityRules.Unknown))
            .OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
        return LsgResult("leasing-desk-alternatives", [Fact("open", "Others with open beds", "COUNT", own is null ? null : others.Count)],
            LtCapped([.. others.Select(p => $"{p.Name}: {LeasingAvailabilityRules.StatusLabel(p.AvailabilityStatus)}")]), "Published availability, which changes. Check the listing before you say a bed is open.",
            own is null ? "No property is published." : $"{own.Name}: {LeasingAvailabilityRules.StatusLabel(own.AvailabilityStatus)}.", choosers: [chooser]);
    }

    public static ToolResultData LtNextDates(DeskInbox inbox, DateOnly today)
    {
        var items = inbox.Leads.Where(l => l.NextDueOn is not null).Select(l => new DueItem(l.NextDueOn!.Value, $"{LtLeadName(l)}: {l.NextStep}{(l.Mine ? "" : $", {l.Owner ?? "no owner"}")}")).ToList();
        return DueList(new FamilyTool("leasing-desk-next-dates", LtDeskBasis), today, LtWeekDays, items);
    }

    public static ToolResultData LtDuplicates(DeskInbox inbox)
    {
        var open = inbox.Matches.Where(m => m.Decision is null).ToList();
        var byId = inbox.Leads.ToDictionary(l => l.Id);
        string Side(Guid id, string name) => byId.TryGetValue(id, out var l)
            ? $"{name}, first seen {Day(DateOnly.FromDateTime(l.FirstAtUtc))}, {l.Owner ?? "no owner"}, {(l.Contacted ? "replied to" : "no reply yet")}" : name;
        return LsgResult("leasing-desk-duplicates", [Fact("pairs", "Pairs to decide", "COUNT", open.Count)],
            LtCapped([.. open.Select(m => $"{m.PropertyName}. {Side(m.LeadId, m.Name)} | {Side(m.OtherLeadId, m.OtherName)}. {m.Why}")]),
            "A person decides on the ownership page; nothing is merged.", open.Count == 0 ? "No possible duplicate is waiting." : null);
    }

    public static ToolResultData LtWeek(DeskActivity activity, DeskQualityData quality, DateTime nowUtc)
    {
        var week = activity.Items.Where(i => i.AtUtc > nowUtc.AddDays(-LtWeekDays)).ToList();
        var lines = week.GroupBy(i => i.What).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key}: {g.Count()}").ToList();
        lines.AddRange(quality.Measures.Select(m => m.Value is { } v ? $"{m.Title}: {v:0.#}% of {m.Denominator}{(m.SmallSample ? " (small sample)" : "")}" : $"{m.Title}: not available"));
        return LsgResult("leasing-desk-week",
        [
            Fact("saved", $"Saved in the last {LtWeekDays} days", "COUNT", week.Count),
            Fact("owned", "Leads you own", "COUNT", quality.Owned),
            Fact("overdue", "Next steps overdue", "COUNT", quality.OverdueSteps),
        ], lines, "Your own work only, for your own use. There is no ranking.");
    }
}
