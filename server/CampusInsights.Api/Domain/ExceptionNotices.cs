namespace CampusInsights.Api.Domain;

/// <summary>An exception a run has just raised (never one that was already there).</summary>
public sealed record FreshException(Guid ExceptionId, string RuleKindCode, string? DatasetCode, string SeverityCode, Guid PropertyId, string Title);

/// <summary>A person in a role, with one property their scope includes. The key stays inside the data layer and these rules.</summary>
public sealed class NoticeRecipient
{
    public long UserKey { get; set; }
    public string RoleCode { get; set; } = "";
    public Guid PropertyId { get; set; }
}

public sealed record ExceptionNotice(long UserKey, string TypeCode, string Title, string Summary, string Route, Guid? RelatedId);

/// <summary>
/// Who hears about a newly raised exception (Phase 26 H6): only CRITICAL and HIGH, only people whose scope includes the property and whose role suits the kind of rule, once each.
/// A data feed raises one exception per property that reads it, so it is said once per dataset. Past <see cref="MaxPerPerson"/>, a person gets one summary instead. Delivery is in the app only.
/// </summary>
public static class ExceptionNotices
{
    /// <summary>Untuned starting value.</summary>
    public const int MaxPerPerson = 3;

    public static IReadOnlyList<string> RolesFor(string ruleKindCode) => ruleKindCode switch
    {
        ExceptionRules.OccupancyBelow => ["COO", "ASSET_MANAGER", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "LEASING_MANAGER"],
        ExceptionRules.PastDueAbove => ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.OverdueWorkOrdersAbove => ["FACILITIES", "REGIONAL_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.DatasetStatusAtLeast => ["DATA_ADMIN"],
        ExceptionRules.VendorUninsuredAbove => ["PROCUREMENT", "REGIONAL_MANAGER"],
        ExceptionRules.CovenantHeadroomBelow => ["FINANCE", "ASSET_MANAGER"],
        ExceptionRules.InspectionsOverdueAbove => ["LEGAL_RISK", "REGIONAL_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.VacantPositionsAbove => ["COO", "REGIONAL_MANAGER"],
        ExceptionRules.BudgetCommittedAbove => ["PROCUREMENT", "FINANCE"],
        ExceptionRules.ContractsUnreviewedAbove => ["PROCUREMENT", "REGIONAL_MANAGER"],
        ExceptionRules.DuplicateInvoicesAbove => ["PROCUREMENT", "FINANCE"],
        ExceptionRules.NewSupplyAbove => ["ASSET_MANAGER", "LEASING_MANAGER", "REGIONAL_MANAGER"],
        ExceptionRules.EnrolmentChangeBelow => ["ASSET_MANAGER", "REGIONAL_MANAGER"],
        ExceptionRules.NoTourSpendAbove => ["MARKETING", "LEASING_MANAGER"],
        ExceptionRules.ScoreDropAbove => ["REGIONAL_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.DebtMaturingAbove => ["FINANCE", "ASSET_MANAGER"],
        ExceptionRules.PlansNotSellingAbove => ["LEASING_MANAGER", "ASSET_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.PlansSoldEarlyAbove => ["LEASING_MANAGER", "ASSET_MANAGER"],
        ExceptionRules.ConcessionOverCapAbove => ["LEASING_MANAGER", "REGIONAL_MANAGER"],
        ExceptionRules.CollectionRateBelow => ["FINANCE", "PROPERTY_MANAGER", "REGIONAL_MANAGER"],
        ExceptionRules.RollTo60Above => ["FINANCE", "PROPERTY_MANAGER"],
        ExceptionRules.TurnsStuckAbove => ["FACILITIES", "PROPERTY_MANAGER"],
        ExceptionRules.TurnFailuresAbove => ["FACILITIES", "REGIONAL_MANAGER"],
        ExceptionRules.RepeatFailuresAbove => ["FACILITIES", "ASSET_MANAGER"],
        ExceptionRules.UrgentElectricalAbove => ["FACILITIES", "LEGAL_RISK", "PROPERTY_MANAGER"],
        ExceptionRules.LeadsUnansweredAbove => ["LEASING_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.RenewalsLapsedAbove => ["LEASING_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.RentUnbilledAbove => ["FINANCE", "PROPERTY_MANAGER"],
        ExceptionRules.ChecksStaleAbove => ["LEASING_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.ArrivalsUnconfirmedAbove => ["LEASING_MANAGER", "PROPERTY_MANAGER"],
        ExceptionRules.DepositsOverdueAbove => ["FINANCE", "PROPERTY_MANAGER", "LEGAL_RISK"],
        ExceptionRules.PaymentsReturnedAbove => ["FINANCE", "PROPERTY_MANAGER"],
        ExceptionRules.AddOnsUnbilledAbove => ["FINANCE", "PROPERTY_MANAGER"],
        ExceptionRules.StayConflictsAbove => ["LEASING_MANAGER", "FACILITIES"],
        ExceptionRules.ArrivalSlotsOverAbove => ["PROPERTY_MANAGER", "FACILITIES"],
        ExceptionRules.TaxAppealsClosingAbove => ["FINANCE", "ASSET_MANAGER", "LEGAL_RISK"],
        ExceptionRules.ReservesShortAbove => ["FINANCE", "ASSET_MANAGER"],
        ExceptionRules.DiligenceOverdueAbove => ["ASSET_MANAGER", "DEVELOPMENT"],
        ExceptionRules.ServiceMeasuresMissedAbove => ["COO", "REGIONAL_MANAGER"],
        ExceptionRules.ContinuityLapsedAbove => ["LEGAL_RISK", "PROPERTY_MANAGER"],
        ExceptionRules.EnergyFilingsOverdueAbove => ["FACILITIES", "ASSET_MANAGER"],
        ExceptionRules.LicencesExpiredAbove => ["LEGAL_RISK", "PROPERTY_MANAGER", "REGIONAL_MANAGER"],
        ExceptionRules.UnitIssuesLateAbove => ["FACILITIES", "PROPERTY_MANAGER"],
        ExceptionRules.OpeningItemsLateAbove => ["DEVELOPMENT", "COO", "PROPERTY_MANAGER"],
        ExceptionRules.ListingsMissingFeesAbove => ["LEASING_MANAGER", "MARKETING"],
        ExceptionRules.RequestsUnrepliedAbove => ["PROPERTY_MANAGER", "FACILITIES"],
        ExceptionRules.ProgrammeThinAbove => ["PROPERTY_MANAGER", "REGIONAL_MANAGER"],
        ExceptionRules.LowReviewsUnansweredAbove => ["MARKETING", "PROPERTY_MANAGER"],
        ExceptionRules.NetworkBreachDaysAbove => ["FACILITIES", "PROCUREMENT"],
        ExceptionRules.LiveFobsAbove => ["PROPERTY_MANAGER", "FACILITIES"],
        ExceptionRules.ServiceWorkLateAbove => ["COO", "REGIONAL_MANAGER"],
        ExceptionRules.UrgentPartWaitsAbove => ["FACILITIES", "PROCUREMENT"],
        ExceptionRules.LargeEventsAheadAbove => ["PROPERTY_MANAGER", "FACILITIES"],
        _ => [],
    };

    public static bool IsUrgent(FreshException e) => e.SeverityCode is "CRITICAL" or "HIGH";

    public static IReadOnlyList<ExceptionNotice> Plan(IReadOnlyList<FreshException> raised, IReadOnlyList<NoticeRecipient> recipients,
        IReadOnlyDictionary<Guid, long>? owners = null)
    {
        var notices = new List<ExceptionNotice>();
        foreach (var person in recipients.GroupBy(r => r.UserKey).OrderBy(g => g.Key))
        {
            // The owner has already had an "action needed" notice, so they are not also told for information.
            var mine = raised.Where(e => IsUrgent(e) && !(owners?.GetValueOrDefault(e.ExceptionId) == person.Key) && person.Any(r => r.PropertyId == e.PropertyId && RolesFor(e.RuleKindCode).Contains(r.RoleCode))).ToList();

            foreach (var feed in mine.Where(e => e.RuleKindCode == ExceptionRules.DatasetStatusAtLeast).GroupBy(e => e.DatasetCode))
                notices.Add(new ExceptionNotice(person.Key, "DATA_FEED", "A data feed needs attention", $"The {feed.Key} dataset is not current. Dashboards that read it show the same.", "/me/data-health", feed.First().ExceptionId));

            var others = mine.Where(e => e.RuleKindCode != ExceptionRules.DatasetStatusAtLeast).ToList();
            if (others.Count > MaxPerPerson)
                notices.Add(new ExceptionNotice(person.Key, "EXCEPTION_SUMMARY", $"{others.Count} new exceptions need attention", $"The first is: {others[0].Title}.", "/work?tab=exceptions", null));
            else
                notices.AddRange(others.Select(e => new ExceptionNotice(person.Key, "EXCEPTION", e.SeverityCode == "CRITICAL" ? "For information: new critical exception" : "For information: new high exception", e.Title, $"/work/exceptions/{e.ExceptionId}", e.ExceptionId)));
        }
        return notices;
    }
}
