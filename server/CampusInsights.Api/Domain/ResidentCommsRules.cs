namespace CampusInsights.Api.Domain;

/// <summary>Who a staff send goes to. Every audience is inside one property the sender can reach.</summary>
public static class ResidentAudiences
{
    public const string Account = "ACCOUNT";
    public const string Unit = "UNIT";
    public const string Building = "BUILDING";
    public const string Phase = "PHASE";
    public const string Property = "PROPERTY";

    public static readonly IReadOnlyList<string> All = [Account, Unit, Building, Phase, Property];

    /// <summary>The audiences that name something (an account code, a unit code, a building code or a lease phase); a whole property needs no code.</summary>
    public static bool NeedsCode(string kind) => kind != Property;
}

/// <summary>The states of a staff send. A send to more people than the threshold waits for a second person.</summary>
public static class BroadcastStatuses
{
    public const string Pending = "PENDING";
    public const string Sent = "SENT";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";

    public static readonly IReadOnlyList<string> All = [Pending, Sent, Approved, Rejected];
}

/// <summary>Untuned starting values for the staff side (docs/kpi-fixtures.md section 43).</summary>
public static class ResidentCommsParameters
{
    /// <summary>A send to more residents than this needs a second person. Small, because the demonstration has six residents.</summary>
    public const int BroadcastApprovalThreshold = 3;
    /// <summary>How many of the oldest open items the page lists.</summary>
    public const int OldestOpenLimit = 10;
    /// <summary>How many recent sends the page lists.</summary>
    public const int RecentSendLimit = 10;
    /// <summary>A notice may name a day this far ahead at most.</summary>
    public const int MaxNoticeDaysAhead = 60;
    /// <summary>An urgent item with no answer for this many days is raised as an exception.</summary>
    public const int UrgentUnansweredDays = 2;
    /// <summary>A pulse rating at or below this is a low rating.</summary>
    public const int LowPulseRating = 2;
    /// <summary>Low pulses are counted over this many days.</summary>
    public const int LowPulseWindowDays = 30;
}

/// <summary>One resident in a property, as the audience rules see them: codes only, never a name or an internal key outside the data layer.</summary>
public sealed record AudienceMember(long ProfileKey, string AccountCode, string UnitCode, string BuildingCode, string Stage);

/// <summary>Who would receive a send: the residents whose lease phase the template applies to, how many were left out for being in another phase, and whether a second person must approve.</summary>
public sealed record AudiencePlan(IReadOnlyList<AudienceMember> Receivers, int NotInPhase, bool NeedsApproval);

/// <summary>
/// Pure rules for what staff may send to residents (Campus Living plan 4.6, CL7). Staff pick a template; they never write what a resident reads. A notice may carry one date, which
/// is added to a fixed sentence. A send to more than <see cref="ResidentCommsParameters.BroadcastApprovalThreshold"/> residents needs a second person, who is not the sender.
/// </summary>
public static class ResidentCommsRules
{
    /// <summary>Staff send notices, requests and acknowledgements. A status update follows a record and a pulse follows an interaction, so the system sends those.</summary>
    public static bool StaffSendable(TouchpointTemplate t) => t.Kind is TouchpointKinds.Notice or TouchpointKinds.Request or TouchpointKinds.Acknowledgement;

    public static IReadOnlyList<TouchpointTemplate> Sendable => TouchpointCatalog.Templates.Where(StaffSendable).ToList();

    public static TouchpointTemplate? FindSendable(string? code) => Sendable.FirstOrDefault(t => t.Code == code);

    /// <summary>The fixed sentence a resident reads for each sendable template. Staff never edit it.</summary>
    private static readonly IReadOnlyDictionary<string, string> Bodies = new Dictionary<string, string>
    {
        ["NOTICE_OUTAGE"] = "A service in your building will be interrupted for planned work. Plan ahead for the time shown.",
        ["NOTICE_EMERGENCY"] = "There is an emergency in your building. Follow the instructions of staff and keep clear of the area shown.",
        ["ACK_FREEZE_CHECKLIST"] = "A hard freeze is forecast. Read the checklist and confirm you will follow it.",
        ["NOTICE_WELCOME_GUIDE"] = "How to join the Wi-Fi, where the laundry room is, and who to call after hours.",
        ["NOTICE_MOVE_IN_WEEK"] = "Move-in is close. Your arrival window, the loading zone and the first-night checklist are in the Arrival tab.",
        ["NOTICE_RENT_REMINDER"] = "Your rent is coming due. You can see what you owe on the Pay tab.",
        ["NOTICE_FILTER_CHANGE"] = "The air filter in your home is due to be changed. A technician may need to come in.",
        ["NOTICE_PEST_VISIT"] = "A pest control visit is planned for your building. Ask the front desk if you want your home included.",
        ["NOTICE_EVENT"] = "There is an event in your building. Everyone is welcome.",
        ["REQ_INSURANCE"] = "Add your policy reference code and the dates it covers. Only the reference code is kept here, never the policy document.",
        ["REQ_GUARANTOR"] = "Your guarantor still has steps to finish. Ask them to complete the link they were sent, then mark this done.",
        ["REQ_ARRIVAL_DETAILS"] = "Tell us your arrival day and how many people will help you move.",
        ["REQ_PARKING_PERMIT"] = "Tell us if you will bring a car so a space can be set aside.",
        ["REQ_PERMISSION_TO_ENTER"] = "A repairer needs to come in. Tell us whether they may enter if you are not home, and whether you have a pet.",
        ["REQ_ROOMMATE_AGREEMENT"] = "Add your part of the roommate agreement so the group can agree house rules.",
        ["REQ_RENEWAL_DECISION"] = "Your renewal offer is open. Tell us whether you will stay, transfer or move out.",
        ["REQ_FORWARDING_ADDRESS"] = "Give us a forwarding address for your deposit statement and any post.",
        ["REQ_KEY_RETURN"] = "Pick a time to hand your keys back at the front desk before your lease ends.",
        ["ACK_INSPECTION_REPORT"] = "Read your move-in inspection report, then confirm it or dispute an item.",
        ["ACK_FIRE_ALARM_TEST"] = "The building fire alarm will be tested. The alarm will sound but you do not need to leave.",
        ["ACK_MOVE_OUT_CHARGE"] = "A charge was added to your deposit statement. Check it, then confirm it or dispute it with a reason.",
    };

