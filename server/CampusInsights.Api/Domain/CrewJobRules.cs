namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Crew work queue (CRW2, docs/campus-ecosystem-plan.md section 7). Pure rules: the state of an offered job (an offer past its date is expired, worked out on read), who may see a job,
/// who may accept, decline, assign or ask about it, why not in plain words, and what a clarification may contain. Whether the company or worker may be offered work at all is
/// <see cref="VendorRules"/>; this adds the job's own state and the property approval. The work order itself is never changed. Starting values are named constants and untuned.
/// </summary>
public static class CrewJobRules
{
    public const int Version = 1;

    /// <summary>The longest note on a question, in characters. A starting value, untuned.</summary>
    public const int MaxNoteLength = 200;

    public const string Offered = "OFFERED", Accepted = "ACCEPTED", Declined = "DECLINED", Expired = "EXPIRED";

    public static readonly IReadOnlyList<string> DeclineReasons = ["NO_CAPACITY", "OUTSIDE_TRADE", "TIMING", "SCOPE_UNCLEAR", "OTHER"];
    public static readonly IReadOnlyList<string> Questions = ["ACCESS", "SCOPE", "TIMING", "PARTS", "OTHER"];
    public static readonly IReadOnlyList<string> Windows = ["MORNING", "AFTERNOON", "ANYTIME"];

    /// <summary>The hours a visit window is drawn over, in minutes after midnight. Starting values, untuned: they place a picture and promise no arrival time.</summary>
    public const int DayStartMinute = 8 * 60, NoonMinute = 12 * 60, DayEndMinute = 17 * 60;

    public static (int Start, int End) WindowMinutes(string code) => code switch
    {
        "MORNING" => (DayStartMinute, NoonMinute), "AFTERNOON" => (NoonMinute, DayEndMinute), _ => (DayStartMinute, DayEndMinute),
    };

    public static string DeclineReasonTitle(string code) => code switch
    {
        "NO_CAPACITY" => "No one free in that window", "OUTSIDE_TRADE" => "Outside our trade", "TIMING" => "The window does not work",
        "SCOPE_UNCLEAR" => "The scope is unclear", "OTHER" => "Another reason", _ => code,
    };

    public static string QuestionTitle(string code) => code switch
    {
        "ACCESS" => "Access to the place", "SCOPE" => "What the job covers", "TIMING" => "The time window", "PARTS" => "Parts or materials", "OTHER" => "Something else", "REPLY" => "Reply", "UPDATE" => "Update", _ => code,
    };

    public static string WindowTitle(string code) => code switch { "MORNING" => "Morning", "AFTERNOON" => "Afternoon", "ANYTIME" => "Any time that day", _ => code };

    public static string StateLabel(string state) => state switch { Offered => "Waiting for an answer", Accepted => "Accepted", Declined => "Declined", Expired => "Offer ended", _ => state };

    public static bool IsDeclineReason(string? code) => code is not null && DeclineReasons.Contains(code);
    public static bool IsQuestion(string? code) => code is not null && Questions.Contains(code);

    /// <summary>The state of a job: an offer whose last day was before today is expired; anything else is as stored.</summary>
    public static string State(string stored, DateOnly offeredUntil, DateOnly today) => stored == Offered && offeredUntil < today ? Expired : stored;

    /// <summary>The administrator, dispatcher and supervisor work with the company's jobs.</summary>
    public static bool IsManager(string roleCode) => roleCode is "ADMIN" or "DISPATCHER" or "SUPERVISOR";

    /// <summary>A manager sees every job of the company; a technician sees only the jobs assigned to them; an invoice submitter sees none in this phase.</summary>
    public static bool CanSee(string roleCode, bool assignedToYou) => IsManager(roleCode) || (roleCode == "TECHNICIAN" && assignedToYou);

