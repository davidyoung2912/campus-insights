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
         "/work", "/pricing", "/collections", "/turns", "/maintenance", "/kpi", "/reviews"];

    /// <summary>A share is an in-app path from a fixed list of areas: never a host, a query string that could carry data, or a traversal.</summary>
    public static bool IsShareRoute(string? route)
    {
        if (route is null || route.Length is 0 or > 200 || route[0] != '/' || route.StartsWith("//", StringComparison.Ordinal)) return false;
        if (route.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '/' or '-')) || route.Contains("..", StringComparison.Ordinal)) return false;
        return SharePrefixes.Any(p => route == p || (p != "/" && route.StartsWith(p + "/", StringComparison.Ordinal)));
    }

    public static string ReasonText(string reason) => reason switch
    {
        "OVERDUE" => "overdue",
        "BLOCKED" => "blocked",
        "NEEDS_DECISION" => "needs a decision",
        "AT_RISK" => "at risk",
        _ => "escalated",
    };
}
