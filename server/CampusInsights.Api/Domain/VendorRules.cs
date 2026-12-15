namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Crew vendor directory and identity (CRW1, docs/campus-ecosystem-plan.md section 7). Pure rules: the effective state of a company and of a worker, what blocks a new
/// assignment, the state of a compliance document, and what each vendor role may see of its own company. A company or worker that is suspended or expired may keep working jobs
/// already accepted but is never offered a new one. Starting values are named constants and untuned.
/// </summary>
public static class VendorRules
{
    public const int Version = 1;

    /// <summary>A compliance document ending within this many days is "ending soon". A starting value, untuned.</summary>
    public const int EndingSoonDays = 30;

    public const string Active = "ACTIVE", Suspended = "SUSPENDED", Expired = "EXPIRED";
    public const string DocValid = "VALID", DocEndingSoon = "ENDING_SOON", DocExpired = "EXPIRED", DocMissing = "MISSING";
    public const string Insurance = "INSURANCE", License = "LICENSE", SafetyTraining = "SAFETY_TRAINING";

    /// <summary>A company needs a valid document of each of these to be offered new work. Safety training is recorded but not required.</summary>
    public static readonly IReadOnlyList<string> RequiredDocuments = [Insurance, License];
    public static readonly IReadOnlyList<string> DocumentCodes = [Insurance, License, SafetyTraining];
    public static readonly IReadOnlyList<string> CategoryCodes = ["PLUMBING", "ELECTRICAL", "HVAC", "TURN_CLEANING", "PAINTING", "FLOORING", "GENERAL_REPAIR", "LANDSCAPING"];
    public static readonly IReadOnlyList<string> RoleCodes = ["ADMIN", "DISPATCHER", "SUPERVISOR", "TECHNICIAN", "INVOICE_SUBMITTER"];

    /// <summary>The statuses a person may set by hand. EXPIRED is never set: it follows from dates.</summary>
    public static bool IsSettable(string? status) => status is Active or Suspended;

    public static string CategoryTitle(string code) => code switch
    {
        "PLUMBING" => "Plumbing", "ELECTRICAL" => "Electrical", "HVAC" => "Heating and cooling", "TURN_CLEANING" => "Turn cleaning", "PAINTING" => "Painting",
        "FLOORING" => "Flooring", "GENERAL_REPAIR" => "General repair", "LANDSCAPING" => "Landscaping", _ => code,
    };

    public static string DocumentTitle(string code) => code switch { Insurance => "Insurance certificate", License => "Trade licence", SafetyTraining => "Safety training record", _ => code };

    public static string RoleName(string code) => code switch
    {
        "ADMIN" => "Vendor administrator", "DISPATCHER" => "Dispatcher", "SUPERVISOR" => "Supervisor", "TECHNICIAN" => "Field technician", "INVOICE_SUBMITTER" => "Invoice submitter", _ => code,
    };

    public static string StateLabel(string state) => state switch { Active => "Active", Suspended => "Suspended", Expired => "Expired", _ => state };

    public static string DocumentStateLabel(string state) => state switch
    {
        DocValid => "Valid", DocEndingSoon => "Ending soon", DocExpired => "Expired", DocMissing => "Not on file", _ => state,
    };

    /// <summary>The state of one compliance document: missing, expired (ended before today), ending soon (within <see cref="EndingSoonDays"/> days) or valid.</summary>
    public static string DocumentState(DateOnly? expiry, DateOnly today)
    {
        if (expiry is null) return DocMissing;
        if (expiry.Value < today) return DocExpired;
        return expiry.Value.DayNumber - today.DayNumber <= EndingSoonDays ? DocEndingSoon : DocValid;
    }

    /// <summary>
    /// The state of a company: suspended when it was suspended by hand, expired when a required document is missing or ended, otherwise active. <paramref name="expiryByDocument"/> maps
    /// a document code to its end date.
    /// </summary>
    public static string CompanyState(string storedStatus, IReadOnlyDictionary<string, DateOnly?> expiryByDocument, DateOnly today)
    {
        if (storedStatus == Suspended) return Suspended;
        foreach (var code in RequiredDocuments)
        {
            var state = DocumentState(expiryByDocument.TryGetValue(code, out var e) ? e : null, today);
            if (state is DocExpired or DocMissing) return Expired;
        }
        return Active;
    }

    /// <summary>The state of a worker: suspended by hand, expired when the worker's own clearance ended before today, otherwise active. A suspended company makes no worker active.</summary>
    public static string WorkerState(string companyState, string storedStatus, DateOnly? clearedUntil, DateOnly today)
    {
        if (storedStatus == Suspended || companyState == Suspended) return Suspended;
        if (clearedUntil is { } c && c < today) return Expired;
        return companyState == Expired ? Expired : Active;
    }

    /// <summary>Why a new assignment is blocked, in plain words, or none. Worker state already folds in the company state, so the company's own reason is named first.</summary>
    public static string? BlockReason(string companyState, string workerState) =>
        companyState == Suspended ? "Your company is suspended, so no new work is offered."
        : companyState == Expired ? "A required company document has ended or is missing, so no new work is offered until it is renewed."
        : workerState == Suspended ? "Your access to new work is suspended."
        : workerState == Expired ? "Your clearance has ended, so no new work is offered until it is renewed."
        : null;

    public static bool CanBeAssigned(string companyState, string workerState) => BlockReason(companyState, workerState) is null;

    /// <summary>A property is approved for a company when its approval has no end or has not ended before today.</summary>
    public static bool CoverageApproved(DateOnly? approvedUntil, DateOnly today) => approvedUntil is null || approvedUntil.Value >= today;

    /// <summary>The roster of the company's workers is for the administrator, supervisor and dispatcher; a technician or invoice submitter sees only their own row.</summary>
    public static bool CanSeeRoster(string roleCode) => roleCode is "ADMIN" or "DISPATCHER" or "SUPERVISOR";

    /// <summary>Compliance documents belong to the administrator only.</summary>
    public static bool CanSeeDocuments(string roleCode) => roleCode == "ADMIN";
}
