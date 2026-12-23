namespace CampusInsights.Api.Domain;

public static class ThreadSides
{
    public const string Internal = "INTERNAL";
    public const string Shared = "SHARED";

    public static readonly IReadOnlyList<string> All = [Internal, Shared];
}

/// <summary>What a thread can hang off (CNV). Chart marks join in C2e, audience records in C2d.</summary>
public static class ThreadSubjects
{
    public const string Exception = "EXCEPTION";
    public const string Finding = "FINDING";
    public const string Action = "ACTION";
    public const string Note = "NOTE";
    public const string Review = "REVIEW";
    public const string Property = "PROPERTY";
    public const string Project = "PROJECT";
    public const string Case = "CASE";
    /// <summary>A titled conversation on a place page (C4, ROM-02).</summary>
    public const string RoomThread = "ROOM_THREAD";
    /// <summary>The conversation on an incident (C6, INC-01).</summary>
    public const string Incident = "INCIDENT";
    /// <summary>A shared or published DataScope analysis or story (DS8). A personal one has no conversation.</summary>
    public const string Analysis = "ANALYSIS";

    /// <summary>Records that someone outside the staff also writes about (C2d). Staff threads on them stay internal; what the other side wrote is shown beside it.</summary>
    public const string ResidentRequest = "RESIDENT_REQUEST";
    public const string CrewJob = "CREW_JOB";
    public const string ConnectPackage = "CONNECT_PACKAGE";
    public const string LeasingLead = "LEASING_LEAD";
    public const string LeasingTour = "LEASING_TOUR";
    /// <summary>A point, bar or cell on one property's chart (C2e, CHT-01). The thread's subject is the property; the mark says which point.</summary>
    public const string Chart = "CHART";
    /// <summary>Records that got a page in V6a.</summary>
    public const string Building = "BUILDING";
    public const string Unit = "UNIT";
    public const string Lease = "LEASE";
    public const string Vendor = "VENDOR";
    public const string Equipment = "EQUIPMENT";
    public const string Campus = "CAMPUS";
    public const string Deal = "DEAL";
    public const int MaxMark = 200;

    public static readonly IReadOnlyList<string> All = [Exception, Finding, Action, Note, Review, Property, Project, ResidentRequest, CrewJob, ConnectPackage, LeasingLead, LeasingTour, Chart, Case, RoomThread, Incident, Building, Unit, Lease, Vendor, Equipment, Campus, Deal, Analysis];

    /// <summary>The staff who hold the internal thread on each kind of record: each staff domain sees its own and no other.</summary>
    public static string DomainOf(string subjectType) => subjectType switch
    {
        ResidentRequest => AccessRules.LivingStaff,
        LeasingLead or LeasingTour => AccessRules.LeasingStaff,
        _ => AccessRules.Employee,
    };

    /// <summary>A chart thread names its point (chart, series and period); no other thread does.</summary>
    public static string? MarkProblem(string subjectType, string mark) =>
        subjectType == Chart
            ? mark.Length is > 0 and <= MaxMark && mark.Count(c => c == '|') >= 2 ? null : "Choose a point on the chart."
            : mark.Length == 0 ? null : "Only a chart has points to comment on.";

    /// <summary>Who is on the other side of a record, or null when only staff write about it.</summary>
    public static string? OtherSideOf(string subjectType) => subjectType switch
    {
        ResidentRequest => "the resident",
        CrewJob => "the vendor",
        ConnectPackage => "the university partner",
        LeasingLead => "the applicant",
        LeasingTour => "the visitor",
        _ => null,
    };
}

public static class MessageTypes
{
    public const string Comment = "COMMENT";
    public const string Question = "QUESTION";
    public const string Update = "UPDATE";
    public const string Concern = "CONCERN";
    public const string Decision = "DECISION";
    public const string Handover = "HANDOVER";

    public static readonly IReadOnlyList<string> All = [Comment, Question, Update, Concern, Decision, Handover];
}

/// <summary>Quick replies with a meaning (CNV-04).</summary>
public static class Reactions
{
    public const string Seen = "SEEN";
    public const string OnIt = "ON_IT";
    public const string Done = "DONE";
    public const string Agree = "AGREE";
    public const string Disagree = "DISAGREE";

    public static readonly IReadOnlyList<string> All = [Seen, OnIt, Done, Agree, Disagree];
}

/// <summary>Conversations (collaboration C2, CNV-02, 04, 06, 07). Pure checks; a problem method returns the problem, or null.</summary>
public static class ThreadRules
{
    /// <summary>Starting values, untuned.</summary>
    public const int MaxText = 2000;
    public const int MaxSharedText = 1000;
    public const int MaxStands = 500;
    public const int MaxMentions = 10;
    /// <summary>A thread shows the latest this many messages.</summary>
    public const int PageSize = 200;

    public static int MaxLength(string side) => side == ThreadSides.Shared ? MaxSharedText : MaxText;

    public static string? MessageProblem(string side, string? type, string? text, bool hasAskedOf, DateOnly? due, int mentions, DateOnly today) =>
        !MessageTypes.All.Contains(type) ? "Choose a kind of message from the list."
        : string.IsNullOrWhiteSpace(text) ? "Write something first."
        : text.Trim().Length > MaxLength(side) ? $"Keep it to {MaxLength(side)} characters."
        : mentions > MaxMentions ? $"Mention at most {MaxMentions} people."
        : type == MessageTypes.Question && !hasAskedOf ? "Say who the question is for."
        : type == MessageTypes.Question && due is null ? "Give the date you need an answer by."
        : type == MessageTypes.Question && due < today ? "That date has passed."
        : type != MessageTypes.Question && (hasAskedOf || due is not null) ? "Only a question has a person and a date."
        : null;

    public static string? StandsProblem(string? text) =>
        text?.Trim().Length > MaxStands ? $"Keep it to {MaxStands} characters." : null;

    /// <summary>Replies are one level deep: a reply to a reply joins the same message.</summary>
    public static long ParentFor(long replyToKey, long? replyToParentKey) => replyToParentKey ?? replyToKey;

    /// <summary>Only the author changes a message, and not after withdrawing it (CNV-07).</summary>
    public static bool CanChange(long authorKey, long userKey, bool withdrawn) => authorKey == userKey && !withdrawn;

    public static bool IsOpenQuestion(string type, DateTime? answeredAtUtc, DateTime? withdrawnAtUtc) =>
        type == MessageTypes.Question && answeredAtUtc is null && withdrawnAtUtc is null;

    /// <summary>A question is answered when the person asked replies to it.</summary>
    public static bool Answers(long askedOfKey, long replierKey) => askedOfKey == replierKey;

    /// <summary>Where the thread opens: the first message after the last one read that someone else wrote; null when everything is read.</summary>
    public static long? FirstUnread(IEnumerable<(long Key, long AuthorKey)> oldestFirst, long? lastReadKey, long userKey)
    {
        foreach (var m in oldestFirst)
            if (m.Key > (lastReadKey ?? 0) && m.AuthorKey != userKey) return m.Key;
        return null;
    }
}
