using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>What a rule observed for one property: two counts or sums, so the ratio is worked out once, here, as a ratio of sums. A null denominator means a plain count.</summary>
public sealed record RuleObservation(Guid PropertyId, string PropertyName, string? CurrencyCode, decimal Numerator, decimal? Denominator, decimal? Exposure);

/// <summary>A rule's configuration as the engine reads it.</summary>
public sealed record ExceptionRuleConfig(string RuleCode, string RuleName, string RuleKindCode, string ExceptionTypeCode, string? MetricCode, string? DatasetCode, string SeverityCode,
    decimal ThresholdValue, bool IsEnabled);

/// <summary>An exception a rule wants raised, before the store checks it is not already there.</summary>
public sealed record RaisedException(Guid PropertyId, string Title, string Description, decimal ObservedValue, decimal? Exposure, string? CurrencyCode);

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 37).</summary>
public static class ExceptionRuleParameters
{
    /// <summary>A floor plan that sells out this many days or more before move-in is called early.</summary>
    public const int EarlySellOutDays = 120;
}

/// <summary>
/// Pure rules for raising exceptions from thresholds (ACT-001, ACT-005). The kinds are a fixed list: a rule is a kind, a threshold and a severity, never free text or SQL.
/// A property with no value (no denominator, or a zero one) raises nothing: unknown is not a breach. Deduplication is the store's unique index on rule, property and month.
/// </summary>
public static class ExceptionRules
{
    public const string OccupancyBelow = "OCCUPANCY_BELOW";
    public const string PastDueAbove = "PAST_DUE_ABOVE";
    public const string OverdueWorkOrdersAbove = "OVERDUE_WORK_ORDERS_ABOVE";
    public const string DatasetStatusAtLeast = "DATASET_STATUS_AT_LEAST";
    public const string TurnsAtRiskAbove = "TURNS_AT_RISK_ABOVE";
    public const string PreventiveOverdueAbove = "PREVENTIVE_OVERDUE_ABOVE";
    public const string BrokenPromisesAbove = "BROKEN_PROMISES_ABOVE";

    public const string VendorUninsuredAbove = "VENDOR_UNINSURED_ABOVE";
    public const string CovenantHeadroomBelow = "COVENANT_HEADROOM_BELOW";
    public const string InspectionsOverdueAbove = "INSPECTIONS_OVERDUE_ABOVE";
    public const string VacantPositionsAbove = "VACANT_POSITIONS_ABOVE";

    public const string BudgetCommittedAbove = "BUDGET_COMMITTED_ABOVE";
    public const string ContractsUnreviewedAbove = "CONTRACTS_UNREVIEWED_ABOVE";
    public const string DuplicateInvoicesAbove = "DUPLICATE_INVOICES_ABOVE";
    public const string NewSupplyAbove = "NEW_SUPPLY_ABOVE";
    public const string EnrolmentChangeBelow = "ENROLMENT_CHANGE_BELOW";
    public const string NoTourSpendAbove = "NO_TOUR_SPEND_ABOVE";
    public const string ScoreDropAbove = "SCORE_DROP_ABOVE";
    public const string DebtMaturingAbove = "DEBT_MATURING_ABOVE";
    public const string PlansNotSellingAbove = "PLANS_NOT_SELLING_ABOVE";
    public const string PlansSoldEarlyAbove = "PLANS_SOLD_EARLY_ABOVE";
    public const string ConcessionOverCapAbove = "CONCESSION_OVER_CAP_ABOVE";
    public const string CollectionRateBelow = "COLLECTION_RATE_BELOW";
    public const string RollTo60Above = "ROLL_TO_60_ABOVE";
    public const string TurnsStuckAbove = "TURNS_STUCK_ABOVE";
    public const string TurnFailuresAbove = "TURN_FAILURES_ABOVE";
    public const string RepeatFailuresAbove = "REPEAT_FAILURES_ABOVE";
    public const string UrgentElectricalAbove = "URGENT_ELECTRICAL_ABOVE";

    // Campus Living (CL7): how residents are answering what the product asks of them.
    public const string ResidentRequestsOverdueAbove = "RESIDENT_REQUESTS_OVERDUE_ABOVE";
    public const string ResidentDisputesAbove = "RESIDENT_DISPUTES_ABOVE";
    public const string ResidentLowPulsesAbove = "RESIDENT_LOW_PULSES_ABOVE";
    public const string ResidentUrgentUnansweredAbove = "RESIDENT_URGENT_UNANSWERED_ABOVE";

