namespace CampusInsights.Api.Domain;

/// <summary>
/// What each relationship in the Campus apps may reach (CE4, docs/campus-ecosystem-plan.md). Pure and versioned, like the Campus Living stage catalogue: the server decides the tabs and
/// the pages, and the client only draws them (src/gates/constituents.test.ts keeps the client's words in step). A relationship that is not listed here has no access at all.
/// Home and Me are always reachable and are not listed. Starting values; change a row with the product owner.
/// </summary>
public sealed record ConstituentRelationshipRule(string Product, string Code, string Name, IReadOnlyList<string> Tabs, IReadOnlyDictionary<string, IReadOnlyList<string>> PageAccess);

public static class ConstituentCatalog
{
    public const int Version = 7;

    public static readonly IReadOnlyList<string> Products = ["family", "crew", "leasing", "connect"];

    /// <summary>The permission an app's endpoints need, held only by that app's access domain.</summary>
    public static string? PermissionFor(string product) => product switch
    {
        "family" => "FAMILY.USE", "crew" => "CREW.USE", "leasing" => "LEASING.USE", "connect" => "CONNECT.USE", _ => null,
    };

    /// <summary>The access domain an app's accounts belong to.</summary>
    public static string? DomainFor(string product) => product switch
    {
        "family" => AccessRules.Family, "crew" => AccessRules.Vendor, "leasing" => AccessRules.Prospect, "connect" => AccessRules.Connect, _ => null,
    };

    // R(product, code, name, "tab,tab", "tab=page|page") - one line per relationship so the client gate can read it.
    private static ConstituentRelationshipRule R(string product, string code, string name, string tabs, string pageAccess = "") =>
        new(product, code, name, tabs.Split(',', StringSplitOptions.RemoveEmptyEntries),
            pageAccess.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=')).ToDictionary(x => x[0], x => (IReadOnlyList<string>)x[1].Split('|')));

    public static readonly IReadOnlyList<ConstituentRelationshipRule> All =
    [
        R("family", "GUARANTOR", "Guarantor", "money,documents,move-in", "money=charges|pay"),
        R("family", "PAYER", "Authorized payer", "money"),
        R("family", "EMERGENCY", "Emergency contact", "move-in,contacts", "move-in=notices;contacts=emergency-contact-verification|emergency-notice-and-contact-preference-center"),
        // FAM5: offered by the resident, who decides what is shared (docs/campus-family-personas-plan.md). They hold none of the money, document or guarantor move-in tabs.
        R("family", "SUPPORTER", "Family supporter", "journey,resources,contact,sharing"),
        R("family", "DELEGATE", "Move-in delegate", "arrival,contacts,changes,pass"),
        R("crew", "ADMIN", "Vendor administrator", "jobs,turns,invoices"),
        R("crew", "DISPATCHER", "Dispatcher", "jobs,turns"),
        R("crew", "TECHNICIAN", "Field technician", "jobs,turns", "jobs=queue|detail|evidence;turns=schedule"),
        R("leasing", "VERIFIED", "Verified prospect", "tour,ask,apply"),
        R("leasing", "APPLICANT", "Applicant", "application,apply,ask"),
        R("leasing", "CO_APPLICANT", "Co-applicant", "application,ask", "application=applicant-identity-verification|personalized-application-checklist|secure-document-submission-and-tracking|application-status-timeline|missing-information-and-correction-loop|co-applicant-and-guarantor-invitation|electronic-signature-handoff|plain-language-terms-and-fee-explanation"),
        R("leasing", "GUARANTOR", "Guarantor", "application", "application=applicant-identity-verification|personalized-application-checklist|secure-document-submission-and-tracking|application-status-timeline|missing-information-and-correction-loop|co-applicant-and-guarantor-invitation|electronic-signature-handoff|plain-language-terms-and-fee-explanation"),
        R("leasing", "SUPPORTER", "Family supporter", "shared,costs,ask"),
        R("leasing", "CONSULTANT", "Leasing consultant", "leads,followup,desk,quality"),
        R("leasing", "TOUR_COORDINATOR", "Tour coordinator", "today,access,outcomes,closeout"),
        R("leasing", "LEASING_MANAGER", "Leasing manager", "funnel,team,offers,recovery"),
        R("leasing", "MARKETING_MANAGER", "Marketing manager", "content,campaigns,spend,audience"),
        // Campus Living's other personas (LVP1). Residents are not listed: their menu follows the lease stage (LivingStageCatalog).
        R("living", "ROOMMATE", "Roommate", "household,together,arrival,privacy"),
        R("living", "COMMUNITY_ASSISTANT", "Community assistant", "shift,events,field,handoff"),
        R("living", "COMMUNITY_MANAGER", "Community manager", "content,service,community,performance"),
        R("living", "FRONT_DESK", "Front desk coordinator", "desk,packages,requests,log"),
        R("connect", "DIRECTOR", "Housing director", "obligations,reports"),
        R("connect", "FACILITIES", "Facilities representative", "projects"),
    ];

    /// <summary>The leasing relationships held by staff (access domain LEASING_STAFF); every other leasing relationship belongs to a prospect.</summary>
    public static readonly IReadOnlySet<string> LeasingTeam = new HashSet<string>(StringComparer.Ordinal) { "CONSULTANT", "TOUR_COORDINATOR", "LEASING_MANAGER", "MARKETING_MANAGER" };

    /// <summary>The Campus Living relationships held by staff (access domain LIVING_STAFF); ROOMMATE belongs to the HOUSEHOLD domain.</summary>
    public static readonly IReadOnlySet<string> LivingTeam = new HashSet<string>(StringComparer.Ordinal) { "COMMUNITY_ASSISTANT", "COMMUNITY_MANAGER", "FRONT_DESK" };

    /// <summary>The prospect relationships that may use their own saved places, verification and application hand-off. A supporter and a co-applicant may not.</summary>
    public static readonly IReadOnlySet<string> LeasingOwnProspect = new HashSet<string>(StringComparer.Ordinal) { "VERIFIED", "APPLICANT" };

    public static ConstituentRelationshipRule? Find(string product, string code) =>
        All.FirstOrDefault(r => r.Product == product && string.Equals(r.Code, code, StringComparison.Ordinal));
}
