using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using A = CampusInsights.Api.Domain.LeasingApplicationRules;

namespace CampusInsights.Api.Metrics;

/// <summary>A person's own part of an application as their page draws it: the applicant's, or a co-applicant's or guarantor's.</summary>
public sealed record LeasingPart(bool HasPart, string? PropertyName, bool Open, string? Stage, string? StageLabel, bool Locked, string LockedNote,
    IReadOnlyList<ApplicationTaskData> Tasks, IReadOnlyList<ApplicationDocumentData> Documents, IReadOnlyList<ApplicationEventData> Timeline, IReadOnlyList<ApplicationExplanationData> Explanations)
{
    public static LeasingPart From(ApplicantWorkspace w) =>
        new(w.HasApplication, w.PropertyName, w.Open, w.Stage, w.StageLabel, w.Locked, w.LockedNote, w.Tasks, w.Documents, w.Timeline, w.Explanations);

    public static LeasingPart From(PartyWorkspace w) =>
        new(w.HasPart, w.PropertyName, w.Open, w.Stage, w.StageLabel, w.Locked, w.LockedNote, w.Tasks, w.Documents, w.Timeline, w.Explanations);
}

/// <summary>
/// The arithmetic and words of Campus Leasing's application and supporter tools (docs/tool-expansion-plan.md, TA4). Pure, over the person's own page. No tool says what a property will
/// decide, no draft carries a reference, a code or an address, and nothing is sent, paid or signed.
/// </summary>
public static partial class ToolCalculators
{
    private const string LsgPartBasis = "Your own application page as it stands. It says nothing about what the property will decide.";

    /// <summary>Why there is nothing to work on, or null when there is.</summary>
    private static string? LsgNothing(LeasingPart p) => !p.HasPart ? "You have no application yet." : p.Locked ? p.LockedNote : null;

    private static IEnumerable<ApplicationTaskData> LsgOpen(LeasingPart p) =>
        p.Tasks.Where(t => t.Status is A.Waiting or A.Blocked).OrderBy(t => t.Status == A.Blocked).ThenBy(t => t.DueDate ?? DateOnly.MaxValue);

    private static string LsgTask(ApplicationTaskData t) => $"{t.Title}: {t.Note}{(t.DueDate is { } d ? $" Due {Day(d)}." : "")}";

    /// <summary>The next step before any application: verify, choose how to be contacted, save a place, apply.</summary>
    public static ToolResultData LsgNextBefore(ProspectData me)
    {
        var step = me.Handoff is { } h && LeasingProspectRules.IsOpen(h.Status) ? h.StatusNote
            : !me.EmailVerified ? "Verify your email address on the Me page."
            : me.Contact is not { ConsentCurrent: true } ? "Save your contact choices on the Me page."
            : me.Saved.Count == 0 ? "Save a place you like, then apply."
            : "Apply, when you are ready, from the Apply page.";
        return LsgResult("lease-next-step", [Fact("saved", "Places saved", "COUNT", me.Saved.Count)], [], "Your own prospect page as it stands.", step);
    }

    /// <summary>Whether a step is the person's to do now. Screening, the guarantor's part and a document in review are open but held by others.</summary>
    private static bool LsgMine(LeasingPart p, ApplicationTaskData t) =>
        t.Status == A.Waiting && t.Owner == "APPLICANT" && t.Code is not ("SCREENING" or "GUARANTOR")
        && p.Documents.FirstOrDefault(d => d.RequirementCode == t.Code)?.Versions.FirstOrDefault()?.Status != A.DocSubmitted;

    public static ToolResultData LsgNextStep(LeasingPart p)
    {
        var open = LsgOpen(p).ToList();
        var next = open.FirstOrDefault(t => LsgMine(p, t));
        var summary = LsgNothing(p) ?? (!p.Open ? "This application is closed."
            : next is not null ? LsgTask(next) : open.Count > 0 ? "Nothing is yours to do yet." : "Your steps are done.");
        return LsgResult("lease-next-step", [Fact("open", "Open steps", "COUNT", p.HasPart && !p.Locked ? open.Count : null)],
            next is null ? [.. open.Select(LsgTask)] : [], LsgPartBasis, summary);
    }

    public static ToolResultData LsgDocumentGaps(LeasingPart p)
    {
        var gaps = p.Documents.Select(d => (d.Title, Latest: d.Versions.FirstOrDefault()))
            .Where(x => x.Latest is null || x.Latest.Status == A.DocReplace).ToList();
        var waiting = p.Documents.Count(d => d.Versions.FirstOrDefault()?.Status == A.DocSubmitted);
        var usable = LsgNothing(p) is null;
        return LsgResult("lease-document-gaps",
        [
            Fact("gaps", "To send or replace", "COUNT", usable ? gaps.Count : null),
            Fact("waiting", "Waiting for review", "COUNT", usable ? waiting : null),
        ], [.. gaps.Select(x => x.Latest is null ? $"{x.Title}: not sent" : $"{x.Title}: replace. {x.Latest.Reason} {x.Latest.Instructions}".TrimEnd())], LsgPartBasis,
            LsgNothing(p) ?? (p.Documents.Count == 0 ? "No document is asked of you yet." : gaps.Count == 0 ? "Nothing is missing." : null));
    }

