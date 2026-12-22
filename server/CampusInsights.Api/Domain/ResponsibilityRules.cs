namespace CampusInsights.Api.Domain;

/// <summary>Someone in line for a duty at a property, best first (the lowest rank). The key stays inside the data layer and these rules.</summary>
public sealed class DutyCandidate
{
    public long UserKey { get; set; }
    public int CandidateRank { get; set; }
}

/// <summary>A current row of the responsibility map, by place. Public ids only.</summary>
public sealed record DutyEntry(string DutyCode, string ScopeTypeCode, Guid ScopeId, bool HasBackup);

/// <summary>A property and the region and organization it sits in.</summary>
public sealed record DutyPlace(Guid PropertyId, Guid RegionId, Guid OrganizationId);

/// <summary>A duty at a property that has nobody named, or nobody behind the person named.</summary>
public sealed record DutyGap(Guid PropertyId, string DutyCode, bool NoPrimary);

/// <summary>
/// Who answers for what (collaboration C0, RSP-01..04, 07). Pure rules: the duties, which duty an exception belongs to, who is next in line and what is uncovered.
/// Responsibility never grants access; the candidates passed in have already been limited to people who can see the property.
/// </summary>
public static class ResponsibilityRules
{
    public const string General = "GENERAL";
    public const string Property = "PROPERTY";
    public const string Region = "REGION";
    public const string Organization = "ORGANIZATION";

    public const string Routed = "ROUTED";
    public const string Taken = "TAKEN";
    public const string Reassigned = "REASSIGNED";
    public const string Returned = "RETURNED";
    public const string NotMine = "NOT_MINE";
    public const string Escalated = "ESCALATED";
    public const string Missed = "MISSED";

    public const int MinReasonLength = 5;
    public const int MaxReasonLength = 300;

    public static readonly IReadOnlyList<(string Code, string Label)> Duties =
    [
        ("LEASING", "Leasing"), ("RENEWALS", "Renewals"), ("TURNS", "Turns"), ("MAINTENANCE", "Maintenance"), ("COLLECTIONS", "Collections"), ("FRONT_DESK", "Front desk"),
        ("COMMUNITY", "Community"), ("VENDOR", "Vendors"), ("UTILITIES", "Utilities"), ("CLOSE", "Month close and finance"), ("SAFETY", "Safety"), ("DATA", "Data feeds"),
        ("PARTNER", "University partners"), ("PROJECT", "Capital projects"), (General, "General property matters"),
    ];

    public static readonly IReadOnlySet<string> ScopeTypes = new HashSet<string>(StringComparer.Ordinal) { Property, Region, Organization };

    public static bool IsDuty(string? code) => code is not null && Duties.Any(d => d.Code == code);

    public static string Label(string code) => Duties.FirstOrDefault(d => d.Code == code).Label ?? code;

