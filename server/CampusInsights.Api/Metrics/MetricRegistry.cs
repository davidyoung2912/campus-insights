namespace CampusInsights.Api.Metrics;

/// <summary>One metric's governed definition (docs/02 section 1.3). The same rows are seeded into <c>ops.MetricDefinition</c>; a test fails if the two drift.</summary>
public sealed record MetricDefinitionEntry(
    string Code, string Name, string DomainCode, string Definition, string Formula, string UnitCode, string AggregationRule,
    string OwnerRoleCode, string CertificationStatusCode, string Version,
    string DateBasis, string ZeroDenominatorBehavior);

/// <summary>
/// The metric registry in code. A metric is certified here only when its hand-calculated fixture in docs/kpi-fixtures.md passes. 3a registers OCC-001..007;
/// 3b adds the leasing metrics LEA-001, 002, 004..013 and 015 (LEA-003 tours completed is not modelled: the seed records bookings only); Phase 9 adds FIN-001..013 and REV-007, 008, 010; Phase 10 adds MNT-001..004, 006..008, OCC-012 and MKT-001..005; Phase 12 adds DEV-001 and DEV-002. Where a definition is a ratio the aggregation rule is RATIO_OF_SUMS: sums of numerators over sums of denominators,
/// never an average of property percentages.
/// </summary>
public static class MetricRegistry
{
    public const string OccupancyDomain = "OCCUPANCY";
    public const string LeasingDomain = "LEASING";
    public const string FinanceDomain = "FINANCE";
    public const string AssetDomain = "ASSET";
    public const string FacilitiesDomain = "FACILITIES";
    public const string MarketingDomain = "MARKETING";
    public const string DevelopmentDomain = "DEVELOPMENT";
    public const string PartnershipDomain = "PARTNERSHIP";
    public const string InvestorDomain = "INVESTOR";
    public const string LegalDomain = "LEGAL";
    public const string SyntheticCertified = "SYNTHETIC_CERTIFIED";
    public const string Illustrative = "ILLUSTRATIVE";
    public const string Version = "1.0";

    public const string TotalPhysicalInventory = "OCC-001";
    public const string RentableBeds = "OCC-002";
    public const string OfflineBeds = "OCC-003";
    public const string LeasedOccupancy = "OCC-004";
    public const string PhysicalOccupancy = "OCC-005";
    public const string PreleasingPercentage = "OCC-006";
    public const string AvailableBeds = "OCC-007";

    public const string UniqueProspects = "LEA-001";
    public const string InquiryEvents = "LEA-002";
    public const string ToursCompleted = "LEA-003";
    public const string LeadToApplication = "LEA-004";
    public const string ApplicationToLease = "LEA-005";
    public const string ExecutedLeaseAgreements = "LEA-006";
    public const string GrossLeasedBeds = "LEA-007";
    public const string CancelledLeasedBeds = "LEA-008";
    public const string NetLeasedBeds = "LEA-009";
    public const string LeasingPace = "LEA-010";
    public const string TargetAttainment = "LEA-011";
    public const string PriorYearPaceDelta = "LEA-012";
    public const string AverageDaysInStage = "LEA-013";
    public const string CancellationRate = "LEA-015";

    public const string OperatingRevenue = "FIN-001";
    public const string OperatingExpenses = "FIN-002";
    public const string Noi = "FIN-003";
    public const string NoiMargin = "FIN-004";
    public const string RevenueBudgetVariance = "FIN-005";
    public const string ExpenseBudgetVariance = "FIN-006";
    public const string NoiBudgetVariance = "FIN-007";
    public const string BudgetVariancePercent = "FIN-008";
    public const string ForecastVariance = "FIN-009";
    public const string RevenuePerBed = "FIN-010";
    public const string ExpensePerBed = "FIN-011";
    public const string NoiPerBed = "FIN-012";
    public const string ControllableExpensePerBed = "FIN-013";
    public const string ReceivablesBalance = "REV-007";
    public const string AgedReceivables = "REV-008";
    public const string DelinquentRate = "REV-010";
    public const string ExpenseRunRate = "FIN-014";
    public const string ForecastAccuracy = "FIN-016";
    public const string ForecastBias = "FIN-017";
    public const string ActualizedForecastShare = "FIN-018";
    public const string NoiGrowth = "AST-001";
    public const string UnderwritingNoiVariance = "AST-002";
    public const string MilestoneCompletion = "AST-003";
    public const string ReturnOnCapitalImprovement = "AST-004";
    public const string ImpliedCapRate = "AST-005";
    public const string DebtServiceCoverage = "AST-006";

    public const string OpenWorkOrders = "MNT-001";
    public const string WorkOrderBacklogAge = "MNT-002";
    public const string WorkOrderSlaCompliance = "MNT-003";
    public const string AverageResolutionTime = "MNT-004";
    public const string TurnCycleTime = "MNT-006";
    public const string TurnCostPerUnit = "MNT-007";
    public const string ReadyByDateRate = "MNT-008";
    public const string FutureAvailabilityExposure = "OCC-012";
    public const string MarketingSpend = "MKT-001";
    public const string CostPerLead = "MKT-002";
    public const string CostPerApplication = "MKT-003";
    public const string CostPerExecutedLease = "MKT-004";
    public const string ChannelLeadToLease = "MKT-005";
    public const string DevelopmentCostVariance = "DEV-001";
    public const string DevelopmentScheduleVariance = "DEV-002";
    public const string PartnershipObligationCompletion = "P3-001";
    public const string CapitalContributedShare = "INV-002";
    public const string DistributionsToPaidIn = "INV-003";
    public const string LegalObligationCompletion = "LEG-001";

    public const string RevenueDomain = "REVENUE";
    public const string RenewalDomain = "RENEWALS";
    public const string RenewalEligibleBeds = "REN-001";
    public const string RenewalOffersIssued = "REN-002";
    public const string RenewalAcceptedBeds = "REN-003";
    public const string RenewalExecutedBeds = "REN-004";
    public const string RenewalConversionRate = "REN-005";
    public const string RenewalOfferRate = "REN-006";
    public const string RenewalCohortMaturity = "REN-009";
    public const string AverageContractualRent = "LEA-016";
    public const string EffectiveRentPerBedMonth = "LEA-017";
    public const string ConcessionRate = "LEA-018";
    public const string ContractualScheduledRent = "REV-001";
    public const string ScheduledConcessions = "REV-002";
    public const string EffectiveContractualRent = "REV-003";

    public const string ExpectedVacancyBeds = "OCC-008";
    public const string TurnReadinessRate = "OCC-010";
    public const string AverageDaysToReady = "OCC-011";
    public const string InventoryUtilization = "OCC-013";
    public const string OpenApplicationAge = "LEA-014";
    public const string LeadResponseTime = "LEA-019";
    public const string LeadToLeaseConversion = "LEA-020";

    public const string EnterpriseDomain = "ENTERPRISE";
    public const string ExceptionExposure = "ENT-001";
    public const string ActionOverdueRate = "ENT-002";
    public const string TimeToAcknowledge = "ENT-003";
    public const string TimeToResolve = "ENT-004";

