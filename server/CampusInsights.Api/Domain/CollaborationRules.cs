namespace CampusInsights.Api.Domain;

/// <summary>Pure rules for working an action together and for sending a colleague a link (expansion plan R1).</summary>
public static class CollaborationRules
{
    public const string General = "GENERAL";
    public const int MaxChecklistItems = 20;
    public const int MaxChecklistText = 200;
    public const int MaxMentions = 5;
    public const int MaxShareNote = 200;

    public static readonly IReadOnlySet<string> Kinds = new HashSet<string>(StringComparer.Ordinal) { General, "COLLECTIONS", "TURN", "PRICING", "MAINTENANCE", "VENDOR", "DATA" };
    public static readonly IReadOnlySet<string> ParticipantRoles = new HashSet<string>(StringComparer.Ordinal) { "HELPER", "WATCHER" };
    public static readonly IReadOnlySet<string> EscalationReasons = new HashSet<string>(StringComparer.Ordinal) { "OVERDUE", "BLOCKED", "NEEDS_DECISION", "AT_RISK" };

    /// <summary>An unfinished action this many days past its due date is escalated without anyone asking. Untuned starting value.</summary>
    public const int AutoEscalateDays = 14;
    public const string AutoEscalateReason = "more than 14 days overdue";

    /// <summary>Who an escalation goes to, when the property is in their scope.</summary>
    public static readonly IReadOnlyList<string> EscalationRoles = ["REGIONAL_MANAGER", "COO"];

    private static readonly string[] SharePrefixes =
        ["/", "/performance", "/finance", "/facilities", "/procurement", "/marketing", "/asset", "/development", "/partnerships", "/investor", "/legal", "/analysis",
         "/work", "/pricing", "/collections", "/turns", "/maintenance", "/kpi", "/reviews", "/datascope"];

    /// <summary>A share is an in-app path from a fixed list of areas: never a host, a query string that could carry data, or a traversal.</summary>
    public static bool IsShareRoute(string? route)
    {
        if (route is null || route.Length is 0 or > 200 || route[0] != '/' || route.StartsWith("//", StringComparison.Ordinal)) return false;
        if (route.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '/' or '-')) || route.Contains("..", StringComparison.Ordinal)) return false;
        return SharePrefixes.Any(p => route == p || (p != "/" && route.StartsWith(p + "/", StringComparison.Ordinal)));
    }

    /// <summary>The context a sent link may carry (ASK-04): the property, region, academic year and term the sender was looking at. Ids and codes only, never data.</summary>
    public static bool IsShareLink(string? link)
    {
        if (link is null || link.Length > MaxShareLink) return false;
        var mark = link.IndexOf('?');
        if (mark < 0) return IsShareRoute(link);
        if (!IsShareRoute(link[..mark])) return false;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in link[(mark + 1)..].Split('&'))
        {
            var parts = pair.Split('=');
            if (parts.Length != 2 || !seen.Add(parts[0])) return false;
            var good = parts[0] switch
            {
                "propertyId" or "regionId" or "academicYearId" => Guid.TryParseExact(parts[1], "D", out _),
                "termType" => parts[1] is "FALL" or "SPRING" or "SUMMER",
                _ => false,
            };
            if (!good) return false;
        }
        return true;
    }

    /// <summary>The property a link is about, from its context or its path; null when it names none.</summary>
    public static Guid? PropertyIn(string link)
    {
        var mark = link.IndexOf('?');
        if (mark >= 0)
            foreach (var pair in link[(mark + 1)..].Split('&'))
                if (pair.StartsWith("propertyId=", StringComparison.Ordinal) && Guid.TryParseExact(pair[11..], "D", out var id)) return id;
        var segments = (mark < 0 ? link : link[..mark]).Split('/', StringSplitOptions.RemoveEmptyEntries);
        var at = Array.IndexOf(segments, "properties");
        return at >= 0 && at + 1 < segments.Length && Guid.TryParseExact(segments[at + 1], "D", out var fromPath) ? fromPath : null;
    }

    /// <summary>The permission the area of a link needs, so the sender can be warned before sending (ASK-05). The page itself is still guarded by its own endpoints.</summary>
    public static string? PermissionFor(string link)
    {
        var area = link.Split('?')[0].Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return area switch
        {
            null => null,
            "finance" or "collections" or "procurement" => "FINANCE.READ",
            "facilities" or "turns" or "maintenance" => "OPERATIONS.READ",
            "marketing" => "LEASING.READ",
            "partnerships" => "PARTNER.READ",
            "investor" => "INVESTOR.READ",
            "legal" => "LEGAL.READ",
            _ => "PORTFOLIO.READ",
        };
    }

    public const int MaxShareLink = 300;

    public static string ReasonText(string reason) => reason switch
    {
        "OVERDUE" => "overdue",
        "BLOCKED" => "blocked",
        "NEEDS_DECISION" => "needs a decision",
        "AT_RISK" => "at risk",
        _ => "escalated",
    };
}
