using CampusInsights.Api.Auth;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>How a dimension's members are identified: a public id, a code, or a calendar period.</summary>
public enum DimensionKind { Id, Code, Time }

/// <summary>
/// One field a result can be broken down or filtered by. <see cref="KeySql"/> and <see cref="LabelSql"/> are hand-written fragments over the dataset's columns
/// (alias <c>v</c>; <c>{date}</c> is the chosen date column). They are the only SQL a request can select, and it selects them by <see cref="Code"/>.
/// </summary>
public sealed record DimensionDef(string Code, string Label, string Group, DimensionKind Kind, string KeySql, string LabelSql, string[] Synonyms, string? Parent = null, string? Column = null);

/// <summary>
/// One figure. A count or amount is the sum <see cref="Part"/>; a ratio is that sum over the sum <see cref="Over"/>, computed once in C# at every level.
/// <see cref="MetricCode"/> names the certified metric it agrees with on the same scope and dates, where there is one. <see cref="Permission"/> is a further
/// permission the figure needs beside its dataset's: money by vendor is a financial figure here as it is on the procurement pages.
/// <see cref="Gap"/> names a part that counts rows with nothing to sum: a group holding one has no value, so a partial sum is never shown.
/// </summary>
public sealed record MeasureDef(string Code, string Label, string Unit, string Better, string Part, string? Over, string? MetricCode, string Formula, string[] Synonyms, string? Permission = null,
    bool Comparable = true, string? Gap = null)
{
    public bool AddsUp => Over is null;
}

/// <summary>The value each row holds for a figure, so its spread can be read and not only its average: a whole-number column and the rows that have one.</summary>
public sealed record SpreadDef(string Value, string Where);

/// <summary>A dataset: one scoped SQL function, the permission it needs, its dimensions, its summed parts and its measures.</summary>
public sealed record DatasetDef(string Code, string Label, string Description, string Permission, string FromSql,
    IReadOnlyDictionary<string, string> DateColumns, string DefaultBasis,
    IReadOnlyList<DimensionDef> Dimensions, IReadOnlyDictionary<string, string> Parts, IReadOnlyList<MeasureDef> Measures, string? CurrencyColumn = null)
{
    /// <summary>Monthly positions, such as beds or balances: each figure is the position at the latest snapshot of each property in the group, never a sum over time.
    /// Its parts hold <see cref="QueryCompiler.Latest"/> where the compiler picks that snapshot.</summary>
    public bool Snapshot { get; init; }
    /// <summary>Whole complete months only, as the finance figures are.</summary>
    public bool MonthGrain { get; init; }
    public IReadOnlyList<string> Compares { get; init; } = [DataScopeLens.PriorYear, DataScopeLens.PriorPeriod];
    public IReadOnlyList<string> Lenses { get; init; } = [DataScopeLens.Share, DataScopeLens.Rank, DataScopeLens.Running, DataScopeLens.Index];
    /// <summary>For budget and forecast: the column of each basis that replaces <c>{amount}</c> in a part. The actual column is under <see cref="DataScopeLens.Actual"/>.</summary>
    public IReadOnlyDictionary<string, string> AmountColumns { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);
    /// <summary>A note that goes with a comparison, where the two periods are not quite like for like.</summary>
    public string? CompareNote { get; init; }

    /// <summary>By measure code: the figures that have a spread across rows.</summary>
    public IReadOnlyDictionary<string, SpreadDef> Spreads { get; init; } = new Dictionary<string, SpreadDef>(StringComparer.Ordinal);

    /// <summary>By measure code: the stages a cohort can be followed to. The value is the days from the start to the stage, -1 where it has not been reached.</summary>
    public IReadOnlyDictionary<string, SpreadDef> Cohorts { get; init; } = new Dictionary<string, SpreadDef>(StringComparer.Ordinal);
    /// <summary>The period when a request names none.</summary>
    public int DefaultMonths { get; init; } = DataScopeLimits.DefaultPeriodMonths;
    /// <summary>For a dataset about people: a group of fewer is hidden (see <see cref="Suppression"/>), and no record behind a figure is shown.</summary>
    public int? MinimumGroup { get; init; }
    /// <summary>The part that counts how many records a group holds, for <see cref="MinimumGroup"/>.</summary>
    public string? SizePart { get; init; }

    /// <summary>A second permission the whole dataset needs, where its own pages ask for two.</summary>
    public string? AlsoRequires { get; init; }

    public bool OpenTo(IReadOnlySet<string> permissions) => permissions.Contains(Permission) && (AlsoRequires is null || permissions.Contains(AlsoRequires));

    public DimensionDef? Dimension(string code) => Dimensions.FirstOrDefault(d => d.Code == code);
    public MeasureDef? Measure(string code) => Measures.FirstOrDefault(m => m.Code == code);
}

/// <summary>What a result is set against, or how it is re-expressed. One at a time.</summary>
public static class DataScopeLens
{
    public const string Actual = "ACTUAL";
    public const string Budget = "BUDGET";
    public const string Forecast = "FORECAST";
    public const string PriorYear = "PRIOR_YEAR";
    public const string PriorPeriod = "PRIOR_PERIOD";

    public const string Share = "SHARE";
    public const string Rank = "RANK";
    public const string Running = "RUNNING";
    public const string Index = "INDEX";
    public const string PerBed = "PER_BED";
    public const string PerOccupiedBed = "PER_OCCUPIED_BED";
}

/// <summary>The catalogue of what DataScope can explore. Change the registry version when a definition changes meaning.</summary>
public static class DataScopeRegistry
{
    public const string Version = "1.8";
    /// <summary>Matches the "Fewer than 5" wording used elsewhere. A starting value, untuned.</summary>
    public const int MinimumGroupSize = 5;
    public const string Unassigned = "none";
    public const string Count = "COUNT";
    public const string Currency = "CURRENCY";
    public const string Days = "DAYS";
    public const string Hours = "HOURS";
    public const string Score = "SCORE";
    public const string Percent = "PERCENT";
    /// <summary>The BEDS unit. Named apart from the <see cref="Beds"/> basis below.</summary>
    public const string BedsUnit = "BEDS";

    private const string Place = "WHERE";
    private const string When = "WHEN";
    private const string What = "WHAT";
    private const string Who = "WHO";

    private static DimensionDef Id(string code, string label, string group, string id, string name, string[] synonyms, string? parent = null) =>
        new(code, label, group, DimensionKind.Id, $"ISNULL(LOWER(CONVERT(NVARCHAR(36), v.{id})), N'{Unassigned}')", $"ISNULL(v.{name}, N'Unassigned')", synonyms, parent, id);

    private static DimensionDef Coded(string code, string label, string column, string[] synonyms) =>
        new(code, label, What, DimensionKind.Code, $"v.{column}", $"v.{column}", synonyms, null, column);

    private static DimensionDef Time(string code, string label, string sql, string[] synonyms, string? parent = null) =>
        new(code, label, When, DimensionKind.Time, sql, sql, synonyms, parent);