    public static ToolResultData LsgWaitingOn(LeasingPart p)
    {
        var open = LsgOpen(p).ToList();
        var review = p.Documents.Count(d => d.Versions.FirstOrDefault()?.Status == A.DocSubmitted);
        var mine = open.Count(t => LsgMine(p, t));
        var usable = LsgNothing(p) is null;
        return LsgResult("lease-waiting-on",
        [
            Fact("you", "Waiting on you", "COUNT", usable ? mine : null),
            Fact("others", "Waiting on others", "COUNT", usable ? open.Count - mine : null),
            Fact("review", "Documents in review", "COUNT", usable ? review : null),
        ], [.. open.Select(t => $"{(LsgMine(p, t) ? "You" : "Others")}: {LsgTask(t)}")], LsgPartBasis, LsgNothing(p));
    }

    public static ToolResultData LsgMoveInMoney(ApplicantWorkspace w, IReadOnlyList<LeasingPlanPick> plans)
    {
        var p = LeasingPart.From(w);
        var due = w.Fees.Where(f => f.State == LeasingPartyRules.FeeDue).Sum(f => f.Amount);
        var later = w.Fees.Where(f => f.State == LeasingPartyRules.FeeNotYet).Sum(f => f.Amount);
        var lines = w.Fees.Select(f => $"{f.Title}: {Money(f.Amount)}, " + (f.State == LeasingPartyRules.FeePaid ? "paid" : f.State == LeasingPartyRules.FeeDue ? "due now" : "not yet")).ToList();
        if (plans.Any(x => x.Rate is not null)) lines.Add($"Then rent each month from the lease start: from {Money(plans.Min(x => x.Rate)!.Value)} per bed at published rates.");
        var usable = LsgNothing(p) is null;
        return LsgResult("lease-movein-money",
        [
            Fact("due", "Due now", "CURRENCY", usable ? due : null),
            Fact("later", "To come", "CURRENCY", usable ? later : null),
        ], usable ? lines : [], "Published fees in the order the application reaches them, and the lowest published rent. No date is set for a fee, and nothing is paid here.", LsgNothing(p));
    }

    public static ToolResultData LsgPartyProgress(ApplicantWorkspace w)
    {
        var p = LeasingPart.From(w);
        var waiting = w.Parties.Where(x => x.Status != LeasingPartyRules.Expired && x.Progress != "Finished their part.").ToList();
        var nudge = waiting.FirstOrDefault();
        return LsgResult("lease-party-progress",
        [
            Fact("invited", "Invited", "COUNT", LsgNothing(p) is null ? w.Parties.Count : null),
            Fact("waiting", "Still to finish", "COUNT", LsgNothing(p) is null ? waiting.Count : null),
        ], [.. w.Parties.Select(x => $"{x.KindLabel}: {x.Progress}")], "What each person has done, never their documents or details. Send the note yourself: this tool sends nothing.",
            LsgNothing(p) ?? (w.Parties.Count == 0 ? "You have not invited anyone." : nudge is null ? "Everyone has finished." : null),
            nudge is null ? null : Lines([$"Hi, a quick note about my application for {w.PropertyName}.",
                nudge.Status == LeasingPartyRules.Pending ? "Your invitation is still waiting for you to accept it." : "Your part still has steps open when you sign in.",
                "Could you look when you have a moment? Thank you."]));
    }

    public static ToolResultData LsgTerms(LeasingPart p, string? wanted)
    {
        var (picked, chooser) = Choose("term", "Term", p.Explanations, e => e.Code, e => e.Title, wanted);
        return LsgResult("lease-terms", [], [], A.ExplanationNote, picked?.Text ?? "No explanation is published.", choosers: [chooser]);
    }

    public static ToolResultData LsgStatusSummary(DateOnly today, LeasingPart p)
    {
        if (LsgNothing(p) is { } why) return LsgResult("lease-status-summary", [], [], LsgPartBasis, why);
        var open = LsgOpen(p).ToList();
        var done = p.Tasks.Count(t => t.Status == A.Completed);
        var lines = new List<string> { $"Application for {p.PropertyName}, as of {Day(today)}", $"Stage: {p.StageLabel}", $"Steps done: {done} of {p.Tasks.Count}" };
        if (open.Count > 0) lines.AddRange(["Open:", .. open.Select(t => "- " + LsgTask(t))]);
        return LsgResult("lease-status-summary", [Fact("done", "Steps done", "COUNT", done), Fact("open", "Steps open", "COUNT", open.Count)], [], LsgPartBasis, draft: Lines(lines));
    }

