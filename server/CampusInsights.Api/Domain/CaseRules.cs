namespace CampusInsights.Api.Domain;

/// <summary>A starting point for a case (CAS-07). The person opening it can change the title and the people.</summary>
public sealed record CaseTemplate(string Code, string Label, string Title, IReadOnlyList<string> Duties);

/// <summary>Cases, blockers and questions on figures (collaboration C3: CAS, BLK, ASK). Pure checks; a problem method returns the problem, or null.</summary>
public static class CaseRules
{
    public const string Spotted = "SPOTTED";
    public const string Diagnosing = "DIAGNOSING";
    public const string Deciding = "DECIDING";
    public const string Doing = "DOING";
    public const string Checking = "CHECKING";
    public const string Closed = "CLOSED";

    public static readonly IReadOnlyList<string> Stages = [Spotted, Diagnosing, Deciding, Doing, Checking, Closed];
    public static readonly IReadOnlyList<string> Outcomes = ["FIXED", "IMPROVED", "NO_CHANGE", "NOT_A_PROBLEM"];
    public static readonly IReadOnlyList<string> Sources = ["SCRATCH", "EXCEPTION", "FINDING", "ACTION", "REVIEW", "FIGURE"];
    public static readonly IReadOnlyList<string> LinkTypes =
        [ThreadSubjects.Exception, ThreadSubjects.Finding, ThreadSubjects.Action, ThreadSubjects.Review, ThreadSubjects.Note, ThreadSubjects.CrewJob];

    /// <summary>Starting values, untuned.</summary>
    public const int MaxTitle = 160, MaxStands = 500, MaxCause = 500, MaxBasis = 200, MaxLinks = 40, MaxParticipants = 20;
    public const decimal MaxStake = 1_000_000_000_000m;

    public static readonly IReadOnlyList<CaseTemplate> Templates =
    [
        new("SLOW_FUNNEL", "Slow leasing funnel", "Leasing is behind pace", ["LEASING", "COMMUNITY"]),
        new("LATE_TURNS", "Late turns", "Turns are running late", ["TURNS", "MAINTENANCE", "LEASING"]),
        new("OVERRUN", "Spending overrun", "Spending is over budget", ["CLOSE", "VENDOR"]),
        new("RENEWAL_SLIDE", "Renewals sliding", "Renewals are slipping", ["RENEWALS", "COMMUNITY"]),
        new("UTILITY_SPIKE", "Utility spike", "Utility use has jumped", ["UTILITIES", "MAINTENANCE"]),
        new("OBLIGATION_AT_RISK", "Obligation at risk", "A university obligation is at risk", ["PARTNER"]),
        new("PROJECT_OVERRUN", "Project overrun", "A capital project is over", ["PROJECT", "CLOSE"]),
        new("REPEAT_REPAIR", "Repeat repair", "The same repair keeps coming back", ["MAINTENANCE", "VENDOR"]),
    ];

    public static string? Text(string? text, int max) => text?.Trim() is { Length: > 0 } t && t.Length <= max ? t : null;

    /// <summary>From deciding on there is a stated cause or "unknown"; closing needs an outcome (CAS-03).</summary>
    public static string? StageProblem(string from, string? to, bool hasCause, bool causeUnknown, string? outcome) =>
        to is null || !Stages.Contains(to) ? "Choose a stage from the list."
        : to == from ? "The case is already at that stage."
        : IndexOf(to) >= IndexOf(Deciding) && !hasCause && !causeUnknown ? "State the cause, or say it is unknown."
        : to == Closed && (outcome is null || !Outcomes.Contains(outcome)) ? "Choose how it came out."
        : null;

    public static string? StakeProblem(decimal? amount, string? basis) =>
        amount is null && string.IsNullOrWhiteSpace(basis) ? null
        : amount is null ? "Give the amount the basis is for."
        : amount is < 0 or > MaxStake ? "Give an amount of 0 or more."
        : Text(basis, MaxBasis) is null ? $"Say what the amount is based on, in up to {MaxBasis} characters."
        : null;

    private static int IndexOf(string stage)
    {
        for (var i = 0; i < Stages.Count; i++)
            if (Stages[i] == stage) return i;
        return -1;
    }
}

public static class BlockerRules
{
    public const string ItemAction = "ACTION";
    public const string ItemCase = "CASE";

    public const string Action = "ACTION";
    public const string Approval = "APPROVAL";
    public const string Answer = "ANSWER";
    public const string VendorJob = "VENDOR_JOB";
    public const string DataFeed = "DATA_FEED";
    public const string Other = "OTHER";

    public static readonly IReadOnlyList<string> Items = [ItemAction, ItemCase];
    public static readonly IReadOnlyList<string> Kinds = [Action, Approval, Answer, VendorJob, DataFeed, Other];
    public const int MaxNote = 300;
    /// <summary>How far a chain is followed (BLK-04). Starting value, untuned.</summary>
    public const int MaxChain = 10;

    /// <summary>BLK-01: a reason, with a link where one exists.</summary>
    public static string? Problem(string? itemType, string? kind, string? onType, bool hasOn, bool hasUser, string? note) =>
        itemType is null || !Items.Contains(itemType) ? "Only an action or a case can be blocked."
        : kind is null || !Kinds.Contains(kind) ? "Say what it is waiting on."
        : note is { Length: > MaxNote } ? $"Keep the note to {MaxNote} characters."
        : kind == Action && (onType != ItemAction || !hasOn) ? "Choose the action it is waiting on."
        : kind != Action && (onType is not null || hasOn) ? "Only waiting on an action takes a link."
        : kind is Approval or Answer && !hasUser ? "Say who it is waiting on."
        : kind == Other && string.IsNullOrWhiteSpace(note) ? "Say what it is waiting on."
        : null;

    /// <summary>
    /// The chain under an item, nearest first (BLK-04): each blocker, then what blocks the action it waits on. The deepest one is the first to unstick. A loop is stopped.
    /// </summary>
    public static IReadOnlyList<(T Blocker, int Depth, bool First)> Chain<T>(Guid item, Func<Guid, IEnumerable<T>> openOn, Func<T, Guid?> waitsOnAction)
    {
        var found = new List<(T Blocker, int Depth)>();
        var seen = new HashSet<Guid>();
        void Walk(Guid id, int depth)
        {
            if (depth >= MaxChain || !seen.Add(id)) return;
            foreach (var b in openOn(id))
            {
                found.Add((b, depth));
                if (waitsOnAction(b) is { } next) Walk(next, depth + 1);
            }
        }
        Walk(item, 0);
        var deepest = found.Count == 0 ? -1 : found.Max(x => x.Depth);
        var first = found.FindIndex(x => x.Depth == deepest);
        return found.Select((x, i) => (x.Blocker, x.Depth, i == first)).ToList();
    }
}

public static class FigureQuestionRules
{
    public const string Metric = "METRIC";
    public const string Review = "REVIEW";
    public const int MaxQuestion = 500, MaxAnswer = 1000, MaxTargets = 10, MaxRowRef = 100;

    public static string? Problem(string? text, int targets, DateOnly? respondBy, DateOnly today) =>
        CaseRules.Text(text, MaxQuestion) is null ? $"Ask your question in up to {MaxQuestion} characters."
        : targets == 0 ? "Say who it is for."
        : targets > MaxTargets ? $"Ask at most {MaxTargets} people."
        : respondBy is null ? "Give the date you need an answer by."
        : respondBy < today ? "That date has passed."
        : null;
}