    // Industry expansion V2: the revenue and protection reviews.
    public const string LeadsUnansweredAbove = "LEADS_UNANSWERED_ABOVE";
    public const string RenewalsLapsedAbove = "RENEWALS_LAPSED_ABOVE";
    public const string RentUnbilledAbove = "RENT_UNBILLED_ABOVE";
    public const string ChecksStaleAbove = "CHECKS_STALE_ABOVE";
    public const string ArrivalsUnconfirmedAbove = "ARRIVALS_UNCONFIRMED_ABOVE";
    public const string DepositsOverdueAbove = "DEPOSITS_OVERDUE_ABOVE";
    public const string PaymentsReturnedAbove = "PAYMENTS_RETURNED_ABOVE";
    public const string AddOnsUnbilledAbove = "ADDONS_UNBILLED_ABOVE";
    public const string StayConflictsAbove = "STAY_CONFLICTS_ABOVE";
    public const string ArrivalSlotsOverAbove = "ARRIVAL_SLOTS_OVER_ABOVE";

    // Industry expansion V3: costs, capital, compliance and openings.
    public const string TaxAppealsClosingAbove = "TAX_APPEALS_CLOSING_ABOVE";
    public const string ReservesShortAbove = "RESERVES_SHORT_ABOVE";
    public const string DiligenceOverdueAbove = "DILIGENCE_OVERDUE_ABOVE";
    public const string ServiceMeasuresMissedAbove = "SERVICE_MEASURES_MISSED_ABOVE";
    public const string ContinuityLapsedAbove = "CONTINUITY_LAPSED_ABOVE";
    public const string EnergyFilingsOverdueAbove = "ENERGY_FILINGS_OVERDUE_ABOVE";
    public const string LicencesExpiredAbove = "LICENCES_EXPIRED_ABOVE";
    public const string UnitIssuesLateAbove = "UNIT_ISSUES_LATE_ABOVE";
    public const string OpeningItemsLateAbove = "OPENING_ITEMS_LATE_ABOVE";

    // Industry expansion V4: residents, buildings and how the company works.
    public const string ListingsMissingFeesAbove = "LISTINGS_MISSING_FEES_ABOVE";
    public const string RequestsUnrepliedAbove = "REQUESTS_UNREPLIED_ABOVE";
    public const string ProgrammeThinAbove = "PROGRAMME_THIN_ABOVE";
    public const string LowReviewsUnansweredAbove = "LOW_REVIEWS_UNANSWERED_ABOVE";
    public const string NetworkBreachDaysAbove = "NETWORK_BREACH_DAYS_ABOVE";
    public const string LiveFobsAbove = "LIVE_FOBS_ABOVE";
    public const string ServiceWorkLateAbove = "SERVICE_WORK_LATE_ABOVE";
    public const string UrgentPartWaitsAbove = "URGENT_PART_WAITS_ABOVE";
    public const string LargeEventsAheadAbove = "LARGE_EVENTS_AHEAD_ABOVE";

    public static readonly IReadOnlyList<string> Kinds = [OccupancyBelow, PastDueAbove, OverdueWorkOrdersAbove, DatasetStatusAtLeast, TurnsAtRiskAbove, PreventiveOverdueAbove, BrokenPromisesAbove,
        VendorUninsuredAbove, CovenantHeadroomBelow, InspectionsOverdueAbove, VacantPositionsAbove,
        BudgetCommittedAbove, ContractsUnreviewedAbove, DuplicateInvoicesAbove, NewSupplyAbove, EnrolmentChangeBelow, NoTourSpendAbove, ScoreDropAbove, DebtMaturingAbove, PlansNotSellingAbove, PlansSoldEarlyAbove, ConcessionOverCapAbove, CollectionRateBelow, RollTo60Above, TurnsStuckAbove, TurnFailuresAbove, RepeatFailuresAbove, UrgentElectricalAbove,
        ResidentRequestsOverdueAbove, ResidentDisputesAbove, ResidentLowPulsesAbove, ResidentUrgentUnansweredAbove,
        LeadsUnansweredAbove, RenewalsLapsedAbove, RentUnbilledAbove, ChecksStaleAbove, ArrivalsUnconfirmedAbove, DepositsOverdueAbove, PaymentsReturnedAbove, AddOnsUnbilledAbove, StayConflictsAbove, ArrivalSlotsOverAbove,
        TaxAppealsClosingAbove, ReservesShortAbove, DiligenceOverdueAbove, ServiceMeasuresMissedAbove, ContinuityLapsedAbove, EnergyFilingsOverdueAbove, LicencesExpiredAbove, UnitIssuesLateAbove, OpeningItemsLateAbove,
        ListingsMissingFeesAbove, RequestsUnrepliedAbove, ProgrammeThinAbove, LowReviewsUnansweredAbove, NetworkBreachDaysAbove, LiveFobsAbove, ServiceWorkLateAbove, UrgentPartWaitsAbove, LargeEventsAheadAbove];

