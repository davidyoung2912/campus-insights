using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Something of the resident's that can still be changed, with the rule that says until when.</summary>
public sealed record ChangeableItem(string Key, string Label, string Rule, DateOnly? Date);

/// <summary>One thing the record finder looks through, with the page it lives on.</summary>
public sealed record FindableLine(string Page, DateOnly Date, string Text);

/// <summary>Renewing, moving out, privacy and anywhere.</summary>
public static partial class ToolCalculators
{
    /// <summary>The hour the quiet-hours check starts at, and matches listed by the record finder. Untuned.</summary>
    public const int QuietCheckHour = 22, FoundListed = 15;

    private const string NoOffer = "There is no renewal offer for you yet.";

    public static ToolResultData LivingStayOrGo(DateOnly today, DateOnly leaseEnd, LivingRenewalData renewal)
    {
        const string basis = "The figures in your offer. Moving costs, utilities and deposits are not in them.";
        if (renewal.Offer is not { } o) return Living("living-stay-or-go", [], [], basis, NoOffer);
        var stay = today <= o.EarlyBy ? o.EarlyRent : o.StandardRent;
        return Living("living-stay-or-go",
        [
            Fact("term", $"Staying, {o.TermMonths} months of rent", "CURRENCY", stay * o.TermMonths),
            Fact("early", "Days left at the early rate", "DAYS", today <= o.EarlyBy ? o.EarlyDaysLeft : null),
            Fact("closes", "Days until the offer closes", "DAYS", today <= o.ClosesOn ? o.DaysLeft : null),
        ], [$"Stay: the new term starts {Day(o.NewTermStarts)}.", $"Leave: your lease ends {Day(leaseEnd)} and no new rent starts."], basis,
            comparison: new ToolComparisonData("Now", "If you stay", [Line("rent", "Rent a month", "CURRENCY", o.CurrentRent, stay)]), hypothetical: true);
    }

    public static ToolResultData LivingCompareOptions(LivingRenewalData renewal)
    {
        const string basis = "The options in your offer, each at its monthly rent for the offered term.";
        if (renewal.Offer is not { } o) return Living("living-compare-options", [], [], basis, NoOffer);
        var priced = renewal.Options.Where(x => x.MonthlyRent is not null).ToList();
        var table = priced.Count == 0 ? null : new ToolTableData("Options", ["A month", $"Over {o.TermMonths} months", "Against now, a month"],
            priced.Select(x => new ToolTableRowData(x.Code, x.Label, "CURRENCY", [x.MonthlyRent, x.MonthlyRent * o.TermMonths, x.MonthlyRent - o.CurrentRent])).ToList());
        return Living("living-compare-options", [Fact("now", "Rent now", "CURRENCY", o.CurrentRent)],
            renewal.Options.Select(x => $"{x.Label}: {x.Description}").ToList(), basis, table: table, hypothetical: true);
    }

    public static ToolResultData LivingWhoAnswered(LivingRenewalGroupData group)
    {
        var waiting = group.HasHousehold ? group.People.Where(p => !p.Answered).ToList() : [];
        return Living("living-who-answered",
        [
            Fact("answered", "Have answered", "COUNT", group.HasHousehold ? group.Answered : null),
            Fact("waiting", "Still to answer", "COUNT", group.HasHousehold ? group.Total - group.Answered : null),
        ], waiting.Select(p => p.IsMe ? "You" : p.Name).ToList(), "Who has answered. What anyone answered, or why, is never shown.",
            !group.HasHousehold ? "You have no shared home." : waiting.Count == 0 ? "Everyone has answered." : null);
    }

    public static ToolResultData LivingDepositRisk(MoveOutData moveOut)
    {
        var d = moveOut.Deposit;
        return Living("living-deposit-risk",
        [
            Fact("held", "Deposit held", "CURRENCY", d?.Held),
            Fact("onHold", "On hold, not agreed", "CURRENCY", d?.OnHold),
            Fact("agreed", "Agreed deductions", "CURRENCY", d?.Agreed),
            Fact("open", "Estimates on open checklist items", "CURRENCY", moveOut.Audit.EstimateOpen),
        ], moveOut.Audit.Items.Where(i => !i.Done).Select(i => $"{i.Label}{(i.Estimate is { } e ? $", estimate {Money(e)}" : "")}").ToList(),
            "Your deposit record and your own checklist. An estimate is not a charge, and this is not the final bill.",
            d is null ? "Your deposit record is not open yet." : null);
    }

