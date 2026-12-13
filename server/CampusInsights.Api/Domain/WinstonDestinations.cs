using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>One place in the app Winston can send a person: a page, or a headed section of a page. Product text only.</summary>
public sealed record WinstonDestination(string PageKey, string? SectionId, string AnchorPage, string Title, string[] Keywords)
{
    /// <summary>The code Winston and the client use: the page key, then the section id.</summary>
    public string Code => SectionId is null ? PageKey : $"{PageKey}/{SectionId}";
}

/// <summary>A link beside an answer. The route is built here from the registry, never taken from the model or from the client.</summary>
public sealed record WinstonLink(string Label, string Route, string Kind);

/// <summary>
/// The registry of places Winston can point to (navigation plan N1 to N3). Page keys are the Winston page catalogue's; section ids and anchor pages are the ones the client's
/// page sections use (<c>shared/sections</c>), so a link opens and scrolls to the section. A test in the front end keeps the two in step; section ids are a contract: renaming one
/// breaks saved links. A route is built only here: a registry entry, the catalogue's route pattern, a validated public id or metric code, and the person's permissions.
/// </summary>
public static class WinstonDestinations
{
    public const int Version = 1;

    private static WinstonDestination S(string page, string section, string anchor, string title, params string[] keywords) => new(page, section, anchor, title, keywords);

    public static readonly IReadOnlyList<WinstonDestination> All =
    [
        S("performance", "overview", "leasing", "Summary", "headline", "kpis"),
        S("performance", "pace", "leasing", "Leasing pace", "pace", "velocity", "target"),
        S("performance", "funnel", "leasing", "Funnel and applications", "funnel", "applications", "tours", "leads"),
        S("performance", "occupancy", "leasing", "Occupancy", "occupancy", "vacancy", "leased"),
        S("performance", "renewals", "leasing", "Renewals and rent", "renewals", "rent", "retention"),
        S("performance", "scenarios", "leasing", "Scenarios to try", "scenario", "what if", "whatif"),
        S("property", "overview", "property", "Summary", "headline", "kpis"),
        S("property", "pace", "property", "Leasing pace and funnel", "pace", "funnel"),
        S("property", "occupancy", "property", "Occupancy and beds", "occupancy", "beds", "inventory"),
        S("finance", "overview", "finance", "Summary", "headline", "kpis"),
        S("finance", "variance", "finance", "Variance and profit and loss", "variance", "noi", "budget", "bridge", "p&l"),
        S("finance", "properties", "finance", "Properties and accounts", "properties", "accounts", "ranking"),
        S("finance", "receivables", "finance", "Receivables and cash", "receivables", "aging", "cash", "collections forecast"),
        S("finance", "forecast", "finance", "Forecast quality", "forecast", "accuracy", "wape"),
        S("finance", "scenarios", "finance", "Scenarios to try", "scenario", "what if", "whatif"),
        S("asset", "overview", "asset", "Summary", "headline", "kpis"),
        S("asset", "watchlist", "asset", "Watchlist", "watchlist", "flagged", "watch"),
        S("asset", "investment", "asset", "Investment and returns", "investment", "returns", "underwriting", "capital"),
        S("asset", "scenarios", "asset", "Scenarios to try", "scenario", "what if", "whatif"),
        S("facilities", "overview", "facilities", "Summary", "headline", "kpis"),
        S("facilities", "backlog", "facilities", "Work-order backlog", "backlog", "work orders", "overdue", "age"),
        S("facilities", "properties", "facilities", "By property", "properties", "by property"),
        S("facilities", "scenarios", "facilities", "Scenarios to try", "scenario", "what if", "whatif"),
        S("marketing", "overview", "marketing", "Summary", "headline", "kpis"),
        S("marketing", "channels", "marketing", "Channels", "channels", "spend", "cost", "attribution"),
        S("marketing", "scenarios", "marketing", "Scenarios to try", "scenario", "what if", "whatif"),
        S("procurement", "overview", "procurement", "Summary", "headline", "kpis"),
        S("procurement", "vendors", "procurement", "Vendors", "vendors", "suppliers", "spend"),
        S("procurement", "expenses", "procurement", "Property expenses", "expenses", "costs"),
        S("procurement", "scenarios", "procurement", "Scenarios to try", "scenario", "what if", "whatif"),
        S("home", "today", "home", "Needs you today", "briefing", "tasks", "today", "quick tasks"),
        S("home", "board", "home", "My widgets", "widgets", "board", "arrange"),
        S("home", "scenarios", "home", "Scenarios to try", "scenario", "what if", "whatif"),
        S("data-health", "datasets", "data-health", "Datasets and refreshes", "datasets", "refresh", "freshness", "feeds"),
        S("data-health", "quality", "data-health", "Quality and certification", "quality", "certification", "failing", "rules"),
        S("data-health", "rules", "data-health", "Exception rules", "exception rules", "rules", "thresholds"),
        S("data-health", "demo", "data-health", "Demonstration and usage", "demonstration", "usage", "winston use"),
        S("governance", "notices", "governance", "Service notices", "notices", "outage", "banner"),
        S("governance", "ownership", "governance", "Ownership, freshness and review", "ownership", "owners", "freshness", "review calendar"),
        S("governance", "definitions", "governance", "Assumptions and lineage", "assumptions", "lineage", "definitions"),
        S("governance", "integrations", "governance", "Integrations and mappings", "integrations", "mappings", "contracts"),
        S("governance", "scorecard", "governance", "Quality scorecard", "scorecard", "governance score"),
        S("access", "requests", "access", "Requests and delegations", "requests", "delegation", "delegate"),
        S("access", "review", "access", "Access review and approvals", "access review", "approvals", "inactive", "expiring"),
        S("access", "domains", "access", "Access domains", "domains", "employee", "investor"),
        S("reports", "views", "reports", "Saved views", "saved views", "views"),
        S("reports", "reports", "reports", "My reports and exports", "reports", "exports", "downloads"),
        S("reports", "approvals", "reports", "Waiting for your approval", "report approvals", "approve"),
        S("pricing", "position", "pricing", "Rates and market position", "rates", "market", "position", "comps"),
        S("pricing", "changes", "pricing", "Rate changes", "rate changes", "changes"),
        S("pricing", "concessions", "pricing", "Concessions", "concessions", "incentives"),
        S("collections", "balances", "collections", "Balances", "balances", "receivable", "owed"),
        S("collections", "writeoffs", "collections", "Write-offs waiting", "write-offs", "writeoffs", "bad debt"),
        S("collections", "chase", "collections", "Accounts to chase", "chase", "accounts", "behind", "delinquent"),
        S("collections", "movement", "collections", "Balance movement", "movement", "trend"),
        S("maintenance", "overview", "maintenance", "Summary", "headline", "kpis"),
        S("maintenance", "queue", "maintenance", "Triage queue", "triage", "queue", "work orders"),
        S("maintenance", "preventive", "maintenance", "Preventive visits due", "preventive", "visits", "inspections"),
        S("maintenance", "equipment", "maintenance", "Equipment and repairs", "equipment", "repairs", "replace"),
        S("analysis", "baseline", "analysis", "Baseline forecast", "baseline", "forecast", "projection"),
        S("analysis", "versions", "analysis", "Forecast versions", "versions", "published", "draft"),
        S("analysis", "accuracy", "analysis", "Accuracy", "accuracy", "backtest", "wape"),
        S("analysis", "scenarios", "analysis", "Scenarios", "scenario", "what if", "whatif"),
        S("property-structure", "overview", "structure", "Overview and lifecycle", "lifecycle", "overview"),
        S("property-structure", "parties", "structure", "Parties and sites", "parties", "sites", "legal entity"),
        S("property-structure", "targets", "structure", "Annual targets", "targets", "annual targets"),
        S("property-structure", "records", "structure", "Contacts and document records", "contacts", "documents"),
        S("property-structure", "notes", "structure", "Notes", "notes"),
        S("kpi", "overview", "kpi", "Where it stands", "stands", "current"),
        S("kpi", "properties", "kpi", "By property, worst first", "by property", "worst"),
        S("kpi", "meaning", "kpi", "What it means", "meaning", "definition", "formula"),
        S("kpi", "work", "kpi", "Exceptions and actions", "exceptions", "actions"),
    ];

