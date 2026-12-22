using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

public sealed record ReviewDefinition(string Code, string Title, string Subtitle, string ReadPermission);

/// <summary>Create: a new record from the page. Subject: a new record about a listed row. Transition: a listed record moves on.</summary>
public enum ReviewMode { Create, Subject, Transition }

/// <summary>
/// One thing a person can do on a review. <c>SecondPerson</c> means the person who asked cannot be the one who answers. <c>KeepSubject</c> stores the row's code on the record, which
/// also means only one live record of the kind can exist for that row.
/// </summary>
public sealed record ReviewActionRule(string Review, string ActionCode, string Label, string Permission, string Kind, ReviewMode Mode, string[] From, string To,
    ReviewField[] Fields, bool SecondPerson = false, bool KeepSubject = true);

/// <summary>What an action's inputs become on the record.</summary>
public sealed record ReviewValues(Guid? PropertyId = null, string? Title = null, decimal? Amount = null, decimal? SecondAmount = null, decimal? ThirdAmount = null,
    DateOnly? TargetDate = null, string? Choice = null, string? Note = null, decimal? FourthAmount = null, decimal? FifthAmount = null);

public static class ReviewStatus
{
    public const string Pending = "PENDING";
    public const string Reviewed = "REVIEWED";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Open = "OPEN";
    public const string Done = "DONE";

    public static bool IsLive(string status) => status is Pending or Reviewed or Open;
}

/// <summary>The reviews and everything that can be done on them (pure). An action not listed here does not exist, and a page offers one only to someone holding its permission.</summary>
public static class ReviewCatalog
{
    /// <summary>The most characters a short title and a note may hold (the database columns).</summary>
    public const int TitleLength = 160;
    public const int NoteLength = 500;
    /// <summary>A target date may be at most this many years ahead.</summary>
    public const int MaxYearsAhead = 5;

    public static readonly IReadOnlyList<ReviewDefinition> All =
    [
        new("opportunities", "Opportunity board", "Every finding with money on it, ranked, with its basis and the review that owns it", PermissionCodes.PortfolioRead),
        new("benchmarks", "Benchmarks", "One measure across every property: where each stands, its rank month by month and the year before", PermissionCodes.PortfolioRead),
        new("leads", "Lead desk", "Inquiries, replies, what is waiting and why leads are lost", PermissionCodes.LeasingRead),
        new("renewals", "Renewal desk", "Offers, answers, deadlines and beds at risk", PermissionCodes.LeasingRead),
        new("assurance", "Revenue assurance", "Leases against what was billed, concessions and cover", PermissionCodes.FinanceRead),
        new("screening", "Screening and guarantors", "Checks on applications, what is flagged and what is slow", PermissionCodes.ScreeningRead),
        new("changes", "Lease changes", "Cancellations, no-shows, transfers, early ends and arrivals", PermissionCodes.LeasingRead),
        new("assignments", "Room assignment", "Beds still to give out, part-filled units and room changes", PermissionCodes.OperationsRead),
        new("deposits", "Security deposits", "Statements, deadlines, deductions and disputes", PermissionCodes.PortfolioRead),
        new("payments", "Payments and cash timing", "Autopay, returned payments, aid days and unpaid rent", PermissionCodes.FinanceRead),
        new("addons", "Add-on revenue", "Parking, pets, furniture and storage: held, billed and waiting", PermissionCodes.PortfolioRead),
        new("shortstays", "Summer and short stays", "Enquiries, held blocks and the August turn", PermissionCodes.LeasingRead),
        new("movedays", "Move-in days", "Arrival slots, queues, faults and readiness", PermissionCodes.OperationsRead),
        new("contracts", "Contracts and purchasing", "Spend against budget, contracts ending and invoices to check", PermissionCodes.FinanceRead),
        new("utilities", "Utilities", "Consumption against the same months last year", PermissionCodes.OperationsRead),
        new("market", "Market and demand", "Enrolment, new supply and beds per student", PermissionCodes.PortfolioRead),
        new("experience", "Campaigns and residents", "Campaign results, survey scores and why residents leave", PermissionCodes.LeasingRead),
        new("capital", "Capital and debt", "Requests, change orders, contingency and loan covenants", PermissionCodes.FinanceRead),
        new("close", "Budget and close", "Month close, variances to explain and next year's budget", PermissionCodes.PlanWork),
        new("people", "Staffing", "Vacancies, overtime and workload by role", PermissionCodes.OperationsRead),
        new("risk", "Risk and insurance", "Incidents, inspections, policies and the risk register", PermissionCodes.RiskRead),
        new("tax", "Property tax", "Assessments, bills against budget and appeal deadlines", PermissionCodes.FinanceRead),
        new("cash", "Cash and reserves", "Weekly cash, reserve requirements and rate hedges", PermissionCodes.FinanceRead),
        new("deals", "Acquisitions and disposals", "The pipeline, underwriting, diligence and committee decisions", PermissionCodes.DealsRead),
        new("agreements", "Management agreements", "Fees, service measures, onboarding and owner requests", PermissionCodes.PortfolioRead),
        new("emergencies", "Emergencies and continuity", "Exposure, events, beds out of use, plans and drills", PermissionCodes.RiskRead),
        new("energy", "Energy and sustainability", "Energy against limits, waste and reduction projects", PermissionCodes.OperationsRead),
        new("licences", "Licences and rules", "Licences, certificates, training coverage and rule changes", PermissionCodes.RiskRead),
        new("condition", "Furniture, pests and water", "Condition by unit, repeat reports and time to clear", PermissionCodes.OperationsRead),
        new("openings", "Opening a new building", "What the date depends on, units ready and signed beds affected", PermissionCodes.PortfolioRead),
        new("fees", "Fees and price disclosure", "What a resident pays beyond rent, what listings show and what is waived", PermissionCodes.PortfolioRead),
        new("requests", "Resident requests and response", "When requests arrive, how fast they are answered and what is still open", PermissionCodes.OperationsRead),
        new("programmes", "Community programmes", "Events planned and held, what they cost and how many came", PermissionCodes.PortfolioRead),
        new("reputation", "Reputation and public reviews", "Ratings by channel, what reviews praise and criticise and what is unanswered", PermissionCodes.LeasingRead),
        new("conduct", "Conduct and community standards", "Coded violations, notices, outcomes and follow-ups by building", PermissionCodes.ConductRead),
        new("accommodations", "Accommodation requests", "Where each request is, what is due and what was recorded", PermissionCodes.AccommodationRead),
        new("network", "Internet and building technology", "Uptime and speed by building, tickets by cause and credits due", PermissionCodes.OperationsRead),
        new("access", "Access, keys and site security", "Door and camera faults, lockouts, keys not returned and patrol cover", PermissionCodes.OperationsRead),
        new("sharedservices", "Head office and shared services", "What work is done where, how long it takes and what comes back", PermissionCodes.OperationsRead),
        new("controls", "Controls and internal audit", "What was tested, what failed and when it will be fixed", PermissionCodes.ControlsRead),
        new("supplychain", "Stores, turn materials and warranties", "Stock, suppliers, turn kits, warranties and what work is waiting on", PermissionCodes.OperationsRead),
        new("campus", "Campus intelligence", "Campus dates, housing rules, access, events and admissions signals", PermissionCodes.PortfolioRead),
    ];

    private static ReviewField Text(string key, string label, bool required = true) => new(key, label, "TEXT", required);
    private static ReviewField Number(string key, string label, decimal min, decimal max, bool required = true) => new(key, label, "NUMBER", required, Min: min, Max: max);
    private static ReviewField Date(string key, string label) => new(key, label, "DATE", true);
    private static ReviewField Choice(string key, string label, params string[] codes) => new(key, label, "CHOICE", true, codes.Select(c => new ReviewOption(c, Words(c))).ToList());

    public static string Words(string code) => code.Length == 0 ? code : char.ToUpperInvariant(code[0]) + code[1..].Replace('_', ' ').ToLowerInvariant();

    private static readonly string[] Pending = [ReviewStatus.Pending];
    private static readonly string[] Open = [ReviewStatus.Open];
    private static readonly string[] None = [];