    /// <summary>Only a notice carries a day, and only a notice about something that happens on a day.</summary>
    public static bool TakesDate(TouchpointTemplate t) => t.Kind == TouchpointKinds.Notice && t.Code is "NOTICE_OUTAGE" or "NOTICE_EVENT" or "NOTICE_EMERGENCY" or "NOTICE_FILTER_CHANGE" or "NOTICE_PEST_VISIT";

    /// <summary>The words a resident reads: the fixed sentence, then the day when one was given.</summary>
    public static string Body(TouchpointTemplate t, DateOnly? onDate)
    {
        var text = Bodies.TryGetValue(t.Code, out var b) ? b : t.Title + ".";
        return onDate is { } d ? $"{text} On {d.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}." : text;
    }

    /// <summary>Why a send is refused before the audience is read, or null.</summary>
    public static IReadOnlyDictionary<string, string> Problems(string? templateCode, string? audienceKind, string? audienceCode, DateOnly? onDate, DateOnly today)
    {
        var problems = new Dictionary<string, string>();
        var t = FindSendable(templateCode);
        if (t is null) problems["templateCode"] = "Pick one of the templates you may send.";
        if (audienceKind is null || !ResidentAudiences.All.Contains(audienceKind)) problems["audienceKind"] = "Use ACCOUNT, UNIT, BUILDING, PHASE or PROPERTY.";
        else if (ResidentAudiences.NeedsCode(audienceKind))
        {
            var code = audienceCode?.Trim();
            if (string.IsNullOrEmpty(code) || code.Length > 40) problems["audienceCode"] = "Name the account, unit, building or phase.";
            else if (audienceKind == ResidentAudiences.Phase && !LivingStages.IsStage(code)) problems["audienceCode"] = "Use a lease phase code such as DAILY.";
        }
        if (onDate is not null)
        {
            if (t is not null && !TakesDate(t)) problems["onDate"] = "This template does not take a day.";
            else if (onDate < today || onDate > today.AddDays(ResidentCommsParameters.MaxNoticeDaysAhead)) problems["onDate"] = $"Use a day from today to {ResidentCommsParameters.MaxNoticeDaysAhead} days ahead.";
        }
        return problems;
    }

    /// <summary>The residents a send reaches. A resident in a lease phase the template does not apply to is left out and counted, never sent a wrong-phase message.</summary>
    public static AudiencePlan Plan(IEnumerable<AudienceMember> property, string kind, string? code, TouchpointTemplate template)
    {
        var c = code?.Trim();
        bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        var chosen = property.Where(m => kind switch
        {
            ResidentAudiences.Account => Same(m.AccountCode, c ?? ""),
            ResidentAudiences.Unit => Same(m.UnitCode, c ?? ""),
            ResidentAudiences.Building => Same(m.BuildingCode, c ?? ""),
            ResidentAudiences.Phase => Same(m.Stage, c ?? ""),
            _ => true,
        }).ToList();
        var receivers = chosen.Where(m => template.Phases.Contains(m.Stage)).ToList();
        return new AudiencePlan(receivers, chosen.Count - receivers.Count, NeedsApproval(receivers.Count));
    }

    /// <summary>More than the threshold needs a second person.</summary>
    public static bool NeedsApproval(int audienceSize) => audienceSize > ResidentCommsParameters.BroadcastApprovalThreshold;

    /// <summary>A send is decided by someone other than the person who asked for it.</summary>
    public static bool MayDecide(long requestedBy, long decider) => requestedBy != decider;

    /// <summary>The due day of a request or acknowledgement sent today, or null for a notice.</summary>
    public static int? DueDays(TouchpointTemplate t) => t.DueDays;
}
