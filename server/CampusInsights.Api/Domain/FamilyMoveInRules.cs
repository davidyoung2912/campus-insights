namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Family move-in support, building notices and notification choices (FAM4, docs/campus-ecosystem-plan.md section 6). Pure rules: the plain words for each checklist item, notice and
/// notification category, which relationship may see which page, and what a "would be sent" log says. Nothing is ever sent: the log shows what would go out under the person's own choices.
/// Resident-controlled sharing of updates (proposal 5.4 D) is a recorded decision and is not built, so no appointment is shown. Starting values are named constants and untuned.
/// </summary>
public static class FamilyMoveInRules
{
    public const int Version = 1;

    /// <summary>The tab of the relationship catalogue that holds the move-in pages.</summary>
    public const string RequiredTab = "move-in";

    public const string Financial = "FINANCIAL", Document = "DOCUMENT", MoveIn = "MOVE_IN", Emergency = "EMERGENCY";
    public const string Arrival = "ARRIVAL", Parking = "PARKING", Loading = "LOADING", EmergencyNotice = "EMERGENCY", Service = "SERVICE";
    public const string Open = "OPEN", Done = "DONE";

    /// <summary>The notice kinds that make up the arrival page (where to go, where to park, how to unload).</summary>
    public static readonly IReadOnlyList<string> ArrivalKinds = [Arrival, Parking, Loading];

    public static readonly IReadOnlyList<string> ChecklistCodes = ["READ_ARRIVAL", "PLAN_PARKING", "SAVE_CONTACT", "READ_NOTICES"];

    public static readonly IReadOnlyList<string> AllCategories = [Financial, Document, MoveIn, Emergency];

    /// <summary>The notification categories a kind of relationship may choose about. Everything else is not theirs to hear.</summary>
    public static IReadOnlyList<string> CategoriesFor(string relationshipCode) => relationshipCode switch
    {
        "GUARANTOR" => AllCategories,
        "PAYER" => [Financial],
        "EMERGENCY" => [Emergency],
        _ => [],
    };

    /// <summary>An emergency notice cannot be switched off.</summary>
    public static bool IsLocked(string category) => category == Emergency;

    public static string CategoryTitle(string c) => c switch
    {
        Financial => "Money",
        Document => "Documents",
        MoveIn => "Move-in",
        Emergency => "Emergencies",
        _ => c,
    };

    public static string CategoryExplanation(string c) => c switch
    {
        Financial => "Reminders about charges that are due soon or overdue.",
        Document => "Reminders about guarantor tasks and documents that are near a deadline.",
        MoveIn => "Move-in checklist items that are still open.",
        Emergency => "Official emergency notices for the property. These are always sent and cannot be turned off.",
        _ => "",
    };

    public static string ChecklistTitle(string code) => code switch
    {
        "READ_ARRIVAL" => "Read the arrival instructions",
        "PLAN_PARKING" => "Plan parking and unloading",
        "SAVE_CONTACT" => "Save the property team's contact details",
        "READ_NOTICES" => "Read the building notices",
        _ => code,
    };

    public static string ChecklistExplanation(string code) => code switch
    {
        "READ_ARRIVAL" => "Know where to go and when before move-in day, so the resident is not left waiting.",
        "PLAN_PARKING" => "Check the parking and loading rules, and whether a permit is needed for the vehicle that will be used.",
        "SAVE_CONTACT" => "Keep the property office's number to hand for the day, in case something is blocked.",
        "READ_NOTICES" => "Skim the current notices so nothing about the building comes as a surprise.",
        _ => "",
    };

    public static string KindTitle(string kind) => kind switch
    {
        Arrival => "Arrival",
        Parking => "Parking",
        Loading => "Loading and unloading",
        EmergencyNotice => "Emergency notice",
        Service => "Service notice",
        _ => kind,
    };

    /// <summary>The checklist is the guarantor's: only a guarantor may mark an item done, and only while it is open.</summary>
    public static bool CanComplete(string relationshipCode, string status) => relationshipCode == "GUARANTOR" && status == Open;

    public static bool IsChecklistCode(string code) => ChecklistCodes.Contains(code);

    /// <summary>A notice still in force at <paramref name="nowUtc"/>: posted already and not ended.</summary>
    public static bool InForce(DateTime postedUtc, DateTime? endsUtc, DateTime nowUtc) => postedUtc <= nowUtc && (endsUtc is null || endsUtc > nowUtc);

    /// <summary>An emergency contact is told about emergencies and nothing else; every other family relationship with this tab sees all the property's notices.</summary>
    public static bool NoticeVisible(string relationshipCode, string kind) => relationshipCode != "EMERGENCY" || kind == EmergencyNotice;

    /// <summary>Whether a page of a tab is open to the relationship: a tab with no page list is open in full, one with a list only to those pages (the emergency contact's "notices").</summary>
    public static bool PageOpen(ConstituentRelationshipRule rule, string tab, string page) =>
        rule.Tabs.Contains(tab) && (!rule.PageAccess.TryGetValue(tab, out var pages) || pages.Contains(page));

    /// <summary>The errors for a notification change; empty when the category belongs to the relationship and may be changed.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckChange(string relationshipCode, string category, bool? enabled)
    {
        var e = new Dictionary<string, string[]>();
        if (enabled is null) e["enabled"] = ["Say whether to turn this on or off."];
        if (!CategoriesFor(relationshipCode).Contains(category)) e["category"] = ["That is not a notification you can choose about."];
        else if (IsLocked(category) && enabled == false) e["category"] = ["Emergency notices cannot be turned off."];
        return e;
    }

    /// <summary>One thing the app would tell the person about, before their choices are applied.</summary>
    public sealed record Candidate(string Category, string Text);

    public sealed record LogLine(string Category, string Text, bool Sent, string Reason);

    /// <summary>
    /// What would be sent: each candidate is sent when its category is on (an emergency always is), otherwise it is listed as not sent with the reason, so a person can see what their choice
    /// holds back. A category the relationship may not hear about never appears at all.
    /// </summary>
    public static IReadOnlyList<LogLine> BuildLog(string relationshipCode, IReadOnlyDictionary<string, bool> enabled, IEnumerable<Candidate> candidates)
    {
        var allowed = CategoriesFor(relationshipCode);
        return candidates.Where(c => allowed.Contains(c.Category)).Select(c =>
        {
            var on = IsLocked(c.Category) || !enabled.TryGetValue(c.Category, out var v) || v;
            return new LogLine(c.Category, c.Text, on, on ? "Would be sent." : "Not sent: you turned this off.");
        }).ToList();
    }
}