    public const string ExpensesDomain = "EXPENSES";
    public const string CommitmentExposure = "EXP-002";
    public const string VendorSpendConcentration = "EXP-003";
    public const string UtilityCostPerBed = "EXP-006";
    public const string ControllableExpenseVariance = "EXP-008";
    public const string VendorSlaCompliance = "EXP-010";

    public const string ForecastDomain = "FORECAST";
    public const string LeasingPaceForecastCode = "FCT-001";
    public const string OccupancyForecastCode = "FCT-002";
    public const string ForecastBacktestErrorCode = "FCT-003";

    // Campus Crew performance (CRW6b). Calculated by CrewPerformance; the domain is FACILITIES because the work is maintenance work.
    public const string CrewAcceptanceTime = "CRW-001";
    public const string CrewDeclineRate = "CRW-002";
    public const string CrewFirstTimeFix = "CRW-003";
    public const string CrewReworkRate = "CRW-004";
    public const string CrewLateFinish = "CRW-005";
    public const string CrewEvidenceCompleteness = "CRW-006";
    public const string CrewComplianceExpiry = "CRW-007";

    private const string SnapshotBasis = "Latest property operating snapshot on or before the as-of date (property time zone dates).";
    private const string RatioZero = "UNAVAILABLE (no value, never 0) when the denominator is 0.";
    private const string CountZero = "A true 0 is a value; a property with no snapshot contributes nothing and lowers coverage.";