    /// <summary>The first day of the month the as-of date falls in: the period an exception is about and the unit of deduplication.</summary>
    public static DateOnly PeriodOf(DateOnly asOf) => new(asOf.Year, asOf.Month, 1);

    /// <summary>What a rule's threshold is measured in: PERCENT, RATIO, SCORE, CURRENCY, STATUS_RANK or COUNT.</summary>
    public static string Unit(string kind) => kind switch
    {
        OccupancyBelow or PastDueAbove or BudgetCommittedAbove or EnrolmentChangeBelow or CollectionRateBelow or RollTo60Above or TurnFailuresAbove => "PERCENT",
        CovenantHeadroomBelow => "RATIO",
        ScoreDropAbove => "SCORE",
        NoTourSpendAbove or DebtMaturingAbove => "CURRENCY",
        DatasetStatusAtLeast => "STATUS_RANK",
        _ => "COUNT",
    };

    /// <summary>
    /// The observed value, from the two sums the store reads: a percentage, a ratio (covenant headroom, a fall in score) or a plain amount. Null when there is nothing to compare.
    /// </summary>
    public static decimal? Value(string kind, RuleObservation o) => Unit(kind) switch
    {
        "PERCENT" => o.Denominator is > 0 ? Math.Round(100m * o.Numerator / o.Denominator.Value, 2, MidpointRounding.AwayFromZero) : null,
        // Headroom is cover above the lender's minimum, and a score fall is the earlier score less the recent one; both stay ratios of sums.
        "RATIO" or "SCORE" => o.Denominator is > 0 ? Math.Round(o.Numerator / o.Denominator.Value, 3, MidpointRounding.AwayFromZero) : null,
        _ => (decimal?)o.Numerator,
    };

    /// <summary>True when the value breaches the threshold: below it for the shortfall kinds, at or above it for a dataset status, above it for the rest.</summary>
    public static bool Breaches(string kind, decimal value, decimal threshold) => kind switch
    {
        OccupancyBelow or CovenantHeadroomBelow or EnrolmentChangeBelow or CollectionRateBelow => value < threshold,
        DatasetStatusAtLeast => value >= threshold,
        _ => value > threshold,
    };

    public static bool IsKind(string? kind) => kind is not null && Kinds.Contains(kind, StringComparer.Ordinal);

    /// <summary>The exceptions a rule wants raised from its observations, one per breaching property.</summary>
    public static IReadOnlyList<RaisedException> Evaluate(ExceptionRuleConfig rule, IEnumerable<RuleObservation> observations)
    {
        var raised = new List<RaisedException>();
        if (!rule.IsEnabled || !IsKind(rule.RuleKindCode)) return raised;
        foreach (var o in observations)
        {
            if (Value(rule.RuleKindCode, o) is not { } value || !Breaches(rule.RuleKindCode, value, rule.ThresholdValue)) continue;
            raised.Add(new RaisedException(o.PropertyId, Title(rule, o.PropertyName), Description(rule, value), value, o.Exposure, o.Exposure is null ? null : o.CurrencyCode));
        }
        return raised;
    }