    public static ToolResultData LivingFindSlot(MoveOutData moveOut)
    {
        var open = moveOut.Days.SelectMany(d => d.Times.Where(t => t.Remaining > 0).Select(t => (d.Date, t.StartMinute, t.Remaining))).OrderBy(x => x.Date).ThenBy(x => x.StartMinute).ToList();
        return Living("living-find-slot", [Fact("open", "Open times", "COUNT", open.Count)],
        [
            .. moveOut.Bookings.Select(b => $"Booked: {Words(b.Kind)}, {Day(b.Date)} at {Clock(b.StartMinute)}"),
            .. open.Take(ListedItems).Select(x => $"{Day(x.Date)} at {Clock(x.StartMinute)}, {x.Remaining} left"),
        ], "Times offered on the move-out checklist that still have a place.",
            moveOut.KeysReturned ? "Your keys are already returned." : open.Count == 0 ? "No time is open." : $"Next open: {Day(open[0].Date)} at {Clock(open[0].StartMinute)}.");
    }

    public static ToolResultData LivingDeductionCheck(MoveOutData moveOut, string? wanted)
    {
        var lines = moveOut.Deposit?.Lines ?? [];
        var (line, chooser) = Choose("deduction", "Deduction", lines, l => l.TouchpointId.ToString("N"), l => $"{l.Label}, {Money(l.Amount)}", wanted);
        const string basis = "The deduction as recorded, beside your own move-in inspection. It does not decide who is right.";
        if (line is null) return Living("living-deduction-check", [], [], basis, "There is no deduction to check.", chooser: chooser);
        var movedIn = line.MoveInCondition is null ? "Nothing was recorded for this at move-in."
            : $"At move-in you recorded: {(line.MoveInCondition == InspectionCatalog.Ok ? "no defect" : "a defect")}{(string.IsNullOrWhiteSpace(line.MoveInNote) ? "" : $", \"{line.MoveInNote}\"")}{(line.MoveInPhotoCode is null ? ", no photo" : ", with a photo")}.";
        return Living("living-deduction-check", [Fact("amount", "Deduction", "CURRENCY", line.Amount)], [line.Explanation, movedIn], basis, movedIn,
            Lines([$"Deduction: {line.Label}, {Money(line.Amount)}", $"Reason given: {line.Explanation}", movedIn]), chooser);
    }

    public static ToolResultData LivingWrapUp(MoveOutData moveOut)
    {
        var open = moveOut.Steps.Count(s => !s.Done);
        List<string> lines = [$"Move-out: lease ends {Day(moveOut.LeaseEnd)}"];
        lines.AddRange(moveOut.Steps.Select(s => $"{(s.Done ? "[x]" : "[ ]")} {s.Label}"));
        lines.AddRange(moveOut.Audit.Items.Where(i => !i.Done).Select(i => $"[ ] {i.Label}"));
        lines.AddRange(moveOut.Bills.Where(b => !b.Done).Select(b => $"[ ] {b.Label}"));
        lines.Add($"[{(moveOut.Forwarding is null ? " " : "x")}] Forwarding address given");
        lines.Add($"[{(moveOut.KeysReturned ? "x" : " ")}] Keys returned");
        return Living("living-wrap-up",
        [
            Fact("steps", "Steps open", "COUNT", open),
            Fact("audit", "Checklist items open", "COUNT", moveOut.Audit.Total - moveOut.Audit.Done),
            Fact("left", "Days to lease end", "DAYS", moveOut.DaysLeft >= 0 ? moveOut.DaysLeft : null),
        ], [], "Your move-out steps, checklist and final bills. Your forwarding address is left out.", draft: Lines(lines));
    }

    public static ToolResultData LivingWhoCanSee(FamilySharingData sharing)
    {
        var labels = sharing.Topics.ToDictionary(t => t.Code, t => t.Label);
        var active = sharing.Shares.Where(s => s.Status == "ACTIVE").ToList();
        return Living("living-who-can-see", [Fact("people", "People with access", "COUNT", active.Count)],
            active.Select(s => $"{s.Person} ({s.RelationshipName}): {(s.Topics.Count == 0 ? "nothing shared" : string.Join(", ", s.Topics.Select(t => labels.GetValueOrDefault(t, t))))}; " +
                (s.LastDay is { } d ? $"until {Day(d)}" : s.EndsAtMoveIn ? "until move-in" : "until you stop it")).ToList(),
            "Your family access list. Change or stop it on the Family access page.", active.Count == 0 ? "Nobody has access." : null);
    }

    public static ToolResultData LivingRecordFinder(IReadOnlyList<FindableLine> lines, string? find)
    {
        const string basis = "Titles of your own updates, requests, charges, events and bookings.";
        var word = find?.Trim();
        if (string.IsNullOrEmpty(word)) return Living("living-record-finder", [], [], basis, "Type a word to find.");
        var found = lines.Where(l => l.Text.Contains(word, StringComparison.OrdinalIgnoreCase)).OrderByDescending(l => l.Date).ToList();
        List<string> working = found.Take(FoundListed).Select(l => $"{l.Page}: {l.Text} ({Day(l.Date)})").ToList();
        if (found.Count > FoundListed) working.Add($"And {found.Count - FoundListed} more.");
        return Living("living-record-finder", [Fact("found", "Found", "COUNT", found.Count)], working, basis, found.Count == 0 ? "Nothing matches." : null);
    }

    public static bool InQuietHours(int minute, int start, int end) => start != end && (start < end ? minute >= start && minute < end : minute >= start || minute < end);

    public static ToolResultData LivingQuietCheck(NotificationPrefsData prefs, int? hour)
    {
        var at = (hour ?? QuietCheckHour) * 60;
        var quiet = InQuietHours(at, prefs.QuietStartMinute, prefs.QuietEndMinute);
        var on = prefs.Preferences.Where(p => p.On && p.Channel != NotificationChannels.InApp).GroupBy(p => p.Category)
            .Select(g => $"{prefs.Categories.FirstOrDefault(c => c.Code == g.Key)?.Label ?? g.Key}: {string.Join(", ", g.Select(p => prefs.Channels.FirstOrDefault(c => c.Code == p.Channel)?.Label ?? p.Channel))}");
        List<string> working = [prefs.QuietStartMinute == prefs.QuietEndMinute ? "You have no quiet hours." : $"Quiet hours: {Clock(prefs.QuietStartMinute)} to {Clock(prefs.QuietEndMinute)}.",
            "Urgent messages always reach you. Everything also waits for you in the app.", .. on];
        return Living("living-quiet-check", [], working, "Your notification choices. Outside channels are simulated here.",
            quiet ? $"At {Clock(at)} a message that is not urgent would be held." : $"At {Clock(at)} a message would not be held for quiet hours.");
    }

    public static ToolResultData LivingCanChange(IReadOnlyList<ChangeableItem> items, string? wanted)
    {
        var ordered = items.OrderBy(i => i.Date ?? DateOnly.MaxValue).ToList();
        var (item, chooser) = Choose("item", "Which one", ordered, i => i.Key, i => i.Label, wanted);
        const string basis = "The rule the page itself applies. The page has the last word.";
        return item is null
            ? Living("living-can-change", [], [], basis, "You have nothing booked to change.", chooser: chooser)
            : Living("living-can-change", [], [item.Rule], basis, item.Rule, chooser: chooser);
    }

    public static ToolResultData LivingCopyPage(string title, IReadOnlyList<string> lines) =>
        Living("living-copy-page", [Fact("rows", "Lines", "COUNT", lines.Count)], [], "That page's main list. Codes and other people's details are left out.",
            lines.Count == 0 ? "There is nothing on that page to copy." : null, lines.Count == 0 ? null : Lines([title], lines.Select(l => $"- {l}")));

    /// <summary>Where to go, by topic. Fixed words.</summary>
    private static readonly IReadOnlyDictionary<string, (string Page, string Who)> WhichPage = new Dictionary<string, (string, string)>
    {
        ["emergency"] = ("Call emergency services first. This app is not an emergency line.", "Emergency services, then the front desk."),
        ["repair"] = ("Fix, Report a problem.", "The property's maintenance team."),
        ["lockout"] = ("Keys and door access, or the front desk.", "The front desk."),
        ["parcel"] = ("Building, Packages.", "The front desk."),
        ["money"] = ("Pay, Balance and ledger.", "The property's leasing office. Payments are made in its portal."),
        ["roommate"] = ("Roommates, Roommate agreement.", "Your roommates first, then the community team."),
        ["guest"] = ("Building, Guest passes.", "The front desk."),
        ["renewal"] = ("Renewal, Your offer.", "The property's leasing office."),
        ["deposit"] = ("Move-Out, Deposit tracker. Dispute a deduction from its update.", "The property team."),
        ["privacy"] = ("Me, Privacy, and Me, Family access.", "You choose who sees what. Ask the property team about their own records."),
    };

    public static ToolResultData LivingWhichPage(string? topic)
    {
        var (page, who) = WhichPage.TryGetValue(topic ?? "", out var found) ? found : WhichPage["emergency"];
        return Living("living-which-page", [], [$"Where: {page}", $"Who: {who}"], "Fixed directions to this app's pages. Some pages appear only in their lease phase.", page);
    }
}
