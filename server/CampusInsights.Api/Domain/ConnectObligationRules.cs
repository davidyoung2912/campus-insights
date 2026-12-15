using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Connect obligations and milestones (CON4, docs/campus-ecosystem-plan.md section 9). Pure rules over what the warehouse already records for a partnership agreement
/// (P3-001: an obligation is complete only with its evidence) and over what people add in the app: evidence a partner submits (a title and a reference code, never a link or a
/// file), Campus staff's review of it, and shared records of minutes, decisions and remediation with an owner on the Campus side or the partner's side. The warehouse is never
/// changed: an accepted submission is shown beside the obligation, it does not complete it. Starting values are named constants and untuned.
/// </summary>
public static class ConnectObligationRules
{
    public const int Version = 1;

    /// <summary>An open item due within this many days is "due soon". A starting value, untuned.</summary>
    public const int DueSoonDays = 14;

    public const int TitleMax = 120;
    public const int ReferenceMin = 3, ReferenceMax = 40;

    public const string EvidenceSubmitted = "SUBMITTED", EvidenceAccepted = "ACCEPTED", EvidenceReturned = "RETURNED";
    public const string Minutes = "MINUTES", Decision = "DECISION", Remediation = "REMEDIATION";
    public const string OwnerCampus = "CAMPUS", OwnerPartner = "PARTNER";
    public const string RecordOpen = "OPEN", RecordDone = "DONE";
    public const string Done = "DONE", Overdue = "OVERDUE", DueSoon = "DUE_SOON", Upcoming = "UPCOMING";

    public static readonly IReadOnlyList<string> Kinds = [Minutes, Decision, Remediation];
    public static readonly IReadOnlyList<string> Owners = [OwnerCampus, OwnerPartner];

    /// <summary>Fixed reasons for sending evidence back, so a partner is never shown free text from a staff member.</summary>
    public static readonly IReadOnlyList<string> ReturnReasons = ["NOT_READABLE", "WRONG_ITEM", "INCOMPLETE", "OUT_OF_DATE"];

    private static readonly Regex Reference = new("^[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.Compiled);

    public static string KindTitle(string code) => code switch { Minutes => "Minutes", Decision => "Decision", Remediation => "Remediation step", _ => code };
    public static string OwnerTitle(string code) => code switch { OwnerCampus => "Campus", OwnerPartner => "Partner", _ => code };

    public static string ReasonTitle(string? code) => code switch
    {
        "NOT_READABLE" => "The reference could not be read",
        "WRONG_ITEM" => "It is not the item the obligation asks for",
        "INCOMPLETE" => "It does not cover everything the obligation asks for",
        "OUT_OF_DATE" => "It is out of date",
        _ => "",
    };

    public static string EvidenceLabel(string status) => status switch
    {
        EvidenceSubmitted => "Waiting for review", EvidenceAccepted => "Accepted by Campus", EvidenceReturned => "Sent back", _ => status,
    };

    public static string TimingLabel(string timing) => timing switch
    {
        Done => "Done", Overdue => "Overdue", DueSoon => "Due soon", Upcoming => "Upcoming", _ => timing,
    };

    /// <summary>P3-001: an obligation is complete only when both its status and its evidence are complete or accepted in the warehouse.</summary>
    public static bool IsComplete(string obligationStatus, string evidenceStatus) =>
        obligationStatus is "COMPLETE" or "ACCEPTED" && evidenceStatus is "COMPLETE" or "ACCEPTED";

    /// <summary>Where an item stands against the as-of date: done, overdue (due before today), due soon (within <see cref="DueSoonDays"/> days) or upcoming.</summary>
    public static string Timing(DateOnly due, bool done, DateOnly today)
    {
        if (done) return Done;
        if (due < today) return Overdue;
        return due.DayNumber - today.DayNumber <= DueSoonDays ? DueSoon : Upcoming;
    }

    /// <summary>A reference code names a document held elsewhere (letters, digits, dot, dash, underscore). Never a link, so no slash, colon or space.</summary>
    public static string? ReferenceProblem(string? code)
    {
        var t = code?.Trim();
        if (string.IsNullOrEmpty(t)) return "Give the reference code of the document.";
        if (t.Length < ReferenceMin || t.Length > ReferenceMax) return $"The reference code must be {ReferenceMin} to {ReferenceMax} characters.";
        return Reference.IsMatch(t) ? null : "A reference code uses letters, numbers, dots, dashes and underscores only. It is a code, not a link.";
    }

    public static string? TitleProblem(string? title)
    {
        var t = title?.Trim();
        if (string.IsNullOrEmpty(t)) return "Give it a title.";
        if (t.Length > TitleMax) return $"The title can be at most {TitleMax} characters.";
        return t.Any(ch => char.IsControl(ch) || ch is '<' or '>') ? "The title can use plain letters, numbers and punctuation only." : null;
    }

    /// <summary>The note is optional, at most 200 plain characters, and holds no email address or link (a partner reads it).</summary>
    public static string? NoteProblem(string? note)
    {
        var t = note?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        if (ConnectPackageRules.NoteProblem(t) is { } p) return p;
        return t.Contains('@') || t.Contains("://", StringComparison.Ordinal) || t.Contains("www.", StringComparison.OrdinalIgnoreCase)
            ? "Leave out email addresses and links. Use a reference code for a document." : null;
    }

    public static string? RecordProblem(string? kind, string? owner)
    {
        if (kind is null || !Kinds.Contains(kind)) return "Choose minutes, a decision or a remediation step.";
        if (owner is null || !Owners.Contains(owner)) return "Choose Campus or the partner as the owner.";
        return null;
    }

    /// <summary>Why a partner cannot submit evidence for an obligation now, or null. One submission waits for review at a time, and a complete obligation takes none.</summary>
    public static string? SubmitProblem(bool complete, bool alreadyWaiting)
    {
        if (complete) return "This obligation is already complete.";
        return alreadyWaiting ? "Evidence for this obligation is already waiting for review." : null;
    }
}
