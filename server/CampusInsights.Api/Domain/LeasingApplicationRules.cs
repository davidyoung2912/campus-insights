using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>One requirement of an application: what it is, who owns it, where it comes from and how many days after starting it is due.</summary>
public sealed record ApplicationRequirement(string Code, string Kind, string Title, string Explain, string Source, string Owner, int? DueDays);

/// <summary>What the rules need to know about an application to say where each task stands.</summary>
public sealed record ApplicationFacts(
    string? ApplicantType, string? Term, string? RoomPreference, int? LeaseMonths, bool FirstTimeRenter, string Identity, DateTime StartedAtUtc, DateTime? SubmittedAtUtc,
    string Stage, bool Open, IReadOnlyDictionary<string, string> LatestDocuments)
{
    /// <summary>LSG11. The application fee's state (LeasingPartyRules.FeeState), or null when the property publishes none.</summary>
    public string? FeeState { get; init; }
    /// <summary>LSG11. Why sending must wait for a co-applicant, or null.</summary>
    public string? PartyWaiting { get; init; }
    /// <summary>LSG11. Whether a guarantor has been invited, and whether an accepted one has finished their part.</summary>
    public bool GuarantorInvited { get; init; }
    public bool GuarantorReady { get; init; }
    /// <summary>LSG11. The applicant's own signature status.</summary>
    public string Signature { get; init; } = LeasingPartyRules.NotSigned;
}

public sealed record ApplicationTask(ApplicationRequirement Requirement, string Status, string Note, DateOnly? DueDate);

/// <summary>
/// LSG10 (pure, tested): the applicant workspace. The identity provider, the property's document review and the application system are all simulated: a state changes only when one of them
/// "reports". No identity document or file is held: a document is a sample picked from a list and a reference code. Nothing here predicts eligibility or gives a reason for a decision.
/// <b>The limits and due days are untuned</b> (docs/kpi-fixtures.md section 68).
/// </summary>
public static partial class LeasingApplicationRules
{
    public const string TermsVersion = "LSG-TERMS-1";
    public const int QuestionsPerDay = 5;
    public const int NoteMaxLength = 300;

    public const string NotStarted = "NOT_STARTED", Pending = "PENDING", Verified = "VERIFIED", NeedsReview = "NEEDS_REVIEW", Failed = "FAILED";

    public const string Started = "STARTED", Submitted = "SUBMITTED", Awaiting = "AWAITING_THIRD_PARTY", ActionRequired = "ACTION_REQUIRED", Approved = "APPROVED", Declined = "DECLINED",
        LeasePreparation = "LEASE_PREPARATION", LeaseExecuted = "LEASE_EXECUTED", Withdrawn = "WITHDRAWN";

    public const string DocSubmitted = "SUBMITTED", DocAccepted = "ACCEPTED", DocReplace = "REPLACE_REQUESTED";

    public const string Completed = "COMPLETED", Waiting = "PENDING", Blocked = "BLOCKED", Waived = "WAIVED";

    public const string Decision = "DECISION", Request = "REQUEST", Reminder = "REMINDER", Question = "QUESTION";

    public const string Document = "DOCUMENT";
    private const string HousingReference = "HOUSING_REF";

    public static readonly IReadOnlyDictionary<string, string> ApplicantTypes = Map(("STUDENT", "Student"), ("INTERNATIONAL", "International student"), ("WORKING", "Working, not studying"));
    public static readonly IReadOnlyDictionary<string, string> Terms = Map(("FALL_2027", "Fall 2027"), ("SPRING_2028", "Spring 2028"));
    public static readonly IReadOnlyDictionary<string, string> RoomPreferences = Map(("PRIVATE", "A private room"), ("SHARED", "A shared room"), ("EITHER", "Either"));
    public static readonly IReadOnlyList<int> LeaseMonthChoices = [5, 10, 12];
    public static readonly IReadOnlyDictionary<string, string> Samples = Map(("CLEAR_SCAN", "Sample: a clear scan"), ("BLURRY_SCAN", "Sample: a blurry scan"), ("OUT_OF_DATE", "Sample: an out-of-date copy"));
    public static readonly IReadOnlyDictionary<string, string> QuestionTopics = Map(("STATUS", "Where my application stands"), ("DOCUMENT", "A document"), ("TERMS", "What a term or step means"),
        ("FEES", "Fees or payment"), ("DECISION", "A decision"), ("OTHER", "Something else"));

