namespace CampusInsights.Api.Domain;

/// <summary>One step of a cycle template. Either a duty or a role names the owner. <see cref="DueDay"/> counts from the period's anchor date.</summary>
public sealed record CycleStepTemplate(string Code, string Title, string? DutyCode, string? RoleCode, int DueDay, bool PerProperty, string? Evidence, params string[] After);

/// <summary>A recurring piece of work. <see cref="Rhythm"/> is MONTHLY, QUARTERLY or ANNUAL; <see cref="FromStart"/> counts due days from the first day of the period, otherwise from its last.</summary>
public sealed record CycleTemplate(string Code, string Label, string Rhythm, bool FromStart, IReadOnlyList<CycleStepTemplate> Steps);

/// <summary>A step of a running cycle, as the rules need it. <see cref="PropertyKey"/> is null for a company-wide step.</summary>
public sealed record CycleStepState(long Key, string Code, long? PropertyKey, DateOnly DueDate, string State, IReadOnlyList<string> After);

/// <summary>
/// Operating cycles (collaboration C7, CYC-01..07). Pure rules: the templates, periods and due dates, when a step opens or completes, and what a late step moves.
/// Due days are starting values, untuned.
/// </summary>
public static class CycleRules
{
    public const string Waiting = "WAITING";
    public const string Open = "OPEN";
    public const string Done = "DONE";

    public const string Monthly = "MONTHLY";
    public const string Quarterly = "QUARTERLY";
    public const string Annual = "ANNUAL";

    public const string Coo = "COO";
    public const string Finance = "FINANCE";
    public const string Regional = "REGIONAL_MANAGER";
    public const string Asset = "ASSET_MANAGER";

    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 100;
    public const int MaxDueDay = 120;

    /// <summary>What a record can show is done (CYC-03). Each has a branch in the evidence query.</summary>
    public static class Evidence
    {
        public const string DataCurrent = "DATA_CURRENT";
        public const string CloseTasks = "CLOSE_TASKS";
        public const string PropertyCommentary = "PROPERTY_COMMENTARY";
        public const string VarianceCommentary = "VARIANCE_COMMENTARY";
        public const string LeasingCommentary = "LEASING_COMMENTARY";
        public const string CommentaryReviewed = "COMMENTARY_REVIEWED";
        public const string CommentaryLocked = "COMMENTARY_LOCKED";
        public const string MeetingHeld = "MEETING_HELD";
        public const string PartnerPackDrafted = "PARTNER_PACK_DRAFTED";
        public const string PartnerPackApproved = "PARTNER_PACK_APPROVED";
        public const string BudgetSubmitted = "BUDGET_SUBMITTED";
        public const string BudgetApproved = "BUDGET_APPROVED";
        public const string RateApproved = "RATE_APPROVED";
        public const string TurnsReady = "TURNS_READY";

        public static readonly IReadOnlyList<string> All =
        [
            DataCurrent, CloseTasks, PropertyCommentary, VarianceCommentary, LeasingCommentary, CommentaryReviewed, CommentaryLocked, MeetingHeld,
            PartnerPackDrafted, PartnerPackApproved, BudgetSubmitted, BudgetApproved, RateApproved, TurnsReady,
        ];
    }

    private static CycleStepTemplate Org(string code, string title, string? duty, string? role, int day, string? evidence = null, params string[] after) => new(code, title, duty, role, day, false, evidence, after);
    private static CycleStepTemplate Each(string code, string title, string? duty, string? role, int day, string? evidence = null, params string[] after) => new(code, title, duty, role, day, true, evidence, after);

