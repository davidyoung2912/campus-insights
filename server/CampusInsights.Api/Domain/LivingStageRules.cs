namespace CampusInsights.Api.Domain;

/// <summary>Lease phase codes (Campus Living plan section 4.5). The order is the journey: a resident moves forward through it.</summary>
public static class LivingStages
{
    public const string PreArrival = "PRE_ARRIVAL";
    public const string MoveIn = "MOVE_IN";
    public const string Daily = "DAILY";
    public const string Community = "COMMUNITY";
    public const string Renewal = "RENEWAL";
    public const string MoveOut = "MOVE_OUT";

    public static readonly IReadOnlyList<string> Journey = [PreArrival, MoveIn, Daily, Community, Renewal, MoveOut];

    public static bool IsStage(string? code) => code is not null && Journey.Contains(code, StringComparer.Ordinal);
}

/// <summary>Milestone codes a lease timeline can carry.</summary>
public static class LivingMilestones
{
    public const string Signed = "SIGNED";
    public const string ReadinessComplete = "READINESS_COMPLETE";
    public const string KeysIssued = "KEYS_ISSUED";
    public const string InspectionSubmitted = "INSPECTION_SUBMITTED";
    public const string RenewalOffered = "RENEWAL_OFFERED";
    public const string RenewalDecided = "RENEWAL_DECIDED";
    public const string MoveOutNotice = "MOVE_OUT_NOTICE";
    public const string KeysReturned = "KEYS_RETURNED";
    public const string DepositSettled = "DEPOSIT_SETTLED";

    public static readonly IReadOnlyList<string> All =
        [Signed, ReadinessComplete, KeysIssued, InspectionSubmitted, RenewalOffered, RenewalDecided, MoveOutNotice, KeysReturned, DepositSettled];
}

/// <summary>Starting values for the stage windows, in days. Untuned: listed in docs/campus-living-plan.md section 4.5.</summary>
public static class LivingStageParameters
{
    /// <summary>Move-out starts this many days before the lease ends.</summary>
    public const int MoveOutWindowDays = 30;
    /// <summary>Move-in lasts this many days from move-in day, and this many more until the inspection is submitted.</summary>
    public const int MoveInDays = 7;
    public const int MoveInStretchedDays = 14;
    /// <summary>Daily routine runs this many days after the move-in week; after that the resident is in community.</summary>
    public const int DailyDays = 30;
}

/// <summary>
/// A lease timeline in days relative to today (0 is today, negative is the past). Real data converts its dates with <see cref="LivingStageRules.FromDates"/>; the
/// demonstration residents store offsets, so they stay in their phase however long the database sits.
/// </summary>
public sealed record LivingOffsets(int LeaseStart, int LeaseEnd, int MoveIn, IReadOnlyDictionary<string, int> Milestones);

/// <summary>What moving a demonstration resident to the next phase does: shift every date earlier by <see cref="ShiftDays"/> (time moves forward), then set and clear milestones (offsets after the shift).</summary>
public sealed record LivingNextPhasePlan(string TargetStage, int ShiftDays, IReadOnlyList<(string Code, int OffsetDays)> Set, IReadOnlyList<string> Clear);

/// <summary>Pure rules that turn a lease timeline into the current lease phase (Campus Living CL2).</summary>
public static class LivingStageRules
{
    public static LivingOffsets FromDates(DateOnly today, DateOnly leaseStart, DateOnly leaseEnd, DateOnly moveIn, IEnumerable<(string Code, DateOnly Date)> milestones) =>
        new(leaseStart.DayNumber - today.DayNumber, leaseEnd.DayNumber - today.DayNumber, moveIn.DayNumber - today.DayNumber,
            milestones.ToDictionary(m => m.Code, m => m.Date.DayNumber - today.DayNumber, StringComparer.Ordinal));

    /// <summary>A milestone counts once its day is today or earlier.</summary>
    public static bool Reached(LivingOffsets o, string code) => o.Milestones.TryGetValue(code, out var d) && d <= 0;

    /// <summary>
    /// The one current phase, by priority: move-out, renewal, pre-arrival, move-in, daily, community. Move-out and renewal apply only once the resident has moved in.
    /// A resident whose renewal is decided and whose lease is within the move-out window is in move-out: the new term is a later edge (plan D8).
    /// </summary>
    public static string Resolve(LivingOffsets o)
    {
        if (o.MoveIn <= 0)
        {
            if (o.LeaseEnd <= LivingStageParameters.MoveOutWindowDays || Reached(o, LivingMilestones.MoveOutNotice)) return LivingStages.MoveOut;
            if (Reached(o, LivingMilestones.RenewalOffered) && !Reached(o, LivingMilestones.RenewalDecided)) return LivingStages.Renewal;
        }
        if (o.MoveIn > 0) return LivingStages.PreArrival;
        var days = -o.MoveIn;
        var moveInWindow = Reached(o, LivingMilestones.InspectionSubmitted) ? LivingStageParameters.MoveInDays : LivingStageParameters.MoveInStretchedDays;
        if (days < moveInWindow) return LivingStages.MoveIn;
        if (days < LivingStageParameters.MoveInDays + LivingStageParameters.DailyDays) return LivingStages.Daily;
        return LivingStages.Community;
    }

    /// <summary>The phase after <paramref name="stage"/>, or null for the last one.</summary>
    public static string? Next(string stage)
    {
        var i = LivingStages.Journey.ToList().IndexOf(stage);
        return i < 0 || i >= LivingStages.Journey.Count - 1 ? null : LivingStages.Journey[i + 1];
    }

    /// <summary>The change that puts a demonstration resident in the next phase, or null when they are in the last one.</summary>
    public static LivingNextPhasePlan? PlanNext(LivingOffsets o)
    {
        var target = Next(Resolve(o));
        if (target is null) return null;
        var inspected = Reached(o, LivingMilestones.InspectionSubmitted);
        var inspect = new List<(string Code, int OffsetDays)>();
        if (!inspected) inspect.Add((LivingMilestones.InspectionSubmitted, -1));
        return target switch
        {
            LivingStages.MoveIn => new(target, Math.Max(0, o.MoveIn), [], []),
            LivingStages.Daily => new(target, Math.Max(0, LivingStageParameters.MoveInDays + o.MoveIn), inspect, []),
            LivingStages.Community => new(target, Math.Max(0, LivingStageParameters.MoveInDays + LivingStageParameters.DailyDays + o.MoveIn), inspect, []),
            LivingStages.Renewal => new(target, 0, [(LivingMilestones.RenewalOffered, 0)], [LivingMilestones.RenewalDecided, LivingMilestones.MoveOutNotice]),
            _ => new(target, Math.Max(0, o.LeaseEnd - LivingStageParameters.MoveOutWindowDays), [], []),
        };
    }

    /// <summary>Applies a plan to a timeline (the same arithmetic the store does in SQL), so a test can check the plan reaches its target.</summary>
    public static LivingOffsets Apply(LivingOffsets o, LivingNextPhasePlan plan)
    {
        var milestones = o.Milestones.ToDictionary(m => m.Key, m => m.Value - plan.ShiftDays, StringComparer.Ordinal);
        foreach (var code in plan.Clear) milestones.Remove(code);
        foreach (var (code, offset) in plan.Set) milestones[code] = offset;
        return new(o.LeaseStart - plan.ShiftDays, o.LeaseEnd - plan.ShiftDays, o.MoveIn - plan.ShiftDays, milestones);
    }
}
