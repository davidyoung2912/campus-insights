namespace CampusInsights.Api.Domain;

/// <summary>Where the metrics of one domain come from: datasets, warehouse tables and the semantic objects that read them (DAT-001).</summary>
public sealed record LineageEntry(string DomainCode, IReadOnlyList<string> Datasets, IReadOnlyList<string> WarehouseObjects, IReadOnlyList<string> SemanticObjects);

/// <summary>An agreed shape of a feed from one source system (INT-001). Specified only: the demonstration is loaded by script, so nothing enforces a contract at run time.</summary>
public sealed record SourceContract(string SourceCode, string Purpose, IReadOnlyList<string> Datasets, string DeliveryFrequency, IReadOnlyList<string> KeyFields,
    IReadOnlyList<string> RequiredFields, string RejectionRule, string ContractVersion);

/// <summary>
/// The lineage and source-contract catalogues. They are code, not data, because they describe how the system is built: a test fails when a metric domain in the seeded
/// metric definitions has no lineage, and when a source system in the seed has no contract.
/// </summary>
public static class IntegrationCatalog
{
    private static LineageEntry L(string domain, string[] datasets, string[] tables, string[] semantic) => new(domain, datasets, tables, semantic);

    public static readonly IReadOnlyList<LineageEntry> Lineage =
    [
        L("OCCUPANCY", ["INVENTORY", "LEASING"], ["dw.FactPropertyOperatingSnapshot", "dw.FactLeasingPaceSnapshot", "dw.FactUnitTurn"],
            ["sem.fnOccupancyInventoryAsOf", "sem.fnPreleasingAsOf", "sem.fnOccupancyTrend", "sem.fnExpectedVacancy", "sem.fnTurnReadiness", "sem.fnInventoryUtilization"]),
        L("LEASING", ["LEASING", "LEASING_FUNNEL"], ["dw.FactLeasingPaceSnapshot", "dw.FactApplication", "dw.FactApplicationStageEvent", "dw.FactLeaseAgreement"],
            ["sem.fnLeasingPaceAsOf", "sem.fnLeasingPaceCurve", "sem.fnLeasingFunnel", "sem.fnApplicationStageTransitions", "sem.fnLeaseCancellationCohort", "sem.fnOpenApplications", "sem.fnLeadResponse", "sem.fnLeadToLease"]),
        L("RENEWALS", ["LEASING"], ["dw.FactLeaseAgreement", "dw.FactRenewalEvent"], ["sem.fnRenewalCohorts"]),
        L("REVENUE", ["LEASING", "FINANCIAL_ACTUALS"], ["dw.FactLeaseChargeSchedule", "dw.FactReceivableSnapshot", "dw.FactLeaseAgreement"], ["sem.fnLeaseRent", "sem.fnReceivablesAsOf"]),
        L("FINANCE", ["FINANCIAL_ACTUALS", "BUDGET_FORECAST"], ["dw.FactFinancialTransaction", "dw.FactBudgetLine", "dw.FactForecastLine", "dw.AccountMapping", "dw.FinancialPeriodStatus", "dw.FactReceivableSnapshot", "dw.FactCashApplication"],
            ["sem.fnFinanceActuals", "sem.fnFinanceBudget", "sem.fnFinanceForecast", "sem.fnReceivablesAsOf"]),
        L("EXPENSES", ["FINANCIAL_ACTUALS", "FACILITIES", "PROCUREMENT"], ["dw.FactFinancialTransaction", "dw.FactWorkOrder", "dw.FactVendorContract", "dw.FactVendorInvoice", "dw.FactPurchaseOrder"], ["sem.fnExpenseControl", "sem.fnVendorSpend"]),
        L("FORECAST", ["LEASING", "INVENTORY"], ["dw.FactLeasingPaceSnapshot", "dw.FactPropertyOperatingSnapshot", "app.ForecastVersion"], ["sem.fnLeasingPaceCurve", "sem.fnOccupancyTrend"]),
        L("FACILITIES", ["FACILITIES"], ["dw.FactWorkOrder", "dw.FactUnitTurn"], ["sem.fnWorkOrderBacklog", "sem.fnWorkOrderCompletions", "sem.fnUnitTurns", "sem.fnTurnCycleDays"]),
        L("MARKETING", ["MARKETING"], ["dw.FactMarketingSpend", "dw.FactProspect"], ["sem.fnMarketingChannels"]),
        L("ASSET", ["FINANCIAL_ACTUALS", "BUDGET_FORECAST", "DEVELOPMENT"], ["dw.FactUnderwritingNoi", "dw.FactAssetPlanMilestone", "dw.FactPropertyValuation", "dw.FactDebtService", "dw.FactProjectBenefit"],
            ["sem.fnUnderwritingNoi", "sem.fnAssetPlanMilestones", "sem.fnPropertyValuationAsOf", "sem.fnDebtService", "sem.fnProjectReturns"]),
        L("ENTERPRISE", [], ["app.Exception", "app.ActionItem"], ["sem.fnExceptionActivity"]),
        L("DEVELOPMENT", ["DEVELOPMENT"], ["dw.DimProject", "dw.FactCapitalProjectCost", "dw.FactProjectMilestone"], ["sem.fnCapitalProjects", "sem.fnProjectMilestones"]),
        L("PARTNERSHIP", ["PARTNERSHIPS"], ["dw.FactPartnershipAgreement", "dw.FactPartnershipObligation"], ["sem.fnPartnershipObligations"]),
        L("INVESTOR", ["OWNERSHIP"], ["dw.FactOwnershipCommitment", "dw.FactOwnershipDistribution"], ["sem.fnOwnershipPosition"]),
        L("LEGAL", ["LEGAL"], ["dw.FactLegalObligation"], ["sem.fnLegalObligations"]),
        // The review pages read these tables with scoped SQL, so they have no semantic objects.
        L("UTILITIES", ["UTILITY_READINGS"], ["dw.FactUtilityReading", "dw.FactUtilityTariff", "dw.FactUtilityOverage"], []),
        L("CAMPAIGNS", ["CAMPAIGN_RESULTS"], ["dw.FactCampaign", "dw.FactCampaignMonth", "dw.FactCampaignEvent"], []),
        L("WORKFORCE", ["STAFFING"], ["dw.FactStaffPosition", "dw.FactStaffWeek"], []),
        L("RISK", ["SAFETY_RECORDS"], ["dw.FactSafetyIncident", "dw.FactSafetyInspection"], []),
    ];

