using System.Globalization;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>Starting values for the leasing manager's pages (LSG15). All are UNTUNED and listed in docs/kpi-fixtures.md section 73.</summary>
public static class LeasingManagerParameters
{
    public static readonly TimeSpan WeekdayOpen = TimeSpan.FromHours(9), WeekdayClose = TimeSpan.FromHours(18);
    public static readonly TimeSpan SaturdayOpen = TimeSpan.FromHours(10), SaturdayClose = TimeSpan.FromHours(14);
    /// <summary>A first human response is in time within this many business hours.</summary>
    public const int TargetBusinessHours = 8;
    /// <summary>Leads and questions made within this many days are measured.</summary>
    public const int ResponseDays = 90;
    public const int CapacityDaysAhead = 14;
    public const int DemandDaysBack = 56;
    public const int MaxExtraPlaces = 20;
    /// <summary>Recent cancellations are flagged when they are more than this many times the earlier average, and at least <see cref="SpikeMinimum"/>.</summary>
    public const decimal SpikeFactor = 2m;
    public const int SpikeMinimum = 3;
    /// <summary>A move of at least this many points from the baseline is improving or worse.</summary>
    public const decimal MovedByPoints = 2m;
    public const int MaxDeferDays = 60;
    public const int MaxReviewDays = 90;
    public const int MaxMilestones = 5;
    public const int MaxTitle = 120;
    public const int MaxNote = 300;
    public const int MaxOpenPlans = 20;
}

public sealed record RecoveryMeasure(string Code, string Label, bool LowerIsBetter);

/// <summary>The leasing manager's rules, pure: no database, no clock. They describe what was recorded and never say why.</summary>
public static class LeasingManagerRules
{
    public static readonly IReadOnlyList<RecoveryMeasure> Measures =
    [
        new("LEAD_RESPONSE", "Lead response within 24 hours", false),
        new("LEAD_TO_TOUR", "Lead to tour", false),
        new("TOUR_TO_APPLICATION", "Tour to application", false),
        new("TOUR_NO_SHOW", "Tour no-show", true),
        new("LEAD_TO_APPLICATION", "Lead to application (leasing records)", false),
        new("APPLICATION_TO_LEASE", "Application to lease (leasing records)", false),
        new("LEASING_PACE", "Leasing pace for next fall", false),
    ];

    public static readonly IReadOnlyDictionary<string, string> Tactics = new Dictionary<string, string>
    {
        ["DAILY_QUEUE_REVIEW"] = "Review the waiting queue every day",
        ["WEEKEND_COVER"] = "Agree weekend cover",
        ["EXTRA_TOUR_PLACES"] = "Ask for more tour places",
        ["TOUR_FOLLOW_UP"] = "Follow up every tour",
        ["LISTING_REFRESH"] = "Check the listing is current",
        ["APPLICATION_CHASE"] = "Help applicants finish",
        ["OFFER_REVIEW"] = "Ask pricing to review offers",
    };

    public static readonly IReadOnlyDictionary<string, string> DeferReasons = new Dictionary<string, string>
    {
        ["WAITING_ON_DATA"] = "Waiting for data", ["SEASONAL"] = "Expected at this time of year", ["ACTION_UNDER_WAY"] = "An action is already under way", ["NOT_OURS"] = "Belongs to another team",
    };

    public static readonly IReadOnlyList<string> ReviewActions = ["ACKNOWLEDGED", "ASSIGNED", "DEFERRED"];
    public static readonly IReadOnlyList<string> PlanClosings = ["COMPLETED", "CANCELLED"];

    /// <summary>Open business time between two property-local moments.</summary>
    public static double BusinessHours(DateTime fromLocal, DateTime toLocal)
    {
        var total = TimeSpan.Zero;
        for (var day = fromLocal.Date; day <= toLocal.Date; day = day.AddDays(1))
        {
            var (open, close) = day.DayOfWeek switch
            {
                DayOfWeek.Sunday => (TimeSpan.Zero, TimeSpan.Zero),
                DayOfWeek.Saturday => (LeasingManagerParameters.SaturdayOpen, LeasingManagerParameters.SaturdayClose),
                _ => (LeasingManagerParameters.WeekdayOpen, LeasingManagerParameters.WeekdayClose),
            };
            var start = day + open;
            var end = day + close;
            if (fromLocal > start) start = fromLocal;
            if (toLocal < end) end = toLocal;
            if (end > start) total += end - start;
        }
        return total.TotalHours;
    }

    public static bool Overdue(double businessHours) => businessHours > LeasingManagerParameters.TargetBusinessHours;