    private static readonly string[] Categories = ["MAINTENANCE", "HVAC", "LANDSCAPING", "HOUSEKEEPING", "SECURITY", "WASTE"];
    private static readonly string[] StaffRoles = ["MANAGEMENT", "LEASING_AGENT", "MAINTENANCE_TECH", "HOUSEKEEPING", "RESIDENT_LIFE"];

    private static ReviewActionRule Create(string review, string code, string label, string permission, string kind, string to, params ReviewField[] fields) =>
        new(review, code, label, permission, kind, ReviewMode.Create, None, to, fields);
    private static ReviewActionRule About(string review, string code, string label, string permission, string kind, string to, params ReviewField[] fields) =>
        new(review, code, label, permission, kind, ReviewMode.Subject, None, to, fields);
    private static ReviewActionRule Move(string review, string code, string label, string permission, string kind, string[] from, string to, params ReviewField[] fields) =>
        new(review, code, label, permission, kind, ReviewMode.Transition, from, to, fields);

    private static IEnumerable<ReviewActionRule> Decision(string review, string suffix, string permission, string kind) =>
    [
        Move(review, $"approve-{suffix}", "Approve", permission, kind, Pending, ReviewStatus.Approved) with { SecondPerson = true },
        Move(review, $"reject-{suffix}", "Reject", permission, kind, Pending, ReviewStatus.Rejected) with { SecondPerson = true },
    ];