    public static readonly DatasetDef Work = new(
        "WORK", "Maintenance work", "Work orders: how many, what they cost and how long they took.", PermissionCodes.OperationsRead,
        "sem.fnDsWork(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["OPENED"] = "OpenedDate", ["COMPLETED"] = "CompletedDate" }, "OPENED",
        [
            Id("REGION", "Region", Place, "RegionId", "RegionName", ["regions"]),
            Id("MARKET", "Market", Place, "MarketId", "MarketName", ["markets", "city"], "REGION"),
            Id("CAMPUS", "Campus", Place, "CampusId", "CampusName", ["campuses", "university"], "MARKET"),
            Id("PROPERTY", "Property", Place, "PropertyId", "PropertyName", ["properties", "community"], "CAMPUS"),
            Coded("PROPERTY_TYPE", "Property type", "PropertyTypeCode", ["type of property"]),
            Time("YEAR", "Year", "CONVERT(CHAR(4), v.{date}, 126)", ["years", "annual"]),
            Time("QUARTER", "Quarter", "CONCAT(YEAR(v.{date}), N'-Q', DATEPART(QUARTER, v.{date}))", ["quarters", "quarterly"], "YEAR"),
            Time("MONTH", "Month", "CONVERT(CHAR(7), v.{date}, 126)", ["months", "monthly"], "QUARTER"),
            Coded("CATEGORY", "Category", "CategoryCode", ["trade", "type of work"]),
            Coded("PRIORITY", "Priority", "PriorityCode", ["urgency"]),
            Coded("STATUS", "Status", "StatusCode", ["state"]),
            Id("VENDOR", "Vendor", Who, "VendorId", "VendorName", ["vendors", "supplier", "contractor"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Orders"] = "COUNT_BIG(*)",
            ["Completed"] = "SUM(x.IsCompleted)",
            ["Open"] = "SUM(x.IsOpen)",
            ["OpenAgeDays"] = "SUM(CASE WHEN x.IsOpen = 1 THEN x.AgeDays ELSE 0 END)",
            ["Cost"] = "SUM(x.CompletedCost)",
            ["Repeats"] = "SUM(x.IsRepeat)",
            ["CompletionDays"] = "SUM(CASE WHEN x.IsCompleted = 1 THEN x.CompletionDays ELSE 0 END)",
            ["OnTime"] = "SUM(CASE WHEN x.IsCompleted = 1 AND x.CompletionDays <= CASE x.PriorityCode WHEN N'CRITICAL' THEN @slaCritical WHEN N'HIGH' THEN @slaHigh WHEN N'MEDIUM' THEN @slaMedium ELSE @slaLow END THEN 1 ELSE 0 END)",
        },
        [
            new("ORDERS", "Work orders", Count, "NONE", "Orders", null, null, "Work orders in the period", ["orders", "requests", "jobs"]),
            new("COMPLETED", "Completed", Count, "NONE", "Completed", null, null, "Work orders completed on or before the as-of date", ["finished", "closed"]),
            new("OPEN", "Still open", Count, "LOWER", "Open", null, MetricRegistry.OpenWorkOrders, "Not cancelled and not completed on the as-of date", ["open", "backlog"], Comparable: false),
            new("OPEN_AGE", "Age of open orders", Days, "LOWER", "OpenAgeDays", "Open", MetricRegistry.WorkOrderBacklogAge, "Days open in total / open work orders", ["backlog age"], Comparable: false),
            new("COST", "Completed cost", Currency, "LOWER", "Cost", null, null, "Actual cost of completed work orders", ["cost", "spend"], PermissionCodes.FinanceRead),
            new("COST_PER_ORDER", "Cost per completed order", Currency, "LOWER", "Cost", "Completed", null, "Completed cost / completed work orders", ["cost per order", "average cost"], PermissionCodes.FinanceRead),
            new("DAYS", "Days to complete", Days, "LOWER", "CompletionDays", "Completed", MetricRegistry.AverageResolutionTime, "Days from opened to completed / completed work orders", ["resolution time", "how long"]),
            new("ON_TARGET", "Completed on target", Percent, "HIGHER", "OnTime", "Completed", MetricRegistry.WorkOrderSlaCompliance, "Completed within the target days for their priority / completed work orders", ["sla", "on time"]),
            new("REPEATS", "Repeat visits", Count, "LOWER", "Repeats", null, null, "Work orders that return to an earlier one", ["callbacks", "repeat work"]),
            new("REPEAT_RATE", "Repeat visit rate", Percent, "LOWER", "Repeats", "Orders", null, "Repeat visits / work orders", ["callback rate"]),
        ],
        "CurrencyCode")
    {
        CompareNote = "Completion is as it stands today for both periods.",
        Spreads = new Dictionary<string, SpreadDef>(StringComparer.Ordinal) { ["DAYS"] = new("x.CompletionDays", "x.IsCompleted = 1") },
    };

    private static IEnumerable<DimensionDef> PlaceAndTime() =>
    [
        Id("REGION", "Region", Place, "RegionId", "RegionName", ["regions"]),
        Id("MARKET", "Market", Place, "MarketId", "MarketName", ["markets", "city"], "REGION"),
        Id("CAMPUS", "Campus", Place, "CampusId", "CampusName", ["campuses", "university"], "MARKET"),
        Id("PROPERTY", "Property", Place, "PropertyId", "PropertyName", ["properties", "community"], "CAMPUS"),
        Coded("PROPERTY_TYPE", "Property type", "PropertyTypeCode", ["type of property"]),
        Time("YEAR", "Year", "CONVERT(CHAR(4), v.{date}, 126)", ["years", "annual"]),
        Time("QUARTER", "Quarter", "CONCAT(YEAR(v.{date}), N'-Q', DATEPART(QUARTER, v.{date}))", ["quarters", "quarterly"], "YEAR"),
        Time("MONTH", "Month", "CONVERT(CHAR(7), v.{date}, 126)", ["months", "monthly"], "QUARTER"),
    ];

    private static DimensionDef Named(string code, string label, string key, string name, string[] synonyms, string? parent = null) =>
        new(code, label, What, DimensionKind.Code, key, name, synonyms, parent);

    /// <summary>A sum over one amount column of the accounts in a class. NULL (no line on that basis) stays NULL, so an absent budget is not read as 0.</summary>
    private static string Amounts(string cases) => $"SUM(CASE x.NoiClassCode {cases} ELSE CASE WHEN x.{{amount}} IS NOT NULL THEN 0 END END)";

    public static readonly DatasetDef Results = new(
        "RESULTS", "Operating results", "Revenue, operating expenses and NOI by month and account, against budget and forecast.", PermissionCodes.FinanceRead,
        "sem.fnDsResults(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["MONTH"] = "MonthDate" }, "MONTH",
        [
            .. PlaceAndTime(),
            Named("SECTION", "Section", "v.NoiClassCode", "CASE v.NoiClassCode WHEN N'REVENUE' THEN N'Revenue' WHEN N'CONTRA_REVENUE' THEN N'Concessions' ELSE N'Operating expense' END", ["revenue or expense"]),
            Named("CATEGORY", "Category", "v.CategoryCode", "v.CategoryCode", ["expense category", "line"], "SECTION"),
            Named("ACCOUNT", "Account", "v.AccountCode", "v.AccountName", ["accounts", "gl"], "CATEGORY"),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Revenue"] = Amounts("WHEN N'REVENUE' THEN x.{amount} WHEN N'CONTRA_REVENUE' THEN -x.{amount}"),
            ["Expense"] = Amounts("WHEN N'OPERATING_EXPENSE' THEN x.{amount}"),
            ["Noi"] = Amounts("WHEN N'REVENUE' THEN x.{amount} WHEN N'CONTRA_REVENUE' THEN -x.{amount} WHEN N'OPERATING_EXPENSE' THEN -x.{amount}"),
        },
        [
            new("EXPENSE", "Operating expense", Currency, "LOWER", "Expense", null, MetricRegistry.OperatingExpenses, "Amounts on operating expense accounts", ["expenses", "opex", "cost"]),
            new("REVENUE", "Operating revenue", Currency, "HIGHER", "Revenue", null, MetricRegistry.OperatingRevenue, "Operating revenue less concessions", ["revenue", "income"]),
            new("NOI", "NOI", Currency, "HIGHER", "Noi", null, MetricRegistry.Noi, "Operating revenue - operating expense", ["net operating income"]),
            new("MARGIN", "NOI margin", Percent, "HIGHER", "Noi", "Revenue", MetricRegistry.NoiMargin, "NOI / operating revenue", ["margin"]),
        ],
        "CurrencyCode")
    {
        MonthGrain = true,
        Compares = [DataScopeLens.Budget, DataScopeLens.Forecast, DataScopeLens.PriorYear, DataScopeLens.PriorPeriod],
        Lenses = [DataScopeLens.Share, DataScopeLens.Rank, DataScopeLens.Running, DataScopeLens.Index, DataScopeLens.PerBed, DataScopeLens.PerOccupiedBed],
        AmountColumns = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DataScopeLens.Actual] = "ActualAmount", [DataScopeLens.Budget] = "BudgetAmount", [DataScopeLens.Forecast] = "ForecastAmount",
        },
    };

