using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Family guarantor task centre (FAM2, docs/campus-ecosystem-plan.md section 6). Pure rules: the plain-language words for each task and document, the state of a deadline, who may
/// sign and who may give proof of insurance, and the checks on a proof reference. A document is a status and a reference code, never the document; signing is a simulated hand-off (the
/// demonstration never connects to a signing or insurance provider). Starting values are named constants and untuned.
/// </summary>
public static class FamilyTaskRules
{
    public const int Version = 1;

    /// <summary>A deadline within this many days is "due soon". A starting value, untuned.</summary>
    public const int DueSoonDays = 7;

    /// <summary>Proof of insurance must still cover this many days after it is given. A starting value, untuned.</summary>
    public const int MinCoverDays = 30;

    /// <summary>The tab of the relationship catalogue that holds these pages. A relationship without it reaches none of this.</summary>
    public const string RequiredTab = "documents";

    public const string Guaranty = "GUARANTY", InsuranceProof = "INSURANCE_PROOF";
    public const string NotStarted = "NOT_STARTED", SentForSignature = "SENT_FOR_SIGNATURE", Signed = "SIGNED", Submitted = "SUBMITTED", Accepted = "ACCEPTED", Rejected = "REJECTED";
    public const string Open = "OPEN", Done = "DONE", DueSoon = "DUE_SOON", Overdue = "OVERDUE";

    private static readonly Regex ReferencePattern = new("^[A-Z0-9][A-Z0-9-]{5,29}$", RegexOptions.Compiled);

    public static string TaskTitle(string taskCode) => taskCode switch
    {
        "GUARANTY_SIGN" => "Sign the guaranty",
        "INSURANCE_PROOF" => "Give proof of insurance",
        "CONTACT_CONFIRM" => "Confirm your contact details",
        _ => taskCode,
    };

    public static string TaskExplanation(string taskCode) => taskCode switch
    {
        "GUARANTY_SIGN" => "You are named on the lease as a guarantor. The guaranty is signed once, by you, on a signing page.",
        "INSURANCE_PROOF" => "The lease asks for proof of insurance. You give a reference for the policy certificate and when it ends; the property team reviews it.",
        "CONTACT_CONFIRM" => "The property team checks that it can reach you about the lease.",
        _ => "",
    };

    public static string DocumentTitle(string documentCode) => documentCode switch
    {
        Guaranty => "Guaranty",
        InsuranceProof => "Proof of insurance",
        _ => documentCode,
    };

    public static string StatusLabel(string status) => status switch
    {
        NotStarted => "Not started",
        SentForSignature => "Waiting for your signature",
        Signed => "Signed",
        Submitted => "Submitted, waiting for review",
        Accepted => "Accepted",
        Rejected => "Sent back: give it again",
        _ => status,
    };

    public static string DocumentExplanation(string documentCode) => documentCode switch
    {
        Guaranty => "The guaranty document you are a party to. Signing opens a simulated signing page; nothing is sent to a real provider.",
        InsuranceProof => "A reference code for the policy certificate and the date the cover ends. The certificate itself is never uploaded in this demonstration.",
        _ => "",
    };

    /// <summary>The state a reader sees for a deadline: done, overdue (before today), due soon (within <see cref="DueSoonDays"/> days) or open.</summary>
    public static string TaskState(string status, DateOnly due, DateOnly today)
    {
        if (status == Done) return Done;
        if (due < today) return Overdue;
        return due.DayNumber - today.DayNumber <= DueSoonDays ? DueSoon : Open;
    }

    /// <summary>Whole days from today to the deadline (negative when late); none for a task already done.</summary>
    public static int? DaysLeft(string status, DateOnly due, DateOnly today) => status == Done ? null : due.DayNumber - today.DayNumber;

    /// <summary>Only the designated signer, on a guarantor relationship, while the guaranty waits for a signature.</summary>
    public static bool CanSign(string relationshipCode, bool isDesignatedSigner, string documentCode, string status) =>
        relationshipCode == "GUARANTOR" && isDesignatedSigner && documentCode == Guaranty && status == SentForSignature;

    /// <summary>A guarantor may give proof of insurance until it is accepted, and again if it was sent back. Not while it waits for review.</summary>
    public static bool CanProvideProof(string relationshipCode, string documentCode, string status) =>
        relationshipCode == "GUARANTOR" && documentCode == InsuranceProof && (status == NotStarted || status == Rejected);

    /// <summary>The checks on a proof of insurance. One message per field; the reference is never echoed.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckProof(string? reference, DateOnly? expiry, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (!ReferencePattern.IsMatch(NormalizeReference(reference)))
            errors["referenceCode"] = ["Enter the reference from the certificate: 6 to 30 letters, numbers or dashes."];
        if (expiry is null) errors["expiryDate"] = ["Enter the date the cover ends."];
        else if (expiry.Value.DayNumber - today.DayNumber < MinCoverDays) errors["expiryDate"] = [$"The cover must run at least {MinCoverDays} days from today."];
        return errors;
    }

    public static string NormalizeReference(string? reference) => (reference ?? "").Trim().ToUpperInvariant();

    /// <summary>The reference the simulated signing page would show after signing: derived from the document's public id, never random, so a repeated read is stable.</summary>
    public static string SigningReference(Guid documentId) => "SIM-" + documentId.ToString("N")[..8].ToUpperInvariant();
}