    private static readonly Dictionary<string, WinstonDestination> ByCode = All.ToDictionary(d => d.Code, StringComparer.Ordinal);

    /// <summary>Pages with their own sectioned layout; a page here can also be linked to without a section.</summary>
    public static IReadOnlyList<string> PageKeys => All.Select(d => d.PageKey).Distinct().ToList();

    public static bool TryGet(string code, out WinstonDestination? destination) => ByCode.TryGetValue(code, out destination);

    /// <summary>True when the page has a section with this id. Used to accept a section the client says is in view; an unknown one is ignored, not an error.</summary>
    public static bool HasSection(string pageKey, string? sectionId) => !string.IsNullOrEmpty(sectionId) && ByCode.ContainsKey($"{pageKey}/{sectionId}");

    public static string? TitleOf(string pageKey, string? sectionId) => sectionId is not null && ByCode.TryGetValue($"{pageKey}/{sectionId}", out var d) ? d.Title : null;

    private static readonly Regex MetricCode = new("^[A-Z]{2,5}-[0-9]{3}$", RegexOptions.Compiled);

    /// <summary>
    /// The in-app route for a page and optional section, or null when the person lacks the page's permissions, the page or section is unknown, or the page needs an id that was
    /// not given. Only a public property id and a registry metric code can fill a route parameter; anything else leaves it out. The result holds only letters, digits, dashes,
    /// slashes and one fragment, never a query from outside.
    /// </summary>
    public static string? Route(string pageKey, string? sectionId, IReadOnlySet<string> permissions, Guid? propertyId = null, string? metricCode = null)
    {
        if (!WinstonPageCatalogue.TryGet(pageKey, out var page) || page is null || !page.Permissions.All(permissions.Contains)) return null;
        WinstonDestination? d = null;
        if (sectionId is not null && !ByCode.TryGetValue($"{pageKey}/{sectionId}", out d)) return null;
        var route = page.Route;
        if (route.Contains(":propertyId")) { if (propertyId is not { } id || id == Guid.Empty) return null; route = route.Replace(":propertyId", id.ToString("D")); }
        if (route.Contains(":metricCode")) { if (metricCode is null || !MetricCode.IsMatch(metricCode)) return null; route = route.Replace(":metricCode", metricCode); }
        if (route.Contains(':')) return null;
        return d is null ? route : $"{route}#sect-{d.AnchorPage}-{d.SectionId}";
    }