    public static readonly IReadOnlyList<ReviewActionRule> Actions =
    [
        Create("contracts", "request-purchase", "Request a purchase", PermissionCodes.SupplyWork, "PURCHASE_REQUEST", ReviewStatus.Pending,
            Text("title", "What is needed"), Number("amount", "Amount", 1, 250000), Choice("choice", "Category", Categories)),
        .. Decision("contracts", "purchase", PermissionCodes.SupplyApprove, "PURCHASE_REQUEST"),
        About("contracts", "start-renewal", "Start renewal or tender", PermissionCodes.SupplyWork, "CONTRACT_RENEWAL", ReviewStatus.Open,
            Choice("choice", "Route", "RENEW", "TENDER"), Date("targetDate", "Decide by")),
        Move("contracts", "close-renewal", "Mark decided", PermissionCodes.SupplyWork, "CONTRACT_RENEWAL", Open, ReviewStatus.Done),
        About("contracts", "check-invoice", "Record check", PermissionCodes.SupplyWork, "INVOICE_CHECK", ReviewStatus.Done,
            Choice("choice", "Result", "MATCHED", "DUPLICATE_REJECTED", "QUERIED_WITH_VENDOR")),

        About("contracts", "review-vendor", "Record scorecard review", PermissionCodes.SupplyWork, "VENDOR_REVIEW", ReviewStatus.Done,
            Choice("choice", "Outcome", "KEEP", "IMPROVE", "REPLACE"), Text("note", "What was agreed")),

        About("utilities", "propose-billing", "Propose billing", PermissionCodes.SupplyWork, "OVERAGE_BILLING", ReviewStatus.Pending),
        .. Decision("utilities", "billing", PermissionCodes.SupplyApprove, "OVERAGE_BILLING"),
        About("utilities", "open-investigation", "Investigate", PermissionCodes.SupplyWork, "INVESTIGATION", ReviewStatus.Open, Text("title", "What to check")),
        Move("utilities", "record-fix", "Record the fix", PermissionCodes.SupplyWork, "INVESTIGATION", Open, ReviewStatus.Done,
            Text("note", "What was fixed"), Number("secondAmount", "Expected saving a month", 0, 100000)),

        Create("market", "log-survey", "Log a rent survey", PermissionCodes.MarketWork, "RENT_SURVEY", ReviewStatus.Done,
            Text("title", "Comparable property"), Number("amount", "Monthly rent a bed", 100, 5000)),
        About("market", "watch-supply", "Watch", PermissionCodes.MarketWork, "SUPPLY_WATCH", ReviewStatus.Open),
        Move("market", "stop-watching", "Stop watching", PermissionCodes.MarketWork, "SUPPLY_WATCH", Open, ReviewStatus.Done),

        About("market", "assume-pace", "Use as a forecast assumption", PermissionCodes.MarketWork, "SCENARIO_ASSUMPTION", ReviewStatus.Done,
            Number("amount", "Change in leasing pace, points", -25, 25)),

        Create("experience", "plan-campaign", "Plan a campaign", PermissionCodes.MarketWork, "CAMPAIGN_PLAN", ReviewStatus.Open,
            Text("title", "Campaign"), Choice("choice", "Channel", "SEARCH", "SOCIAL", "CAMPUS_EVENT", "LISTING"), Number("amount", "Budget", 100, 500000), Date("targetDate", "Start")),
        Move("experience", "launch-campaign", "Mark launched", PermissionCodes.MarketWork, "CAMPAIGN_PLAN", Open, ReviewStatus.Done),
        About("experience", "pause-campaign", "Pause", PermissionCodes.MarketWork, "CAMPAIGN_PAUSE", ReviewStatus.Open),
        Move("experience", "resume-campaign", "Resume", PermissionCodes.MarketWork, "CAMPAIGN_PAUSE", Open, ReviewStatus.Done),
        About("experience", "request-budget-move", "Change budget", PermissionCodes.MarketWork, "BUDGET_MOVE", ReviewStatus.Pending,
            Number("amount", "New budget", 0, 500000)),
        .. Decision("experience", "budget-move", PermissionCodes.MarketApprove, "BUDGET_MOVE"),
        About("experience", "start-recovery", "Start a recovery plan", PermissionCodes.MarketWork, "RECOVERY_PLAN", ReviewStatus.Open,
            Text("title", "What will change"), Date("targetDate", "Check again on")),
        Move("experience", "finish-recovery", "Mark done", PermissionCodes.MarketWork, "RECOVERY_PLAN", Open, ReviewStatus.Done),

        Create("capital", "submit-request", "Submit a capital request", PermissionCodes.PlanWork, "CAPITAL_REQUEST", ReviewStatus.Pending,
            Text("title", "What is proposed"), Number("amount", "Cost", 1000, 20000000), Number("secondAmount", "Annual benefit", 0, 5000000),
            Choice("choice", "Reason", "LIFE_SAFETY", "SYSTEM_RENEWAL", "REVENUE", "EFFICIENCY"), Date("targetDate", "Needed by")),
        .. Decision("capital", "request", PermissionCodes.PlanApprove, "CAPITAL_REQUEST"),
        About("capital", "raise-change-order", "Raise a change order", PermissionCodes.PlanWork, "CHANGE_ORDER", ReviewStatus.Pending,
            Text("title", "What changed"), Number("amount", "Added cost", 0, 5000000), Number("secondAmount", "Added days", 0, 365),
            Choice("choice", "Reason", "SITE_CONDITION", "DESIGN", "MARKET_PRICE", "OWNER_REQUEST")) with { KeepSubject = false },
        .. Decision("capital", "change-order", PermissionCodes.PlanApprove, "CHANGE_ORDER"),
        Move("capital", "rank-request", "Set priority", PermissionCodes.PlanReview, "CAPITAL_REQUEST", Pending, ReviewStatus.Pending, Number("thirdAmount", "Priority, 1 first", 1, 99)),
        About("capital", "request-draw", "Request a draw", PermissionCodes.PlanWork, "DRAW_REQUEST", ReviewStatus.Pending, Number("amount", "Amount", 1000, 10000000)) with { KeepSubject = false },
        .. Decision("capital", "draw", PermissionCodes.PlanApprove, "DRAW_REQUEST"),
        About("capital", "sign-certificate", "Sign certificate", PermissionCodes.PlanApprove, "COVENANT_CERTIFICATE", ReviewStatus.Done),

        About("renewals", "send-offer", "Send the offer", PermissionCodes.PricingPropose, "RENEWAL_OFFER", ReviewStatus.Open, Date("targetDate", "Answer by")),
        Move("renewals", "close-offer", "Record response", PermissionCodes.PricingPropose, "RENEWAL_OFFER", Open, ReviewStatus.Done, Choice("choice", "Answer", "ACCEPTED", "DECLINED")),
        About("renewals", "note-response", "Record response", PermissionCodes.PricingPropose, "RENEWAL_ANSWER", ReviewStatus.Done, Choice("choice", "Answer", "ACCEPTED", "DECLINED")),
        About("renewals", "propose-price", "Propose another price", PermissionCodes.PricingPropose, "RENEWAL_PRICE", ReviewStatus.Pending,
            Number("amount", "Monthly rent", 1, 20000), Text("note", "Why")),
        .. Decision("renewals", "price", PermissionCodes.PricingApprove, "RENEWAL_PRICE"),
        About("renewals", "release-bed", "Release the bed", PermissionCodes.PricingPropose, "BED_RELEASE", ReviewStatus.Done),

        About("assurance", "request-backbill", "Ask to back-bill", PermissionCodes.CollectionsWork, "BACKBILL", ReviewStatus.Pending, Text("note", "What happened")),
        .. Decision("assurance", "backbill", PermissionCodes.CollectionsApprove, "BACKBILL"),
        About("assurance", "request-writeoff", "Ask to write off", PermissionCodes.CollectionsWork, "WRITE_OFF", ReviewStatus.Pending, Text("note", "Why")),
        .. Decision("assurance", "writeoff", PermissionCodes.CollectionsApprove, "WRITE_OFF"),
        About("assurance", "end-concession", "End the concession", PermissionCodes.CollectionsWork, "CONCESSION_END", ReviewStatus.Done),
        About("assurance", "record-cover", "Record cover", PermissionCodes.CollectionsWork, "COVER_RECORD", ReviewStatus.Done, Text("note", "Certificate reference")),

        About("screening", "request-document", "Ask for a document", PermissionCodes.ScreeningWork, "DOCUMENT_REQUEST", ReviewStatus.Open,
            Choice("choice", "Document", "IDENTITY", "PROOF_OF_INCOME", "RENTAL_REFERENCE", "GUARANTOR_FORM")),
        Move("screening", "close-request", "Mark received", PermissionCodes.ScreeningWork, "DOCUMENT_REQUEST", Open, ReviewStatus.Done),
        About("screening", "record-result", "Record a result", PermissionCodes.ScreeningWork, "CHECK_RESULT", ReviewStatus.Done, Choice("choice", "Result", "VERIFIED", "NEEDS_MORE")) with { KeepSubject = false },
        About("screening", "escalate-check", "Escalate", PermissionCodes.ScreeningWork, "CHECK_ESCALATION", ReviewStatus.Open, Text("note", "What you saw")),
        Move("screening", "close-escalation", "Close", PermissionCodes.ScreeningWork, "CHECK_ESCALATION", Open, ReviewStatus.Done, Text("note", "What was decided")),
        About("screening", "request-guarantor-exception", "Ask for a guarantor exception", PermissionCodes.ScreeningWork, "GUARANTOR_EXCEPTION", ReviewStatus.Pending, Text("note", "Why")),
        .. Decision("screening", "exception", PermissionCodes.ScreeningApprove, "GUARANTOR_EXCEPTION"),

        About("changes", "confirm-arrival", "Confirm arrival", PermissionCodes.PricingPropose, "ARRIVAL_CONFIRMED", ReviewStatus.Done),
        About("changes", "record-cancellation", "Record a cancellation request", PermissionCodes.PricingPropose, "CANCELLATION_REQUEST", ReviewStatus.Done,
            Choice("choice", "Reason", "FOUND_ELSEWHERE", "PRICE", "SCHOOL_PLANS", "FINANCES", "ROOMMATES", "NOT_ADMITTED", "OTHER")),
        About("changes", "offer-relet", "Offer a re-let", PermissionCodes.PricingPropose, "RELET_OFFER", ReviewStatus.Open, Date("targetDate", "Re-let by")),
        Move("changes", "close-relet", "Mark re-let", PermissionCodes.PricingPropose, "RELET_OFFER", Open, ReviewStatus.Done),
        About("changes", "reopen-bed", "Reopen the bed for sale", PermissionCodes.PricingPropose, "BED_REOPEN", ReviewStatus.Done),
        About("changes", "request-fee-waiver", "Ask for a release or fee waiver", PermissionCodes.PricingPropose, "FEE_WAIVER", ReviewStatus.Pending, Text("note", "Why")),
        .. Decision("changes", "waiver", PermissionCodes.PricingApprove, "FEE_WAIVER"),

        About("assignments", "accept-bed", "Accept this bed", PermissionCodes.ActionsWrite, "BED_ASSIGNMENT", ReviewStatus.Done),
        About("assignments", "hold-unit", "Hold the unit", PermissionCodes.ActionsWrite, "UNIT_HOLD", ReviewStatus.Open, Date("targetDate", "Hold until")),
        Move("assignments", "release-hold", "Release the hold", PermissionCodes.ActionsWrite, "UNIT_HOLD", Open, ReviewStatus.Done),
        About("assignments", "approve-move", "Approve the room change", PermissionCodes.ActionsWrite, "ROOM_MOVE", ReviewStatus.Done),

        About("deposits", "build-statement", "Build the statement", PermissionCodes.ActionsWrite, "DEPOSIT_STATEMENT", ReviewStatus.Pending),
        .. Decision("deposits", "statement", PermissionCodes.CollectionsApprove, "DEPOSIT_STATEMENT"),
        Move("deposits", "record-refund", "Record the refund", PermissionCodes.ActionsWrite, "DEPOSIT_STATEMENT", [ReviewStatus.Approved], ReviewStatus.Done),
        About("deposits", "open-dispute", "Open the dispute", PermissionCodes.ActionsWrite, "DEPOSIT_DISPUTE", ReviewStatus.Open),
        Move("deposits", "resolve-dispute", "Resolve", PermissionCodes.ActionsWrite, "DEPOSIT_DISPUTE", Open, ReviewStatus.Done, Text("note", "What was decided")),

        About("payments", "start-drive", "Start an autopay drive", PermissionCodes.CollectionsWork, "AUTOPAY_DRIVE", ReviewStatus.Open, Date("targetDate", "Ends")),
        Move("payments", "close-drive", "Close the drive", PermissionCodes.CollectionsWork, "AUTOPAY_DRIVE", Open, ReviewStatus.Done),
        About("payments", "apply-fee", "Apply the returned-payment fee", PermissionCodes.CollectionsWork, "RETURN_FEE", ReviewStatus.Done),
        About("payments", "waive-fee", "Waive the fee", PermissionCodes.CollectionsWork, "RETURN_WAIVER", ReviewStatus.Done, Text("note", "Why")),
        About("payments", "block-method", "Block the failed method", PermissionCodes.CollectionsWork, "METHOD_BLOCK", ReviewStatus.Done),
        About("payments", "propose-plan", "Set a plan around the aid day", PermissionCodes.CollectionsWork, "AID_PLAN", ReviewStatus.Pending, Date("targetDate", "Pay by")),
        .. Decision("payments", "plan", PermissionCodes.CollectionsApprove, "AID_PLAN"),

        About("addons", "bill-item", "Send for billing", PermissionCodes.ActionsWrite, "ADDON_BILL", ReviewStatus.Done),
        About("addons", "give-space", "Give the space", PermissionCodes.ActionsWrite, "ADDON_ALLOCATION", ReviewStatus.Done),
        Create("addons", "propose-addon-price", "Propose a price", PermissionCodes.PricingPropose, "ADDON_PRICE", ReviewStatus.Pending,
            Choice("choice", "What", "PARKING", "PET", "FURNITURE", "STORAGE"), Number("amount", "Monthly price", 1, 1000)),
        .. Decision("addons", "price", PermissionCodes.PricingApprove, "ADDON_PRICE"),

        Create("shortstays", "log-enquiry", "Log an enquiry", PermissionCodes.PricingPropose, "STAY_ENQUIRY", ReviewStatus.Open,
            Text("title", "Who is asking (organisation)"), Number("amount", "Beds", 1, 500), Date("targetDate", "Arrives")),
        Move("shortstays", "close-enquiry", "Close the enquiry", PermissionCodes.PricingPropose, "STAY_ENQUIRY", Open, ReviewStatus.Done),
        About("shortstays", "quote-stay", "Quote", PermissionCodes.PricingPropose, "STAY_QUOTE", ReviewStatus.Done, Number("secondAmount", "Nightly rate a bed", 1, 1000)) with { KeepSubject = false },
        About("shortstays", "request-block", "Ask to approve the group block", PermissionCodes.PricingPropose, "GROUP_BLOCK", ReviewStatus.Pending),
        .. Decision("shortstays", "block", PermissionCodes.PricingApprove, "GROUP_BLOCK"),
        About("shortstays", "release-hold", "Release the hold", PermissionCodes.PricingPropose, "HOLD_RELEASE", ReviewStatus.Done),
        About("shortstays", "flag-turn", "Flag the turn conflict", PermissionCodes.PricingPropose, "TURN_CONFLICT", ReviewStatus.Open),
        Move("shortstays", "clear-conflict", "Mark resolved", PermissionCodes.PricingPropose, "TURN_CONFLICT", Open, ReviewStatus.Done),

        Create("movedays", "open-slots", "Open arrival slots", PermissionCodes.ActionsWrite, "ARRIVAL_SLOTS", ReviewStatus.Done, Date("targetDate", "Day"), Number("amount", "Arrivals an hour", 1, 200)),
        Create("movedays", "plan-staffing", "Plan staffing for a day", PermissionCodes.ActionsWrite, "MOVE_STAFFING", ReviewStatus.Done, Date("targetDate", "Day"), Number("amount", "Staff on site", 1, 100)),
        About("movedays", "move-booking", "Move the booking", PermissionCodes.ActionsWrite, "BOOKING_MOVE", ReviewStatus.Done, Date("targetDate", "New day")),
        About("movedays", "record-condition", "Record a condition check", PermissionCodes.ActionsWrite, "CONDITION_CHECK", ReviewStatus.Done, Choice("choice", "Condition", "GOOD", "CLEANING", "DAMAGE")) with { KeepSubject = false },
        About("movedays", "raise-issue", "Raise to maintenance", PermissionCodes.ActionsWrite, "MOVE_ISSUE", ReviewStatus.Open),
        Move("movedays", "close-issue", "Mark fixed", PermissionCodes.ActionsWrite, "MOVE_ISSUE", Open, ReviewStatus.Done),

        // What residents ask for in Campus Living (V2l). Staff close them; only a resident opens one.
        Move("changes", "close-arrival", "Mark seen", PermissionCodes.ActionsWrite, "ARRIVAL_CONFIRM", Open, ReviewStatus.Done),
        Move("changes", "close-cancel", "Mark handled", PermissionCodes.ActionsWrite, "CANCEL_REQUEST", Open, ReviewStatus.Done),
        Move("assignments", "close-prefs", "Mark used", PermissionCodes.ActionsWrite, "MATCH_PREFS", Open, ReviewStatus.Done),
        Move("assignments", "close-room", "Mark handled", PermissionCodes.ActionsWrite, "ROOM_ASK", Open, ReviewStatus.Done),
        Move("addons", "close-addon", "Mark handled", PermissionCodes.ActionsWrite, "ADDON_ASK", Open, ReviewStatus.Done),

        About("leads", "ask-follow-up", "Ask for follow-up", PermissionCodes.ActionsWrite, "LEAD_FOLLOW_UP", ReviewStatus.Open, Date("targetDate", "Reply by")),
        Move("leads", "close-follow-up", "Mark followed up", PermissionCodes.ActionsWrite, "LEAD_FOLLOW_UP", Open, ReviewStatus.Done),

        About("close", "complete-task", "Mark complete", PermissionCodes.PlanWork, "CLOSE_TASK", ReviewStatus.Done),
        About("close", "explain-variance", "Explain", PermissionCodes.PlanWork, "VARIANCE_NOTE", ReviewStatus.Done, Text("note", "Why it differs")),
        About("close", "submit-budget", "Submit budget", PermissionCodes.PlanWork, "BUDGET", ReviewStatus.Pending,
            Number("amount", "Rent growth, percent", -10, 15), Number("secondAmount", "Occupancy target, percent", 50, 100), Number("thirdAmount", "Other expense growth, percent", -10, 20),
            Number("fourthAmount", "Payroll growth, percent", -10, 20), Number("fifthAmount", "Utility rate growth, percent", -10, 30)),
        Move("close", "review-budget", "Mark reviewed", PermissionCodes.PlanReview, "BUDGET", Pending, ReviewStatus.Reviewed) with { SecondPerson = true },
        Move("close", "approve-budget", "Approve", PermissionCodes.PlanApprove, "BUDGET", [ReviewStatus.Reviewed], ReviewStatus.Approved) with { SecondPerson = true },
        Move("close", "return-budget", "Return", PermissionCodes.PlanReview, "BUDGET", [ReviewStatus.Pending, ReviewStatus.Reviewed], ReviewStatus.Rejected) with { SecondPerson = true },

        Create("people", "open-requisition", "Open a requisition", PermissionCodes.WorkforceWork, "REQUISITION", ReviewStatus.Pending,
            Choice("choice", "Role", StaffRoles), Number("amount", "Positions", 1, 10), Date("targetDate", "Needed by")),
        Create("people", "request-overtime", "Ask for overtime", PermissionCodes.WorkforceWork, "OVERTIME", ReviewStatus.Pending,
            Choice("choice", "Role", StaffRoles), Number("amount", "Hours", 1, 500), Date("targetDate", "Week of")),
        .. Decision("people", "staffing", PermissionCodes.WorkforceApprove, "REQUISITION"),
        .. Decision("people", "overtime", PermissionCodes.WorkforceApprove, "OVERTIME"),

        Create("people", "plan-season", "Plan seasonal staffing", PermissionCodes.WorkforceWork, "SEASON_PLAN", ReviewStatus.Open,
            Choice("choice", "Role", StaffRoles), Number("amount", "Extra positions", 1, 20), Date("targetDate", "Starting"), Text("title", "Season")),
        Move("people", "close-season", "Mark finished", PermissionCodes.WorkforceWork, "SEASON_PLAN", Open, ReviewStatus.Done),

        About("risk", "corrective-action", "Add corrective action", PermissionCodes.RiskWork, "CORRECTIVE", ReviewStatus.Open,
            Text("title", "What will be done"), Date("targetDate", "Due")),
        Move("risk", "close-corrective", "Close with evidence", PermissionCodes.RiskWork, "CORRECTIVE", Open, ReviewStatus.Done, Text("note", "Evidence reference")),
        About("risk", "renew-policy", "Start renewal", PermissionCodes.RiskWork, "POLICY_RENEWAL", ReviewStatus.Open),
        Move("risk", "mark-renewed", "Mark renewed", PermissionCodes.RiskWork, "POLICY_RENEWAL", Open, ReviewStatus.Done),
        About("risk", "review-risk", "Record review", PermissionCodes.RiskWork, "RISK_REVIEW", ReviewStatus.Done, Text("note", "What was decided"), Date("targetDate", "Next review")),

        About("tax", "log-notice", "Log the notice", PermissionCodes.PlanWork, "TAX_NOTICE", ReviewStatus.Done, Text("note", "Notice reference")) with { KeepSubject = false },
        About("tax", "propose-appeal", "Propose an appeal", PermissionCodes.PlanWork, "TAX_APPEAL", ReviewStatus.Pending, Text("note", "Grounds for it")),
        .. Decision("tax", "appeal", PermissionCodes.PlanApprove, "TAX_APPEAL"),
        Move("tax", "record-result", "Record the result", PermissionCodes.PlanWork, "TAX_APPEAL", [ReviewStatus.Approved], ReviewStatus.Done,
            Choice("choice", "Result", "WON", "SETTLED", "LOST"), Number("secondAmount", "Agreed value", 0, 500000000, required: false)),
        About("tax", "update-accrual", "Update the accrual", PermissionCodes.PlanWork, "TAX_ACCRUAL", ReviewStatus.Done, Number("amount", "Accrual for the year", 0, 50000000)) with { KeepSubject = false },

        About("cash", "propose-transfer", "Propose a transfer", PermissionCodes.PlanWork, "CASH_TRANSFER", ReviewStatus.Pending, Number("amount", "Amount", 1, 20000000), Text("note", "From and to which account")) with { KeepSubject = false },
        .. Decision("cash", "transfer", PermissionCodes.PlanApprove, "CASH_TRANSFER"),
        About("cash", "request-draw", "Request a reserve draw", PermissionCodes.PlanWork, "RESERVE_DRAW", ReviewStatus.Pending, Number("amount", "Amount", 1, 20000000), Text("note", "What it pays for")),
        .. Decision("cash", "draw", PermissionCodes.PlanApprove, "RESERVE_DRAW"),
        About("cash", "start-hedge", "Start hedge renewal", PermissionCodes.PlanWork, "HEDGE_RENEWAL", ReviewStatus.Open, Date("targetDate", "Cover needed by")),
        Move("cash", "close-hedge", "Mark covered", PermissionCodes.PlanWork, "HEDGE_RENEWAL", Open, ReviewStatus.Done, Text("note", "Reference")),
        About("cash", "explain-week", "Explain the week", PermissionCodes.PlanWork, "CASH_MISS", ReviewStatus.Done, Text("note", "Why it fell short")),

        Create("deals", "add-deal", "Add a deal", PermissionCodes.DealsWork, "DEAL_IDEA", ReviewStatus.Open, Text("title", "Deal name"), Number("amount", "Asking price", 0, 500000000), Number("secondAmount", "Beds", 1, 5000)),
        Move("deals", "close-deal-idea", "Mark screened", PermissionCodes.DealsWork, "DEAL_IDEA", Open, ReviewStatus.Done, Text("note", "What was decided")),
        About("deals", "advance-stage", "Record a stage move", PermissionCodes.DealsWork, "DEAL_STAGE", ReviewStatus.Done, Choice("choice", "Moved to", "UNDERWRITING", "DILIGENCE", "COMMITTEE", "CLOSED", "DROPPED")) with { KeepSubject = false },
        About("deals", "assign-diligence", "Assign diligence", PermissionCodes.DealsWork, "DILIGENCE_TASK", ReviewStatus.Open, Text("title", "Who and what"), Date("targetDate", "Due by")),
        Move("deals", "close-diligence", "Mark checked", PermissionCodes.DealsWork, "DILIGENCE_TASK", Open, ReviewStatus.Done, Text("note", "Evidence reference")),
        About("deals", "submit-committee", "Submit to committee", PermissionCodes.DealsWork, "DEAL_DECISION", ReviewStatus.Pending, Text("note", "What is recommended")),
        .. Decision("deals", "deal", PermissionCodes.DealsApprove, "DEAL_DECISION"),

        About("agreements", "record-result", "Record a service result", PermissionCodes.ActionsWrite, "SERVICE_RESULT", ReviewStatus.Done, Text("note", "What was found")),
        About("agreements", "accept-deduction", "Accept the deduction", PermissionCodes.ActionsWrite, "DEDUCTION_ACCEPTED", ReviewStatus.Done),
        About("agreements", "contest-deduction", "Contest the deduction", PermissionCodes.ActionsWrite, "DEDUCTION_DISPUTE", ReviewStatus.Open, Text("note", "Why")),
        Move("agreements", "close-dispute", "Record the outcome", PermissionCodes.ActionsWrite, "DEDUCTION_DISPUTE", Open, ReviewStatus.Done, Choice("choice", "Outcome", "UPHELD", "REDUCED", "WITHDRAWN")),
        About("agreements", "answer-request", "Answer the request", PermissionCodes.ActionsWrite, "OWNER_ANSWER", ReviewStatus.Done, Text("note", "What was sent")),
        About("agreements", "complete-task", "Mark done", PermissionCodes.ActionsWrite, "ONBOARDING_DONE", ReviewStatus.Done),
        About("agreements", "open-renewal", "Open a renewal", PermissionCodes.ActionsWrite, "AGREEMENT_RENEWAL", ReviewStatus.Open, Date("targetDate", "Decide by")),
        Move("agreements", "close-agreement-renewal", "Mark decided", PermissionCodes.ActionsWrite, "AGREEMENT_RENEWAL", Open, ReviewStatus.Done),

        Create("emergencies", "open-incident", "Open incident checklist", PermissionCodes.RiskWork, "INCIDENT_ROOM", ReviewStatus.Open, Text("title", "What has happened")),
        Move("emergencies", "close-incident", "Close the checklist", PermissionCodes.RiskWork, "INCIDENT_ROOM", Open, ReviewStatus.Done, Text("note", "What was done")),
        About("emergencies", "mark-building", "Mark a building affected", PermissionCodes.RiskWork, "BUILDING_AFFECTED", ReviewStatus.Done, Text("note", "Which building")) with { KeepSubject = false },
        About("emergencies", "relocate-beds", "Record a relocation", PermissionCodes.RiskWork, "BED_RELOCATION", ReviewStatus.Done, Number("amount", "Beds moved", 1, 2000), Text("note", "Where to")) with { KeepSubject = false },
        About("emergencies", "open-claim", "Record a claim", PermissionCodes.RiskWork, "EVENT_CLAIM", ReviewStatus.Done, Text("note", "Claim reference")),
        About("emergencies", "record-drill", "Record a drill", PermissionCodes.RiskWork, "DRILL", ReviewStatus.Done, Date("targetDate", "Drill date")) with { KeepSubject = false },
        About("emergencies", "review-plan", "Record a plan review", PermissionCodes.RiskWork, "PLAN_REVIEW", ReviewStatus.Done, Date("targetDate", "Next review")) with { KeepSubject = false },

        About("energy", "plan-reduction", "Plan a reduction project", PermissionCodes.ActionsWrite, "REDUCTION_PLAN", ReviewStatus.Open, Text("title", "What to do"), Date("targetDate", "By")),
        Move("energy", "close-reduction", "Mark done", PermissionCodes.ActionsWrite, "REDUCTION_PLAN", Open, ReviewStatus.Done, Text("note", "What was done")),
        About("energy", "send-to-capital", "Send to capital", PermissionCodes.ActionsWrite, "CAPITAL_ASK", ReviewStatus.Open, Text("note", "Why now")),
        Move("energy", "close-capital", "Record the answer", PermissionCodes.ActionsWrite, "CAPITAL_ASK", Open, ReviewStatus.Done, Choice("choice", "Answer", "APPROVED_TO_PLAN", "DEFERRED", "DECLINED")),
        About("energy", "record-savings", "Record verified savings", PermissionCodes.ActionsWrite, "VERIFIED_SAVING", ReviewStatus.Done, Number("amount", "Saved a year", 0, 10000000), Text("note", "Evidence reference")) with { KeepSubject = false },
        About("energy", "file-benchmark", "Record the filing", PermissionCodes.ActionsWrite, "BENCHMARK_FILED", ReviewStatus.Done, Text("note", "Filing reference")),

        About("licences", "renew-licence", "Start renewal", PermissionCodes.RiskWork, "LICENCE_RENEWAL", ReviewStatus.Open, Date("targetDate", "Submit by")),
        Move("licences", "mark-licence-renewed", "Mark renewed", PermissionCodes.RiskWork, "LICENCE_RENEWAL", Open, ReviewStatus.Done, Text("note", "Reference")),
        About("licences", "assign-training", "Assign training", PermissionCodes.RiskWork, "TRAINING_ASSIGNED", ReviewStatus.Open, Date("targetDate", "Complete by")),
        Move("licences", "close-training", "Mark covered", PermissionCodes.RiskWork, "TRAINING_ASSIGNED", Open, ReviewStatus.Done),
        About("licences", "assess-rule", "Record the assessment", PermissionCodes.RiskWork, "RULE_ASSESSMENT", ReviewStatus.Done, Choice("choice", "Outcome", "NO_CHANGE", "CHANGE_NEEDED"), Text("note", "What it means here")),
        About("licences", "sign-off", "Sign off the property", PermissionCodes.RiskWork, "SITE_SIGN_OFF", ReviewStatus.Done, Text("note", "Basis")) with { KeepSubject = false },

        About("condition", "order-replacement", "Order replacement", PermissionCodes.ActionsWrite, "FURNITURE_ORDER", ReviewStatus.Open, Date("targetDate", "Needed by")),
        Move("condition", "close-order", "Mark delivered", PermissionCodes.ActionsWrite, "FURNITURE_ORDER", Open, ReviewStatus.Done),
        About("condition", "schedule-treatment", "Schedule treatment", PermissionCodes.ActionsWrite, "TREATMENT", ReviewStatus.Open, Date("targetDate", "Visit date")),
        Move("condition", "close-treatment", "Mark treated", PermissionCodes.ActionsWrite, "TREATMENT", Open, ReviewStatus.Done, Text("note", "What was done")),
        About("condition", "hold-unit", "Hold from assignment", PermissionCodes.ActionsWrite, "UNIT_HOLD", ReviewStatus.Open),
        Move("condition", "release-unit", "Release the unit", PermissionCodes.ActionsWrite, "UNIT_HOLD", Open, ReviewStatus.Done),
        About("condition", "confirm-clearance", "Confirm clearance", PermissionCodes.ActionsWrite, "CLEARANCE", ReviewStatus.Done, Text("note", "Evidence reference")),

        About("openings", "close-item", "Close with evidence", PermissionCodes.PlanWork, "ITEM_CLOSED", ReviewStatus.Done, Text("note", "Evidence reference")),
        About("openings", "declare-risk", "Declare the date at risk", PermissionCodes.PlanWork, "DATE_AT_RISK", ReviewStatus.Pending, Text("note", "Why, and what would recover it")),
        .. Decision("openings", "risk", PermissionCodes.PlanApprove, "DATE_AT_RISK"),
        About("openings", "propose-fallback", "Propose fallback housing", PermissionCodes.PlanWork, "FALLBACK_HOUSING", ReviewStatus.Pending, Number("secondAmount", "Cost", 0, 2000000), Text("note", "Where and for how long")),
        .. Decision("openings", "fallback", PermissionCodes.PlanApprove, "FALLBACK_HOUSING"),
        About("openings", "accept-unit", "Accept the unit", PermissionCodes.ActionsWrite, "UNIT_ACCEPTED", ReviewStatus.Done),
        Create("openings", "notify-leaseholders", "Record that leaseholders were told", PermissionCodes.ActionsWrite, "LEASEHOLDERS_TOLD", ReviewStatus.Done, Text("title", "What they were told")),

        Create("fees", "propose-fee", "Propose a fee", PermissionCodes.CollectionsWork, "FEE_PROPOSAL", ReviewStatus.Pending,
            Text("title", "What the fee is for"), Number("amount", "A month", 0, 500)),
        .. Decision("fees", "fee", PermissionCodes.CollectionsApprove, "FEE_PROPOSAL"),
        About("fees", "approve-record", "Record the approval", PermissionCodes.CollectionsApprove, "FEE_RECORD", ReviewStatus.Done, Text("note", "Approval reference")),
        About("fees", "propose-retire", "Propose retiring it", PermissionCodes.CollectionsWork, "FEE_RETIRE", ReviewStatus.Pending, Text("note", "Why")),
        .. Decision("fees", "retire", PermissionCodes.CollectionsApprove, "FEE_RETIRE"),
        About("fees", "propose-waiver", "Ask to waive", PermissionCodes.CollectionsWork, "FEE_WAIVER_ASK", ReviewStatus.Pending, Text("note", "Why")),
        .. Decision("fees", "fee-waiver", PermissionCodes.CollectionsApprove, "FEE_WAIVER_ASK"),
        Create("fees", "record-check", "Record a listing check", PermissionCodes.MarketWork, "LISTING_CHECK", ReviewStatus.Done,
            Choice("choice", "Result", "ALL_FEES_SHOWN", "FEE_MISSING"), Text("title", "Which listing")),
        About("fees", "correct-listing", "Correct the listing", PermissionCodes.MarketWork, "LISTING_FIX", ReviewStatus.Open, Date("targetDate", "Fix by")),
        Move("fees", "close-listing-fix", "Mark corrected", PermissionCodes.MarketWork, "LISTING_FIX", Open, ReviewStatus.Done, Text("note", "What changed")),

        About("requests", "claim-request", "Claim it", PermissionCodes.ActionsWrite, "REQUEST_CLAIM", ReviewStatus.Open),
        Move("requests", "reassign-request", "Reassign", PermissionCodes.ActionsWrite, "REQUEST_CLAIM", Open, ReviewStatus.Open, Text("note", "To which team")),
        Move("requests", "close-claim", "Mark answered", PermissionCodes.ActionsWrite, "REQUEST_CLAIM", Open, ReviewStatus.Done),
        About("requests", "escalate-request", "Escalate", PermissionCodes.ActionsWrite, "REQUEST_ESCALATION", ReviewStatus.Open, Text("note", "Why")),
        Move("requests", "close-escalation-request", "Close", PermissionCodes.ActionsWrite, "REQUEST_ESCALATION", Open, ReviewStatus.Done, Text("note", "What was done")),
        About("requests", "link-work-order", "Link a work order", PermissionCodes.ActionsWrite, "REQUEST_WORK_ORDER", ReviewStatus.Done, Text("note", "Work order code")),
        Create("requests", "set-cover", "Set after-hours cover", PermissionCodes.ActionsWrite, "AFTER_HOURS_COVER", ReviewStatus.Done, Text("title", "Which team covers"), Date("targetDate", "From")),

        Create("programmes", "plan-event", "Plan an event", PermissionCodes.ActionsWrite, "EVENT_PLAN", ReviewStatus.Open, Text("title", "What the event is"), Number("amount", "Budget", 0, 20000), Date("targetDate", "On")),
        Move("programmes", "close-event", "Record it held", PermissionCodes.ActionsWrite, "EVENT_PLAN", Open, ReviewStatus.Done, Number("secondAmount", "Attendance", 0, 5000)),
        About("programmes", "ask-event-budget", "Ask to approve the budget", PermissionCodes.ActionsWrite, "EVENT_BUDGET", ReviewStatus.Pending),
        .. Decision("programmes", "event-budget", PermissionCodes.SupplyApprove, "EVENT_BUDGET"),
        About("programmes", "record-attendance", "Record attendance", PermissionCodes.ActionsWrite, "ATTENDANCE_RECORD", ReviewStatus.Done, Number("secondAmount", "Attendance", 0, 5000)),
        About("programmes", "repeat-programme", "Repeat it", PermissionCodes.ActionsWrite, "PROGRAMME_CALL", ReviewStatus.Done, Text("note", "What to change")),
        About("programmes", "retire-programme", "Retire it", PermissionCodes.ActionsWrite, "PROGRAMME_CALL", ReviewStatus.Done, Text("note", "Why")),

        About("reputation", "assign-response", "Assign a response", PermissionCodes.MarketWork, "REVIEW_RESPONSE", ReviewStatus.Open, Date("targetDate", "Reply by")),
        Move("reputation", "record-sent", "Record it sent", PermissionCodes.MarketWork, "REVIEW_RESPONSE", Open, ReviewStatus.Done),
        About("reputation", "open-recovery", "Open a recovery plan", PermissionCodes.MarketWork, "REPUTATION_PLAN", ReviewStatus.Open, Text("title", "What will change"), Date("targetDate", "Check again on")),
        Move("reputation", "close-recovery-plan", "Mark done", PermissionCodes.MarketWork, "REPUTATION_PLAN", Open, ReviewStatus.Done),
        About("reputation", "resolve-theme", "Mark a theme resolved", PermissionCodes.MarketWork, "THEME_RESOLVED", ReviewStatus.Done, Choice("choice", "Theme", "MAINTENANCE", "STAFF", "NOISE", "INTERNET", "VALUE", "CLEANLINESS")) with { KeepSubject = false },

        Create("conduct", "log-concern", "Log a concern", PermissionCodes.ConductWork, "CONDUCT_CONCERN", ReviewStatus.Done,
            Choice("choice", "Type", "QUIET_HOURS", "GUESTS", "PETS", "SMOKING", "PARKING", "TRASH", "COMMON_AREA"), Text("title", "Building")),
        About("conduct", "record-notice", "Record a notice", PermissionCodes.ConductWork, "CONDUCT_NOTICE", ReviewStatus.Done),
        About("conduct", "set-follow-up", "Set a follow-up", PermissionCodes.ConductWork, "CONDUCT_FOLLOW_UP", ReviewStatus.Open, Date("targetDate", "Follow up on")),
        Move("conduct", "close-follow-up", "Mark followed up", PermissionCodes.ConductWork, "CONDUCT_FOLLOW_UP", Open, ReviewStatus.Done),
        About("conduct", "close-case", "Close with an outcome", PermissionCodes.ConductWork, "CONDUCT_CLOSE", ReviewStatus.Done, Choice("choice", "Outcome", "REMINDER", "WARNING", "FEE", "NO_ACTION")),

        About("accommodations", "acknowledge-request", "Acknowledge", PermissionCodes.AccommodationWork, "ACCOMMODATION_ACK", ReviewStatus.Done),
        About("accommodations", "ask-information", "Ask for information", PermissionCodes.AccommodationWork, "ACCOMMODATION_INFO", ReviewStatus.Open, Date("targetDate", "Answer by")),
        Move("accommodations", "close-ask", "Mark handled", PermissionCodes.AccommodationWork, "ACCOMMODATION_ASK", Open, ReviewStatus.Done, Text("note", "What was done")),
        Move("accommodations", "close-information", "Mark received", PermissionCodes.AccommodationWork, "ACCOMMODATION_INFO", Open, ReviewStatus.Done),
        About("accommodations", "record-decision", "Record a decision", PermissionCodes.AccommodationWork, "ACCOMMODATION_DECISION", ReviewStatus.Pending, Choice("choice", "Decision", "APPROVED", "ALTERNATIVE", "DECLINED")),
        .. Decision("accommodations", "accommodation", PermissionCodes.AccommodationDecide, "ACCOMMODATION_DECISION"),
        About("accommodations", "schedule-adjustment", "Schedule the adjustment", PermissionCodes.AccommodationWork, "ADJUSTMENT_DATE", ReviewStatus.Open, Date("targetDate", "Done by")),
        Move("accommodations", "close-adjustment", "Mark done", PermissionCodes.AccommodationWork, "ADJUSTMENT_DATE", Open, ReviewStatus.Done),

        About("network", "open-provider-ticket", "Open a provider ticket", PermissionCodes.ActionsWrite, "PROVIDER_TICKET", ReviewStatus.Open, Text("note", "What is wrong")),
        Move("network", "close-provider-ticket", "Mark resolved", PermissionCodes.ActionsWrite, "PROVIDER_TICKET", Open, ReviewStatus.Done),
        About("network", "claim-credit", "Claim the credit", PermissionCodes.SupplyWork, "SERVICE_CREDIT", ReviewStatus.Open),
        Move("network", "record-credit", "Record the answer", PermissionCodes.SupplyWork, "SERVICE_CREDIT", Open, ReviewStatus.Done, Choice("choice", "Answer", "CREDITED", "REFUSED")),
        About("network", "plan-upgrade", "Plan an upgrade", PermissionCodes.ActionsWrite, "NETWORK_UPGRADE", ReviewStatus.Open, Date("targetDate", "By")),
        Move("network", "close-upgrade", "Mark done", PermissionCodes.ActionsWrite, "NETWORK_UPGRADE", Open, ReviewStatus.Done),
        About("network", "send-network-notice", "Record a resident notice", PermissionCodes.ActionsWrite, "NETWORK_NOTICE", ReviewStatus.Done, Text("note", "What residents were told")) with { KeepSubject = false },

        About("access", "deactivate-fob", "Deactivate the fob record", PermissionCodes.ActionsWrite, "FOB_DEACTIVATE", ReviewStatus.Done),
        About("access", "charge-replacement", "Ask to charge a replacement", PermissionCodes.ActionsWrite, "KEY_CHARGE", ReviewStatus.Pending, Number("amount", "Charge", 0, 500)),
        .. Decision("access", "key-charge", PermissionCodes.CollectionsApprove, "KEY_CHARGE"),
        About("access", "raise-fault", "Raise the fault", PermissionCodes.ActionsWrite, "SITE_FAULT", ReviewStatus.Open, Date("targetDate", "Repair by")),
        Move("access", "close-lockout", "Mark let in", PermissionCodes.ActionsWrite, "LOCKOUT_REPORT", Open, ReviewStatus.Done),
        Move("access", "close-lost-fob", "Mark replaced", PermissionCodes.ActionsWrite, "LOST_FOB", Open, ReviewStatus.Done),
        Move("access", "close-door", "Mark checked", PermissionCodes.ActionsWrite, "DOOR_REPAIR", Open, ReviewStatus.Done),
        Move("access", "close-fault", "Mark repaired", PermissionCodes.ActionsWrite, "SITE_FAULT", Open, ReviewStatus.Done, Text("note", "What was done")),
        Create("access", "adjust-patrol", "Adjust patrol cover", PermissionCodes.ActionsWrite, "PATROL_CHANGE", ReviewStatus.Done, Number("amount", "Hours a week", 0, 168), Text("title", "Why")),

        About("sharedservices", "move-central", "Propose moving it central", PermissionCodes.ActionsWrite, "CENTRAL_MOVE", ReviewStatus.Pending, Text("note", "Which team and why")),
        .. Decision("sharedservices", "central-move", PermissionCodes.SupplyApprove, "CENTRAL_MOVE"),
        About("sharedservices", "set-service-target", "Set a service target", PermissionCodes.ActionsWrite, "SERVICE_TARGET", ReviewStatus.Done, Number("amount", "Hours", 1, 720)) with { KeepSubject = false },
        About("sharedservices", "rebalance-queue", "Rebalance the queue", PermissionCodes.ActionsWrite, "QUEUE_REBALANCE", ReviewStatus.Done, Text("note", "How")) with { KeepSubject = false },
        Create("sharedservices", "start-trial", "Trial a change here", PermissionCodes.ActionsWrite, "CHANGE_TRIAL", ReviewStatus.Open, Text("title", "What changes"), Date("targetDate", "Compare on")),
        Move("sharedservices", "close-trial", "Record the result", PermissionCodes.ActionsWrite, "CHANGE_TRIAL", Open, ReviewStatus.Done, Choice("choice", "Result", "KEEP", "DROP")),

        About("controls", "run-test", "Record a test", PermissionCodes.ControlsWork, "CONTROL_TEST", ReviewStatus.Done, Number("amount", "Sample size", 1, 500), Number("secondAmount", "Exceptions", 0, 500)) with { KeepSubject = false },
        About("controls", "raise-finding", "Raise a finding", PermissionCodes.ControlsWork, "CONTROL_RAISED", ReviewStatus.Done, Text("note", "What was found")) with { KeepSubject = false },
        About("controls", "agree-fix", "Agree a fix for sign-off", PermissionCodes.ControlsWork, "CONTROL_FIX", ReviewStatus.Pending, Text("note", "The fix"), Date("targetDate", "By")),
        .. Decision("controls", "control-fix", PermissionCodes.ControlsSign, "CONTROL_FIX"),
        About("controls", "retest", "Record a retest", PermissionCodes.ControlsWork, "CONTROL_RETEST", ReviewStatus.Done, Choice("choice", "Result", "PASSED", "STILL_FAILING")) with { KeepSubject = false },

        About("supplychain", "reorder", "Reorder", PermissionCodes.SupplyWork, "PART_ORDER", ReviewStatus.Open, Number("amount", "Quantity", 1, 10000)),
        Move("supplychain", "receive-order", "Mark received", PermissionCodes.SupplyWork, "PART_ORDER", Open, ReviewStatus.Done),
        About("supplychain", "issue-part", "Issue", PermissionCodes.SupplyWork, "PART_ISSUE", ReviewStatus.Done, Number("amount", "Quantity", 1, 10000), Text("note", "Work order code")) with { KeepSubject = false },
        About("supplychain", "transfer-part", "Transfer in", PermissionCodes.SupplyWork, "PART_TRANSFER", ReviewStatus.Open, Number("amount", "Quantity", 1, 10000), Text("note", "From which property")),
        Move("supplychain", "close-used-part", "Take off stock", PermissionCodes.SupplyWork, "PART_USED", Open, ReviewStatus.Done),
        Move("supplychain", "close-transfer", "Mark arrived", PermissionCodes.SupplyWork, "PART_TRANSFER", Open, ReviewStatus.Done),
        About("supplychain", "count-stock", "Record a count", PermissionCodes.SupplyWork, "COUNT_ADJUST", ReviewStatus.Pending, Number("amount", "Counted", 0, 10000)),
        About("supplychain", "adjust-count", "Ask to adjust the record", PermissionCodes.SupplyWork, "COUNT_ADJUST", ReviewStatus.Pending, Number("amount", "Counted", 0, 10000), Text("note", "Why it differs")),
        .. Decision("supplychain", "count", PermissionCodes.SupplyApprove, "COUNT_ADJUST"),
        About("supplychain", "propose-bulk-buy", "Propose a bulk buy", PermissionCodes.SupplyWork, "BULK_BUY", ReviewStatus.Pending, Number("amount", "Quantity", 1, 100000)),
        .. Decision("supplychain", "bulk-buy", PermissionCodes.SupplyApprove, "BULK_BUY"),
        About("supplychain", "use-substitute", "Switch to a substitute", PermissionCodes.SupplyWork, "SUBSTITUTE_PART", ReviewStatus.Done, Text("note", "Approved substitute")) with { KeepSubject = false },
        About("supplychain", "accept-short", "Record the delivery", PermissionCodes.SupplyWork, "SHORT_DELIVERY", ReviewStatus.Done, Choice("choice", "Outcome", "ACCEPTED", "SHORTED")),
        About("supplychain", "claim-warranty", "Claim the warranty", PermissionCodes.SupplyWork, "WARRANTY_CLAIM", ReviewStatus.Open, Text("note", "Claim reference")),
        Move("supplychain", "close-warranty", "Record the answer", PermissionCodes.SupplyWork, "WARRANTY_CLAIM", Open, ReviewStatus.Done, Choice("choice", "Answer", "PAID", "REFUSED")),
        About("supplychain", "act-on-recall", "Act on the recall", PermissionCodes.SupplyWork, "RECALL_ACTION", ReviewStatus.Open, Date("targetDate", "Done by")),
        Move("supplychain", "close-recall", "Mark done", PermissionCodes.SupplyWork, "RECALL_ACTION", Open, ReviewStatus.Done),
        About("supplychain", "book-tool", "Book it", PermissionCodes.SupplyWork, "TOOL_BOOKING", ReviewStatus.Open, Date("targetDate", "On")),
        Move("supplychain", "close-booking", "Mark returned", PermissionCodes.SupplyWork, "TOOL_BOOKING", Open, ReviewStatus.Done),
        Create("supplychain", "build-turn-order", "Ask for the turn order", PermissionCodes.SupplyWork, "TURN_ORDER", ReviewStatus.Pending, Text("title", "What it covers"), Number("amount", "Kits", 1, 100000), Date("targetDate", "Order by")),
        .. Decision("supplychain", "turn-order", PermissionCodes.SupplyApprove, "TURN_ORDER"),

        Create("campus", "add-event", "Add an event", PermissionCodes.ActionsWrite, "CAMPUS_EVENT_ADDED", ReviewStatus.Done, Text("title", "What the event is"), Date("targetDate", "On")),
        About("campus", "plan-event-cover", "Plan staffing and parking", PermissionCodes.ActionsWrite, "EVENT_COVER", ReviewStatus.Open, Text("note", "Staff, patrols and parking")),
        Move("campus", "close-event-cover", "Mark covered", PermissionCodes.ActionsWrite, "EVENT_COVER", Open, ReviewStatus.Done),
        About("campus", "hold-works", "Hold works and tours", PermissionCodes.ActionsWrite, "WORKS_HOLD", ReviewStatus.Done),
        About("campus", "brief-property", "Brief the property", PermissionCodes.ActionsWrite, "PROPERTY_BRIEF", ReviewStatus.Done, Text("note", "What to expect")),
        About("campus", "assess-change", "Assess the rule change", PermissionCodes.ActionsWrite, "RULE_CHANGE_ASSESSMENT", ReviewStatus.Done, Choice("choice", "Effect", "MORE_DEMAND", "LESS_DEMAND", "LITTLE_EFFECT"), Text("note", "Why")),
        About("campus", "feed-scenario", "Note it for a forecast scenario", PermissionCodes.ActionsWrite, "SCENARIO_FEED", ReviewStatus.Done, Number("amount", "Students", 0, 100000)),
        About("campus", "plan-marketing", "Plan admissions marketing", PermissionCodes.MarketWork, "CAMPUS_MARKETING", ReviewStatus.Open, Date("targetDate", "Start")),
        Move("campus", "close-marketing", "Mark started", PermissionCodes.MarketWork, "CAMPUS_MARKETING", Open, ReviewStatus.Done),
        About("campus", "log-visit", "Log a campus visit", PermissionCodes.ActionsWrite, "CAMPUS_VISIT", ReviewStatus.Done, Text("note", "Who was met, by role")) with { KeepSubject = false },
        About("campus", "raise-transport", "Raise with the university", PermissionCodes.ActionsWrite, "TRANSPORT_ISSUE", ReviewStatus.Open, Text("note", "The issue")),
        Move("campus", "close-transport", "Record the answer", PermissionCodes.ActionsWrite, "TRANSPORT_ISSUE", Open, ReviewStatus.Done, Text("note", "What was agreed")),
        About("campus", "change-timetable", "Ask for a timetable change", PermissionCodes.ActionsWrite, "TIMETABLE_CHANGE", ReviewStatus.Done, Text("note", "The change")),
    ];

