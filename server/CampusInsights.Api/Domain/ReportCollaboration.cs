namespace CampusInsights.Api.Domain;

/// <summary>
/// Pure rules for report recipients and delivery (REP-004) and for recurring meeting packs (REP-007). Limits are starting values.
/// </summary>
public static class ReportCollaboration
{
    public const int MaxRecipients = 20;
    public const int MaxAgendaItems = 12;
    public const int MaxTitleLength = 160;
    public const int MaxNotesLength = 1000;

    public static readonly IReadOnlyList<string> Cadences = ["WEEKLY", "MONTHLY", "QUARTERLY"];

    /// <summary>The in-app views a meeting agenda item may open. A route outside this list is refused, so an agenda can never send someone off the app.</summary>
    public static readonly IReadOnlyList<string> AgendaRoutes =
    [
        "/", "/performance", "/finance", "/asset", "/facilities", "/marketing", "/procurement", "/development", "/partnerships", "/investor", "/legal", "/analysis", "/work", "/me/reports",
    ];

    /// <summary>One of the listed views, or a saved DataScope analysis by its id, which opens under each reader's own access.</summary>
    public static bool IsAgendaRoute(string route) =>
        AgendaRoutes.Contains(route, StringComparer.Ordinal)
        || (route.StartsWith(AnalysisRoute, StringComparison.Ordinal) && Guid.TryParseExact(route[AnalysisRoute.Length..], "D", out _));

    private const string AnalysisRoute = "/datascope/a/";

    public static bool IsCadence(string? code) => code is not null && Cadences.Contains(code, StringComparer.Ordinal);

    /// <summary>The meeting after <paramref name="from"/>: a week, a month or three months on. A month-end date clamps to the shorter month.</summary>
    public static DateOnly Next(string cadence, DateOnly from) => cadence switch
    {
        "WEEKLY" => from.AddDays(7),
        "MONTHLY" => from.AddMonths(1),
        "QUARTERLY" => from.AddMonths(3),
        _ => throw new ArgumentOutOfRangeException(nameof(cadence)),
    };

    /// <summary>The next meeting once one is held on <paramref name="heldOn"/>: the planned date moved on by the cadence until it falls after the day held, so a late meeting does not leave the next one in the past.</summary>
    public static DateOnly Roll(string cadence, DateOnly planned, DateOnly heldOn)
    {
        var next = Next(cadence, planned);
        // Stepping from the original date each time keeps a monthly meeting on its day (the 31st clamps, then returns).
        var n = 1;
        while (next <= heldOn && n < 520) { n++; next = cadence switch { "WEEKLY" => planned.AddDays(7 * n), "MONTHLY" => planned.AddMonths(n), _ => planned.AddMonths(3 * n) }; }
        return next;
    }

    public sealed record AgendaInput(string? Title, string? ViewRoute, bool HasReport);

    /// <summary>Why a pack cannot be saved, by field, or an empty map. Every agenda item needs a title and something to open: an in-app view, a report, or both.</summary>
    public static IReadOnlyDictionary<string, string> PackProblems(string? title, string? cadence, DateOnly? nextMeeting, IReadOnlyList<AgendaInput>? items, DateOnly today)
    {
        var e = new Dictionary<string, string>();
        var t = title?.Trim() ?? "";
        if (t.Length == 0 || t.Length > MaxTitleLength) e["title"] = $"Give a title of 1 to {MaxTitleLength} characters.";
        if (!IsCadence(cadence)) e["cadence"] = "Use WEEKLY, MONTHLY or QUARTERLY.";
        if (nextMeeting is not { } d) e["nextMeetingDate"] = "A date for the next meeting is required.";
        else if (d < today) e["nextMeetingDate"] = "The next meeting cannot be in the past.";
        if (items is null || items.Count == 0) e["items"] = "Add at least one agenda item.";
        else if (items.Count > MaxAgendaItems) e["items"] = $"At most {MaxAgendaItems} agenda items.";
        else
            for (var i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var it_title = it.Title?.Trim() ?? "";
                if (it_title.Length == 0 || it_title.Length > MaxTitleLength) { e["items"] = $"Item {i + 1} needs a title of 1 to {MaxTitleLength} characters."; break; }
                if (it.ViewRoute is { } r && !IsAgendaRoute(r)) { e["items"] = $"Item {i + 1} opens a view that is not available."; break; }
                if (it.ViewRoute is null && !it.HasReport) { e["items"] = $"Item {i + 1} needs a view or a report to open."; break; }
            }
        return e;
    }

    /// <summary>The delivery state shown for a queued job: waiting or running is QUEUED, finished is DELIVERED, failed is FAILED.</summary>
    public static string DeliveryStatus(string jobStatus) => jobStatus switch { "SUCCEEDED" => "DELIVERED", "FAILED" => "FAILED", _ => "QUEUED" };

    /// <summary>A recipient is approved by someone other than the person who asked for them and other than the recipient.</summary>
    public static bool MayApproveRecipient(long approverKey, long requesterKey, long recipientKey) => approverKey != requesterKey && approverKey != recipientKey;
}