    public static string Title(ExceptionRuleConfig rule, string propertyName) => rule.RuleKindCode switch
    {
        OccupancyBelow => $"Occupancy below target at {propertyName}",
        PastDueAbove => $"Delinquent balance high at {propertyName}",
        OverdueWorkOrdersAbove => $"Work orders past target at {propertyName}",
        DatasetStatusAtLeast => $"Data feed {rule.DatasetCode} needs attention for {propertyName}",
        TurnsAtRiskAbove => $"Turns may miss move-in at {propertyName}",
        PreventiveOverdueAbove => $"Preventive visits overdue at {propertyName}",
        BrokenPromisesAbove => $"Payment promises broken at {propertyName}",
        VendorUninsuredAbove => $"Vendors without current insurance at {propertyName}",
        CovenantHeadroomBelow => $"Covenant headroom thin at {propertyName}",
        InspectionsOverdueAbove => $"Safety inspections overdue at {propertyName}",
        VacantPositionsAbove => $"Positions vacant at {propertyName}",
        BudgetCommittedAbove => $"Contract spend near or past budget at {propertyName}",
        ContractsUnreviewedAbove => $"Contracts ending without a plan at {propertyName}",
        DuplicateInvoicesAbove => $"Invoices sharing a vendor reference at {propertyName}",
        NewSupplyAbove => $"New student beds coming near {propertyName}",
        EnrolmentChangeBelow => $"Enrolment falling at the campus of {propertyName}",
        NoTourSpendAbove => $"Campaign spend without tours at {propertyName}",
        ScoreDropAbove => $"Resident score falling at {propertyName}",
        DebtMaturingAbove => $"Debt maturing within 18 months at {propertyName}",
        PlansNotSellingAbove => $"Floor plans not on course to sell out at {propertyName}",
        PlansSoldEarlyAbove => $"Floor plans selling out very early at {propertyName}",
        ConcessionOverCapAbove => $"Concessions over their bed cap at {propertyName}",
        CollectionRateBelow => $"Instalment collection slow at {propertyName}",
        RollTo60Above => $"More balances ageing past 30 days at {propertyName}",
        TurnsStuckAbove => $"Unit turns stuck in one stage at {propertyName}",
        TurnFailuresAbove => $"Turn inspections failing often at {propertyName}",
        RepeatFailuresAbove => $"Repeat failures at {propertyName}",
        UrgentElectricalAbove => $"Urgent electrical work past target at {propertyName}",
        ResidentRequestsOverdueAbove => $"Resident requests past their due date at {propertyName}",
        ResidentDisputesAbove => $"Residents disputing what they were asked to confirm at {propertyName}",
        ResidentLowPulsesAbove => $"Low resident ratings after an interaction at {propertyName}",
        ResidentUrgentUnansweredAbove => $"Urgent resident items with no answer at {propertyName}",
        LeadsUnansweredAbove => $"Leads waiting for a reply at {propertyName}",
        RenewalsLapsedAbove => $"Renewal offers lapsing at {propertyName}",
        RentUnbilledAbove => $"Rent not billed at {propertyName}",
        ChecksStaleAbove => $"Screening checks waiting at {propertyName}",
        ArrivalsUnconfirmedAbove => $"Arrivals not confirmed at {propertyName}",
        DepositsOverdueAbove => $"Deposits past their return date at {propertyName}",
        PaymentsReturnedAbove => $"Payments coming back at {propertyName}",
        AddOnsUnbilledAbove => $"Add-ons not billed at {propertyName}",
        StayConflictsAbove => $"Short stays running into the turn at {propertyName}",
        ArrivalSlotsOverAbove => $"Arrival slots over capacity at {propertyName}",
        TaxAppealsClosingAbove => $"Appeal windows closing at {propertyName}",
        ReservesShortAbove => $"Reserves short at {propertyName}",
        DiligenceOverdueAbove => $"Deal diligence overdue near {propertyName}",
        ServiceMeasuresMissedAbove => $"Agreement measures missed at {propertyName}",
        ContinuityLapsedAbove => $"Continuity out of date at {propertyName}",
        EnergyFilingsOverdueAbove => $"Energy filing overdue at {propertyName}",
        LicencesExpiredAbove => $"Expired licences at {propertyName}",
        UnitIssuesLateAbove => $"Unit reports not cleared at {propertyName}",
        OpeningItemsLateAbove => $"Opening items forecast late at {propertyName}",
        ListingsMissingFeesAbove => $"Listings missing fees at {propertyName}",
        RequestsUnrepliedAbove => $"Requests waiting for a reply at {propertyName}",
        ProgrammeThinAbove => $"Events few attended at {propertyName}",
        LowReviewsUnansweredAbove => $"Low reviews unanswered at {propertyName}",
        NetworkBreachDaysAbove => $"Internet below contract at {propertyName}",
        LiveFobsAbove => $"Fobs still live at {propertyName}",
        ServiceWorkLateAbove => $"Work past target at {propertyName}",
        UrgentPartWaitsAbove => $"Urgent work waiting on parts at {propertyName}",
        LargeEventsAheadAbove => $"Large events near {propertyName}",
        _ => rule.RuleName,
    };