    public static ReviewDefinition? Find(string? code) => All.FirstOrDefault(r => r.Code == code);

    public static ReviewActionRule? Rule(string review, string actionCode) => Actions.FirstOrDefault(a => a.Review == review && a.ActionCode == actionCode);

    /// <summary>
    /// Whether a waiting record is for this person to decide: someone else asked, and they may both read the review and take a step on it. Used by the approvals inbox.
    /// </summary>
    public static bool AwaitsDecision(string review, string kind, string status, bool mine, IReadOnlySet<string> permissions) =>
        !mine && Find(review) is { } definition && permissions.Contains(definition.ReadPermission)
        && Actions.Any(a => a.Review == review && a.Kind == kind && a.SecondPerson && a.To != ReviewStatus.Rejected && a.From.Contains(status) && permissions.Contains(a.Permission));

    /// <summary>
    /// Reads an action's inputs against its fields. Unknown keys are ignored; a missing required value, a number out of range, a choice not offered or a date in the past is an error.
    /// A page command also needs <c>propertyId</c>, which must be one of <paramref name="properties"/>.
    /// </summary>
    public static (ReviewValues Values, Dictionary<string, string[]> Errors) Read(ReviewActionRule rule, IReadOnlyDictionary<string, string?>? input, DateOnly today, IReadOnlyCollection<Guid> properties)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var values = new ReviewValues();
        string? Raw(string key) => input is not null && input.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;