    /// <summary>The duty an exception belongs to: the rule that raised it says most; without one, its type. Seed 60 mirrors the type half.</summary>
    public static string DutyFor(string exceptionTypeCode, string? ruleKindCode) => ruleKindCode switch
    {
        ExceptionRules.PastDueAbove or ExceptionRules.BrokenPromisesAbove or ExceptionRules.CollectionRateBelow or ExceptionRules.RollTo60Above => "COLLECTIONS",
        ExceptionRules.VendorUninsuredAbove or ExceptionRules.ContractsUnreviewedAbove or ExceptionRules.DuplicateInvoicesAbove or ExceptionRules.BudgetCommittedAbove => "VENDOR",
        ExceptionRules.OverdueWorkOrdersAbove or ExceptionRules.PreventiveOverdueAbove or ExceptionRules.RepeatFailuresAbove => "MAINTENANCE",
        ExceptionRules.UrgentElectricalAbove or ExceptionRules.InspectionsOverdueAbove => "SAFETY",
        ExceptionRules.LeadsUnansweredAbove or ExceptionRules.ChecksStaleAbove or ExceptionRules.ArrivalsUnconfirmedAbove => "LEASING",
        ExceptionRules.RenewalsLapsedAbove => "RENEWALS",
        ExceptionRules.RentUnbilledAbove or ExceptionRules.DepositsOverdueAbove or ExceptionRules.PaymentsReturnedAbove or ExceptionRules.AddOnsUnbilledAbove => "COLLECTIONS",
        ExceptionRules.StayConflictsAbove or ExceptionRules.ArrivalSlotsOverAbove => "TURNS",
        ExceptionRules.TaxAppealsClosingAbove or ExceptionRules.ReservesShortAbove => "CLOSE",
        ExceptionRules.DiligenceOverdueAbove or ExceptionRules.OpeningItemsLateAbove => "PROJECT",
        ExceptionRules.ServiceMeasuresMissedAbove => "PARTNER",
        ExceptionRules.ContinuityLapsedAbove or ExceptionRules.LicencesExpiredAbove => "SAFETY",
        ExceptionRules.EnergyFilingsOverdueAbove => "UTILITIES",
        ExceptionRules.UnitIssuesLateAbove => "MAINTENANCE",
        ExceptionRules.ListingsMissingFeesAbove or ExceptionRules.ProgrammeThinAbove or ExceptionRules.LowReviewsUnansweredAbove => "LEASING",
        ExceptionRules.RequestsUnrepliedAbove or ExceptionRules.UrgentPartWaitsAbove => "MAINTENANCE",
        ExceptionRules.NetworkBreachDaysAbove => "UTILITIES",
        ExceptionRules.LiveFobsAbove or ExceptionRules.LargeEventsAheadAbove => "SAFETY",
        ExceptionRules.ServiceWorkLateAbove => "CLOSE",
        _ => exceptionTypeCode switch
        {
            "LEASING_PACE" => "LEASING",
            "FINANCIAL_VARIANCE" => "CLOSE",
            "RENEWAL" => "RENEWALS",
            "UNIT_TURN" => "TURNS",
            "UTILITY_ANOMALY" => "UTILITIES",
            "DATA_QUALITY" => "DATA",
            _ => ruleKindCode?.StartsWith("RESIDENT_", StringComparison.Ordinal) == true ? "COMMUNITY" : General,
        },
    };

    /// <summary>The first person in line who has not already said it is not theirs; null when nobody is left, which is a gap, never a guess.</summary>
    public static long? NextOwner(IEnumerable<DutyCandidate> candidates, IReadOnlySet<long> declined) =>
        candidates.OrderBy(c => c.CandidateRank).Where(c => !declined.Contains(c.UserKey)).Select(c => (long?)c.UserKey).FirstOrDefault();

    /// <summary>A reason for passing something on, or null when it is too short or too long.</summary>
    public static string? Reason(string? text) => text?.Trim() is { Length: >= MinReasonLength and <= MaxReasonLength } r ? r : null;

    /// <summary>Every property and duty with no primary, or a primary and no backup, anywhere up the chain (the property, its region, its organization).</summary>
    public static IReadOnlyList<DutyGap> Gaps(IReadOnlyList<DutyPlace> places, IReadOnlyList<DutyEntry> entries)
    {
        var byPlace = entries.ToLookup(e => (e.DutyCode, e.ScopeId));
        var gaps = new List<DutyGap>();
        foreach (var place in places)
        {
            foreach (var (code, _) in Duties)
            {
                var chain = byPlace[(code, place.PropertyId)].Concat(byPlace[(code, place.RegionId)]).Concat(byPlace[(code, place.OrganizationId)]).ToList();
                // A second level up counts as cover: routing goes there when the first person cannot take it.
                if (chain.Count == 0) gaps.Add(new DutyGap(place.PropertyId, code, true));
                else if (chain.Count == 1 && !chain[0].HasBackup) gaps.Add(new DutyGap(place.PropertyId, code, false));
            }
        }
        return gaps;
    }
}
