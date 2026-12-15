namespace CampusInsights.Api.Domain;

/// <summary>
/// What each relationship in the Campus apps may reach (CE4, docs/campus-ecosystem-plan.md). Pure and versioned, like the Campus Living stage catalogue: the server decides the tabs and
/// the pages, and the client only draws them (src/gates/constituents.test.ts keeps the client's words in step). A relationship that is not listed here has no access at all.
/// Home and Me are always reachable and are not listed. Starting values; change a row with the product owner.
/// </summary>
public sealed record ConstituentRelationshipRule(string Product, string Code, string Name, IReadOnlyList<string> Tabs, IReadOnlyDictionary<string, IReadOnlyList<string>> PageAccess);

public static class ConstituentCatalog
{
    public const int Version = 1;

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
        R("family", "GUARANTOR", "Guarantor", "money,documents,move-in"),
        R("family", "PAYER", "Authorized payer", "money"),
        R("family", "EMERGENCY", "Emergency contact", "move-in", "move-in=notices"),
        R("crew", "ADMIN", "Vendor administrator", "jobs,turns,invoices"),
        R("crew", "DISPATCHER", "Dispatcher", "jobs,turns"),
        R("crew", "TECHNICIAN", "Field technician", "jobs,turns", "jobs=queue|detail|evidence;turns=schedule"),
        R("leasing", "VERIFIED", "Verified prospect", "tour,ask,apply"),
        R("connect", "DIRECTOR", "Housing director", "obligations,reports"),
        R("connect", "FACILITIES", "Facilities representative", "projects"),
    ];

    public static ConstituentRelationshipRule? Find(string product, string code) =>
        All.FirstOrDefault(r => r.Product == product && string.Equals(r.Code, code, StringComparison.Ordinal));
}