    public static IReadOnlyList<MetricDefinitionEntry> All { get; } =
    [
        new(TotalPhysicalInventory, "Total Physical Inventory", OccupancyDomain,
            "Count of physical beds under the bed inventory basis, rentable or offline.",
            "TotalBedCapacity at the latest snapshot on or before the as-of date", "BEDS", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(RentableBeds, "Rentable Beds", OccupancyDomain,
            "Beds considered rentable under the inventory policy at the snapshot date.",
            "RentableBeds", "BEDS", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(OfflineBeds, "Offline Beds", OccupancyDomain,
            "Beds excluded from rentable inventory for an approved reason at the snapshot date.",
            "OfflineBeds (Total Physical Inventory - Rentable Beds)", "BEDS", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(LeasedOccupancy, "Leased Occupancy", OccupancyDomain,
            "Share of rentable beds covered by qualifying leases at the as-of date.",
            "LeasedBeds / RentableBeds", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, SnapshotBasis, RatioZero),
        new(PhysicalOccupancy, "Physical Occupancy", OccupancyDomain,
            "Share of rentable beds physically occupied at the snapshot date.",
            "PhysicalOccupiedBeds / RentableBeds", "PERCENT", "RATIO_OF_SUMS",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, RatioZero),
        new(PreleasingPercentage, "Preleasing Percentage", OccupancyDomain,
            "Share of rentable beds covered by net executed leases for a future academic term, as of a snapshot date.",
            "NetLeasedBeds (term, latest pace snapshot on or before as-of) / RentableBeds", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version,
            "Latest leasing pace snapshot for the term on or before the as-of date; rentable beds from the operating snapshot on the same as-of date.", RatioZero),
        new(AvailableBeds, "Available Beds", OccupancyDomain,
            "Rentable beds not committed under a qualifying lease at the as-of date.",
            "RentableBeds - LeasedBeds - HeldBeds (HeldBeds = 0, not modelled)", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(UniqueProspects, "Unique Prospects", LeasingDomain,
            "Count of distinct prospect identities whose first qualifying inquiry falls in the selected period and scope.",
            "COUNT(DISTINCT ProspectKey) where first inquiry date is in the period", "COUNT", "DISTINCT_COUNT_PER_PROPERTY",
            "LEASING_MANAGER", SyntheticCertified, Version, "First inquiry date (acquisition cohort).", "A true 0 is a value. Prospects are attributed to one property, so counts add across properties."),
        new(InquiryEvents, "Inquiry / Lead Events", LeasingDomain,
            "Number of qualifying inquiry events (web and phone inquiries) received during the selected period.",
            "COUNT(LeadEventKey) where EventTypeCode IN (WEB_INQUIRY, PHONE_INQUIRY) and event date is in the period", "COUNT", "SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Event date.", "A true 0 is a value."),
        new(ToursCompleted, "Tours Completed", LeasingDomain,
            "Count of tours completed in the selected period and scope. A booked tour that has not happened is not counted.",
            "COUNT(LeadEventKey) where EventTypeCode = TOUR_COMPLETED and event date is in the period", "COUNT", "SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Tour completion date.", "A true 0 is a value."),
        new(LeadToApplication, "Lead-to-Application Conversion", LeasingDomain,
            "Share of eligible prospect cohort members who submit an application within the conversion window.",
            "Prospects with an application within LeadToApplicationWindowDays / Prospects whose window has fully elapsed at the as-of date", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "First inquiry date, fixed conversion window (30 days, untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(ApplicationToLease, "Application-to-Executed-Lease Conversion", LeasingDomain,
            "Share of eligible submitted applications that result in an executed lease within the conversion window.",
            "Applications with an EXECUTED stage outcome within ApplicationToLeaseWindowDays / Applications whose window has fully elapsed at the as-of date", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Application created date, fixed conversion window (60 days, untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(ExecutedLeaseAgreements, "Executed Lease Agreements", LeasingDomain,
            "Count of distinct lease agreements executed for the term, cumulative at the pace snapshot.",
            "ExecutedLeaseCount at the latest pace snapshot on or before the as-of date", "COUNT", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(GrossLeasedBeds, "Gross Executed Leased Beds", LeasingDomain,
            "Beds covered by qualifying executed leases for the term, before cancellations, cumulative at the pace snapshot.",
            "GrossLeasedBeds at the latest pace snapshot on or before the as-of date", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(CancelledLeasedBeds, "Cancelled Leased Beds", LeasingDomain,
            "Beds from executed leases for the term that were subsequently cancelled, cumulative at the pace snapshot.",
            "CancelledBeds at the latest pace snapshot on or before the as-of date", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(NetLeasedBeds, "Net Leased Beds", LeasingDomain,
            "Gross executed leased beds less cancelled leased beds for the term.",
            "Gross Executed Leased Beds - Cancelled Leased Beds", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(LeasingPace, "Leasing Pace", LeasingDomain,
            "Net leased beds for an academic term at a pace snapshot, as a share of the term's rentable bed basis (the property's target rentable beds).",
            "Net Leased Beds / TargetRentableBeds (basis stated in every response)", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(TargetAttainment, "Leasing Target Attainment", LeasingDomain,
            "Net leased beds compared with the approved leasing target for the same scope and snapshot.",
            "Net Leased Beds / TargetBeds (leasing target, which is not the rentable basis)", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(PriorYearPaceDelta, "Prior-Year Leasing Pace Delta", LeasingDomain,
            "Difference between current and prior-year leasing pace at the matched academic milestone, in percentage points, over the properties that have both.",
            "Current pace - prior-year pace at the same DaysBeforeTermStart, over the matched property cohort", "PERCENT_POINTS", "RATIO_OF_SUMS_DIFFERENCE",
            "LEASING_MANAGER", SyntheticCertified, Version, "Matched DaysBeforeTermStart of the latest pace snapshot on or before the as-of date; same term type, prior academic year.", "UNAVAILABLE (N/A, never 0) when no property has both a current and a matched prior-year snapshot, or a basis is 0."),
        new(AverageDaysInStage, "Average Days in Funnel Stage", LeasingDomain,
            "Average elapsed days from entering a funnel stage to the next stage, for completed transitions.",
            "SUM(NextStageAt - StageEntryAt) / COUNT(completed transitions); median and 90th percentile reported alongside", "DAYS", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Applications created in the period; the transition completed on or before the as-of date.", "UNAVAILABLE (no value, never 0) when the stage has no completed transitions."),
        new(CancellationRate, "Lease Cancellation Rate", LeasingDomain,
            "Share of the mature executed lease cohort cancelled within the cancellation window after execution.",
            "Mature executed agreements cancelled within CancellationWindowDays / Mature executed agreements (executed at least the window before the as-of date)", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Lease execution date; cancellation event within 30 days (untuned) of execution.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(OperatingRevenue, "Operating Revenue", FinanceDomain,
            "Operating revenue on the approved NOI basis: mapped operating revenue accounts less mapped contra-revenue (concessions), the REV-006 net basis, for the scope and accounting months.",
            "SUM(Amount, NoiClass REVENUE) - SUM(Amount, NoiClass CONTRA_REVENUE)", "CURRENCY", "SUM",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the APPROVED account mapping in effect on the first day of the month; actual ledger months on or before the as-of date.", "A true 0 is a value; a property with no ledger rows in the period contributes nothing and lowers coverage."),
        new(OperatingExpenses, "Operating Expenses", FinanceDomain,
            "Mapped property operating expense accounts for the scope and accounting months. Capital improvements and other excluded accounts are not operating expenses.",
            "SUM(Amount, NoiClass OPERATING_EXPENSE)", "CURRENCY", "SUM",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the APPROVED account mapping in effect on the first day of the month; actual ledger months on or before the as-of date.", "A true 0 is a value; a property with no ledger rows in the period contributes nothing and lowers coverage."),
        new(Noi, "Net Operating Income (NOI)", FinanceDomain,
            "Operating revenue less operating expenses on the approved basis. Synthetic values are illustrative.",
            "Operating Revenue - Operating Expenses", "CURRENCY", "RECOMPUTE",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the APPROVED account mapping in effect on the first day of the month; actual ledger months on or before the as-of date.", "A true 0 is a value; a property with no ledger rows in the period contributes nothing and lowers coverage."),
        new(NoiMargin, "NOI Margin", FinanceDomain,
            "Net operating income as a share of operating revenue.",
            "NOI / Operating Revenue", "PERCENT", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the APPROVED account mapping in effect on the first day of the month; actual ledger months on or before the as-of date.", "UNAVAILABLE (no value, never 0) when operating revenue is 0."),
        new(RevenueBudgetVariance, "Revenue Budget Variance", FinanceDomain,
            "Actual operating revenue less approved budget revenue for the same scope, months and currency. Positive is favourable.",
            "Actual Operating Revenue - Approved Budget Revenue", "CURRENCY", "SUM_OF_DIFFERENCE",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the approved budget version of each fiscal year.", "UNAVAILABLE (no value, never 0) when the comparison basis has no lines for the scope and months."),
        new(ExpenseBudgetVariance, "Expense Budget Variance", FinanceDomain,
            "Actual operating expenses less approved budget expenses for the same scope, months and currency. Positive is unfavourable.",
            "Actual Operating Expenses - Approved Budget Expenses", "CURRENCY", "SUM_OF_DIFFERENCE",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the approved budget version of each fiscal year.", "UNAVAILABLE (no value, never 0) when the comparison basis has no lines for the scope and months."),
        new(NoiBudgetVariance, "NOI Budget Variance", FinanceDomain,
            "Actual NOI less budget NOI on the same basis and period. Positive is favourable. The NOI bridge parts add up to this figure.",
            "Actual NOI - Budget NOI", "CURRENCY", "SUM_OF_DIFFERENCE",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the approved budget version of each fiscal year.", "UNAVAILABLE (no value, never 0) when the comparison basis has no lines for the scope and months."),
        new(BudgetVariancePercent, "Budget Variance Percentage", FinanceDomain,
            "Budget variance (revenue, expenses, NOI or an account) as a share of the absolute budget.",
            "(Actual - Budget) / ABS(Budget)", "PERCENT", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the approved budget version of each fiscal year.", "UNAVAILABLE (N/A, never 0) when the budget is 0 or absent."),
        new(ForecastVariance, "Forecast Variance", FinanceDomain,
            "Actual NOI less the latest forecast NOI for the same scope and months (the comparison is named in every response). Positive is favourable.",
            "Actual NOI - Latest Forecast NOI", "CURRENCY", "SUM_OF_DIFFERENCE",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the latest forecast version of each fiscal year (CURRENT, else WORKING), base case.", "UNAVAILABLE (no value, never 0) when the comparison basis has no lines for the scope and months."),
        new(RevenuePerBed, "Revenue per Rentable Bed", FinanceDomain,
            "Operating revenue for the period over the average rentable beds of the period (a period total, not a monthly rate).",
            "Operating Revenue / Average Rentable Beds", "CURRENCY", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; average of the month-end rentable beds over the months of the period.", "UNAVAILABLE (no value, never 0) when there is no rentable bed basis for the period."),
        new(ExpensePerBed, "Expense per Rentable Bed", FinanceDomain,
            "Operating expenses for the period over the average rentable beds of the period.",
            "Operating Expenses / Average Rentable Beds", "CURRENCY", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; average of the month-end rentable beds over the months of the period.", "UNAVAILABLE (no value, never 0) when there is no rentable bed basis for the period."),
        new(NoiPerBed, "NOI per Rentable Bed", FinanceDomain,
            "NOI for the period over the average rentable beds of the period.",
            "NOI / Average Rentable Beds", "CURRENCY", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; average of the month-end rentable beds over the months of the period.", "UNAVAILABLE (no value, never 0) when there is no rentable bed basis for the period."),
        new(ControllableExpensePerBed, "Controllable Expense per Bed", FinanceDomain,
            "Controllable operating expenses (accounts the approved mapping marks controllable) over the average rentable beds of the period.",
            "Controllable Operating Expenses / Average Rentable Beds", "CURRENCY", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; average of the month-end rentable beds over the months of the period.", "UNAVAILABLE (no value, never 0) when there is no rentable bed basis for the period."),
        new(ReceivablesBalance, "Accounts Receivable Balance", FinanceDomain,
            "Open receivable balance at the latest snapshot on or before the as-of date, summed over the properties in scope. Aggregates only.",
            "SUM(OpenBalance) at each property's latest snapshot", "CURRENCY", "SEMI_ADDITIVE_SUM",
            "FINANCE", SyntheticCertified, Version, "Latest receivable snapshot on or before the as-of date (one date per property).", "A true 0 is a value; a property with no snapshot contributes nothing and lowers coverage."),
        new(AgedReceivables, "Aged Receivables", FinanceDomain,
            "Open receivable balance by age bucket (current, 1-30, 31-60, 61-90, 90+ days) at the latest snapshot. Aggregates only.",
            "SUM(OpenBalance) by AgingBucketCode at each property's latest snapshot", "CURRENCY", "SEMI_ADDITIVE_SUM",
            "FINANCE", SyntheticCertified, Version, "Latest receivable snapshot on or before the as-of date (one date per property).", "A true 0 is a value; a property with no snapshot contributes nothing and lowers coverage."),
        new(DelinquentRate, "Delinquent Balance Rate", FinanceDomain,
            "Receivables 31 or more days past due as a share of the open receivable balance (the denominator is shown).",
            "Open balance in buckets 31_60, 61_90 and 90_PLUS / Open balance in all buckets", "PERCENT", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Latest receivable snapshot on or before the as-of date; threshold DelinquentBuckets (untuned).", "UNAVAILABLE (no value, never 0) when the open balance is 0."),
        new(ExpenseRunRate, "Expense Run Rate", FinanceDomain,
            "Operating expenses projected for the months left in the calendar year: the average monthly operating expenses of the last 3 months of the period, times the months remaining after the period ends. A simple average with no seasonality adjustment.",
            "(Operating expenses of the last 3 months / 3) x Months remaining in the calendar year", "CURRENCY", "SUM_OF_DIFFERENCE",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; the last 3 months ending at the period end, each with a ledger line.", "UNAVAILABLE (no value, never 0) when the period has fewer than 3 months or one of the last 3 has no ledger line. 0 months remaining is a true 0."),
        new(ForecastAccuracy, "Forecast Accuracy (WAPE)", FinanceDomain,
            "Weighted absolute percentage error of the latest forecast NOI against actual NOI, over the closed property-months that have both. The forecast is the latest version, not one frozen 30, 60 or 90 days before period end.",
            "SUM(ABS(Actual NOI - Forecast NOI)) / SUM(ABS(Actual NOI))", "PERCENT", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; closed or restated months only; property by month.", "UNAVAILABLE (N/A, never 0) when no closed property-month has both, or the actual NOI is 0 in total."),
        new(ForecastBias, "Forecast Bias", FinanceDomain,
            "Signed forecast error as a share of actual NOI, on the same property-months as forecast accuracy. Positive means the forecast was above actual; negative means below.",
            "SUM(Forecast NOI - Actual NOI) / SUM(ABS(Actual NOI))", "PERCENT", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; closed or restated months only; property by month.", "UNAVAILABLE (N/A, never 0) when no closed property-month has both, or the actual NOI is 0 in total."),
        new(ActualizedForecastShare, "Actualized Forecast Share", FinanceDomain,
            "Share of the months in the period that have a forecast whose actual NOI is closed. Status metadata decides: a month is actualized only when its period is closed or restated and it has ledger lines.",
            "Months with a forecast and closed actuals / Months with a forecast", "PERCENT", "RATIO_OF_SUMS",
            "FINANCE", SyntheticCertified, Version, "Accounting date month; period status from the financial period calendar.", "UNAVAILABLE (N/A, never 0) when no month in the period has a forecast."),
        new(NoiGrowth, "NOI Growth", AssetDomain,
            "Growth in NOI against the same months a year earlier, over the same-store cohort: the properties with a NOI in both periods. Not adjusted for ownership share or acquisitions.",
            "(Sum of current NOI - Sum of prior-year NOI) / ABS(Sum of prior-year NOI)", "PERCENT", "RATIO_OF_SUMS",
            "ASSET_MANAGER", SyntheticCertified, Version, "Accounting date month; the period and the same months of the previous year.", "UNAVAILABLE (N/A, never 0) when no property has a NOI in both periods, or the prior-year NOI of the cohort is 0."),
        new(UnderwritingNoiVariance, "Underwriting NOI Variance", AssetDomain,
            "Actual NOI less the original underwriting NOI for the same properties and months. A reforecast underwriting version is kept separate and never replaces the original. Positive is favourable.",
            "Sum of actual NOI - Sum of original underwriting NOI", "CURRENCY", "SUM_OF_DIFFERENCE",
            "ASSET_MANAGER", SyntheticCertified, Version, "Accounting date month; closed or restated months that have both an actual and an underwriting NOI.", "UNAVAILABLE (no value, never 0) when no property-month has both."),
        new(MilestoneCompletion, "Asset Plan Milestone Completion", AssetDomain,
            "Share of the asset plan milestones due in the period that were completed on or before the as-of date. A milestone count is not a measure of benefit realized.",
            "Milestones completed / Milestones due in the period", "PERCENT", "RATIO_OF_SUMS",
            "ASSET_MANAGER", SyntheticCertified, Version, "Milestone due date within the period and on or before the as-of date; completion date on or before the as-of date.", "UNAVAILABLE (N/A, never 0) when no milestone is due in the period."),
        new(ReturnOnCapitalImprovement, "Return on Capital Improvement", AssetDomain,
            "Measured annual NOI benefit of completed capital projects over the capital invested in them. A measured association, not a proven cause.",
            "Sum of (Measured annual NOI - Baseline annual NOI) / Sum of invested capital", "PERCENT", "RATIO_OF_SUMS",
            "ASSET_MANAGER", SyntheticCertified, Version, "Latest benefit measurement on or before the as-of date; invested capital is the approved actual cost to the as-of date.", "UNAVAILABLE (N/A, never 0) when there is no completed project with a measured benefit in the caller's project grants, or invested capital is 0."),
        new(ImpliedCapRate, "Implied Capitalization Rate", AssetDomain,
            "Trailing twelve months NOI over the latest value estimate. The estimate is an internal figure, not an appraisal.",
            "Sum of trailing twelve months NOI / Sum of latest value estimates", "PERCENT", "RATIO_OF_SUMS",
            "ASSET_MANAGER", SyntheticCertified, Version, "Twelve closed months ending at the period end; the latest value estimate on or before the as-of date.", "UNAVAILABLE (N/A, never 0) when no property has twelve closed months of NOI and a value estimate."),
        new(DebtServiceCoverage, "Debt Service Coverage Ratio (DSCR)", AssetDomain,
            "Net operating cash flow (NOI less the replacement reserve) over debt service (interest and principal), for the months with a loan. A property with no debt has no ratio.",
            "Sum of (NOI - Replacement reserve) / Sum of debt service", "RATIO", "RATIO_OF_SUMS",
            "ASSET_MANAGER", SyntheticCertified, Version, "Accounting date month; closed or restated months that have both a NOI and a debt service row.", "UNAVAILABLE (N/A, never 0) when no property has debt in the period, or debt service is 0."),
        new(OpenWorkOrders, "Open Work Orders", FacilitiesDomain,
            "Count of distinct work orders open at the as-of date: opened on or before it, not cancelled and not completed on or before it. A work order is one row, never an event row.",
            "COUNT(DISTINCT WorkOrderKey) where opened <= as-of and not cancelled and (no completion or completion > as-of)", "COUNT", "SEMI_ADDITIVE_SUM",
            "FACILITIES", SyntheticCertified, Version, "As of the as-of date: opened on or before it, not cancelled, no completion on or before it.", "A true 0 is a value; a property with no source rows contributes nothing and lowers coverage."),
        new(WorkOrderBacklogAge, "Work Order Backlog Age", FacilitiesDomain,
            "Average age in days of the open work orders at the as-of date (as-of date less opened date), with the count older than the SLA target for its priority shown beside it.",
            "SUM(AsOf - OpenedDate) / Open Work Orders", "DAYS", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "As of the as-of date: opened on or before it, not cancelled, no completion on or before it.", "UNAVAILABLE (no value, never 0) when there are no open work orders."),
        new(WorkOrderSlaCompliance, "Work Order SLA Compliance", FacilitiesDomain,
            "Share of work orders completed in the period that were completed within the target days for their priority (starting values, untuned). Open work orders already past their target are reported separately and never dropped.",
            "On-time completed work orders / Completed work orders", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Completion date between the period dates (and on or before the as-of date).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(AverageResolutionTime, "Average Work Order Resolution Time", FacilitiesDomain,
            "Average days from opened date to completion date for the work orders completed in the period (an average; a median needs row-level data).",
            "SUM(CompletedDate - OpenedDate) / Completed work orders", "DAYS", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Completion date between the period dates (and on or before the as-of date).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(TurnCycleTime, "Turn Cycle Time", FacilitiesDomain,
            "Average days from turn start to ready date for the unit turns that became ready in the period. The median and 90th percentile are reported beside it.",
            "SUM(ReadyDate - TurnStartDate) / Ready turns", "DAYS", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Turns with a ready date between the period dates (and on or before the as-of date).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(TurnCostPerUnit, "Turn Cost per Unit / Bed", FacilitiesDomain,
            "Directly attributed turn cost per unit turned, for the unit turns that became ready in the period. Units are the grain; a per-bed cost is a separate measure and is not built.",
            "SUM(TurnCost) / Ready turns", "CURRENCY", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Turns with a ready date between the period dates (and on or before the as-of date).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(ReadyByDateRate, "Ready-by-Date Rate", FacilitiesDomain,
            "Share of the unit turns that became ready in the period that were ready on or before their required-ready date. Turns still open past their required date are reported separately.",
            "Turns ready on or before RequiredReadyDate / Ready turns", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Turns with a ready date between the period dates (and on or before the as-of date).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(FutureAvailabilityExposure, "Future Availability Exposure", OccupancyDomain,
            "Units whose turn is not yet ready and whose required-ready date has passed or falls within the exposure horizon (starting value, untuned), with the beds they hold. A forecast of readiness, not of leasing: it does not net lease commitments.",
            "COUNT(open turns where RequiredReadyDate <= as-of + horizon)", "COUNT", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, "As of the as-of date: turns started on or before it and not ready by it.", "A true 0 is a value; a property with no source rows contributes nothing and lowers coverage."),
        new(MarketingSpend, "Marketing Spend", MarketingDomain,
            "Marketing spend dated in the period, in one currency, for the scope.",
            "SUM(SpendAmount)", "CURRENCY", "SUM_OF_DIFFERENCE",
            "MARKETING", SyntheticCertified, Version, "Spend date, first inquiry date and application created date between the period dates; first-source attribution.", "A true 0 is a value; a property with no source rows contributes nothing and lowers coverage."),
        new(CostPerLead, "Cost per Lead", MarketingDomain,
            "Spend over the unique prospects first inquiring in the period (cost per unique prospect). The inquiry events are shown beside it; the denominator is always named.",
            "Marketing Spend / Unique prospects", "CURRENCY", "RATIO_OF_SUMS",
            "MARKETING", SyntheticCertified, Version, "Spend date, first inquiry date and application created date between the period dates; first-source attribution.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CostPerApplication, "Cost per Application", MarketingDomain,
            "Spend over the applications created in the period by prospects of the channel (first-source attribution).",
            "Marketing Spend / Applications created", "CURRENCY", "RATIO_OF_SUMS",
            "MARKETING", SyntheticCertified, Version, "Spend date, first inquiry date and application created date between the period dates; first-source attribution.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CostPerExecutedLease, "Cost per Executed Lease", MarketingDomain,
            "Spend over the executed lease agreements that came from the applications created in the period (first-source attribution, not lagged). Cost per leased bed is a separate measure and is not built.",
            "Marketing Spend / Executed lease agreements", "CURRENCY", "RATIO_OF_SUMS",
            "MARKETING", SyntheticCertified, Version, "Spend date, first inquiry date and application created date between the period dates; first-source attribution.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(ChannelLeadToLease, "Channel Lead-to-Lease Conversion", MarketingDomain,
            "Executed lease agreements over the unique prospects first inquiring in the period, per channel and overall. A period cohort that is not windowed: recent prospects have had little time to convert.",
            "Executed lease agreements / Unique prospects", "PERCENT", "RATIO_OF_SUMS",
            "MARKETING", SyntheticCertified, Version, "Spend date, first inquiry date and application created date between the period dates; first-source attribution.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(DevelopmentCostVariance, "Project Cost Variance", DevelopmentDomain,
            "Forecast at completion less the approved baseline budget, for the capital projects in scope. Forecast at completion is the spent cost plus the approved commitments; pending change requests are shown beside it and never counted as approved. There is no estimate-to-complete source, so it is a floor, not a forecast of the final cost.",
            "SUM(Spent + Approved commitments) - SUM(Approved budget)", "CURRENCY", "SUM",
            "DEVELOPMENT", SyntheticCertified, Version, "Cost date on or before the as-of date; approved costs only.", "A true 0 is a value; a project with no approved budget or cost lines contributes nothing and lowers coverage."),
        new(DevelopmentScheduleVariance, "Project Schedule Variance", DevelopmentDomain,
            "The largest slip, in calendar days, across a project's critical milestones: the actual date (or the current forecast date while the milestone is open) less the baseline date. Positive means late. Across projects, the worst project is shown, with the projects past the at-risk threshold counted beside it.",
            "MAX over critical milestones of (ActualDate or ForecastDate) - BaselineDate", "DAYS", "WORST_CASE_MAX",
            "DEVELOPMENT", SyntheticCertified, Version, "Milestone actual date on or before the as-of date counts as complete; otherwise the forecast date applies.", "UNAVAILABLE (no value, never 0) when no project in scope has a critical milestone."),
        new(PartnershipObligationCompletion, "Partnership Obligation Completion", PartnershipDomain,
            "Share of the partnership obligations due in the period, and on or before the as-of date, that are complete: both the work and its evidence are complete or accepted. Finished work without its evidence does not count.",
            "Complete obligations due / All obligations due", "PERCENT", "RATIO_OF_SUMS",
            "PARTNERSHIPS", SyntheticCertified, Version, "Obligation due date between the period dates and not after the as-of date.", "UNAVAILABLE (no value, never 0) when no obligation is due in the period."),
        new(CapitalContributedShare, "Capital Contributed Share", InvestorDomain,
            "Share of the committed capital that has been contributed, from the latest commitment snapshot on or before the as-of date. A vehicle with no snapshot has no value.",
            "Contributed capital / Committed capital", "PERCENT", "RATIO_OF_SUMS",
            "INVESTOR", SyntheticCertified, Version, "Latest commitment snapshot dated on or before the as-of date.", "UNAVAILABLE (no value, never 0) when there is no snapshot or nothing is committed. Not added across currencies."),
        new(DistributionsToPaidIn, "Distributions to Paid-In Capital", InvestorDomain,
            "Distributions (income and return of capital) dated on or before the as-of date, as a share of the contributed capital. A realised measure only: it says nothing of the value still held.",
            "Distributions to date / Contributed capital", "PERCENT", "RATIO_OF_SUMS",
            "INVESTOR", SyntheticCertified, Version, "Distribution date on or before the as-of date; contributed capital from the latest snapshot.", "UNAVAILABLE (no value, never 0) when there is no snapshot or nothing has been contributed. Not added across currencies."),
        new(LegalObligationCompletion, "Legal Obligation Completion", LegalDomain,
            "Share of the register obligations due on or before the as-of date that are complete: both the work and its evidence are complete or accepted. The register holds dates, owners and statuses only, never document content or legal interpretation.",
            "Complete obligations due to date / All obligations due to date", "PERCENT", "RATIO_OF_SUMS",
            "LEGAL", SyntheticCertified, Version, "Obligation due date on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no obligation is due yet."),
        new(RenewalEligibleBeds, "Renewal-Eligible Beds", RenewalDomain,
            "Beds in the property's latest renewal cohort that meet the renewal eligibility rules, from the cohort snapshot on or before the as-of date. Bed grain; the cohort is the latest one per property.",
            "EligibleBeds at the latest cohort snapshot on or before the as-of date", "COUNT", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot on or before the as-of date.", "A true 0 is a value; a property with no cohort contributes nothing and lowers coverage."),
        new(RenewalOffersIssued, "Renewal Offers Issued", RenewalDomain,
            "Eligible beds with a renewal offer sent, from the latest cohort snapshot. Bed grain.",
            "OffersSentBeds at the latest cohort snapshot on or before the as-of date", "COUNT", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot on or before the as-of date.", "A true 0 is a value; a property with no cohort contributes nothing and lowers coverage."),
        new(RenewalAcceptedBeds, "Renewal Accepted Beds", RenewalDomain,
            "Eligible beds whose renewal offer was accepted, from the latest cohort snapshot. Accepted is not executed.",
            "AcceptedBeds at the latest cohort snapshot on or before the as-of date", "COUNT", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot on or before the as-of date.", "A true 0 is a value; a property with no cohort contributes nothing and lowers coverage."),
        new(RenewalExecutedBeds, "Executed Renewal Beds", RenewalDomain,
            "Eligible beds covered by an executed renewal agreement, from the latest cohort snapshot. Bed grain.",
            "ExecutedRenewalBeds at the latest cohort snapshot on or before the as-of date", "COUNT", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot on or before the as-of date.", "A true 0 is a value; a property with no cohort contributes nothing and lowers coverage."),
        new(RenewalConversionRate, "Renewal Conversion Rate", RenewalDomain,
            "Share of the eligible bed cohort converted to executed renewals. Pending beds stay pending, not declined. PROVISIONAL while any cohort in scope has not passed its maturity window (REN-009).",
            "Executed renewal beds / Renewal-eligible beds", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot on or before the as-of date; maturity window of 90 days (untuned) from the snapshot.", "UNAVAILABLE (no value, never 0) when there are no eligible beds."),
        new(RenewalOfferRate, "Renewal Offer Rate", RenewalDomain,
            "Share of the eligible beds that have been issued a renewal offer as of the cohort snapshot.",
            "Eligible beds offered / Renewal-eligible beds", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot on or before the as-of date.", "UNAVAILABLE (no value, never 0) when there are no eligible beds."),
        new(RenewalCohortMaturity, "Renewal Cohort Maturity", RenewalDomain,
            "Share of the property cohorts in scope that have passed the maturity window (starting value 90 days, untuned) since their latest snapshot. It decides whether a conversion rate is certified or provisional.",
            "Mature cohorts / Cohorts", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest cohort snapshot date plus the maturity window, against the as-of date.", "UNAVAILABLE (no value, never 0) when no property in scope has a cohort."),
        new(AverageContractualRent, "Average Contractual Monthly Rent per Leased Bed", LeasingDomain,
            "Contractual monthly rent of the leases in force at the as-of date over the beds they allocate: executed on or before the as-of date, not cancelled, running on it. A unit lease carries the unit's rent and its allocated beds. One currency per answer.",
            "Sum of monthly contractual rent of in-force leases / Sum of allocated beds of in-force leases", "CURRENCY", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Leases executed on or before the as-of date, not cancelled, and running on the as-of date.", "UNAVAILABLE (no value, never 0) when no lease is in force."),
        new(EffectiveRentPerBedMonth, "Effective Rent per Bed-Month", LeasingDomain,
            "Scheduled base rent less the concessions scheduled in the same period, over the lease bed-months of the base-rent charges in the period. Fees and utilities are excluded; kept separate from recognised revenue. One-time concessions are measured in the month they are scheduled, not amortised.",
            "(Scheduled base rent - Scheduled concessions) / Lease bed-months", "CURRENCY", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Charge date between the period dates and on or before the as-of date; leases executed by the as-of date and not cancelled.", "UNAVAILABLE (no value, never 0) when there are no bed-months."),
        new(ConcessionRate, "Concession Rate", LeasingDomain,
            "Concessions scheduled in the period relative to the scheduled base rent of the same period. One-time credits are measured in their scheduled month, not amortised across the lease term.",
            "Scheduled concessions / Scheduled base rent", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Charge date between the period dates and on or before the as-of date; leases executed by the as-of date and not cancelled.", "UNAVAILABLE (no value, never 0) when scheduled base rent is 0."),
        new(ContractualScheduledRent, "Contractual Scheduled Rent", RevenueDomain,
            "Scheduled base rent of the leases executed by the as-of date and not cancelled, for charges dated in the period, in one currency. Contractual, not recognised revenue.",
            "SUM(base-rent charge amount)", "CURRENCY", "SUM",
            "FINANCE", SyntheticCertified, Version, "Charge date between the period dates and on or before the as-of date.", "A true 0 is a value; a property with no charge rows contributes nothing and lowers coverage."),
        new(ScheduledConcessions, "Scheduled Concessions", RevenueDomain,
            "Concession charges scheduled in the period for the leases executed by the as-of date and not cancelled, in one currency, shown as a positive amount.",
            "SUM(concession charge amount)", "CURRENCY", "SUM",
            "FINANCE", SyntheticCertified, Version, "Charge date between the period dates and on or before the as-of date.", "A true 0 is a value; a property with no charge rows contributes nothing and lowers coverage."),
        new(EffectiveContractualRent, "Effective Contractual Rent", RevenueDomain,
            "Scheduled contractual rent less scheduled concessions for the period, in one currency. Contractual, not recognised revenue (REV-004 is the ledger measure).",
            "Contractual scheduled rent - Scheduled concessions", "CURRENCY", "SUM_OF_DIFFERENCE",
            "FINANCE", SyntheticCertified, Version, "Charge date between the period dates and on or before the as-of date.", "A true 0 is a value; a property with no charge rows contributes nothing and lowers coverage."),
        new(ExpectedVacancyBeds, "Notice / Expected Vacancy Beds", OccupancyDomain,
            "Beds on executed, non-cancelled leases that end within the horizon after the as-of date (starting value 60 days, untuned). This is projected lease expiration only: the data holds no move-out notices, so a confirmed notice is not separated from it, and a renewal is not netted off.",
            "SUM(allocated beds) of leases with an end date after the as-of date and within the horizon", "COUNT", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, "Lease end date after the as-of date and within the horizon; lease executed on or before the as-of date.", "A true 0 is a value; a property with no leases contributes nothing and lowers coverage."),
        new(TurnReadinessRate, "Unit / Bed Readiness Rate", OccupancyDomain,
            "Share of the beds in unit turns that were due to be ready in the period that were ready on or before the required-ready date. Bed grain (unit bed capacity); the denominator is the scheduled readiness population, not all inventory. Differs from MNT-008, which is by units that became ready in the period.",
            "Beds ready on or before the required date / Beds due to be ready", "PERCENT", "RATIO_OF_SUMS",
            "PROPERTY_MANAGER", SyntheticCertified, Version, "Required-ready date between the period dates and on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no turn was due."),
        new(AverageDaysToReady, "Average Days to Ready", OccupancyDomain,
            "Average calendar days from turn start to ready date for the unit turns that became ready in the period. The same calculation as MNT-006, published under this code so occupancy views can cite it.",
            "SUM(ReadyDate - TurnStartDate) / Ready turns", "DAYS", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Ready date between the period dates and on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no turn became ready."),
        new(InventoryUtilization, "Inventory Utilization", OccupancyDomain,
            "Occupied rentable beds over rentable beds, summed across the monthly operating snapshots dated in the period. Monthly snapshots stand in for bed-days, so this is occupied bed-months over rentable bed-months, not a daily count.",
            "SUM(physically occupied beds) / SUM(rentable beds) over the snapshots in the period", "PERCENT", "RATIO_OF_SUMS",
            "ASSET_MANAGER", SyntheticCertified, Version, "Snapshot date between the period dates and on or before the as-of date.", "UNAVAILABLE (no value, never 0) when there is no snapshot or no rentable bed in the period."),
        new(OpenApplicationAge, "Open Application Age", LeasingDomain,
            "Average calendar days since the latest stage event of the applications still open at the as-of date (created on or before it, not decided or ended on or before it). The count older than the aging threshold (starting value 30 days, untuned) is shown beside it. Calendar days only; no pause policy is recorded.",
            "SUM(AsOf - latest stage event date) / Open applications", "DAYS", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "As of the as-of date: created on or before it, not decided on or before it, not withdrawn or declined.", "UNAVAILABLE (no value, never 0) when there are no open applications."),
        new(LeadResponseTime, "Lead Response Time", LeasingDomain,
            "Average elapsed calendar hours from an inquiry to its first recorded response, for inquiry events dated in the period. The median and 90th percentile (in minutes) are shown beside it. Business-hours variants are not built: the source records calendar minutes only.",
            "SUM(response minutes) / 60 / Inquiries with a response", "HOURS", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Inquiry event date between the period dates and on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no inquiry has a recorded response."),
        new(LeadToLeaseConversion, "Lead-to-Lease Conversion", LeasingDomain,
            "Share of the prospects whose lead window (120 days from first inquiry, untuned) ended in the period that executed a non-cancelled lease within the window. An end-to-end cohort measure, not the product of the stage rates. Prospects still inside their window are counted apart and never treated as lost.",
            "Distinct mature prospects with a lease executed within the window / Distinct mature prospects", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Window end date (first inquiry date plus the window) between the period dates and on or before the as-of date; lease executed within the window after the first inquiry.", "UNAVAILABLE (no value, never 0) when no prospect in the period is mature."),
        new(ExceptionExposure, "Exception Exposure", EnterpriseDomain,
            "Sum of the estimated exposure on exceptions open at the as-of date (open or in progress) that carry an estimate, in the property's currency. Exceptions with no estimate are counted apart, not valued at 0. Overlap between exceptions is not detected, so the sum is an upper bound.",
            "SUM(EstimatedExposure) of open exceptions with an estimate", "CURRENCY", "SUM",
            "COO", SyntheticCertified, Version, "Latest recorded status: open or in progress, detected on or before the as-of date.", "A true 0 is a value; a property with no open exception contributes nothing and lowers coverage."),
        new(ActionOverdueRate, "Action Overdue Rate", EnterpriseDomain,
            "Share of the open actions that have a due date that are past it. Open means open, in progress or blocked; cancelled and completed actions are out. Count and rate are both shown.",
            "Open actions past due date / Open actions with a due date", "PERCENT", "RATIO_OF_SUMS",
            "COO", SyntheticCertified, Version, "Latest recorded status; due date before the as-of date; created on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no open action has a due date."),
        new(TimeToAcknowledge, "Time to Acknowledge Exception", EnterpriseDomain,
            "Average calendar hours from an exception being detected to its first status change (the first response, taken from the audit trail), for exceptions detected in the period. An exception nobody has touched is not in the average. Calendar time only.",
            "SUM(first status change - detected) / 60 / Exceptions with a response", "HOURS", "RATIO_OF_SUMS",
            "COO", SyntheticCertified, Version, "Detected date between the period dates; first status change on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no exception detected in the period has had a response."),
        new(TimeToResolve, "Time to Resolve Exception", EnterpriseDomain,
            "Average calendar hours from an exception being detected to its resolution, for exceptions resolved in the period. A reopened exception counts only for its latest resolution. A median needs row-level data and is not built.",
            "SUM(resolved - detected) / 60 / Resolved exceptions", "HOURS", "RATIO_OF_SUMS",
            "COO", SyntheticCertified, Version, "Resolved date between the period dates and on or before the as-of date; status resolved.", "UNAVAILABLE (no value, never 0) when no exception was resolved in the period."),
        new(CommitmentExposure, "Actual Plus Remaining Commitment", ExpensesDomain,
            "Invoices received this calendar year up to the as-of date, plus purchase orders raised this year with no invoice yet. An order is counted once: as its invoice when there is one, otherwise as the commitment. One currency per answer.",
            "Invoiced amount + Amount of open purchase orders", "CURRENCY", "SUM",
            "PROCUREMENT", SyntheticCertified, Version, "Invoice received date and purchase order date, from 1 January of the as-of year.", "A true 0 is a value."),
        new(VendorSpendConcentration, "Vendor Spend Concentration", ExpensesDomain,
            "Share of the actual work-order cost completed in the period that sits with the top three vendors (starting value, untuned). Spend is the actual cost of completed work orders with a vendor, the only place a vendor is recorded against cost; purchase orders and invoices are not in the data. One currency per answer.",
            "Spend with the top 3 vendors / Spend with all vendors", "PERCENT", "RATIO_OF_SUMS",
            "PROCUREMENT", SyntheticCertified, Version, "Work order completion date between the period dates and on or before the as-of date.", "UNAVAILABLE (no value, never 0) when there is no vendor spend."),
        new(UtilityCostPerBed, "Utility Cost per Rentable Bed", ExpensesDomain,
            "Utilities expense (approved operating-expense accounts in the utilities category) per rentable bed per month, for the closed or restated months in the period. Rentable bed-months come from the monthly operating snapshots. Meter consumption is not in the data.",
            "Utilities actual expense / Rentable bed-months", "CURRENCY", "RATIO_OF_SUMS",
            "PROCUREMENT", SyntheticCertified, Version, "Closed or restated accounting months between the period month starts; monthly snapshot rentable beds of the same months.", "UNAVAILABLE (no value, never 0) when there are no closed months or no rentable beds."),
        new(ControllableExpenseVariance, "Controllable Expense Variance", ExpensesDomain,
            "Actual controllable operating expense less the approved budget for it, over that budget, for the closed or restated months in the period. Positive means over budget, which is unfavourable for an expense.",
            "(Controllable actual - Controllable budget) / Controllable budget", "PERCENT", "RATIO_OF_SUMS",
            "PROCUREMENT", SyntheticCertified, Version, "Closed or restated accounting months between the period month starts.", "UNAVAILABLE (no value, never 0) when the controllable budget is 0 or there is no closed month."),
        new(VendorSlaCompliance, "Vendor SLA Compliance", ExpensesDomain,
            "Share of the work orders completed in the period by vendors that were completed within the target days for their priority (starting values shared with MNT-003, untuned). Work orders with no vendor are not in it.",
            "On-time vendor work orders / Completed vendor work orders", "PERCENT", "RATIO_OF_SUMS",
            "PROCUREMENT", SyntheticCertified, Version, "Work order completion date between the period dates and on or before the as-of date.", "UNAVAILABLE (no value, never 0) when no vendor completed a work order."),
        new(LeasingPaceForecastCode, "Leasing Pace Forecast", ForecastDomain,
            "Forecast net leased beds at term start for the next term with a pace snapshot, from the latest milestone: this term's net leased beds scaled by how much earlier terms grew from the same milestone to term start. The range is the lowest to the highest of the earlier terms' implied results. A baseline until a version of it is published; it is not a fitted model.",
            "Current net leased beds x (SUM earlier terms' beds at term start / SUM earlier terms' beds at the same milestone)", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Pace snapshots on or before the as-of date for the term; earlier terms matched at exactly the same days before term start.", "UNAVAILABLE (no value, never 0) when no earlier term has the milestone or the current term has no snapshot."),
        new(OccupancyForecastCode, "Occupancy Forecast", ForecastDomain,
            "Forecast physical occupancy of rentable beds for each of the coming months: the same month a year earlier plus the change in occupancy between the latest month and the same month a year before it, held between 0% and 100%. The range is the largest miss of the same method at that horizon in the past. A baseline until a version of it is published.",
            "Occupancy(month - 12) + (Occupancy(latest) - Occupancy(latest - 12)); occupancy = SUM occupied beds / SUM rentable beds", "PERCENT", "RATIO_OF_SUMS",
            "COO", SyntheticCertified, Version, "Monthly operating snapshots on or before the as-of date; the forecast months follow the latest snapshot month.", "UNAVAILABLE (no value, never 0) for a month whose year-earlier month, or the latest month's year-earlier month, has no snapshot or no rentable beds."),
        new(ForecastBacktestErrorCode, "Forecast Backtest Error (WAPE)", ForecastDomain,
            "How far a baseline would have missed in the past: the sum of absolute differences between what the method predicted from earlier data and what happened, over the sum of what happened. Bias, the signed version, is shown beside it. For a published version the same measure is taken against actuals once they exist (the forecast accuracy report).",
            "SUM(|predicted - actual|) / SUM(actual)", "PERCENT", "RATIO_OF_SUMS",
            "COO", SyntheticCertified, Version, "Leave-one-term-out for pace; every past origin with enough history, 1 to 6 months ahead, for occupancy; for the accuracy report, versions whose target date is on or before the as-of date.", "UNAVAILABLE (no value, never 0) when there is nothing to backtest or the actuals sum to 0."),
        new(CrewAcceptanceTime, "Crew Job Acceptance Time", FacilitiesDomain,
            "Average hours from a Campus Crew job being offered to the company accepting it, over accepted jobs.",
            "SUM(accepted at - offered at) in hours / Accepted jobs", "HOURS", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Jobs offered in the 90-day window ending on the as-of date (untuned).", "UNAVAILABLE (no value, never 0) when no job was accepted."),
        new(CrewDeclineRate, "Crew Decline Rate", FacilitiesDomain,
            "Share of Campus Crew offers the company answered that it declined.",
            "Declined offers / (Accepted offers + Declined offers)", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Jobs offered in the 90-day window ending on the as-of date (untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CrewFirstTimeFix, "Crew First-Time Fix", FacilitiesDomain,
            "Share of Campus Crew jobs the property has closed that were accepted without being sent back for rework.",
            "Accepted jobs with no rework round / Jobs closed (accepted or rejected)", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Jobs offered in the 90-day window ending on the as-of date (untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CrewReworkRate, "Crew Rework Rate", FacilitiesDomain,
            "Share of Campus Crew jobs the property has reviewed that were sent back at least once.",
            "Jobs with at least one rework round / Jobs reviewed", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Jobs offered in the 90-day window ending on the as-of date (untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CrewLateFinish, "Crew Late Finish Rate", FacilitiesDomain,
            "Share of handed-over Campus Crew visits finished after the day they were booked for. The booked day is the window, not a contract term.",
            "Visits completed after the window date / Visits handed over", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Jobs offered in the 90-day window ending on the as-of date (untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CrewEvidenceCompleteness, "Crew Evidence Completeness", FacilitiesDomain,
            "Share of handed-over Campus Crew visits with every checklist item ticked and at least one before and one after sample picture.",
            "Complete visits / Visits handed over", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Jobs offered in the 90-day window ending on the as-of date (untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(CrewComplianceExpiry, "Crew Compliance Expiry", FacilitiesDomain,
            "Share of Campus Crew company documents that have ended or end within 30 days (untuned).",
            "Documents ending within 30 days of the as-of date / Documents on file", "PERCENT", "RATIO_OF_SUMS",
            "FACILITIES", SyntheticCertified, Version, "Document end date against the as-of date.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
    ];

    private static readonly Dictionary<string, MetricDefinitionEntry> ByCode = All.ToDictionary(m => m.Code, StringComparer.Ordinal);

    public static MetricDefinitionEntry Get(string code) =>
        ByCode.TryGetValue(code, out var m) ? m : throw new KeyNotFoundException($"Metric {code} is not in the registry.");

    public static bool TryGet(string code, out MetricDefinitionEntry? entry) => ByCode.TryGetValue(code, out entry);

    /// <summary>True for a certification that allows the SYNTHETIC / CURRENT status. Anything else makes the result PROVISIONAL.</summary>
    public static bool IsCertified(string certification) => certification is SyntheticCertified or "CERTIFIED";
}