    public static readonly IReadOnlyList<CycleTemplate> Templates =
    [
        new("MONTH_CLOSE", "Month close and review", Monthly, false,
        [
            Org("DATA", "Data feeds are current", "DATA", null, 2, Evidence.DataCurrent),
            Each("CLOSE_TASKS", "Close tasks are done", "GENERAL", null, 9, Evidence.CloseTasks, "DATA"),
            Each("COMMENTARY", "Write the property commentary", "GENERAL", null, 11, Evidence.PropertyCommentary, "CLOSE_TASKS"),
            Each("VARIANCES", "Explain the material variances", null, Asset, 12, Evidence.VarianceCommentary, "CLOSE_TASKS"),
            Each("REGIONAL_REVIEW", "Review the commentary", null, Regional, 15, Evidence.CommentaryReviewed, "COMMENTARY", "VARIANCES"),
            Org("FINANCE_LOCK", "Lock the commentary", null, Finance, 17, Evidence.CommentaryLocked, "REGIONAL_REVIEW"),
            Org("ASSET_VIEW", "Give the asset view", null, Asset, 19, null, "FINANCE_LOCK"),
            Org("MEETING", "Hold the monthly review", null, Coo, 21, Evidence.MeetingHeld, "ASSET_VIEW"),
        ]),
        new("LEASING_REVIEW", "Leasing and renewal review", Monthly, false,
        [
            Each("PACE", "Check leasing pace and renewals", "LEASING", null, 2),
            Each("UPDATE", "Write the leasing update", "LEASING", null, 4, Evidence.LeasingCommentary, "PACE"),
            Each("EXCEPTIONS", "Raise what the region must see", null, Regional, 6, null, "UPDATE"),
            Org("DECISIONS", "Record the decisions", null, Coo, 8, null, "EXCEPTIONS"),
        ]),
        new("PARTNER_PACK", "Investor and partner pack", Quarterly, false,
        [
            Org("LOCKED_MONTH", "Lock the last month of the quarter", null, Finance, 18, Evidence.CommentaryLocked),
            Each("COMMENTARY", "Write the quarter's commentary", "GENERAL", null, 20, Evidence.PropertyCommentary, "LOCKED_MONTH"),
            Org("DRAFT", "Draft the partner packs", "PARTNER", null, 24, Evidence.PartnerPackDrafted, "COMMENTARY"),
            Org("APPROVE", "Second approval", null, Coo, 27, Evidence.PartnerPackApproved, "DRAFT"),
            Org("DELIVER", "Deliver and record", "PARTNER", null, 30, null, "APPROVE"),
        ]),
        new("BUDGET", "Budget", Annual, true,
        [
            Org("ASSUMPTIONS", "Publish the assumptions", null, Finance, -75),
            Each("SUBMIT", "Submit the property budget", "GENERAL", null, -50, Evidence.BudgetSubmitted, "ASSUMPTIONS"),
            Each("REVIEW", "Review the budget", null, Regional, -35, null, "SUBMIT"),
            Each("APPROVE", "Approve the budget", null, Finance, -20, Evidence.BudgetApproved, "REVIEW"),
        ]),
        new("TURN_SEASON", "Turn season", Monthly, true,
        [
            Each("MOVE_OUTS", "Confirm the move-outs", "GENERAL", null, -30),
            Each("CAPACITY", "Book vendor capacity", "VENDOR", null, -25, null, "MOVE_OUTS"),
            Each("ORDERS", "Place the orders", "MAINTENANCE", null, -20, null, "CAPACITY"),
            Each("TURNS", "Turn the units", "TURNS", null, -3, Evidence.TurnsReady, "ORDERS"),
            Each("INSPECT", "Inspect", "MAINTENANCE", null, -2, null, "TURNS"),
            Each("SIGN_OFF", "Sign off move-in", "GENERAL", null, 0, null, "INSPECT"),
        ]),
        new("RENEWAL_CAMPAIGN", "Renewal campaign", Monthly, true,
        [
            Each("PRICING", "Propose renewal pricing", "RENEWALS", null, 0),
            Each("APPROVAL", "Approve the pricing", null, Regional, 7, Evidence.RateApproved, "PRICING"),
            Each("OFFERS", "Send the offers", "RENEWALS", null, 12, null, "APPROVAL"),
            Each("FOLLOW_UP", "Follow up", "RENEWALS", null, 26, null, "OFFERS"),
            Org("REVIEW", "Review the campaign", null, Coo, 35, null, "FOLLOW_UP"),
        ]),
    ];

