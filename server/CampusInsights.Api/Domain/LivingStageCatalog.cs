namespace CampusInsights.Api.Domain;

/// <summary>A page under a tab. <see cref="Preview"/> pages are read-only previews drawn in CL3; the rest are planned and listed so the navigation contract is complete.</summary>
public sealed record LivingPageConfig(string Key, string Label, string Route, bool Preview);

/// <summary>A tab in the phone bar and the left rail. <see cref="Area"/> is one of the client's colour areas (blue, teal, pink, gold, plum).</summary>
public sealed record LivingTabConfig(string Key, string Label, string Route, string Area, IReadOnlyList<LivingPageConfig> Pages);

public sealed record LivingStageConfig(string Code, string Label, string Summary, IReadOnlyList<LivingTabConfig> Tabs);

/// <summary>
/// The navigation for each lease phase (Campus Living plan section 4.5), pure and versioned like <see cref="WorkspaceCatalog"/>: Home, up to three phase tabs, then Me, so the phone bar never
/// exceeds five. Keys and routes are a contract with the client's icon and route maps; <c>src/gates/living.test.ts</c> checks them once the client lands.
/// </summary>
public static class LivingStageCatalog
{
    public const int Version = 1;

    public const string HomeRoute = "/living";
    public const string MeRoute = "/living/me";

    private static LivingPageConfig P(string stage, string tab, string key, string label, bool preview = false, bool landing = false) =>
        new(key, label, landing ? $"/living/{stage}/{tab}" : $"/living/{stage}/{tab}/{key}", preview);

    private static LivingTabConfig T(string stage, string tab, string label, string area, params LivingPageConfig[] pages) =>
        new($"{stage}-{tab}", label, $"/living/{stage}/{tab}", area, pages);

    public static readonly IReadOnlyList<LivingStageConfig> Stages =
    [
        new(LivingStages.PreArrival, "Pre-Arrival", "Almost home",
        [
            T("pre-arrival", "get-ready", "Get Ready", "gold", P("pre-arrival", "get-ready", "readiness", "Readiness checklist", false, true), P("pre-arrival", "get-ready", "documents", "Documents and signatures"), P("pre-arrival", "get-ready", "insurance", "Insurance and guarantor")),
            T("pre-arrival", "roommates", "Roommates", "pink", P("pre-arrival", "roommates", "introductions", "Roommate introductions", false, true), P("pre-arrival", "roommates", "packing", "Shared packing list")),
            T("pre-arrival", "arrival", "Arrival", "teal", P("pre-arrival", "arrival", "move-in-slot", "Move-in slot", false, true), P("pre-arrival", "arrival", "fast-pass", "Fast-pass"), P("pre-arrival", "arrival", "parking", "Parking"), P("pre-arrival", "arrival", "countdown", "Countdown")),
        ]),
        new(LivingStages.MoveIn, "Move-In", "Welcome in",
        [
            T("move-in", "inspect", "Inspect", "teal", P("move-in", "inspect", "inspection", "Photo inspection", false, true)),
            T("move-in", "settle-in", "Settle In", "gold", P("move-in", "settle-in", "first-48-hours", "First 48 hours", false, true), P("move-in", "settle-in", "pulse", "Settled in?")),
            T("move-in", "access", "Access", "plum", P("move-in", "access", "keys", "Keys and door access", false, true), P("move-in", "access", "contacts", "Building contacts")),
        ]),
        new(LivingStages.Daily, "Daily Routine", "Tap. Solve. Relax.",
        [
            T("daily", "pay", "Pay", "gold", P("daily", "pay", "balance", "Balance and ledger", true, true)),
            T("daily", "fix", "Fix", "teal", P("daily", "fix", "report", "Report a problem", false, true), P("daily", "fix", "track", "Track a request"), P("daily", "fix", "rate", "Rate a repair")),
            T("daily", "building", "Building", "pink", P("daily", "building", "packages", "Packages", false, true), P("daily", "building", "guests", "Guest passes"), P("daily", "building", "amenities", "Amenity booking")),
        ]),
        new(LivingStages.Community, "Community", "Find your people",
        [
            T("community", "events", "Events", "pink", P("community", "events", "events", "Events and RSVP", true, true)),
            T("community", "roommates", "Roommates", "plum", P("community", "roommates", "agreement", "Roommate agreement", false, true), P("community", "roommates", "chores", "Chores"), P("community", "roommates", "bills", "Bill split")),
            T("community", "neighbours", "Neighbours", "teal", P("community", "neighbours", "announcements", "Announcements", false, true), P("community", "neighbours", "board", "Board"), P("community", "neighbours", "clubs", "Clubs")),
        ]),
        new(LivingStages.Renewal, "Renewal", "Stay, switch or go",
        [
            T("renewal", "offer", "Offer", "gold", P("renewal", "offer", "your-offer", "Your offer", true, true)),
            T("renewal", "group", "Group", "pink", P("renewal", "group", "sync", "Roommate group sync", false, true)),
            T("renewal", "compare", "Compare", "teal", P("renewal", "compare", "options", "Stay, transfer or upgrade", false, true)),
        ]),
        new(LivingStages.MoveOut, "Move-Out", "Leave it right",
        [
            T("move-out", "checklist", "Checklist", "plum", P("move-out", "checklist", "self-audit", "Self-audit and key return", true, true)),
            T("move-out", "deposit", "Deposit", "gold", P("move-out", "deposit", "tracker", "Deposit tracker", false, true), P("move-out", "deposit", "forwarding", "Forwarding address")),
            T("move-out", "wrap-up", "Wrap Up", "teal", P("move-out", "wrap-up", "donations", "Donation drop-off", false, true), P("move-out", "wrap-up", "final-bills", "Final bills"), P("move-out", "wrap-up", "farewell", "Farewell")),
        ]),
    ];

    /// <summary>Pages that work end to end (CL8 onward). Everything else is a read-only preview or planned. A page key is unique across phases.</summary>
    public static readonly IReadOnlySet<string> LivePages = new HashSet<string>
    {
        "readiness", "documents", "insurance", "move-in-slot", "fast-pass", "parking", "countdown",
        "inspection", "first-48-hours", "pulse", "keys", "contacts",
        "balance", "report", "track", "rate", "packages", "guests", "amenities",
        "introductions", "agreement", "chores",
        "events", "announcements", "board", "clubs", "packing", "bills",
        "your-offer", "sync", "options",
        "self-audit", "tracker", "forwarding", "donations", "final-bills", "farewell",
    };

    public static string Availability(LivingPageConfig page) => LivePages.Contains(page.Key) ? "LIVE" : page.Preview ? "PREVIEW" : "PLANNED";

    public static LivingStageConfig For(string stage) => Stages.Single(s => s.Code == stage);

    /// <summary>Home, the phase's tabs, then Me.</summary>
    public static IReadOnlyList<LivingTabConfig> TabsFor(string stage) =>
    [
        new("home", "Home", HomeRoute, "blue", []),
        .. For(stage).Tabs,
        new("me", "Me", MeRoute, "plum", []),
    ];
}
