namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Connect agreements and entitlements (CON1, docs/campus-ecosystem-plan.md section 9). Pure rules: the state of a partner's access under one agreement, which data
/// products and actions it permits, and what each partner role may see. Connect reads curated data products only, at the aggregation level the agreement names; nothing here
/// reaches the Insights Partnerships screens, which keep working from <c>app.fnAllowedAgreement</c>. Starting values are named constants and untuned.
/// </summary>
public static class ConnectRules
{
    public const int Version = 1;

    /// <summary>A review due within this many days is "review due soon". A starting value, untuned.</summary>
    public const int ReviewDueSoonDays = 30;

    /// <summary>After a review, the next one is due this many days later. A starting value, untuned.</summary>
    public const int ReviewIntervalDays = 180;

    public const string Active = "ACTIVE", Suspended = "SUSPENDED", Ended = "ENDED", ReviewDue = "REVIEW_DUE", ReviewOverdue = "REVIEW_OVERDUE";
    public const string LevelProperty = "PROPERTY", LevelAgreement = "AGREEMENT";

    public const string PropertySummary = "PROPERTY_SUMMARY", Scorecard = "SCORECARD", ReportPackage = "REPORT_PACKAGE", Obligations = "OBLIGATIONS",
        Milestones = "MILESTONES", EvidenceRoom = "EVIDENCE_ROOM", ResourceLinks = "RESOURCE_LINKS", EmergencyRelay = "EMERGENCY_RELAY";
    public const string View = "VIEW", Comment = "COMMENT", SubmitEvidence = "SUBMIT_EVIDENCE";

    public static readonly IReadOnlyList<string> DataProducts =
        [PropertySummary, Scorecard, ReportPackage, Obligations, Milestones, EvidenceRoom, ResourceLinks, EmergencyRelay];
    public static readonly IReadOnlyList<string> Actions = [View, Comment, SubmitEvidence];

    /// <summary>The kinds of data a partner never receives, whatever an agreement says (plan section 9; a gate test scans the Connect contracts for them in CON2).</summary>
    public static readonly IReadOnlyList<string> ExcludedData =
    [
        "Conduct logs", "Wellness or counselling data", "Academic or disciplinary records", "Resident rosters", "Internal financials outside the agreement",
        "Internal commentary or assistant conversations", "Free-text work-order notes",
    ];

    /// <summary>The statuses a person may set by hand. ENDED and the review states follow from dates.</summary>
    public static bool IsSettable(string? status) => status is Active or Suspended;

    public static string ProductTitle(string code) => code switch
    {
        PropertySummary => "Property summary", Scorecard => "Scorecard", ReportPackage => "Reporting packages", Obligations => "Obligations",
        Milestones => "Milestones", EvidenceRoom => "Evidence room", ResourceLinks => "Resource links", EmergencyRelay => "Emergency notices relayed", _ => code,
    };

    public static string ActionTitle(string code) => code switch { View => "View", Comment => "Comment", SubmitEvidence => "Submit evidence", _ => code };

    public static string LevelTitle(string code) => code switch
    {
        LevelProperty => "One property at a time", LevelAgreement => "The agreement as a whole", _ => code,
    };

    public static string StateLabel(string state) => state switch
    {
        Active => "In force", ReviewDue => "Review due soon", ReviewOverdue => "Review overdue", Suspended => "Suspended", Ended => "Ended", _ => state,
    };

    /// <summary>Whether a data product can carry an action. Everything can be viewed; only some can be commented on or take evidence.</summary>
    public static bool IsValidPair(string product, string action) => action switch
    {
        View => DataProducts.Contains(product),
        Comment => product is Scorecard or ReportPackage or Obligations or Milestones or EvidenceRoom,
        SubmitEvidence => product is Obligations or Milestones or EvidenceRoom,
        _ => false,
    };

    /// <summary>
    /// The state of one agreement's access: suspended by hand, ended (an entitlement end date or the agreement's own end date has passed), review overdue (the next review date
    /// is before today), review due soon (within <see cref="ReviewDueSoonDays"/> days) or in force.
    /// </summary>
    public static string State(string storedStatus, DateOnly? entitlementEnd, DateOnly? agreementEnd, DateOnly nextReview, DateOnly today)
    {
        if (storedStatus == Suspended) return Suspended;
        if ((entitlementEnd is { } e && e < today) || (agreementEnd is { } a && a < today)) return Ended;
        if (nextReview < today) return ReviewOverdue;
        return nextReview.DayNumber - today.DayNumber <= ReviewDueSoonDays ? ReviewDue : Active;
    }

    /// <summary>Access is in force while the agreement is active or its review is only due soon. An overdue review, a suspension or an end gives no access.</summary>
    public static bool InForce(string state) => state is Active or ReviewDue;

    /// <summary>Why access is not in force, in plain words, or none.</summary>
    public static string? Reason(string state) => state switch
    {
        Suspended => "Access under this agreement is suspended, so nothing from it is shown.",
        Ended => "This agreement's access has ended, so nothing from it is shown.",
        ReviewOverdue => "The access review for this agreement is overdue, so nothing from it is shown until it is reviewed.",
        _ => null,
    };

    /// <summary>Whether the agreement permits this product and action right now.</summary>
    public static bool Permits(string state, IEnumerable<(string Product, string Action)> entitlements, string product, string action) =>
        InForce(state) && IsValidPair(product, action) && entitlements.Contains((product, action));

    /// <summary>
    /// What a partner role may see of the agreement's data products. A housing director sees every product the agreement permits; a facilities representative sees only the
    /// project side (milestones, evidence, links and emergency notices). A role that is not listed sees nothing.
    /// </summary>
    public static bool RoleCanSee(string roleCode, string product) => roleCode switch
    {
        "DIRECTOR" => DataProducts.Contains(product),
        "FACILITIES" => product is Milestones or EvidenceRoom or ResourceLinks or EmergencyRelay,
        _ => false,
    };

    public static DateOnly NextReviewAfter(DateOnly reviewedOn) => reviewedOn.AddDays(ReviewIntervalDays);
}
