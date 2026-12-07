namespace CampusInsights.Api.Domain;

/// <summary>The allowed values and moves for exceptions and actions. Pure rules: no I/O, so they are tested directly.</summary>
public static class Lifecycle
{
    public const string Open = "OPEN";
    public const string InProgress = "IN_PROGRESS";
    public const string Resolved = "RESOLVED";
    public const string Dismissed = "DISMISSED";
    public const string Blocked = "BLOCKED";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";

    /// <summary>The kinds of exception a person can raise by hand: the seeded kinds plus OTHER. A rules engine (Phase 15a) may add kinds; the client mirrors this list in <c>workRules.ts</c>.</summary>
    public static readonly IReadOnlySet<string> ExceptionTypes = new HashSet<string>(StringComparer.Ordinal)
        { "LEASING_PACE", "FINANCIAL_VARIANCE", "RENEWAL", "UNIT_TURN", "UTILITY_ANOMALY", "DATA_QUALITY", "OTHER" };

    /// <summary>Severity and priority share one scale (the same CHECK constraint values in the schema).</summary>
    public static readonly IReadOnlySet<string> Levels = new HashSet<string>(StringComparer.Ordinal) { "LOW", "MEDIUM", "HIGH", "CRITICAL" };

    public static readonly IReadOnlySet<string> ExceptionStatuses = new HashSet<string>(StringComparer.Ordinal) { Open, InProgress, Resolved, Dismissed };
    public static readonly IReadOnlySet<string> ActionStatuses = new HashSet<string>(StringComparer.Ordinal) { Open, InProgress, Blocked, Completed, Cancelled };

    private static readonly IReadOnlyDictionary<string, string[]> ExceptionMoves = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        [Open] = [InProgress, Resolved, Dismissed],
        [InProgress] = [Open, Resolved, Dismissed],
        // Reopening is a move back to OPEN, recorded as its own audit event.
        [Resolved] = [Open],
        [Dismissed] = [Open],
    };

    private static readonly IReadOnlyDictionary<string, string[]> ActionMoves = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        [Open] = [InProgress, Blocked, Completed, Cancelled],
        [InProgress] = [Open, Blocked, Completed, Cancelled],
        [Blocked] = [Open, InProgress, Cancelled],
        [Completed] = [Open],
        [Cancelled] = [Open],
    };

    public static bool CanMoveException(string from, string to) => ExceptionMoves.TryGetValue(from, out var next) && next.Contains(to, StringComparer.Ordinal);
    public static bool CanMoveAction(string from, string to) => ActionMoves.TryGetValue(from, out var next) && next.Contains(to, StringComparer.Ordinal);

    public static bool IsReopen(string from, string to) => to == Open && (from is Resolved or Dismissed or Completed or Cancelled);
    public static bool ExceptionClosed(string status) => status is Resolved or Dismissed;
    public static bool ActionClosed(string status) => status is Completed or Cancelled;

    /// <summary>Overdue means open work with a due date before today (UTC). Closed work is never overdue.</summary>
    public static bool IsOverdue(string status, DateOnly? dueDate, DateOnly today) => !ActionClosed(status) && dueDate is { } d && d < today;
}
