using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Family guarantor gaps (FAM9, docs/campus-family-personas-plan.md). Pure rules: the matched obligation, its state, the plain summary, receipts, the insurance requirement and
/// expiry reminder, and the guarantor's case topics. An obligation is a dated record from a simulated source; nothing here is a legal reading of a guaranty. Starting values are untuned.
/// </summary>
public static class FamilyGuarantyRules
{
    public const string Matched = "MATCHED", Review = "REVIEW", NotMatched = "NOT_MATCHED";
    public const string Active = "ACTIVE", Ended = "ENDED", Upcoming = "UPCOMING";
    public const string ViewedCode = "OBLIGATION";
    /// <summary>A certificate ending within this many days is due for renewal. A starting value, untuned.</summary>
    public const int RenewSoonDays = 30;

    public static readonly IReadOnlyList<(string Code, string Label)> CaseTopics =
    [
        ("GUARANTY", "What the guaranty covers, or a change to it"),
        ("DOCUMENTS", "Signing or proof of insurance"),
        ("OTHER", "Something else about my guaranty"),
    ];

    public static string CaseTopicLabel(string code) => CaseTopics.FirstOrDefault(t => t.Code == code).Label ?? code;

    public static IReadOnlyDictionary<string, string[]> CheckCase(string? topicCode, string? message)
    {
        var e = new Dictionary<string, string[]>();
        if (CaseTopics.All(t => t.Code != topicCode)) e["topicCode"] = ["Choose what it is about."];
        // The same message rules as every family case: length, no control characters and no card or identity number.
        if (FamilySupporterRules.CheckCase("OTHER", message).TryGetValue("message", out var problem)) e["message"] = problem;
        return e;
    }

    /// <summary>Only the source's clear match shows a summary; anything else waits for staff.</summary>
    public static string Match(string? matchCode) => matchCode switch { null => NotMatched, Matched => Matched, _ => Review };

    public static string MatchText(string match) => match switch
    {
        Matched => "This is the obligation the property's records match to you.",
        Review => "The records could point to more than one obligation, so the property team is reviewing the match. Nothing is shown until they have.",
        _ => "No obligation is matched to you yet. Ask the property team if you expected one.",
    };

    /// <summary>The last day is covered; the obligation has ended from the day after it.</summary>
    public static bool HasEnded(DateOnly? endDate, DateOnly today) => endDate is { } d && d < today;

    public static string State(DateOnly effective, DateOnly end, DateOnly today) => HasEnded(end, today) ? Ended : effective > today ? Upcoming : Active;

    public static string StateLabel(string state) => state switch { Ended => "Ended", Upcoming => "Not started yet", _ => "In force" };

    public static string EndedMessage(DateOnly end) =>
        $"Your guaranty ended on {Day(end)}, so these pages are closed to you. Your guaranty record, history and help stay open.";

    /// <summary>Why a guarantor's task, payment and move-in pages are closed, or null while they are open.</summary>
    public static string? ClosedReason(DateTime? endDate, DateOnly today) =>
        endDate is { } d && HasEnded(DateOnly.FromDateTime(d), today) ? EndedMessage(DateOnly.FromDateTime(d)) : null;

    public static string CoveredLabel(string code) => code switch { "RENT_AND_FEES" => "Rent and lease fees", "RENT_ONLY" => "Rent only", _ => code };

    public static string KindLabel(string code) => code switch { "ORIGINAL" => "First record", "CHANGE" => "Change", "RENEWAL" => "Renewal", _ => code };

    public static string Summary(string coveredCode, decimal? limit, DateOnly effective, DateOnly end) =>
        $"You guarantee {CoveredLabel(coveredCode).ToLowerInvariant()} on this lease from {Day(effective)} to {Day(end)}" +
        (limit is { } l ? $", up to {l.ToString("$#,##0", CultureInfo.InvariantCulture)} in total." : ", with no stated limit.") +
        " This is a plain summary; the signed guaranty is what binds you.";

    public const string InsuranceRequirement = "The lease asks for proof that the resident's belongings and liability are insured for the whole lease.";

    /// <summary>A reminder for a certificate that has ended or ends soon; none otherwise.</summary>
    public static string? InsuranceReminder(DateOnly? expiry, DateOnly today)
    {
        if (expiry is not { } e) return null;
        var days = e.DayNumber - today.DayNumber;
        if (days < 0) return $"The cover ended on {Day(e)}. Give a new certificate reference.";
        return days <= RenewSoonDays ? $"The cover ends on {Day(e)}. Have the renewed certificate ready." : null;
    }

    /// <summary>A receipt for a proof the guarantor gave: derived from the document and the moment, never random.</summary>
    public static string ProofReceipt(Guid documentId, DateTime submittedUtc) =>
        "RCP-" + documentId.ToString("N")[..6].ToUpperInvariant() + "-" + submittedUtc.ToString("yyMMddHHmm", CultureInfo.InvariantCulture);

    private static string Day(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}
