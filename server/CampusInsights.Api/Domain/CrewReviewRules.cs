namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Crew completion review (CRW4, docs/campus-ecosystem-plan.md section 7). Pure rules for the property team's decision on a visit the vendor has handed over: accept it, send it back for rework
/// or reject it, each with a fixed reason code. A review is a new record, never an edit, and the work order fact is never changed. Only a visit that is done and has no review since it was handed over
/// can be decided; a rework puts the visit back on site and the vendor hands it over again; a job is sent back a limited number of times. Starting values are named constants and untuned.
/// </summary>
public static class CrewReviewRules
{
    public const int Version = 1;

    /// <summary>The most times one job can be sent back for rework before it must be accepted or rejected. A starting value, untuned.</summary>
    public const int MaxReworkRounds = 2;
    /// <summary>Days a finished job can wait for the property to review before it is marked late. A starting value, untuned.</summary>
    public const int LateAfterDays = 2;
    /// <summary>The most decided jobs shown on the review page. A starting value, untuned.</summary>
    public const int RecentLimit = 20;

    public const string Accepted = "ACCEPTED", Rework = "REWORK", Rejected = "REJECTED";
    public const string Awaiting = "AWAITING", WithVendor = "WITH_VENDOR", Closed = "CLOSED", NotReady = "NOT_READY";

    public static readonly IReadOnlyList<string> Decisions = [Accepted, Rework, Rejected];
    public static readonly IReadOnlyList<string> ReworkReasons = ["INCOMPLETE", "QUALITY", "EVIDENCE", "CLEANUP"];
    public static readonly IReadOnlyList<string> RejectReasons = ["WRONG_WORK", "QUALITY", "INCOMPLETE"];

    public static string ReasonTitle(string code) => code switch
    {
        "INCOMPLETE" => "The work is not finished", "QUALITY" => "The work is not to standard", "EVIDENCE" => "The pictures do not show the work",
        "CLEANUP" => "The area was not left clean", "WRONG_WORK" => "This is not the work that was asked for", _ => code,
    };

    public static string DecisionTitle(string code) => code switch
    {
        Accepted => "Accepted", Rework => "Sent back for rework", Rejected => "Rejected", _ => code,
    };

    public static bool IsDecision(string? code) => code is not null && Decisions.Contains(code);

    /// <summary>The reasons allowed for a decision: none for an acceptance.</summary>
    public static IReadOnlyList<string> ReasonsFor(string? decision) => decision switch
    {
        Rework => ReworkReasons, Rejected => RejectReasons, _ => [],
    };

    /// <summary>
    /// Where a job stands for the property. Awaiting: the visit is done and nobody has decided since. WithVendor: sent back and not handed over again. Closed: the last decision was an acceptance or a
    /// rejection and the visit has not been reopened. NotReady: anything else (never reviewed, still being worked).
    /// </summary>
    public static string State(string? visitStatus, string? lastDecision, DateTime? completedAtUtc, DateTime? lastReviewedAtUtc)
    {
        if (visitStatus == CrewFieldRules.Completed)
        {
            var decidedSince = lastReviewedAtUtc is not null && completedAtUtc is not null && lastReviewedAtUtc >= completedAtUtc;
            if (!decidedSince) return Awaiting;
            return lastDecision is Accepted or Rejected ? Closed : Awaiting;
        }
        if (visitStatus == CrewFieldRules.Arrived && lastDecision == Rework) return WithVendor;
        return NotReady;
    }

    public static string StateLabel(string state, string? lastDecision) => state switch
    {
        Awaiting => "Waiting for your review",
        WithVendor => "Sent back to the vendor",
        Closed => lastDecision == Rejected ? "Rejected" : "Accepted",
        _ => "Not ready for review",
    };

    /// <summary>The vendor's own plain words for where a finished job stands with the property, or null when there is nothing to say.</summary>
    public static string? VendorNote(string state, string? lastDecision, string? reasonCode) => state switch
    {
        Awaiting => "Handed over. The property team has not reviewed it yet.",
        WithVendor => "The property team sent this back for rework" + (reasonCode is null ? "." : ": " + ReasonTitle(reasonCode).ToLowerInvariant() + "."),
        Closed => lastDecision == Rejected ? "The property team rejected this job" + (reasonCode is null ? "." : ": " + ReasonTitle(reasonCode).ToLowerInvariant() + ".") : "The property team accepted this job.",
        _ => null,
    };

    /// <summary>Whole days a handed-over job has waited, never negative.</summary>
    public static int DaysWaiting(DateTime completedAtUtc, DateTime nowUtc) => Math.Max(0, (int)Math.Floor((nowUtc - completedAtUtc).TotalDays));

    public static bool IsLate(int daysWaiting) => daysWaiting >= LateAfterDays;

    /// <summary>The checks on a decision: a known decision and, for rework or rejection, one of that decision's reasons. Returns the problems by field; empty when valid.</summary>
    public static Dictionary<string, string[]> Check(string? decision, string? reasonCode)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsDecision(decision)) { errors["decision"] = ["Choose accept, rework or reject."]; return errors; }
        if (decision == Accepted)
        {
            if (reasonCode is not null) errors["reasonCode"] = ["An acceptance has no reason."];
        }
        else if (reasonCode is null || !ReasonsFor(decision).Contains(reasonCode)) errors["reasonCode"] = ["Choose the reason."];
        return errors;
    }

    /// <summary>Why this decision cannot be made now, or null. Only a job waiting for review can be decided, and a job is sent back only so many times.</summary>
    public static string? DecideBlock(string state, string decision, int reworkRounds)
    {
        if (state != Awaiting) return "This job is not waiting for review. Reload and check its state.";
        if (decision == Rework && reworkRounds >= MaxReworkRounds)
            return $"This job has already been sent back {MaxReworkRounds} times. Accept it or reject it.";
        return null;
    }
}