        if (rule.Mode == ReviewMode.Create)
        {
            if (Guid.TryParse(Raw("propertyId"), out var id) && properties.Contains(id)) values = values with { PropertyId = id };
            else errors["propertyId"] = ["Choose a property."];
        }

        foreach (var f in rule.Fields)
        {
            var raw = Raw(f.Key);
            if (raw is null)
            {
                if (f.Required) errors[f.Key] = [$"{f.Label} is needed."];
                continue;
            }
            switch (f.Type)
            {
                case "NUMBER":
                    if (!decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) || n < f.Min || n > f.Max)
                    {
                        errors[f.Key] = [string.Create(CultureInfo.InvariantCulture, $"Enter a number from {f.Min} to {f.Max}.")];
                        break;
                    }
                    values = f.Key switch
                    {
                        "amount" => values with { Amount = n },
                        "secondAmount" => values with { SecondAmount = n },
                        "fourthAmount" => values with { FourthAmount = n },
                        "fifthAmount" => values with { FifthAmount = n },
                        _ => values with { ThirdAmount = n },
                    };
                    break;
                case "DATE":
                    if (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) || d < today || d > today.AddYears(MaxYearsAhead))
                        errors[f.Key] = ["Choose a date from today onwards."];
                    else values = values with { TargetDate = d };
                    break;
                case "CHOICE":
                    if (f.Options?.Any(o => o.Value == raw) != true) errors[f.Key] = ["Choose from the list."];
                    else values = values with { Choice = raw };
                    break;
                default:
                    var limit = f.Key == "note" ? NoteLength : TitleLength;
                    if (raw.Length > limit) errors[f.Key] = [$"Use {limit} characters or fewer."];
                    else values = f.Key == "note" ? values with { Note = raw } : values with { Title = raw };
                    break;
            }
        }
        return (values, errors);
    }
}