    public static string Description(ExceptionRuleConfig rule, decimal value)
    {
        var t = rule.ThresholdValue.ToString("0.##", CultureInfo.InvariantCulture);
        var v = value.ToString("0.##", CultureInfo.InvariantCulture);
        return rule.RuleKindCode switch
        {
            OccupancyBelow => $"Physical occupancy is {v} percent against a rule threshold of {t} percent ({rule.RuleCode}).",
            PastDueAbove => $"{v} percent of the open receivable balance is 31 or more days past due, above the rule threshold of {t} percent ({rule.RuleCode}).",
            OverdueWorkOrdersAbove => $"{v} open work orders are past their target days, above the rule threshold of {t} ({rule.RuleCode}).",
            DatasetStatusAtLeast => $"The {rule.DatasetCode} dataset is {DataOps.Statuses.FirstOrDefault(s => DataOps.Rank(s) == (int)value) ?? "not current"}. Dashboards that read it show the same status ({rule.RuleCode}).",
            TurnsAtRiskAbove => $"{v} unit turns are late or at risk of missing move-in, above the rule threshold of {t} ({rule.RuleCode}).",
            PreventiveOverdueAbove => $"{v} preventive visits are past their due date, above the rule threshold of {t} ({rule.RuleCode}).",
            BrokenPromisesAbove => $"{v} resident payment promises have passed unpaid, above the rule threshold of {t} ({rule.RuleCode}).",
            VendorUninsuredAbove => $"{v} vendor contracts have an insurance certificate past its date, above the rule threshold of {t} ({rule.RuleCode}).",
            CovenantHeadroomBelow => $"Debt service cover is {v} above the lender's minimum at the latest test, under the rule threshold of {t} ({rule.RuleCode}).",
            InspectionsOverdueAbove => $"{v} safety inspections are past their due date, above the rule threshold of {t} ({rule.RuleCode}).",
            VacantPositionsAbove => $"{v} full-time positions are vacant, above the rule threshold of {t} ({rule.RuleCode}).",
            BudgetCommittedAbove => $"Invoiced and ordered contract spend is {v} percent of this year's budget, above the rule threshold of {t} percent ({rule.RuleCode}).",
            ContractsUnreviewedAbove => $"{v} contracts end within 120 days with no renewal or tender started, above the rule threshold of {t} ({rule.RuleCode}).",
            DuplicateInvoicesAbove => $"{v} invoices share a vendor reference and have not been checked, above the rule threshold of {t} ({rule.RuleCode}).",
            NewSupplyAbove => $"{v} new beds within 1.5 km are due this year or later, above the rule threshold of {t} ({rule.RuleCode}).",
            EnrolmentChangeBelow => $"Campus enrolment changed by {v} percent on the year before, under the rule threshold of {t} percent ({rule.RuleCode}).",
            NoTourSpendAbove => $"Running campaigns with no tour have spent {v}, above the rule threshold of {t} ({rule.RuleCode}).",
            ScoreDropAbove => $"The resident score fell {v} points against the six months before, above the rule threshold of {t} ({rule.RuleCode}).",
            DebtMaturingAbove => $"{v} of debt matures within 18 months, above the rule threshold of {t} ({rule.RuleCode}).",
            PlansNotSellingAbove => $"{v} floor plans are projected to finish below 95 percent signed, above the rule threshold of {t} ({rule.RuleCode}).",
            PlansSoldEarlyAbove => $"{v} floor plans sell out 120 days or more before move-in, which suggests the rate is low, above the rule threshold of {t} ({rule.RuleCode}).",
            ConcessionOverCapAbove => $"{v} running concessions are over their bed cap, above the rule threshold of {t} ({rule.RuleCode}).",
            CollectionRateBelow => $"{v} percent of the charges due two months ago has been paid, under the rule threshold of {t} percent ({rule.RuleCode}).",
            RollTo60Above => $"The balance 31 to 60 days past due rose {v} percent on the snapshot before, above the rule threshold of {t} percent ({rule.RuleCode}).",
            TurnsStuckAbove => $"{v} turns have sat in the same stage for more than 4 days, above the rule threshold of {t} ({rule.RuleCode}).",
            TurnFailuresAbove => $"{v} percent of this season's turns have failed an inspection, above the rule threshold of {t} percent ({rule.RuleCode}).",
            RepeatFailuresAbove => $"{v} units have had three or more work orders of one kind in 90 days, above the rule threshold of {t} ({rule.RuleCode}).",
            UrgentElectricalAbove => $"{v} high priority electrical work orders are open past their target, above the rule threshold of {t} ({rule.RuleCode}).",
            ResidentRequestsOverdueAbove => $"{v} requests and acknowledgements sent to residents are past their due date with no answer, above the rule threshold of {t} ({rule.RuleCode}).",
            ResidentDisputesAbove => $"{v} acknowledgements are disputed and still open, waiting on staff, above the rule threshold of {t} ({rule.RuleCode}).",
            ResidentLowPulsesAbove => $"{v} resident ratings of {ResidentCommsParameters.LowPulseRating} or lower in the last {ResidentCommsParameters.LowPulseWindowDays} days, above the rule threshold of {t} ({rule.RuleCode}).",
            ResidentUrgentUnansweredAbove => $"{v} urgent items have gone {ResidentCommsParameters.UrgentUnansweredDays} days or more without an answer, above the rule threshold of {t} ({rule.RuleCode}).",
            LeadsUnansweredAbove => $"{v} leads have had no reply for a day or more, above the rule threshold of {t} ({rule.RuleCode}).",
            RenewalsLapsedAbove => $"{v} renewal offers passed their deadline in the last 60 days with no answer, above the rule threshold of {t} ({rule.RuleCode}).",
            RentUnbilledAbove => $"{v} of this fall's rent charges have no bill, above the rule threshold of {t} ({rule.RuleCode}).",
            ChecksStaleAbove => $"{v} screening checks have been open more than 14 days, above the rule threshold of {t} ({rule.RuleCode}).",
            ArrivalsUnconfirmedAbove => $"{v} leases starting within 60 days have no confirmed arrival, above the rule threshold of {t} ({rule.RuleCode}).",
            DepositsOverdueAbove => $"{v} deposits are past the date they were due back, above the rule threshold of {t} ({rule.RuleCode}).",
            PaymentsReturnedAbove => $"{v} payments were returned in the last 30 days, above the rule threshold of {t} ({rule.RuleCode}).",
            AddOnsUnbilledAbove => $"{v} add-ons are in use and not billed, above the rule threshold of {t} ({rule.RuleCode}).",
            StayConflictsAbove => $"{v} held short stays have not left when the August turn starts, above the rule threshold of {t} ({rule.RuleCode}).",
            ArrivalSlotsOverAbove => $"{v} arrival slots have more booked than they hold, above the rule threshold of {t} ({rule.RuleCode}).",
            TaxAppealsClosingAbove => $"{v} appeal windows close within 30 days with nothing filed, above the rule threshold of {t} ({rule.RuleCode}).",
            ReservesShortAbove => $"{v} reserves are below their requirement, above the rule threshold of {t} ({rule.RuleCode}).",
            DiligenceOverdueAbove => $"{v} diligence items on live deals are past their date, above the rule threshold of {t} ({rule.RuleCode}).",
            ServiceMeasuresMissedAbove => $"{v} service measures were missed last month, above the rule threshold of {t} ({rule.RuleCode}).",
            ContinuityLapsedAbove => $"{v} continuity plans or drills are out of date, above the rule threshold of {t} ({rule.RuleCode}).",
            EnergyFilingsOverdueAbove => $"{v} benchmark filings are past their date, above the rule threshold of {t} ({rule.RuleCode}).",
            LicencesExpiredAbove => $"{v} licences or certificates have expired, above the rule threshold of {t} ({rule.RuleCode}).",
            UnitIssuesLateAbove => $"{v} pest, leak or mould reports are open past two weeks, above the rule threshold of {t} ({rule.RuleCode}).",
            OpeningItemsLateAbove => $"{v} items of the opening programme are forecast later than planned, above the rule threshold of {t} ({rule.RuleCode}).",
            ListingsMissingFeesAbove => $"{v} listings leave out a mandatory fee, above the rule threshold of {t} ({rule.RuleCode}).",
            RequestsUnrepliedAbove => $"{v} resident requests have had no reply after 8 hours, above the rule threshold of {t} ({rule.RuleCode}).",
            ProgrammeThinAbove => $"{v} paid events in the last year drew fewer than 15 people, above the rule threshold of {t} ({rule.RuleCode}).",
            LowReviewsUnansweredAbove => $"{v} low public reviews from the last 90 days have no reply, above the rule threshold of {t} ({rule.RuleCode}).",
            NetworkBreachDaysAbove => $"{v} days in the last 30 had uptime below the contract, above the rule threshold of {t} ({rule.RuleCode}).",
            LiveFobsAbove => $"{v} fobs are still live after their holder moved out, above the rule threshold of {t} ({rule.RuleCode}).",
            ServiceWorkLateAbove => $"{v} kinds of work took longer than their target last month, above the rule threshold of {t} ({rule.RuleCode}).",
            UrgentPartWaitsAbove => $"{v} urgent jobs are waiting on a part, above the rule threshold of {t} ({rule.RuleCode}).",
            LargeEventsAheadAbove => $"{v} large campus events fall in the next 60 days, above the rule threshold of {t} ({rule.RuleCode}).",
            _ => rule.RuleName,
        };
    }

