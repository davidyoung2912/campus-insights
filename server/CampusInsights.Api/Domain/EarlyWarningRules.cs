using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>One kind of thing on the horizon (EWS-01). <see cref="Permission"/> is the permission of the screen its date comes from; <see cref="Duty"/> is who it belongs to.</summary>
public sealed record HorizonKind(string Code, string Label, string Duty, string Permission, string Route);

/// <summary>A dated thing as the sources give it. <see cref="HasActivity"/> is null where the source does not track activity.</summary>
public sealed record HorizonFact(string Kind, long? PropertyKey, DateOnly Date, int Count, string? Label, bool WillMiss = false, bool? HasActivity = null, string? Basis = null);

/// <summary>A rule that tells another team (EWS-04). <see cref="Duties"/> are told at the property; <see cref="Regional"/> also tells whoever keeps the region.</summary>
public sealed record KnockOnKind(string Code, string Label, IReadOnlyList<string> Duties, bool Regional, string MightDo);

/// <summary>Horizon readiness, load, knock-on wording and heads-up checks (collaboration C5: EWS-01 to EWS-09). Pure.</summary>
public static class EarlyWarningRules
{
    // Untuned starting values.
    public static readonly IReadOnlyList<int> Windows = [14, 30, 90];
    public const int DefaultWindow = 30;
    public const int LateDays = 30;
    public const int SummaryCap = 5;
    public const int HeadsUpMin = 10, HeadsUpMax = 300, HeadsUpAheadDays = 365, ClosedShownDays = 30, AlertShownDays = 30;
    public const int TurnAlertDays = 7, MilestoneSlipDays = 14, RateDays = 7, PaceDays = 28, ContractDays = 30, ObligationDays = 14, NoActivityDays = 5;
    public const decimal PacePoints = 3m, CostRisePercent = 20m, EnrolmentFallPercent = 0m;

    public const string OnTrack = "ON_TRACK", NoOwner = "NO_OWNER", NoActivity = "NO_ACTIVITY", AtRisk = "AT_RISK";
    public const string Useful = "USEFUL", NotRelevant = "NOT_RELEVANT", Case = "CASE";
    public static readonly IReadOnlyList<string> Responses = [Useful, NotRelevant, Case];
    public static readonly IReadOnlyList<string> Outcomes = ["HAPPENED", "PREVENTED", "DID_NOT_HAPPEN"];

    public const string HeadsUpKind = "HEADS_UP";

    public static readonly IReadOnlyList<HorizonKind> Kinds =
    [
        new("MOVE_IN", "Move-ins", "FRONT_DESK", "LEASING.READ", "/leasing"),
        new("MOVE_OUT", "Lease ends", "TURNS", "LEASING.READ", "/leasing"),
        new("TURN", "Turns to finish", "TURNS", "OPERATIONS.READ", "/turns"),
        new("RENEWAL", "Renewal offers to answer", "RENEWALS", "LEASING.READ", "/leasing"),
        new("CONTRACT", "Vendor contract ends", "VENDOR", "OPERATIONS.READ", "/facilities"),
        new("CERTIFICATE", "Vendor insurance lapses", "VENDOR", "OPERATIONS.READ", "/facilities"),
        new("OBLIGATION", "Partnership obligation", "PARTNER", "PARTNER.READ", "/partnerships"),
        new("LEGAL", "Legal obligation", "GENERAL", "LEGAL.READ", "/legal"),
        new("MILESTONE", "Project milestone", "PROJECT", "PORTFOLIO.READ", "/asset"),
        new("CLOSE", "Month-close task", "CLOSE", "FINANCE.READ", "/finance"),
        new("PACK", "Meeting pack", "GENERAL", "PORTFOLIO.READ", "/me/meetings"),
        new("DEBT", "Loan matures", "CLOSE", "FINANCE.READ", "/finance"),
        new("INSURANCE", "Property insurance expires", "CLOSE", "FINANCE.READ", "/finance"),
        new(HeadsUpKind, "Heads-up", "GENERAL", "PORTFOLIO.READ", "/work/ahead"),
    ];

    private static readonly Dictionary<string, HorizonKind> KindsByCode = Kinds.ToDictionary(k => k.Code, StringComparer.Ordinal);

    public static HorizonKind Kind(string code) => KindsByCode[code];

    public static int Window(int? days) => days is { } d && Windows.Contains(d) ? d : DefaultWindow;

    /// <summary>The first that applies: late or going to miss; nobody named; a tracked source with nothing happening; on track (EWS-02).</summary>
    public static (string Code, string Rule) Readiness(HorizonFact fact, bool hasOwner, DateOnly today) =>
        fact.Date < today ? (AtRisk, "Past its date and still open.")
        : fact.WillMiss ? (AtRisk, fact.Basis ?? "The source shows it will not be ready by its date.")
        : !hasOwner ? (NoOwner, "Nobody is named for this duty here.")
        : fact.HasActivity == false ? (NoActivity, "Nothing has been recorded on it lately.")
        : (OnTrack, "Not late, has someone named, and nothing says it will miss.");

    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    /// <summary>Counts by duty and week. A count of things, never of people (EWS-03). Late things count in this week.</summary>
    public static IReadOnlyList<(string Duty, DateOnly Week, int Count)> Load(IEnumerable<(string Duty, DateOnly Date, int Count)> items, DateOnly today) =>
        items.GroupBy(i => (i.Duty, Week: WeekStart(i.Date < today ? today : i.Date)))
            .Select(g => (g.Key.Duty, g.Key.Week, g.Sum(i => i.Count)))
            .OrderBy(x => x.Week).ThenBy(x => x.Duty, StringComparer.Ordinal).ToList();