    public static readonly DatasetDef Funnel = new(
        "FUNNEL", "Leasing funnel", "Prospects by where they came from, and how far they have got: toured, applied, leased.", PermissionCodes.LeasingRead,
        "sem.fnDsFunnel(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["INQUIRY"] = "InquiryDate" }, "INQUIRY",
        [
            .. PlaceAndTime(),
            Named("SOURCE", "Lead source", "v.LeadSourceCode", "v.LeadSourceName", ["source", "channel"], "CHANNEL"),
            Coded("CHANNEL", "Channel group", "ChannelGroupCode", ["channel groups"]),
            Coded("TOUR_FORMAT", "Tour format", "TourFormatCode", ["kind of tour"]),
            Coded("TOUR_OUTCOME", "Tour outcome", "TourOutcomeCode", ["how the tour went"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Prospects"] = "COUNT_BIG(*)", ["Toured"] = "SUM(x.IsToured)", ["Applied"] = "SUM(x.IsApplied)", ["Leased"] = "SUM(x.IsLeased)",
            // The furthest stage each prospect has reached, for the funnel method: the four add to the prospects.
            ["AtLease"] = "SUM(x.IsLeased)",
            ["AtApply"] = "SUM(CASE WHEN x.IsLeased = 0 AND x.IsApplied = 1 THEN 1 ELSE 0 END)",
            ["AtTour"] = "SUM(CASE WHEN x.IsLeased = 0 AND x.IsApplied = 0 AND x.IsToured = 1 THEN 1 ELSE 0 END)",
            ["AtInquiry"] = "SUM(CASE WHEN x.IsLeased = 0 AND x.IsApplied = 0 AND x.IsToured = 0 THEN 1 ELSE 0 END)",
        },
        [
            new("PROSPECTS", "Prospects", Count, "HIGHER", "Prospects", null, MetricRegistry.UniqueProspects, "Prospects whose first inquiry is in the period", ["leads", "inquiries"]),
            new("TOURED", "Toured", Count, "HIGHER", "Toured", null, null, "Of those, completed a tour by the as-of date", ["tours"]),
            new("APPLIED", "Applied", Count, "HIGHER", "Applied", null, null, "Of those, started an application by the as-of date", ["applications"]),
            new("LEASED", "Leased", Count, "HIGHER", "Leased", null, null, "Of those, signed a lease by the as-of date", ["leases", "signed"]),
            new("TOUR_RATE", "Toured so far", Percent, "HIGHER", "Toured", "Prospects", null, "Toured / prospects, with no time limit", ["tour rate"]),
            new("APPLY_RATE", "Applied so far", Percent, "HIGHER", "Applied", "Prospects", null, "Applied / prospects, with no time limit", ["application rate"]),
            new("LEASE_RATE", "Leased so far", Percent, "HIGHER", "Leased", "Prospects", null, "Leased / prospects, with no time limit", ["conversion"]),
        ])
    {
        CompareNote = "Earlier prospects have had longer to move on, so their rates tend to be higher.",
        Cohorts = new Dictionary<string, SpreadDef>(StringComparer.Ordinal)
        {
            ["TOURED"] = new("ISNULL(x.TourDays, -1)", "1 = 1"), ["APPLIED"] = new("ISNULL(x.ApplyDays, -1)", "1 = 1"), ["LEASED"] = new("ISNULL(x.LeaseDays, -1)", "1 = 1"),
        },
    };

    public static readonly DatasetDef Renewals = new(
        "RENEWALS", "Renewal cohorts", "Each year's renewal campaign: the beds that could renew, and how many were offered, accepted and signed.", PermissionCodes.LeasingRead,
        "sem.fnDsRenewals(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["CAMPAIGN"] = "EventDate" }, "CAMPAIGN",
        [
            .. PlaceAndTime(),
            Named("COHORT", "Renewal cohort", "v.CohortCode", "v.CohortName", ["cohort", "campaign"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Eligible"] = "SUM(x.EligibleBeds)", ["Offered"] = "SUM(x.OffersSentBeds)", ["Accepted"] = "SUM(x.AcceptedBeds)", ["Signed"] = "SUM(x.ExecutedRenewalBeds)",
            ["Declined"] = "SUM(x.DeclinedBeds)", ["Pending"] = "SUM(x.PendingBeds)",
        },
        [
            new("ELIGIBLE", "Beds that could renew", BedsUnit, "NONE", "Eligible", null, null, "Eligible beds of each campaign", ["eligible"]),
            new("OFFER_RATE", "Offered", Percent, "HIGHER", "Offered", "Eligible", null, "Beds offered a renewal / eligible beds", ["offers"]),
            new("ACCEPT_RATE", "Accepted", Percent, "HIGHER", "Accepted", "Eligible", null, "Beds accepted / eligible beds", ["acceptance", "renewal rate"]),
            new("SIGNED_RATE", "Signed", Percent, "HIGHER", "Signed", "Eligible", null, "Beds with a signed renewal / eligible beds", ["signed"]),
            new("DECLINED_RATE", "Declined", Percent, "LOWER", "Declined", "Eligible", null, "Beds declined / eligible beds", ["declined"]),
            new("PENDING_RATE", "Still pending", Percent, "LOWER", "Pending", "Eligible", null, "Beds awaiting an answer / eligible beds", ["pending"]),
        ])
    {
        DefaultMonths = 60,
        Compares = [DataScopeLens.PriorYear],
    };

    public static readonly DatasetDef Service = new(
        "SERVICE", "Resident service requests", "Requests from residents: how many, what about and how quickly they were answered.", PermissionCodes.OperationsRead,
        "sem.fnDsService(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["OPENED"] = "OpenedDate" }, "OPENED",
        [
            .. PlaceAndTime(),
            Coded("TOPIC", "Topic", "TopicCode", ["what about"]),
            Coded("CHANNEL", "Channel", "ChannelCode", ["how it arrived"]),
            Coded("OUTCOME", "Outcome", "OutcomeCode", ["result"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Requests"] = "COUNT_BIG(*)", ["Replied"] = "SUM(x.IsReplied)", ["ReplyHours"] = "SUM(x.ReplyMinutes) / 60.0", ["Escalated"] = "SUM(x.IsEscalated)",
        },
        [
            new("REQUESTS", "Requests", Count, "NONE", "Requests", null, null, "Requests opened in the period", ["requests"]),
            new("REPLY_HOURS", "Hours to first reply", Hours, "LOWER", "ReplyHours", "Replied", null, "Hours to the first reply / requests replied to", ["response time", "how fast"]),
            new("REPLIED_RATE", "Replied to", Percent, "HIGHER", "Replied", "Requests", null, "Requests replied to by the as-of date / requests", ["answered"]),
            new("ESCALATED_RATE", "Escalated", Percent, "LOWER", "Escalated", "Requests", null, "Requests closed as escalated / requests", ["escalations"]),
        ])
    {
        MinimumGroup = MinimumGroupSize,
        SizePart = "Requests",
        Compares = [],
        Lenses = [],
    };

    public static readonly DatasetDef Feedback = new(
        "FEEDBACK", "Resident feedback", "Monthly resident surveys: how many answered and what they scored.", PermissionCodes.LeasingRead,
        "sem.fnDsFeedback(@userKey, @utc, @asOf)", Dates(("MONTH", "MonthDate")), "MONTH",
        [.. PlaceAndTime()],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Responses"] = "SUM(x.ResponseCount)", ["Score"] = "SUM(x.ScoreSum)", ["Ratings"] = "SUM(x.ServiceRatingCount)", ["Rating"] = "SUM(x.ServiceRatingSum)",
        },
        [
            new("RESPONSES", "Survey responses", Count, "NONE", "Responses", null, null, "Survey responses in the months", ["responses"]),
            new("SCORE", "Average survey score", Score, "HIGHER", "Score", "Responses", null, "Total of the scores / responses", ["satisfaction"]),
            new("SERVICE_RATING", "Average service rating", Score, "HIGHER", "Rating", "Ratings", null, "Total of the service ratings / ratings", ["service"]),
        ])
    {
        MonthGrain = true,
        MinimumGroup = MinimumGroupSize,
        SizePart = "Responses",
        Compares = [],
        Lenses = [],
    };

    /// <summary>The bed basis behind the per-bed lenses, grouped by the same place and time fields. Never offered as a dataset.</summary>
    public static readonly DatasetDef Beds = new(
        "BEDS", "Beds", "Month-end beds.", PermissionCodes.FinanceRead, "sem.fnDsBeds(@userKey, @utc, @asOf)",
        new Dictionary<string, string>(StringComparer.Ordinal) { ["MONTH"] = "MonthDate" }, "MONTH",
        [.. PlaceAndTime()],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["RentableBeds"] = "SUM(x.RentableBeds)", ["OccupiedBeds"] = "SUM(x.OccupiedBeds)", ["Months"] = "COUNT(DISTINCT x.MonthDate)",
        },
        []) { MonthGrain = true };

    /// <summary>Team datasets (DS10, see <see cref="TeamDatasets"/>): activity counted by property, with no resident in a row. Not in <see cref="Datasets"/>.</summary>
    public static readonly DatasetDef Events = new(
        "EVENTS", "Community events", "Events at your properties: how many, how full they were and who turned up.", PermissionCodes.LivingManageUse,
        "sem.fnDsEvents(@userKey, @utc, @asOf)", Dates(("EVENT", "EventDate")), "EVENT",
        [.. PlaceAndTime(), Coded("KIND", "Kind of event", "KindCode", ["type of event"])],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Events"] = "COUNT_BIG(*)", ["Places"] = "SUM(x.Capacity)", ["Going"] = "SUM(x.Going)", ["Attended"] = "SUM(x.Attended)",
        },
        [
            new("EVENTS", "Events", Count, "NONE", "Events", null, null, "Events held in the period", ["events"]),
            new("ATTENDED", "People attending", Count, "HIGHER", "Attended", null, null, "Attendances across the events", ["attendance", "turnout"]),
            new("PER_EVENT", "Attendance per event", Count, "HIGHER", "Attended", "Events", null, "Attendances / events", ["average attendance"]),
            new("FILL_RATE", "Places taken", Percent, "HIGHER", "Going", "Places", null, "Sign-ups / places offered", ["how full"]),
            new("TURNOUT", "Sign-ups who came", Percent, "HIGHER", "Attended", "Going", null, "Attendances / sign-ups", ["show rate"]),
        ]);

    public static readonly DatasetDef AmenityUse = new(
        "AMENITY", "Amenity use", "Bookable rooms by month and time of day: slots open, booked and used.", PermissionCodes.LivingManageUse,
        "sem.fnDsAmenityUse(@userKey, @utc, @asOf)", Dates(("MONTH", "MonthDate")), "MONTH",
        [
            .. PlaceAndTime(),
            Named("AMENITY", "Amenity", "v.AmenityCode", "v.AmenityName", ["amenities", "room"]),
            Coded("TIME_BAND", "Time of day", "TimeBandCode", ["morning or evening"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Open"] = "SUM(x.SlotsOpen)", ["Booked"] = "SUM(x.SlotsBooked)", ["Unused"] = "SUM(x.SlotsBooked - x.SlotsUsed)",
        },
        [
            new("BOOKED", "Slots booked", Count, "HIGHER", "Booked", null, null, "Booked slots in the months", ["bookings"]),
            new("BOOKED_RATE", "Open slots booked", Percent, "HIGHER", "Booked", "Open", null, "Booked slots / open slots", ["use", "how busy"]),
            new("UNUSED_RATE", "Booked and not used", Percent, "LOWER", "Unused", "Booked", null, "Booked slots nobody checked in to / booked slots", ["no show"]),
        ])
    {
        MonthGrain = true,
    };

    /// <summary>DS11: what an outside company or partner may explore. Also team datasets, so never in <see cref="Datasets"/>. No person, amount or resident is in a row.</summary>
    public static readonly DatasetDef CrewJobs = new(
        "CREW_JOBS", "Your company's jobs", "Jobs offered to your company: how many, how they were answered and how reviews went.", PermissionCodes.CrewUse,
        "sem.fnDsCrewJobs(@userKey, @utc, @asOf)", Dates(("OFFERED", "OfferedDate")), "OFFERED",
        [
            .. PropertyAndTime(),
            Coded("CATEGORY", "Trade", "CategoryCode", ["category", "kind of work"]),
            Coded("JOB_STATE", "Job state", "JobStateCode", ["status"]),
            Coded("DECLINE_REASON", "Decline reason", "DeclineReasonCode", ["why declined"]),
            Coded("REVIEW", "Latest review", "ReviewCode", ["review decision"]),
            Coded("WINDOW", "Time window", "WindowCode", ["morning or afternoon"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Jobs"] = "COUNT_BIG(*)", ["Answered"] = "SUM(x.IsAnswered)", ["Accepted"] = "SUM(x.IsAccepted)", ["Declined"] = "SUM(x.IsDeclined)",
            ["Completed"] = "SUM(x.IsCompleted)", ["Reviewed"] = "SUM(x.IsReviewed)", ["Reworked"] = "SUM(x.IsReworked)",
        },
        [
            new("JOBS", "Jobs offered", Count, "NONE", "Jobs", null, null, "Jobs offered in the period", ["jobs"]),
            new("ACCEPTED", "Jobs accepted", Count, "HIGHER", "Accepted", null, null, "Offers accepted", ["accepted"]),
            new("COMPLETED", "Jobs completed", Count, "HIGHER", "Completed", null, null, "Jobs completed on site by the as-of date", ["completed"]),
            new("DECLINE_RATE", "Decline rate", Percent, "LOWER", "Declined", "Answered", null, "Declined offers / offers the company answered", ["declines"]),
            new("REWORK_RATE", "Rework rate", Percent, "LOWER", "Reworked", "Reviewed", null, "Jobs sent back at least once / jobs the property has reviewed", ["sent back"]),
        ]);

    public static readonly DatasetDef ConnectPackages = new(
        "CONNECT_PACKAGES", "Approved reporting packages", "Bed figures from the packages approved and shared with you. A package with a figure not shown is left out.",
        PermissionCodes.ConnectUse, "sem.fnDsConnectPackages(@userKey, @utc, @asOf)", Dates(("PACKAGE", "PackageDate")), "PACKAGE",
        [.. PropertyAndTime(), Id("AGREEMENT", "Agreement", What, "AgreementId", "AgreementCode", ["agreements"])],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Rentable"] = At("RentableBeds"), ["Leased"] = At("LeasedBeds"), ["Vacant"] = At("VacantBeds"),
        },
        [
            new("RENTABLE_BEDS", "Rentable beds", BedsUnit, "NONE", "Rentable", null, null, "Rentable beds in the latest approved package of each property", ["beds"]),
            new("LEASED_BEDS", "Leased beds", BedsUnit, "HIGHER", "Leased", null, null, "Leased beds in the latest approved package of each property", ["leased"]),
            new("VACANT_BEDS", "Vacant beds", BedsUnit, "LOWER", "Vacant", null, null, "Vacant beds in the latest approved package of each property", ["vacant"]),
            new("LEASED_OCCUPANCY", "Leased occupancy", Percent, "HIGHER", "Leased", "Rentable", null, "Leased beds / rentable beds", ["occupancy"]),
        ])
    {
        Snapshot = true,
        Compares = [],
        Lenses = [],
    };

    public static readonly DatasetDef ConnectObligations = new(
        "CONNECT_OBLIGATIONS", "Agreement obligations", "Obligations of your agreements that have fallen due: how many are complete and how many are overdue.",
        PermissionCodes.ConnectUse, "sem.fnDsConnectObligations(@userKey, @utc, @asOf)", Dates(("DUE", "DueDate")), "DUE",
        [
            .. PropertyAndTime(),
            Id("AGREEMENT", "Agreement", What, "AgreementId", "AgreementCode", ["agreements"]),
            Coded("STATUS", "Status", "ObligationStatusCode", ["state"]),
            Coded("EVIDENCE", "Evidence", "EvidenceStatusCode", ["evidence status"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Obligations"] = "COUNT_BIG(*)", ["Complete"] = "SUM(x.IsComplete)", ["Overdue"] = "SUM(x.IsOverdue)",
        },
        [
            new("OBLIGATIONS", "Obligations due", Count, "NONE", "Obligations", null, null, "Obligations due in the period", ["obligations"]),
            new("COMPLETE_RATE", "Complete", Percent, "HIGHER", "Complete", "Obligations", null, "Obligations with work and evidence complete / obligations due", ["completed"]),
            new("OVERDUE", "Overdue", Count, "LOWER", "Overdue", null, null, "Obligations due before the as-of date and not complete", ["late"]),
        ]);

    /// <summary>Property and time only: an outside account has no use for the region, market or campus of Campus's portfolio.</summary>
    private static IEnumerable<DimensionDef> PropertyAndTime() =>
        PlaceAndTime().Where(d => d.Code is not ("REGION" or "MARKET" or "CAMPUS")).Select(d => d.Code == "PROPERTY" ? d with { Parent = null } : d);

    private static Dictionary<string, string> Dates(params (string Basis, string Column)[] dates) =>
        dates.ToDictionary(d => d.Basis, d => d.Column, StringComparer.Ordinal);

    private static string At(string column) => $"SUM(CASE WHEN {QueryCompiler.Latest} THEN x.{column} END)";

    /// <summary>A position is compared with an earlier one, ranked or indexed; a share of time or a running total of positions would mean nothing.</summary>
    private static readonly IReadOnlyList<string> SnapshotLenses = [DataScopeLens.Rank, DataScopeLens.Index];

    public static readonly DatasetDef Turns = new(
        "TURNS", "Unit turns", "Turns between residents: how many are ready, how long they took and what they cost.", PermissionCodes.OperationsRead,
        "sem.fnDsTurns(@userKey, @utc, @asOf)", Dates(("STARTED", "StartedDate"), ("READY", "ReadyDate"), ("MOVE_OUT", "MoveOutDate")), "STARTED",
        [
            .. PlaceAndTime(),
            Coded("FLOOR_PLAN", "Floor plan", "FloorPlanName", ["unit type"]),
            Coded("STATUS", "Status", "StatusCode", ["state"]),
            Coded("DELAY_REASON", "Delay reason", "DelayReasonCode", ["why late"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Turns"] = "COUNT_BIG(*)",
            ["Staged"] = "SUM(x.IsStaged)", ["InspectDays"] = "SUM(x.InspectDays)", ["RepairDays"] = "SUM(x.RepairDays)", ["CleanDays"] = "SUM(x.CleanDays)", ["Ready"] = "SUM(x.IsReady)", ["Open"] = "SUM(x.IsOpen)", ["CycleDays"] = "SUM(x.CycleDays)",
            ["OnTime"] = "SUM(x.IsOnTime)", ["Cost"] = "SUM(x.ReadyCost)",
        },
        [
            new("TURNS", "Turns", Count, "NONE", "Turns", null, null, "Unit turns started in the period", ["turns"]),
            new("READY", "Ready", Count, "NONE", "Ready", null, null, "Turns ready on or before the as-of date", ["finished"]),
            new("OPEN", "Not ready yet", Count, "LOWER", "Open", null, null, "Turns not ready on the as-of date", ["open"], Comparable: false),
            new("DAYS", "Days to turn", Days, "LOWER", "CycleDays", "Ready", MetricRegistry.TurnCycleTime, "Days from start to ready / ready turns", ["turn time", "how long"]),
            new("ON_TIME", "Ready by the required date", Percent, "HIGHER", "OnTime", "Ready", MetricRegistry.ReadyByDateRate, "Ready on or before the required date / ready turns", ["on time", "late"]),
            new("COST", "Turn cost", Currency, "LOWER", "Cost", null, null, "Cost of the ready turns", ["cost", "spend"]),
            new("COST_PER_TURN", "Cost per ready turn", Currency, "LOWER", "Cost", "Ready", MetricRegistry.TurnCostPerUnit, "Cost of the ready turns / ready turns", ["cost per turn"]),
            new("INSPECT_DAYS", "Days to inspection", Days, "LOWER", "InspectDays", "Staged", null, "Days from start to inspection / ready turns with stage dates", ["inspection stage"]),
            new("REPAIR_DAYS", "Days in repairs", Days, "LOWER", "RepairDays", "Staged", null, "Days from inspection to repairs done / ready turns with stage dates", ["repair stage"]),
            new("CLEAN_DAYS", "Days to finish cleaning", Days, "LOWER", "CleanDays", "Staged", null, "Days from repairs done to ready / ready turns with stage dates", ["cleaning stage"]),
        ],
        "CurrencyCode")
    {
        CompareNote = "A turn's readiness is as it stands today for both periods.",
        Spreads = new Dictionary<string, SpreadDef>(StringComparer.Ordinal)
        {
            ["DAYS"] = new("x.CycleDays", "x.IsReady = 1"), ["INSPECT_DAYS"] = new("x.InspectDays", "x.IsStaged = 1"),
            ["REPAIR_DAYS"] = new("x.RepairDays", "x.IsStaged = 1"), ["CLEAN_DAYS"] = new("x.CleanDays", "x.IsStaged = 1"),
        },
    };

    public static readonly DatasetDef Occupancy = new(
        "OCCUPANCY", "Occupancy", "Beds rentable, occupied and leased, at the latest month end of each group.", PermissionCodes.PortfolioRead,
        "sem.fnDsOccupancy(@userKey, @utc, @asOf)", Dates(("SNAPSHOT", "SnapshotDate")), "SNAPSHOT",
        [.. PlaceAndTime()],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Rentable"] = At("RentableBeds"), ["Offline"] = At("OfflineBeds"), ["Occupied"] = At("OccupiedBeds"), ["Leased"] = At("LeasedBeds"), ["Available"] = At("AvailableBeds"),
            ["Potential"] = At("GrossPotentialRent"), ["PotentialGap"] = $"SUM(CASE WHEN {QueryCompiler.Latest} AND x.GrossPotentialRent IS NULL THEN 1 ELSE 0 END)",
        },
        [
            new("PHYSICAL", "Physical occupancy", Percent, "HIGHER", "Occupied", "Rentable", MetricRegistry.PhysicalOccupancy, "Occupied beds / rentable beds at the latest month end", ["occupancy"]),
            new("LEASED_RATE", "Leased occupancy", Percent, "HIGHER", "Leased", "Rentable", MetricRegistry.LeasedOccupancy, "Leased beds / rentable beds at the latest month end", ["leased"]),
            new("RENTABLE", "Rentable beds", BedsUnit, "NONE", "Rentable", null, MetricRegistry.RentableBeds, "Rentable beds at the latest month end", ["beds"]),
            new("OCCUPIED", "Occupied beds", BedsUnit, "HIGHER", "Occupied", null, null, "Physically occupied beds at the latest month end", ["occupied"]),
            new("AVAILABLE", "Available beds", BedsUnit, "LOWER", "Available", null, MetricRegistry.AvailableBeds, "Rentable beds - leased beds at the latest month end", ["vacant"]),
            new("OFFLINE", "Offline beds", BedsUnit, "LOWER", "Offline", null, MetricRegistry.OfflineBeds, "Offline beds at the latest month end", ["offline"]),
            new("POTENTIAL_RENT", "Gross potential rent", Currency, "NONE", "Potential", null, null,
                "Rentable beds x rate-card monthly rate per bed, at the latest month end", ["potential rent", "gpr"], PermissionCodes.FinanceRead, Gap: "PotentialGap"),
        ],
        "CurrencyCode")
    {
        Snapshot = true,
        Lenses = SnapshotLenses,
    };

    public static readonly DatasetDef Leases = new(
        "LEASES", "Leases and renewals", "Signed leases that have not been cancelled: how many, for how many beds and at what rent.", PermissionCodes.LeasingRead,
        "sem.fnDsLeases(@userKey, @utc, @asOf)", Dates(("SIGNED", "ExecutedDate"), ("START", "StartDate")), "SIGNED",
        [
            .. PlaceAndTime(),
            Named("LEASE_TYPE", "Lease type", "v.LeaseTypeCode", "v.LeaseTypeName", ["type of lease"]),
            Coded("TERM", "Term", "TermTypeCode", ["term type"]),
            Coded("RENEWAL", "New or renewal", "RenewalCode", ["renewals"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Leases"] = "COUNT_BIG(*)", ["Beds"] = "SUM(x.Beds)", ["Renewals"] = "SUM(x.IsRenewal)", ["Rent"] = "SUM(x.MonthlyRent)", ["Concessions"] = "SUM(x.ConcessionAmount)",
        },
        [
            new("LEASES", "Leases signed", Count, "HIGHER", "Leases", null, null, "Leases signed in the period and not cancelled", ["leases"]),
            new("BEDS", "Beds", BedsUnit, "HIGHER", "Beds", null, null, "Beds on those leases", ["beds"]),
            new("RENEWAL_SHARE", "Renewal share", Percent, "HIGHER", "Renewals", "Leases", null, "Renewal leases / leases", ["renewal rate"]),
            new("RENT_PER_BED", "Monthly rent per bed", Currency, "HIGHER", "Rent", "Beds", null, "Contract monthly rent / beds", ["rent"], PermissionCodes.FinanceRead),
            new("CONCESSIONS", "Concessions given", Currency, "LOWER", "Concessions", null, null, "Total concessions on those leases", ["discounts"], PermissionCodes.FinanceRead),
        ],
        "CurrencyCode");

    /// <summary>A lease counts as cancelled when that happens this soon after signing, and is judged only once that long has passed (LEA-015).</summary>
    private const int Window = LeasingParameters.CancellationWindowDays;
    private static readonly string Mature = $"x.DaysSinceExecution >= {Window}";
    private static readonly string Gone = $"x.DaysSinceExecution >= {Window} AND x.CancelledAfterDays <= {Window}";

    public static readonly DatasetDef Cancellations = new(
        "CANCELLATIONS", "Lease cancellations", "Executed leases by the date signed: how many were cancelled soon after, and how many beds went with them.", PermissionCodes.LeasingRead,
        "sem.fnDsCancellations(@userKey, @utc, @asOf)", Dates(("SIGNED", "ExecutedDate")), "SIGNED",
        [
            .. PlaceAndTime(),
            Named("LEASE_TYPE", "Lease type", "v.LeaseTypeCode", "v.LeaseTypeName", ["type of lease"]),
            Coded("TERM", "Term", "TermTypeCode", ["term type"]),
            Coded("RENEWAL", "New or renewal", "RenewalCode", ["renewals"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Mature"] = $"SUM(CASE WHEN {Mature} THEN 1 ELSE 0 END)",
            ["Cancelled"] = $"SUM(CASE WHEN {Gone} THEN 1 ELSE 0 END)",
            ["CancelledBeds"] = $"SUM(CASE WHEN {Gone} THEN x.Beds ELSE 0 END)",
            ["Pending"] = $"SUM(CASE WHEN x.DaysSinceExecution < {Window} THEN 1 ELSE 0 END)",
        },
        [
            new("CANCEL_RATE", "Cancellation rate", Percent, "LOWER", "Cancelled", "Mature", null,
                $"Leases cancelled within {Window} days of signing / leases signed at least {Window} days ago", ["cancellations", "cancel rate"]),
            new("CANCELLED", "Leases cancelled", Count, "LOWER", "Cancelled", null, null, $"Leases cancelled within {Window} days of signing, of those signed at least {Window} days ago", ["cancelled leases"]),
            new("CANCELLED_BEDS", "Beds cancelled", BedsUnit, "LOWER", "CancelledBeds", null, null, "Beds on those cancelled leases", ["cancelled beds"]),
            new("PAST_WINDOW", "Leases past the window", Count, "NONE", "Mature", null, null, $"Leases signed at least {Window} days ago", ["mature leases"]),
            new("IN_WINDOW", "Still inside the window", Count, "NONE", "Pending", null, null, $"Leases signed less than {Window} days ago, left out of the rate", ["pending leases"]),
        ])
    {
        CompareNote = $"Leases signed less than {Window} days before the as-of date are left out of the rate.",
    };

    public static readonly DatasetDef Receivables = new(
        "RECEIVABLES", "Receivables", "What is owed, by age, at the latest monthly position of each property.", PermissionCodes.FinanceRead,
        "sem.fnDsReceivables(@userKey, @utc, @asOf)", Dates(("SNAPSHOT", "SnapshotDate")), "SNAPSHOT",
        [.. PlaceAndTime(), Coded("AGING", "Age of balance", "AgingBucketCode", ["aging", "overdue by"])],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Open"] = At("OpenBalance"), ["PastDue"] = At("PastDueBalance"), ["Delinquent"] = At("DelinquentBalance"),
        },
        [
            new("BALANCE", "Open balance", Currency, "LOWER", "Open", null, MetricRegistry.ReceivablesBalance, "Open balance at the latest position", ["receivables", "owed"]),
            new("PAST_DUE", "Past due", Currency, "LOWER", "PastDue", null, null, "Past-due balance at the latest position", ["overdue"]),
            new("DELINQUENT_RATE", "31 or more days past due", Percent, "LOWER", "Delinquent", "Open", MetricRegistry.DelinquentRate, "Balance 31+ days past due / open balance", ["delinquency"]),
        ],
        "CurrencyCode")
    {
        Snapshot = true,
        Lenses = SnapshotLenses,
    };

    public static readonly DatasetDef Marketing = new(
        "MARKETING", "Marketing spend", "Spend and what came of it, by lead source.", PermissionCodes.LeasingRead,
        "sem.fnDsMarketing(@userKey, @utc, @asOf)", Dates(("ACTIVITY", "ActivityDate")), "ACTIVITY",
        [
            .. PlaceAndTime(),
            Named("SOURCE", "Lead source", "v.LeadSourceCode", "v.LeadSourceName", ["source", "channel"], "CHANNEL"),
            Coded("CHANNEL", "Channel group", "ChannelGroupCode", ["channel groups"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Spend"] = "SUM(x.Spend)", ["Prospects"] = "SUM(x.Prospects)", ["Applications"] = "SUM(x.Applications)", ["Leases"] = "SUM(x.Leases)",
        },
        [
            new("SPEND", "Spend", Currency, "NONE", "Spend", null, MetricRegistry.MarketingSpend, "Marketing spend dated in the period", ["cost", "spend"]),
            new("COST_PER_LEAD", "Cost per prospect", Currency, "LOWER", "Spend", "Prospects", MetricRegistry.CostPerLead, "Spend / unique prospects", ["cost per lead"]),
            new("COST_PER_APPLICATION", "Cost per application", Currency, "LOWER", "Spend", "Applications", MetricRegistry.CostPerApplication, "Spend / applications created", []),
            new("COST_PER_LEASE", "Cost per lease", Currency, "LOWER", "Spend", "Leases", MetricRegistry.CostPerExecutedLease, "Spend / executed leases from those applications", ["cost to win"]),
            new("CONVERSION", "Lead to lease", Percent, "HIGHER", "Leases", "Prospects", MetricRegistry.ChannelLeadToLease, "Executed leases / unique prospects, with no time limit", ["conversion"]),
        ],
        "CurrencyCode")
    {
        CompareNote = "Earlier prospects have had longer to move on, so their rates tend to be higher.",
    };

    public static readonly DatasetDef Projects = new(
        "PROJECTS", "Capital projects", "Capital projects in your project access: approved budget, what is spent and what is committed.", PermissionCodes.FinanceRead,
        "sem.fnDsProjects(@userKey, @utc, @asOf)", Dates(("STARTED", "StartedDate")), "STARTED",
        [
            .. PlaceAndTime(),
            Id("PROJECT", "Project", What, "ProjectId", "ProjectName", ["capital project"]),
            Coded("PROJECT_TYPE", "Project type", "ProjectTypeCode", ["kind of project"]),
            Coded("PROJECT_STATUS", "Project status", "ProjectStatusCode", ["project stage"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Projects"] = "COUNT_BIG(*)", ["Budget"] = "SUM(x.ApprovedBudget)", ["Spent"] = "SUM(x.SpentCost)", ["Committed"] = "SUM(x.CommittedCost)", ["Pending"] = "SUM(x.PendingChange)",
        },
        [
            new("PROJECTS", "Capital projects", Count, "NONE", "Projects", null, null, "Projects whose baseline start is in the period", ["projects"]),
            new("BUDGET", "Approved budget", Currency, "NONE", "Budget", null, null, "Approved budget of those projects", ["approved budget"]),
            new("SPENT", "Spent to date", Currency, "NONE", "Spent", null, null, "Approved actual cost up to the as-of date", ["spent"]),
            new("COMMITTED", "Committed cost", Currency, "NONE", "Committed", null, null, "Approved commitments up to the as-of date", ["commitments made"]),
            new("PENDING_CHANGE", "Changes awaiting approval", Currency, "LOWER", "Pending", null, null, "Pending changes up to the as-of date", ["pending changes"]),
            new("SPENT_SHARE", "Share of budget spent", Percent, "NONE", "Spent", "Budget", null, "Spent to date / approved budget", ["budget used"]),
        ],
        "CurrencyCode")
    {
        AlsoRequires = PermissionCodes.OperationsRead,
        DefaultMonths = 48,
        Compares = [],
    };

    public static readonly DatasetDef Milestones = new(
        "MILESTONES", "Project milestones", "Milestones that have fallen due: how many are done, done on time, and by how many days they moved.", PermissionCodes.FinanceRead,
        "sem.fnDsMilestones(@userKey, @utc, @asOf)", Dates(("BASELINE", "BaselineDate")), "BASELINE",
        [
            .. PlaceAndTime(),
            Id("PROJECT", "Project", What, "ProjectId", "ProjectName", ["capital project"]),
            Coded("PROJECT_TYPE", "Project type", "ProjectTypeCode", ["kind of project"]),
            Coded("MILESTONE", "Milestone", "MilestoneName", ["gate"]),
            Coded("CRITICAL", "Critical", "CriticalCode", ["critical path"]),
            Coded("STATE", "Outcome", "StateCode", ["milestone outcome"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Milestones"] = "COUNT_BIG(*)", ["Complete"] = "SUM(x.IsComplete)", ["OnTime"] = "SUM(x.IsOnTime)", ["SlipDays"] = "SUM(x.SlipDays)",
        },
        [
            new("MILESTONES", "Milestones due", Count, "NONE", "Milestones", null, null, "Milestones with a baseline date in the period", ["milestones"]),
            new("DONE_RATE", "Milestones done", Percent, "HIGHER", "Complete", "Milestones", null, "Done by the as-of date / milestones due", []),
            new("ON_TIME_RATE", "Done by the baseline date", Percent, "HIGHER", "OnTime", "Complete", null, "Done on or before the baseline date / milestones done", ["milestones on time"]),
            new("SLIP_DAYS", "Days past baseline", Days, "LOWER", "SlipDays", "Complete", null, "Days from the baseline date to the actual date / milestones done", ["slip"]),
        ])
    {
        AlsoRequires = PermissionCodes.OperationsRead,
        DefaultMonths = 48,
        Compares = [],
    };

    public static readonly DatasetDef Staffing = new(
        "STAFFING", "Staffing workload", "Hours scheduled, overtime and work items by property and role. Weekly totals, with no individual.", PermissionCodes.OperationsRead,
        "sem.fnDsStaffing(@userKey, @utc, @asOf)", Dates(("WEEK", "WeekDate")), "WEEK",
        [.. PlaceAndTime(), Coded("ROLE", "Role", "RoleCode", ["job role"])],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Scheduled"] = "SUM(x.ScheduledHours)", ["Overtime"] = "SUM(x.OvertimeHours)", ["Items"] = "SUM(x.WorkItems)",
        },
        [
            new("SCHEDULED_HOURS", "Scheduled hours", Hours, "NONE", "Scheduled", null, null, "Hours scheduled in the weeks", ["staffing", "capacity"]),
            new("OVERTIME_HOURS", "Overtime hours", Hours, "LOWER", "Overtime", null, null, "Overtime hours in the weeks", ["overtime"]),
            new("OVERTIME_RATE", "Overtime share", Percent, "LOWER", "Overtime", "Scheduled", null, "Overtime hours / scheduled hours", ["overtime rate"]),
            new("WORK_ITEMS", "Work items", Count, "NONE", "Items", null, null, "Work items recorded in the weeks", ["workload"]),
            new("ITEMS_PER_HOUR", "Work items per scheduled hour", Score, "NONE", "Items", "Scheduled", null, "Work items / scheduled hours", ["workload per hour"]),
        ]);

    public static readonly DatasetDef Incidents = new(
        "INCIDENTS", "Safety incidents", "Coded safety incidents by category and severity. Small groups are hidden.", PermissionCodes.RiskRead,
        "sem.fnDsIncidents(@userKey, @utc, @asOf)", Dates(("INCIDENT", "IncidentDate")), "INCIDENT",
        [
            .. PlaceAndTime(),
            Coded("INCIDENT_CATEGORY", "Incident category", "CategoryCode", ["kind of incident"]),
            Coded("SEVERITY", "Severity", "SeverityCode", ["how serious"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal) { ["Incidents"] = "COUNT_BIG(*)" },
        [new("INCIDENTS", "Safety incidents", Count, "LOWER", "Incidents", null, null, "Coded incidents dated in the period", ["incidents"])])
    {
        MinimumGroup = MinimumGroupSize,
        SizePart = "Incidents",
        Compares = [],
        Lenses = [],
    };

    public static readonly DatasetDef Inspections = new(
        "INSPECTIONS", "Safety inspections", "Inspections that have fallen due: completed, passed and overdue.", PermissionCodes.RiskRead,
        "sem.fnDsInspections(@userKey, @utc, @asOf)", Dates(("DUE", "DueDate")), "DUE",
        [
            .. PlaceAndTime(),
            Coded("INSPECTION_TYPE", "Inspection type", "InspectionTypeCode", ["kind of inspection"]),
            Coded("RESULT", "Inspection result", "ResultCode", ["pass or fail"]),
        ],
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Due"] = "COUNT_BIG(*)", ["Completed"] = "SUM(x.IsCompleted)", ["Passed"] = "SUM(x.IsPassed)", ["Overdue"] = "SUM(x.IsOverdue)",
        },
        [
            new("DUE", "Inspections due", Count, "NONE", "Due", null, null, "Inspections due in the period", ["inspections"]),
            new("COMPLETED_RATE", "Inspections completed", Percent, "HIGHER", "Completed", "Due", null, "Completed by the as-of date / inspections due", []),
            new("PASS_RATE", "Inspection pass rate", Percent, "HIGHER", "Passed", "Completed", null, "Passed / inspections completed", ["pass rate"]),
            new("OVERDUE_INSPECTIONS", "Overdue inspections", Count, "LOWER", "Overdue", null, null, "Due before the as-of date and not completed", ["missed inspections"]),
        ]);

    public static readonly IReadOnlyList<DatasetDef> Datasets =
        [Work, Results, Funnel, Turns, Occupancy, Leases, Cancellations, Receivables, Marketing, Renewals, Service, Feedback, Projects, Milestones, Staffing, Incidents, Inspections];

    public static DatasetDef? Dataset(string? code) => Datasets.FirstOrDefault(d => d.Code == code);
}