    /// <summary>Why a threshold change is refused, or null.</summary>
    public static string? ThresholdProblem(string kind, decimal threshold) => kind switch
    {
        OccupancyBelow or PastDueAbove => threshold is < 0 or > 100 ? "Use a percentage from 0 to 100." : null,
        OverdueWorkOrdersAbove or TurnsAtRiskAbove or PreventiveOverdueAbove or BrokenPromisesAbove or VendorUninsuredAbove or InspectionsOverdueAbove or VacantPositionsAbove or ContractsUnreviewedAbove or DuplicateInvoicesAbove or NewSupplyAbove or PlansNotSellingAbove or PlansSoldEarlyAbove or ConcessionOverCapAbove or TurnsStuckAbove or RepeatFailuresAbove or UrgentElectricalAbove or ResidentRequestsOverdueAbove or ResidentDisputesAbove or ResidentLowPulsesAbove or ResidentUrgentUnansweredAbove or LeadsUnansweredAbove or RenewalsLapsedAbove or RentUnbilledAbove or ChecksStaleAbove or ArrivalsUnconfirmedAbove or DepositsOverdueAbove or PaymentsReturnedAbove or AddOnsUnbilledAbove or StayConflictsAbove or ArrivalSlotsOverAbove or TaxAppealsClosingAbove or ReservesShortAbove or DiligenceOverdueAbove or ServiceMeasuresMissedAbove or ContinuityLapsedAbove or EnergyFilingsOverdueAbove or LicencesExpiredAbove or UnitIssuesLateAbove or OpeningItemsLateAbove or ListingsMissingFeesAbove or RequestsUnrepliedAbove or ProgrammeThinAbove or LowReviewsUnansweredAbove or NetworkBreachDaysAbove or LiveFobsAbove or ServiceWorkLateAbove or UrgentPartWaitsAbove or LargeEventsAheadAbove => threshold < 0 || threshold != decimal.Truncate(threshold) || threshold > 100_000 ? "Use a whole number from 0 to 100000." : null,
        CovenantHeadroomBelow => threshold is < 0 or > 5 ? "Use a cover margin from 0 to 5." : null,
        DatasetStatusAtLeast => threshold is < 1 or > 4 || threshold != decimal.Truncate(threshold) ? "Use a status rank from 1 (uncertified) to 4 (unavailable)." : null,
        BudgetCommittedAbove => Between(threshold, 0, 500),
        EnrolmentChangeBelow => Between(threshold, -100, 100),
        NoTourSpendAbove => Between(threshold, 0, 10000000),
        ScoreDropAbove => Between(threshold, 0, 100),
        DebtMaturingAbove => Between(threshold, 0, 1000000000),
        CollectionRateBelow => Between(threshold, 0, 100),
        RollTo60Above => Between(threshold, 0, 1000),
        TurnFailuresAbove => Between(threshold, 0, 100),
        _ => "Unknown rule kind.",
    };

    private static string? Between(decimal threshold, decimal min, decimal max) => threshold < min || threshold > max ? $"Use a number from {min} to {max}." : null;
}