    public static LineageEntry? LineageFor(string domainCode) => Lineage.FirstOrDefault(l => string.Equals(l.DomainCode, domainCode, StringComparison.OrdinalIgnoreCase));

    private static SourceContract C(string source, string purpose, string[] datasets, string frequency, string[] keys, string[] required, string version = "0.1") =>
        new(source, purpose, datasets, frequency, keys, required, Rejection, version);

    public const string Rejection = "A record that lacks a required field, repeats a key in the same batch, or carries a value the mapping does not know is rejected and counted in the batch's rejected rows, never silently dropped.";

    public static readonly IReadOnlyList<SourceContract> Contracts =
    [
        C("IDENTITY", "Who a person is: the claims the sign-in provider issues. The demonstration signs in inside the API; a production identity provider would issue the same claims.", [], "ON_SIGN_IN",
            ["subject"], ["subject", "displayName", "email", "status"]),
        C("SYN-PMS", "Property master and bed inventory: the properties, buildings, units, beds and the occupancy snapshots.", ["PROPERTY_MASTER", "INVENTORY"], "DAILY",
            ["propertyCode", "bedCode", "snapshotDate"], ["propertyCode", "regionCode", "totalBedCapacity", "bedCode", "inventoryClass", "rentableBeds", "physicalOccupiedBeds", "leasedBeds", "snapshotDate"]),
        C("SYN-CRM", "Leasing CRM: prospects, inquiries, applications and stage events.", ["LEASING_FUNNEL"], "DAILY",
            ["prospectCode", "applicationCode", "eventAtUtc"], ["prospectCode", "propertyCode", "createdDate", "applicationCode", "stageCode", "eventAtUtc", "outcomeCode"]),
        C("SYN-LEASE", "Lease administration: executed leases, allocations, charges and cancellations.", ["LEASING"], "DAILY",
            ["leaseCode"], ["leaseCode", "propertyCode", "termCode", "leaseStatusCode", "executedDate", "allocatedBedCount", "monthlyRent"]),
        C("SYN-GL", "General ledger: financial transactions by account, property and accounting date.", ["FINANCIAL_ACTUALS"], "DAILY",
            ["transactionCode"], ["transactionCode", "propertyCode", "accountCode", "accountingDate", "amount", "currencyCode"]),
        C("SYN-PLAN", "Planning: budget and forecast by account, property and month.", ["BUDGET_FORECAST"], "MONTHLY",
            ["propertyCode", "accountCode", "month", "scenarioCode"], ["propertyCode", "accountCode", "month", "scenarioCode", "amount", "currencyCode"]),
        C("SYN-MAINT", "Facilities: work orders and unit turns.", ["FACILITIES"], "DAILY",
            ["workOrderCode"], ["workOrderCode", "propertyCode", "priorityCode", "statusCode", "openedDate", "completedDate", "actualCost"]),
        C("SYN-MKT", "Marketing: spend and lead source by channel and month.", ["MARKETING"], "WEEKLY",
            ["channelCode", "month"], ["channelCode", "propertyCode", "month", "spendAmount", "currencyCode"]),
        C("SYN-PROJECT", "Development projects: budget lines and milestones.", ["DEVELOPMENT"], "MONTHLY",
            ["projectCode", "milestoneCode"], ["projectCode", "propertyCode", "budgetAmount", "milestoneCode", "plannedDate", "actualDate"]),
        C("SYN-PARTNER", "University partnerships: agreements and obligations with their evidence.", ["PARTNERSHIPS"], "MONTHLY",
            ["agreementCode", "obligationCode"], ["agreementCode", "propertyCode", "obligationCode", "dueDate", "statusCode", "evidenceReference"]),
        C("SYN-OWNER", "Ownership reporting: commitments, contributions and distributions by vehicle.", ["OWNERSHIP"], "MONTHLY",
            ["vehicleCode", "snapshotDate"], ["vehicleCode", "snapshotDate", "committedAmount", "contributedAmount", "distributedAmount", "currencyCode"]),
        C("SYN-LEGAL", "Legal register: obligation dates, owners and statuses only, never document content.", ["LEGAL"], "MONTHLY",
            ["obligationCode"], ["obligationCode", "propertyCode", "obligationTypeCode", "dueDate", "ownerRoleCode", "statusCode"]),
    ];
}