    public static readonly IReadOnlyList<KnockOnKind> KnockOns =
    [
        new("TURN_SIGNED_BED", "Turn at risk on a signed bed", ["LEASING", "GENERAL"], true, "Stop assigning the unit and agree another one, or move the turn up."),
        new("MILESTONE_SLIP", "Project milestone slips", ["LEASING", "PARTNER", "CLOSE"], true, "Check beds on sale, university commitments and cash timing."),
        new("RATE_APPROVED", "Rate change approved", ["LEASING", "CLOSE", "GENERAL"], false, "Update what is advertised and the forecast."),
        new("PACE_MOVED", "Leasing pace moved", ["CLOSE", "TURNS"], true, "Look again at revenue and turn volume."),
        new("CONTRACT_LAPSE", "Vendor contract or insurance lapsing", ["MAINTENANCE", "GENERAL"], false, "Check open jobs with this vendor and line up another."),
        new("VISIT_BLOCKED", "Vendor visit blocked", ["GENERAL"], false, "Check what was promised to the resident."),
        new("COST_OVER", "Utility cost up", ["CLOSE", "MAINTENANCE"], true, "Check the effect on operating income and look for a fault."),
        new("VACANT_SLOW_LEADS", "Vacancy where leads wait", ["LEASING"], true, "Arrange cover for lead replies."),
        new("MARKET_CHANGE", "More supply or fewer students", ["LEASING"], true, "Look at the forecast early."),
        new("DATA_STALE", "Data feed behind", [], false, "Do not publish figures from this feed until it is current."),
        new("OBLIGATION_EVIDENCE", "Obligation evidence missing", ["PARTNER", "PROJECT"], true, "Ask for the evidence before the partner does."),
    ];

    private static readonly Dictionary<string, KnockOnKind> KnockByCode = KnockOns.ToDictionary(k => k.Code, StringComparer.Ordinal);

    public static KnockOnKind? KnockOn(string code) => KnockByCode.GetValueOrDefault(code);

    /// <summary>What happened, in codes and counts. "May affect", never a claimed cause (EWS-05).</summary>
    public static string What(string rule, string? label, int count)
    {
        var n = count.ToString(CultureInfo.InvariantCulture);
        var what = rule switch
        {
            "TURN_SIGNED_BED" => $"{n} units with a signed lease may not be ready",
            "MILESTONE_SLIP" => $"{n} milestones on {label} have slipped",
            "RATE_APPROVED" => $"{n} rate changes were approved",
            "PACE_MOVED" => $"Signed beds are down against target for {label}",
            "CONTRACT_LAPSE" => $"A contract or insurance with {label} is about to lapse",
            "VISIT_BLOCKED" => $"{n} vendor visits are blocked",
            "COST_OVER" => $"{label} cost is up on the same month last year",
            "VACANT_SLOW_LEADS" => $"A position is vacant and {n} lead follow-ups are overdue",
            "MARKET_CHANGE" => $"{label} has changed in the market",
            "DATA_STALE" => $"The {label} feed is not current",
            "OBLIGATION_EVIDENCE" => $"{n} obligations are due soon without evidence",
            _ => "Something changed",
        };
        var text = what + ". It may affect your work.";
        return text.Length <= 200 ? text : text[..200];
    }

    /// <summary>One alert per trigger, subject and ISO week.</summary>
    public static string Period(DateOnly today) => string.Create(CultureInfo.InvariantCulture,
        $"{ISOWeek.GetYear(today.ToDateTime(TimeOnly.MinValue))}-{ISOWeek.GetWeekOfYear(today.ToDateTime(TimeOnly.MinValue)):D2}");

    /// <summary>The people who get one summary instead of single notices because this run has more than the cap for them.</summary>
    public static IReadOnlySet<long> Summarised(IEnumerable<long> recipientOfEachNewAlert) =>
        recipientOfEachNewAlert.GroupBy(r => r).Where(g => g.Count() > SummaryCap).Select(g => g.Key).ToHashSet();

    /// <summary>A share of the answered alerts; null when nothing was answered, never 0.</summary>
    public static decimal? NotRelevantPercent(int answered, int notRelevant) =>
        answered <= 0 ? null : Math.Round(100m * notRelevant / answered, 1, MidpointRounding.AwayFromZero);

    public static (string Field, string Problem)? HeadsUpProblem(string? dutyCode, string? text, DateOnly? expected, DateOnly today) =>
        !ResponsibilityRules.IsDuty(dutyCode) ? ("dutyCode", "Choose what it is about.")
        : text?.Trim() is not { Length: >= HeadsUpMin and <= HeadsUpMax } ? ("text", $"Say what may happen, in {HeadsUpMin} to {HeadsUpMax} characters.")
        : expected is not { } date || date < today || date > today.AddDays(HeadsUpAheadDays) ? ("expectedDate", "Choose a date from today to a year ahead.")
        : null;
}
