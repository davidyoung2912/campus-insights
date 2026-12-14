namespace CampusInsights.Api.Domain;

/// <summary>One page the person visited just before the question, with the section they last had in view there. Codes only.</summary>
public sealed record WinstonTrailEntry(string PageCode, string? SectionId);

/// <summary>
/// The activity trail (docs/winston-context-plan.md, W2): the last few pages and sections the person visited, kept in the browser's memory and sent only with a question. The server
/// keeps what it can check against its own catalogue and registry and drops the rest, so a trail can name nothing but places Winston knows. It is told to the model as product text built
/// from titles, used to rank the places Winston points to (somewhere just visited goes last) and shown to the person. It never widens scope or permission.
/// </summary>
public static class WinstonTrailRules
{
    /// <summary>Starting values, untuned: how many earlier pages count, and how many entries are read before the request is refused as malformed.</summary>
    public const int MaxEntries = 5;
    public const int MaxSent = 10;

    /// <summary>
    /// The entries the server will use, oldest first, or a plain message for a 422 when far more were sent than a client ever sends. An unknown or not-permitted page is dropped, an
    /// unknown section is cleared, a repeat of the entry before it is dropped, and only the last <see cref="MaxEntries"/> are kept.
    /// </summary>
    public static (IReadOnlyList<WinstonTrailEntry> Trail, string? Problem) Check(IReadOnlyList<(string? PageCode, string? SectionId)>? sent, IReadOnlySet<string> permissions)
    {
        if (sent is null || sent.Count == 0) return ([], null);
        if (sent.Count > MaxSent) return ([], "That list of recent pages is too long.");
        List<WinstonTrailEntry> kept = [];
        foreach (var (rawPage, rawSection) in sent)
        {
            var page = rawPage?.Trim();
            if (string.IsNullOrEmpty(page) || page.Length > WinstonPageRules.MaxKeyChars || !WinstonPageCatalogue.TryGet(page, out var p) || p is null || !p.Permissions.All(permissions.Contains)) continue;
            var section = WinstonDestinations.HasSection(page, rawSection?.Trim()) ? rawSection!.Trim() : null;
            var entry = new WinstonTrailEntry(page, section);
            if (kept.Count > 0 && kept[^1] == entry) continue;
            kept.Add(entry);
        }
        return (kept.Count > MaxEntries ? kept.GetRange(kept.Count - MaxEntries, MaxEntries) : kept, null);
    }

    /// <summary>"Receivables › Aging" for one entry: the page title and, when there is one, the section title. Built from the catalogue, never from the request.</summary>
    public static string Label(WinstonTrailEntry e)
    {
        var title = WinstonPageCatalogue.TryGet(e.PageCode, out var p) && p is not null ? p.Title : e.PageCode;
        return WinstonDestinations.TitleOf(e.PageCode, e.SectionId) is { } s ? $"{title} › {s}" : title;
    }

    /// <summary>The trail in words, oldest first, or null when there is none.</summary>
    public static string? Describe(IReadOnlyList<WinstonTrailEntry>? trail) => trail is null || trail.Count == 0 ? null : string.Join(", ", trail.Select(Label));

    /// <summary>
    /// Model-named links in the order they should be offered: places the person has not just visited first, the rest after, each group in its own order. A link is "just visited" when its
    /// route is the route of a trail entry, or, for an entry with no section, when it is a section of that page.
    /// </summary>
    public static IReadOnlyList<WinstonLink> Prefer(IReadOnlyList<WinstonLink> links, IReadOnlyList<WinstonTrailEntry>? trail, IReadOnlySet<string> permissions, Guid? propertyId)
    {
        if (trail is null || trail.Count == 0 || links.Count < 2) return links;
        HashSet<string> exact = [];
        HashSet<string> pages = [];
        foreach (var e in trail)
        {
            if (WinstonDestinations.Route(e.PageCode, e.SectionId, permissions, propertyId) is { } r) exact.Add(r);
            if (e.SectionId is null && WinstonDestinations.Route(e.PageCode, null, permissions, propertyId) is { } pr) pages.Add(pr);
        }
        bool Visited(WinstonLink l) => exact.Contains(l.Route) || pages.Contains(l.Route.Split('#')[0]);
        return links.OrderBy(l => Visited(l) ? 1 : 0).ToList();
    }
}