    /// <summary>Why this person cannot accept the job, or null when they can. <paramref name="vendorBlock"/> is the company or worker block from <see cref="VendorRules.BlockReason"/>.</summary>
    public static string? AcceptBlock(string roleCode, bool assignedToYou, string state, string? vendorBlock, bool propertyApproved)
    {
        if (!CanSee(roleCode, assignedToYou)) return "This job is not assigned to you.";
        var closed = ClosedReason(state);
        if (closed is not null) return closed;
        if (vendorBlock is not null) return vendorBlock;
        if (!propertyApproved) return "Your company is not approved for this property, so this job cannot be accepted.";
        return null;
    }

    /// <summary>Why this person cannot decline the job, or null when they can. Declining takes no work on, so a suspension does not stop it.</summary>
    public static string? DeclineBlock(string roleCode, bool assignedToYou, string state)
    {
        if (!CanSee(roleCode, assignedToYou)) return "This job is not assigned to you.";
        return ClosedReason(state);
    }

    /// <summary>Why this person cannot assign the job to a worker, or null when they can. A worker must be one who can be offered work, and the property must be approved.</summary>
    public static string? AssignBlock(string roleCode, string state, bool propertyApproved, bool workStarted = false)
    {
        if (!IsManager(roleCode)) return "Only an administrator, dispatcher or supervisor assigns a job.";
        if (state is Declined or Expired) return "This job is no longer open.";
        if (workStarted) return "Work has started on this job, so it cannot be given to someone else.";
        if (!propertyApproved) return "Your company is not approved for this property.";
        return null;
    }

    /// <summary>Whether a worker of the company may be assigned: any role but the invoice submitter, and only one who can be offered work.</summary>
    public static bool WorkerCanTakeJobs(string workerRoleCode, bool workerCanBeAssigned) => workerRoleCode != "INVOICE_SUBMITTER" && workerCanBeAssigned;

    /// <summary>Why this person cannot ask the property team about the job, or null when they can.</summary>
    public static string? AskBlock(string roleCode, bool assignedToYou, string state)
    {
        if (!CanSee(roleCode, assignedToYou)) return "This job is not assigned to you.";
        return state is Declined or Expired ? "This job is no longer open, so questions about it are closed." : null;
    }

    private static string? ClosedReason(string state) => state switch
    {
        Offered => null,
        Accepted => "This job is already accepted.",
        Declined => "This job is already declined.",
        Expired => "The offer has ended. Ask the property team to offer it again.",
        _ => "This job cannot be changed.",
    };

    /// <summary>
    /// The checks on a question. A fixed topic is required; "something else" needs a note; a note is at most <see cref="MaxNoteLength"/> characters and holds no email address
    /// or phone number (the property team and the crew talk through the job, never by exchanging contacts). Returns the problems by field; empty when valid.
    /// </summary>
    public static Dictionary<string, string[]> CheckQuestion(string? question, string? note)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsQuestion(question)) errors["question"] = ["Choose what your question is about."];
        var text = (note ?? "").Trim();
        if (question == "OTHER" && text.Length == 0) errors["note"] = ["Say what you need to know."];
        else if (text.Length > MaxNoteLength) errors["note"] = [$"Keep the note to {MaxNoteLength} characters or fewer."];
        else if (HoldsContact(text)) errors["note"] = ["Leave out email addresses and phone numbers. The property team can answer here."];
        return errors;
    }

    /// <summary>True when the text has an @ sign or a run of seven or more digits (ignoring spaces, dashes, dots and brackets between them).</summary>
    public static bool HoldsContact(string text)
    {
        if (text.Contains('@')) return true;
        var run = 0;
        foreach (var ch in text)
        {
            if (char.IsDigit(ch)) { if (++run >= 7) return true; }
            else if (ch is not (' ' or '-' or '.' or '(' or ')' or '+')) run = 0;
        }
        return false;
    }

    /// <summary>The cleaned note, or null when empty.</summary>
    public static string? CleanNote(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