    /// <summary>A UTC moment in the property's own time; UTC when the time zone is not known.</summary>
    public static DateTime Local(DateTime utc, string? timeZone) =>
        timeZone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone) ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone) : utc;

    /// <summary>Booked places over offered places as a percentage; null when nothing is offered.</summary>
    public static decimal? Utilisation(int booked, int places) => places <= 0 ? null : Math.Round(100m * booked / places, 1);

    public static bool IsSpike(int recent, int earlier, int earlierPeriods) =>
        earlierPeriods > 0 && recent >= LeasingManagerParameters.SpikeMinimum && recent > LeasingManagerParameters.SpikeFactor * earlier / earlierPeriods;

    /// <summary>Why a concession programme is flagged against the approved policy. An empty list is within policy; nothing is changed either way.</summary>
    public static IReadOnlyList<string> PolicyFlags(decimal amountPerBed, int bedCap, int bedsUsed, decimal? maxAmount, int? maxCap)
    {
        var flags = new List<string>();
        if (maxAmount is null || maxCap is null) flags.Add("No approved policy");
        else
        {
            if (amountPerBed > maxAmount) flags.Add("Above the approved amount per bed");
            if (bedCap > maxCap) flags.Add("Cap above the approved number of beds");
        }
        if (bedsUsed > bedCap) flags.Add("Used more than its own cap");
        return flags;
    }

    /// <summary>TARGET_MET, IMPROVING, NO_CHANGE, WORSE or UNKNOWN. It is about the measure only: closing a plan changes nothing here.</summary>
    public static string Verdict(decimal? baseline, decimal? current, decimal target, bool lowerIsBetter)
    {
        if (current is not { } now) return "UNKNOWN";
        if (lowerIsBetter ? now <= target : now >= target) return "TARGET_MET";
        if (baseline is not { } then) return "UNKNOWN";
        var better = lowerIsBetter ? then - now : now - then;
        return better >= LeasingManagerParameters.MovedByPoints ? "IMPROVING" : better <= -LeasingManagerParameters.MovedByPoints ? "WORSE" : "NO_CHANGE";
    }

    public static string VerdictText(string verdict) => verdict switch
    {
        "TARGET_MET" => "At or past the target now. That does not show the plan caused it.",
        "IMPROVING" => "Better than the baseline, not yet at the target.",
        "WORSE" => "Worse than the baseline.",
        "NO_CHANGE" => "About where it started.",
        _ => "Cannot be judged: the measure has no value now or had none at the start. Unknown, not unchanged.",
    };

    public static string Percent(decimal? value) => value is { } v ? v.ToString("0.0", CultureInfo.InvariantCulture) + "%" : "Not available";

    public static bool TextFits(string? text, int max) => text is null || (text.Trim().Length <= max && !text.Contains('@'));

    public static Dictionary<string, string[]> CheckPlan(LeasingPlanRequest r, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (r.PropertyId is null) errors["propertyId"] = ["Choose a property."];
        if (Measures.All(m => m.Code != r.MeasureCode)) errors["measureCode"] = ["Choose a listed measure."];
        if (r.Target is not (>= 0 and <= 200)) errors["target"] = ["Give a target from 0 to 200 percent."];
        if (r.OwnerId is null) errors["ownerId"] = ["Choose an owner."];
        if (r.ReviewOn is not { } review || review <= today || review > today.AddDays(LeasingManagerParameters.MaxReviewDays)) errors["reviewOn"] = [$"Choose a review date within the next {LeasingManagerParameters.MaxReviewDays} days."];
        if (r.Tactics is not { Count: > 0 } || r.Tactics.Any(t => !Tactics.ContainsKey(t))) errors["tactics"] = ["Choose at least one listed tactic."];
        var milestones = r.Milestones ?? [];
        if (milestones.Count > LeasingManagerParameters.MaxMilestones) errors["milestones"] = [$"Give at most {LeasingManagerParameters.MaxMilestones} milestones."];
        else if (milestones.Any(m => string.IsNullOrWhiteSpace(m.Title) || !TextFits(m.Title, LeasingManagerParameters.MaxTitle) || m.DueOn is not { } d || d < today || d > today.AddDays(LeasingManagerParameters.MaxReviewDays)))
            errors["milestones"] = [$"Each milestone needs a short title without an email address and a date within {LeasingManagerParameters.MaxReviewDays} days."];
        return errors;
    }

    public static Dictionary<string, string[]> CheckReview(LeasingFindingReviewRequest r, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (r.Action is null || !ReviewActions.Contains(r.Action)) errors["action"] = ["Choose acknowledge, assign or defer."];
        if (r.Action == "ASSIGNED" && r.OwnerId is null) errors["ownerId"] = ["Choose who takes it."];
        if (r.Action == "DEFERRED")
        {
            if (r.Reason is null || !DeferReasons.ContainsKey(r.Reason)) errors["reason"] = ["Choose a reason."];
            if (r.DeferUntil is not { } until || until <= today || until > today.AddDays(LeasingManagerParameters.MaxDeferDays)) errors["deferUntil"] = [$"Choose a date within the next {LeasingManagerParameters.MaxDeferDays} days."];
        }
        return errors;
    }
}