    private static ToolChooserData LsgPlaceChooser(IReadOnlyList<SharedPlaceData> places, SharedPlaceData? picked) =>
        new("place", "Shared place", picked?.PropertyId.ToString("N"), [.. places.Select(x => new ToolOptionData(x.PropertyId.ToString("N"), x.PropertyName))]);

    public static ToolResultData LsgFamilySplit(IReadOnlyList<SharedPlaceData> places, SharedPlaceData? place, decimal? family, int? months)
    {
        var count = months ?? 12;
        var rent = place?.FromMonthlyRate;
        decimal? student = rent is { } r && family is { } f ? Math.Max(0m, r - f) : null;
        return LsgResult("lease-family-split",
        [
            Fact("rent", "Lowest rent a month", "CURRENCY", rent),
            Fact("student", "Left to the student a month", "CURRENCY", student),
            Fact("familyTotal", $"Family over {count} months", "CURRENCY", rent is { } x && family is { } y ? Math.Min(x, y) * count : null),
            Fact("studentTotal", $"Student over {count} months", "CURRENCY", student * count),
        ], [], "The lowest published rent per bed at a shared place and the amount you type. Fees and bills are not in it.",
            places.Count == 0 ? "No place has been shared with you." : family is null ? "Type what the family pays a month." : null, choosers: [LsgPlaceChooser(places, place)]);
    }

    public static ToolResultData LsgOnceMonthly(IReadOnlyList<SharedPlaceData> places, SharedPlaceData? place, SupportPropertyData? property)
    {
        var fees = property?.Facts.Where(f => f.Topic == "FEE" && f.Amount is not null).ToList() ?? [];
        var once = fees.Where(f => f.Period == "ONCE").ToList();
        var monthly = fees.Where(f => f.Period == "MONTHLY").ToList();
        var deposit = property?.Facts.FirstOrDefault(f => f.Topic == "DEPOSIT")?.Amount;
        return LsgResult("lease-once-monthly",
        [
            Fact("once", "Paid once", "CURRENCY", property is null ? null : once.Sum(f => f.Amount!.Value)),
            Fact("monthly", "Each month, if all apply", "CURRENCY", property is null ? null : monthly.Sum(f => f.Amount!.Value)),
            Fact("deposit", "Deposit, held apart", "CURRENCY", deposit),
        ], [.. once.Select(f => $"Once: {f.Label}, {Money(f.Amount!.Value)}"), .. monthly.Select(f => $"Monthly: {f.Label}, {Money(f.Amount!.Value)}")],
            "Published fees apart from rent. A monthly fee may apply only to some, such as parking.", places.Count == 0 ? "No place has been shared with you." : null,
            choosers: [LsgPlaceChooser(places, place)]);
    }

    public static ToolResultData LsgTrip(DateOnly today, SupporterShareData? share, MoveInGuideData? guide)
    {
        const string basis = "The shared tour, your party details and the property's published arrival guide.";
        if (share?.Tour is not { } tour) return LsgResult("lease-trip", [], [], basis, "No tour has been shared with you.");
        var lines = new List<string> { $"Visit to {tour.PropertyName}", $"{tour.DayLabel}, {tour.TimeLabel}", tour.MeetingNote };
        if (share.Party is { } party)
            lines.Add($"Coming: {party.Attendees}{(party.Arrival is { } a && LeasingSupportRules.Arrivals.TryGetValue(a, out var how) ? $", {how.ToLowerInvariant()}" : "")}");
        if (guide is not null) lines.AddRange([$"Arriving: {guide.Arrival}", $"Parking: {guide.Parking}", $"Nearby services: {guide.Services}"]);
        return LsgResult("lease-trip", [Fact("away", "Days to go", "COUNT", tour.Date >= today ? tour.Date.DayNumber - today.DayNumber : null)],
            share.Party is null ? ["Say how many are coming on the tour party page."] : [], basis, draft: Lines(lines));
    }

    public static ToolResultData LsgCallbackDraft(IReadOnlyList<SharedPlaceData> places, SharedPlaceData? place, string? topic, string? question)
    {
        var about = topic is not null && LeasingSupportRules.Topics.TryGetValue(topic, out var label) ? label : LeasingSupportRules.Topics["VISIT"];
        const string basis = "A short note to paste into Ask for a callback. It is not saved or sent from here.";
        var chooser = LsgPlaceChooser(places, place);
        // The callback form refuses an address, and a long run of digits has no place in a note.
        if (question is not null && (question.Contains('@') || question.Count(char.IsDigit) > 8))
            return LsgResult("lease-callback-draft", [], [], basis, "Leave out addresses and long numbers.", choosers: [chooser]);
        var note = $"{about}{(place is null ? "" : $", {place.PropertyName}")}. {(string.IsNullOrWhiteSpace(question) ? "Could someone call me back?" : question.Trim())}";
        return LsgResult("lease-callback-draft", [], [], basis, draft: note.Length > LeasingSupportRules.CallbackNoteMaxLength ? note[..LeasingSupportRules.CallbackNoteMaxLength] : note, choosers: [chooser]);
    }
}