    public static string LabelOf(WinstonDestination d) => d.SectionId is null ? PageTitle(d.PageKey) : $"{PageTitle(d.PageKey)} › {d.Title}";

    private static string PageTitle(string key) => WinstonPageCatalogue.TryGet(key, out var p) && p is not null ? p.Title : key;

    /// <summary>Every destination with a fixed route this person may open, for the client's matcher and the page's list of sections.</summary>
    public static IReadOnlyList<(WinstonDestination Destination, string Route)> Openable(IReadOnlySet<string> permissions) =>
        All.Select(d => (Destination: d, Route: Route(d.PageKey, d.SectionId, permissions))).Where(x => x.Route is not null).Select(x => (x.Destination, x.Route!)).ToList();

    private static readonly Regex Marker = new(@"\[\[go:([a-z0-9-]+(?:/[a-z0-9-]+)?)\]\]", RegexOptions.Compiled);

    public const int MaxLinks = 5;

    /// <summary>
    /// Replaces each <c>[[go:page/section]]</c> marker in the model's text with the destination's plain label and returns the links for the ones the person may open. A marker that
    /// is not in the registry, or not permitted, is removed and gives no link: the model cannot make a route.
    /// </summary>
    public static (string Text, IReadOnlyList<WinstonLink> Links) Resolve(string text, IReadOnlySet<string> permissions, Guid? propertyId = null)
    {
        List<WinstonLink> links = [];
        var clean = Marker.Replace(text, m =>
        {
            var code = m.Groups[1].Value;
            var key = code.Split('/')[0];
            var section = code.Contains('/') ? code.Split('/')[1] : null;
            var route = Route(key, section, permissions, propertyId);
            if (route is null) return "";
            var label = section is not null && ByCode.TryGetValue(code, out var d) ? LabelOf(d) : PageTitle(key);
            if (links.All(l => l.Route != route) && links.Count < MaxLinks) links.Add(new WinstonLink(label, route, section is null ? "PAGE" : "SECTION"));
            return label;
        });
        return (Regex.Replace(clean, @"[ \t]{2,}", " "), links);
    }

    private static readonly Regex Ask = new(@"^(?:please |can you |could you |winston,? )*(?:go to|take me to|jump to|navigate to|open|show me|bring me to|where (?:is|are|do i (?:find|see))|find)\s+(?:the |my |a )?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly HashSet<string> Stop = new(["the", "my", "a", "an", "page", "section", "screen", "tab", "me", "to", "of", "on", "for", "in"], StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// "Take me to receivables": the destinations a navigation request names. Only a request that starts with a navigation phrase counts, so a question about a figure is not a
    /// navigation. Every remaining word must appear in the destination's page title, section title or keywords; the best few come first. Permission-filtered.
    /// </summary>
    public static IReadOnlyList<WinstonLink> Match(string? question, IReadOnlySet<string> permissions, Guid? propertyId = null, int max = 3)
    {
        if (string.IsNullOrWhiteSpace(question)) return [];
        var q = question.Trim().TrimEnd('?', '.', '!');
        var m = Ask.Match(q);
        if (!m.Success) return [];
        var words = q[m.Length..].Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Where(w => !Stop.Contains(w)).Select(w => w.ToLowerInvariant()).ToList();
        if (words.Count == 0 || words.Count > 6) return [];
        return All
            .Select(d => (D: d, Hay: $"{PageTitle(d.PageKey)} {d.Title} {string.Join(' ', d.Keywords)}".ToLowerInvariant()))
            .Where(x => words.All(w => x.Hay.Contains(w)))
            .Select(x => (x.D, Score: words.Count(w => x.D.Title.ToLowerInvariant().Contains(w)) * 2 + words.Count(w => PageTitle(x.D.PageKey).ToLowerInvariant().Contains(w))))
            .OrderByDescending(x => x.Score)
            .Select(x => (x.D, Route: Route(x.D.PageKey, x.D.SectionId, permissions, propertyId)))
            .Where(x => x.Route is not null)
            .Take(max)
            .Select(x => new WinstonLink(LabelOf(x.D), x.Route!, "SECTION"))
            .ToList();
    }

    /// <summary>The codes a person may use in a marker, for the model's turn: only places they can open.</summary>
    public static IReadOnlyList<string> CodesFor(IReadOnlySet<string> permissions) => Openable(permissions).Select(x => x.Destination.Code).ToList();
}