    /// <summary>Why the property asks for a document again: the words the applicant may see, and what to do. Staff notes are never part of it.</summary>
    public static readonly IReadOnlyDictionary<string, (string Reason, string Instructions)> ReplaceReasons = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["UNREADABLE"] = ("The copy could not be read.", "Send a clear copy with all the text readable."),
        ["OUT_OF_DATE"] = ("The copy is out of date.", "Send a current copy."),
        ["NAME_MISMATCH"] = ("The name does not match the application.", "Send a copy showing the name on your application, or ask the leasing team."),
        ["MISSING_PAGE"] = ("A page is missing.", "Send every page."),
    };

    /// <summary>Approved, fixed explanations. They are general: they are not about one application and they do not change any contract.</summary>
    public static readonly IReadOnlyList<(string Code, string Title, string Text)> Explanations =
    [
        ("STEPS", "The steps of an application", "You start an application, check who you are, give your details and documents, and send it. The property then has it checked and decides. A lease comes only after that."),
        ("FEES", "Application fee and deposit", "A property publishes its application fee and security deposit. A fee is paid once with an application; a deposit is held for the lease and returned less any agreed deductions. Nothing is paid on this page."),
        ("SCREENING", "Screening", "Screening is a check done by another service under the property's own rules. Campus Leasing does not decide it, see its detail or predict its result."),
        ("GUARANTY", "Guarantor", "A guarantor is someone who agrees in writing to pay if the resident does not. Whether one is needed depends on the property and the applicant."),
        ("LEASE", "The lease", "The lease is the contract. Its own words decide dates, rent and conditions. An explanation here never replaces or changes them."),
    ];

    public const string ExplanationNote = "General explanations, not advice about your application. For a legal question, a waiver or an exception, ask the leasing team.";
    public const string HandoffNote = "Identity check, document review, screening and decisions belong to other services. Here they are simulated: the buttons marked simulated act as them.";

    public static string IdentityLabel(string s) => s switch
    {
        NotStarted => "Not started", Pending => "Pending", Verified => "Verified", NeedsReview => "Needs review", Failed => "Failed", _ => s,
    };

    public static string IdentityNote(string s) => s switch
    {
        NotStarted => "Check who you are before any private part of your application is shown.",
        Pending => "The identity service has your request and has not reported yet.",
        Verified => "The identity service says this is you. No identity document is held here.",
        NeedsReview => "A person needs to look at the check. Ask the leasing team if you have heard nothing.",
        Failed => "The check did not succeed. You can start it again, or ask the leasing team for another way.",
        _ => "",
    };

    public static bool CanStartIdentity(string from) => from is NotStarted or Failed;

    public static IReadOnlyList<string> IdentityReports(string from) => from switch
    {
        Pending => [Verified, NeedsReview, Failed],
        NeedsReview => [Verified, Failed],
        _ => [],
    };

    public static string StageLabel(string s) => s switch
    {
        Started => "Started, not sent", Submitted => "Sent", Awaiting => "Waiting for an outside check", ActionRequired => "Something is needed from you", Approved => "Approved",
        Declined => "Not approved", LeasePreparation => "Lease being prepared", LeaseExecuted => "Lease signed", Withdrawn => "Withdrawn", _ => s,
    };

    /// <summary>The usual order of an application. An outside check, a request to the applicant and a refusal are not steps on the way, so they are not in it.</summary>
    private static readonly string[] MainPath = [Started, Submitted, Approved, LeasePreparation, LeaseExecuted];

    /// <summary>The stages after this one. Nothing is listed where the next step is not known: after a refusal, a withdrawal or a request to the applicant.</summary>
    public static IReadOnlyList<string> Ahead(string stage)
    {
        var at = Array.IndexOf(MainPath, stage == Awaiting ? Submitted : stage);
        return at < 0 ? [] : MainPath[(at + 1)..];
    }

    /// <summary>A stage still to come is named without an outcome: the decision is not yet made.</summary>
    public static string AheadLabel(string stage) => stage == Approved ? "Decision" : StageLabel(stage);

    /// <summary>What the simulated application system can report from here. Nothing is reported for an application that has not been sent or that is waiting on the applicant.
    /// A signed lease is reported only when everyone has finished and signed (<see cref="LeasingPartyRules.LeaseBlocked"/>).</summary>
    public static IReadOnlyList<string> SourceReports(string stage, bool leaseReady = false) => stage switch
    {
        LeasePreparation when leaseReady => [LeaseExecuted],
        Submitted => [Awaiting, Approved, Declined],
        Awaiting => [Approved, Declined],
        Approved => [LeasePreparation],
        _ => [],
    };

    /// <summary>A document can be asked for again, or accepted, only before a decision.</summary>
    public static bool CanReview(string stage) => stage is Started or Submitted or Awaiting or ActionRequired;

    /// <summary>The formal decision text for a status the source reports, with no reason given and a contact route where the policy has one.</summary>
    public static (string Title, string Body)? DecisionMessage(string stage) => stage switch
    {
        Approved => ("Your application was approved", "The application system reports an approval. The lease is prepared next; nothing is signed yet."),
        Declined => ("Your application was not approved", "The application system reports this decision. No reason is shown here. To ask about it or to appeal, send a question to the leasing team."),
        LeaseExecuted => ("Your lease is signed", "The application system reports a signed lease. Your Campus Living invitation is on the move-in page."),
        _ => null,
    };

    public static IReadOnlyList<ApplicationTask> Tasks(IReadOnlyList<ApplicationRequirement> requirements, ApplicationFacts f) =>
        requirements.Select(r => TaskFor(r, f)).ToList();

    private static ApplicationTask TaskFor(ApplicationRequirement r, ApplicationFacts f)
    {
        DateOnly? due = r.DueDays is { } d ? DateOnly.FromDateTime(f.StartedAtUtc).AddDays(d) : null;
        var (status, note) = r.Kind switch
        {
            "DETAILS" => DetailsDone(f) ? (Completed, "Your details are saved.") : (Waiting, "Choose your applicant type, term, room and lease length."),
            "IDENTITY" => f.Identity == Verified ? (Completed, IdentityNote(Verified)) : (Waiting, IdentityNote(f.Identity)),
            Document => DocumentStatus(r.Code, f),
            "SUBMIT" => f.SubmittedAtUtc is not null ? (Completed, "You sent your application.")
                : SubmitBlocked(requirements: null, f) is null ? (Waiting, "Send your application when you are ready.") : (Blocked, "Finish your details and documents first."),
            "GUARANTOR" => f.GuarantorReady ? (Completed, "Your guarantor has finished their part.")
                : (Waiting, f.GuarantorInvited ? "Your guarantor has not finished yet." : "Invite a guarantor from the invitations page."),
            "SCREENING" => f.Stage is Approved or LeasePreparation or LeaseExecuted ? (Completed, "The application system has reported a result.")
                : f.SubmittedAtUtc is null ? (Blocked, "Starts after you send your application.") : (Waiting, "Done by another service."),
            "FEE" => f.FeeState switch
            {
                LeasingPartyRules.FeePaid => (Completed, "Paid on the simulated payment page."),
                LeasingPartyRules.FeeDue => (Waiting, "Pay it on the fees page before sending."),
                _ => (Blocked, "Save your details first, or no fee is published."),
            },
            "SIGNATURE" => f.Stage == LeaseExecuted ? (Completed, "The application system says a lease is signed.")
                : f.Signature == LeasingPartyRules.Signed ? (Completed, "You signed. The lease is not complete until everyone has.")
                : f.Stage == LeasePreparation ? (Waiting, "Sign on the signature page.") : (Blocked, "Signing comes after the lease is prepared."),
            _ => (Waiting, ""),
        };
        return new ApplicationTask(r, status, note, due);
    }

    private static (string, string) DocumentStatus(string code, ApplicationFacts f)
    {
        if (code == HousingReference && f.FirstTimeRenter) return (Waived, "Not needed: you said this is your first time renting.");
        if (!f.LatestDocuments.TryGetValue(code, out var latest)) return (Waiting, "Nothing sent yet.");
        return latest switch
        {
            DocAccepted => (Completed, "Accepted."),
            DocReplace => (Waiting, "A replacement is needed. See Corrections."),
            _ => (Waiting, "Sent, waiting for the property to review it."),
        };
    }

    public static bool DetailsDone(ApplicationFacts f) => f.ApplicantType is not null && f.Term is not null && f.RoomPreference is not null && f.LeaseMonths is not null;

    /// <summary>Why the application cannot be sent yet, or null when it can. With no requirement list only the details and identity are checked.</summary>
    public static string? SubmitBlocked(IReadOnlyList<ApplicationRequirement>? requirements, ApplicationFacts f)
    {
        if (!f.Open) return "This application is closed.";
        if (f.SubmittedAtUtc is not null) return "Your application has already been sent.";
        if (f.Identity != Verified) return "Check who you are first.";
        if (!DetailsDone(f)) return "Save your details first.";
        var missing = requirements?.Where(r => r.Kind == Document).Any(r =>
        {
            if (r.Code == HousingReference && f.FirstTimeRenter) return false;
            return !f.LatestDocuments.TryGetValue(r.Code, out var latest) || latest == DocReplace;
        }) == true;
        if (missing) return "Send every document on your checklist first.";
        if (f.FeeState is not null && f.FeeState != LeasingPartyRules.FeePaid) return "Pay the application fee first.";
        return f.PartyWaiting;
    }

    public static IReadOnlyDictionary<string, string[]> CheckDetails(string? type, string? term, string? room, int? months)
    {
        var errors = new Dictionary<string, string[]>();
        if (type is null || !ApplicantTypes.ContainsKey(type)) errors["applicantType"] = ["Choose what best describes you."];
        if (term is null || !Terms.ContainsKey(term)) errors["term"] = ["Choose when you want to move in."];
        if (room is null || !RoomPreferences.ContainsKey(room)) errors["roomPreference"] = ["Choose a room preference."];
        if (months is null || !LeaseMonthChoices.Contains(months.Value)) errors["leaseMonths"] = ["Choose a lease length."];
        return errors;
    }

    /// <summary>A question's topic and optional short note, with no email address or link in it.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckQuestion(string? topic, string? note)
    {
        var errors = new Dictionary<string, string[]>();
        if (topic is null || !QuestionTopics.ContainsKey(topic)) errors["topic"] = ["Choose what your question is about."];
        var text = note?.Trim() ?? "";
        if (text.Length > NoteMaxLength) errors["note"] = [$"Use at most {NoteMaxLength} characters."];
        else if (text.Any(c => char.IsControl(c) && c is not '\n' and not '\r' and not '\t')) errors["note"] = ["Use plain words only."];
        else if (Contact().IsMatch(text)) errors["note"] = ["Leave email addresses and links out of the note."];
        return errors;
    }

    public static string DocumentReference(Guid id) => "SIM-DOC-" + id.ToString("N")[..8].ToUpperInvariant();

    [GeneratedRegex(@"\S+@\S+\.\S+|https?://|www\.", RegexOptions.IgnoreCase)]
    private static partial Regex Contact();

    private static IReadOnlyDictionary<string, string> Map(params (string Code, string Label)[] items) => items.ToDictionary(x => x.Code, x => x.Label, StringComparer.Ordinal);
}