    public static CycleTemplate? Find(string? code) => Templates.FirstOrDefault(t => t.Code == code);

    public static string RoleLabel(string role) => role switch { Coo => "COO", Finance => "Finance", Regional => "Regional manager", Asset => "Asset manager", _ => role };

    /// <summary>Why a period cannot be used, or null. A period is named by its first day.</summary>
    public static string? PeriodProblem(string rhythm, DateOnly start) =>
        start.Day != 1 ? "Choose the first day of a month."
        : rhythm == Quarterly && (start.Month - 1) % 3 != 0 ? "A quarter starts in January, April, July or October."
        : rhythm == Annual && start.Month != 1 ? "A budget year starts in January."
        : null;

    public static DateOnly PeriodEnd(string rhythm, DateOnly start) =>
        start.AddMonths(rhythm switch { Quarterly => 3, Annual => 12, _ => 1 }).AddDays(-1);

    public static DateOnly Due(CycleTemplate template, DateOnly periodStart, int dueDay) =>
        (template.FromStart ? periodStart : PeriodEnd(template.Rhythm, periodStart)).AddDays(dueDay);

    public static string PeriodLabel(string rhythm, DateOnly start) => rhythm switch
    {
        Quarterly => $"Quarter {(start.Month - 1) / 3 + 1} {start.Year}",
        Annual => $"{start.Year}",
        _ => start.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>The steps one step waits for: the same property's or the company-wide one; a company-wide step waits for every property's.</summary>
    public static IEnumerable<CycleStepState> Before(CycleStepState step, IReadOnlyList<CycleStepState> all) =>
        all.Where(o => step.After.Contains(o.Code) && (step.PropertyKey is null || o.PropertyKey is null || o.PropertyKey == step.PropertyKey));

    /// <summary>
    /// Moves a cycle as far as the records allow: a waiting step opens when everything before it is done (CYC-02), and an open step with evidence completes (CYC-03).
    /// Returns the steps that opened and those that completed, each once.
    /// </summary>
    public static (IReadOnlyList<long> Opened, IReadOnlyList<long> Completed) Advance(IReadOnlyList<CycleStepState> steps, IReadOnlySet<long> evidenced)
    {
        var state = steps.ToDictionary(s => s.Key, s => s.State);
        var opened = new List<long>();
        var completed = new List<long>();
        bool moved;
        do
        {
            moved = false;
            foreach (var s in steps)
            {
                if (state[s.Key] == Waiting && Before(s, steps).All(b => state[b.Key] == Done))
                {
                    state[s.Key] = Open;
                    opened.Add(s.Key);
                    moved = true;
                }
                if (state[s.Key] == Open && evidenced.Contains(s.Key))
                {
                    state[s.Key] = Done;
                    completed.Add(s.Key);
                    moved = true;
                }
            }
        }
        while (moved);
        return (opened, completed);
    }

    /// <summary>
    /// The date each unfinished step can now be expected, by dependency alone (CYC-05): never before its due date or today, and as many days after a late step as it was due after it.
    /// </summary>
    public static IReadOnlyDictionary<long, DateOnly> Expected(IReadOnlyList<CycleStepState> steps, DateOnly today)
    {
        var expected = new Dictionary<long, DateOnly>();
        DateOnly Of(CycleStepState s)
        {
            if (expected.TryGetValue(s.Key, out var known)) return known;
            var date = s.DueDate < today ? today : s.DueDate;
            foreach (var b in Before(s, steps).Where(b => b.State != Done))
            {
                var after = Of(b).AddDays(Math.Max(0, s.DueDate.DayNumber - b.DueDate.DayNumber));
                if (after > date) date = after;
            }
            expected[s.Key] = date;
            return date;
        }
        foreach (var s in steps.Where(s => s.State != Done)) Of(s);
        return expected;
    }
}
