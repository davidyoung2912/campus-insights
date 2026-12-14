namespace CampusInsights.Api.Domain;

/// <summary>What a touchpoint is (Campus Living plan section 4.6). One model for everything the product says to a resident or asks of them.</summary>
public static class TouchpointKinds
{
    public const string Notice = "NOTICE";
    public const string StatusUpdate = "STATUS_UPDATE";
    public const string Request = "REQUEST";
    public const string Acknowledgement = "ACKNOWLEDGEMENT";
    public const string Pulse = "PULSE";

    public static readonly IReadOnlyList<string> All = [Notice, StatusUpdate, Request, Acknowledgement, Pulse];
}

public static class TouchpointStatuses
{
    public const string Created = "CREATED";
    public const string Delivered = "DELIVERED";
    public const string Seen = "SEEN";
    public const string Actioned = "ACTIONED";
    public const string Acknowledged = "ACKNOWLEDGED";
    public const string Disputed = "DISPUTED";
    public const string Declined = "DECLINED";
    public const string Answered = "ANSWERED";
    public const string Skipped = "SKIPPED";
    public const string Closed = "CLOSED";
    public const string Expired = "EXPIRED";
    public const string Withdrawn = "WITHDRAWN";

    public static readonly IReadOnlyList<string> All =
        [Created, Delivered, Seen, Actioned, Acknowledged, Disputed, Declined, Answered, Skipped, Closed, Expired, Withdrawn];

    /// <summary>Still waiting on someone. A disputed item stays open: it waits on staff, not on the resident.</summary>
    public static bool IsOpen(string status) => status is Created or Delivered or Seen or Disputed;

    /// <summary>Not yet answered by the resident, so it can still be read, acted on or dismissed.</summary>
    public static bool IsWithResident(string status) => status is Created or Delivered or Seen;
}

/// <summary>What a resident can do to a touchpoint, plus the two things staff and the system do to one (used from CL7).</summary>
public static class TouchpointActions
{
    public const string See = "SEE";
    public const string Acknowledge = "ACKNOWLEDGE";
    public const string Dispute = "DISPUTE";
    public const string Complete = "COMPLETE";
    public const string Decline = "DECLINE";
    public const string Extend = "EXTEND";
    public const string Answer = "ANSWER";
    public const string Skip = "SKIP";
    public const string Dismiss = "DISMISS";
    public const string Withdraw = "WITHDRAW";
    public const string Expire = "EXPIRE";

    public static readonly IReadOnlyList<string> Resident = [See, Acknowledge, Dispute, Complete, Decline, Extend, Answer, Skip, Dismiss];
}

public static class TouchpointActors
{
    public const string Resident = "RESIDENT";
    public const string Staff = "STAFF";
    public const string System = "SYSTEM";
}

/// <summary>Untuned starting values: how long an extension is, how often one may be asked for, and how long silence is tolerated. Listed in the plan.</summary>
public static class TouchpointParameters
{
    public const int MaxExtensions = 1;
    public const int ExtensionDays = 7;
    public const int EscalateAfterDays = 3;
    public const int ExpireAfterDays = 7;
    public const int ReasonMinLength = 3;
    public const int ReasonMaxLength = 500;
}

/// <summary>The result of an allowed action: the status it leads to and the event it writes.</summary>
public sealed record TouchpointStep(string To, string EventCode);

/// <summary>
/// The pure lifecycle of a touchpoint: CREATED, DELIVERED, SEEN, then one of ACTIONED, ACKNOWLEDGED, DISPUTED, DECLINED, ANSWERED, SKIPPED or CLOSED; or EXPIRED or WITHDRAWN.
/// Seen, acknowledged and agreed are different things: opening an item only ever moves it to SEEN.
/// </summary>
public static class TouchpointLifecycle
{
    /// <summary>The step an action takes from a status, or null when the kind or status does not allow it.</summary>
    public static TouchpointStep? Next(string kind, string status, string action)
    {
        var open = TouchpointStatuses.IsOpen(status);
        var withResident = TouchpointStatuses.IsWithResident(status);
        return action switch
        {
            TouchpointActions.See when status is TouchpointStatuses.Created or TouchpointStatuses.Delivered => new(TouchpointStatuses.Seen, "SEEN"),
            TouchpointActions.Acknowledge when kind == TouchpointKinds.Acknowledgement && withResident => new(TouchpointStatuses.Acknowledged, "ACKNOWLEDGED"),
            TouchpointActions.Dispute when kind == TouchpointKinds.Acknowledgement && withResident => new(TouchpointStatuses.Disputed, "DISPUTED"),
            TouchpointActions.Complete when kind == TouchpointKinds.Request && withResident => new(TouchpointStatuses.Actioned, "ACTIONED"),
            TouchpointActions.Decline when kind == TouchpointKinds.Request && withResident => new(TouchpointStatuses.Declined, "DECLINED"),
            TouchpointActions.Extend when kind == TouchpointKinds.Request && withResident => new(status, "EXTENSION_REQUESTED"),
            TouchpointActions.Answer when kind == TouchpointKinds.Pulse && withResident => new(TouchpointStatuses.Answered, "ANSWERED"),
            TouchpointActions.Skip when kind == TouchpointKinds.Pulse && withResident => new(TouchpointStatuses.Skipped, "SKIPPED"),
            TouchpointActions.Dismiss when (kind is TouchpointKinds.Notice or TouchpointKinds.StatusUpdate) && withResident => new(TouchpointStatuses.Closed, "DISMISSED"),
            TouchpointActions.Withdraw when open => new(TouchpointStatuses.Withdrawn, "WITHDRAWN"),
            TouchpointActions.Expire when open => new(TouchpointStatuses.Expired, "EXPIRED"),
            _ => null,
        };
    }

    /// <summary>What the resident may do now, so the client never works the rules out for itself. An extension is offered once, and only to an item that has a due date.</summary>
    public static IReadOnlyList<string> Allowed(string kind, string status, int extensionCount, bool hasDueDate) =>
        TouchpointActions.Resident
            .Where(a => Next(kind, status, a) is not null)
            .Where(a => a != TouchpointActions.Extend || (extensionCount < TouchpointParameters.MaxExtensions && hasDueDate))
            .ToList();

    /// <summary>True for something the resident is being asked to do: a request, an acknowledgement or a pulse they have not answered.</summary>
    public static bool NeedsYou(string kind, string status) =>
        (kind is TouchpointKinds.Request or TouchpointKinds.Acknowledgement or TouchpointKinds.Pulse) && TouchpointStatuses.IsWithResident(status);

    /// <summary>Not opened yet.</summary>
    public static bool IsUnseen(string status) => status is TouchpointStatuses.Created or TouchpointStatuses.Delivered;

    /// <summary>
    /// Acknowledgement rules 1, 2 and 4 (plan 4.6): the resident must confirm explicitly (no default, no pre-ticked box), and what they confirm is the exact version that was shown.
    /// Returns a message for the resident, or null when the acknowledgement may be recorded.
    /// </summary>
    public static string? CheckAcknowledge(string storedVersion, string? shownVersion, bool? confirmed)
    {
        if (confirmed != true) return "Confirm that you have read this before you acknowledge it.";
        if (!string.Equals(storedVersion, shownVersion, StringComparison.Ordinal)) return "The text changed after you opened it. Read it again, then confirm.";
        return null;
    }

    /// <summary>A reason a resident gives when they dispute or decline: trimmed, within the limits, or null when it is not acceptable.</summary>
    public static string? CleanReason(string? reason)
    {
        var text = reason?.Trim();
        return text is { Length: >= TouchpointParameters.ReasonMinLength and <= TouchpointParameters.ReasonMaxLength } ? text : null;
    }

    /// <summary>
    /// Acknowledgement rule 5: silence has a defined outcome per template (REMIND, ESCALATE, EXPIRE or NONE), never an implied yes. Returns what happens after a number of days past due.
    /// </summary>
    public static string SilenceStep(string silence, int daysPastDue)
    {
        if (daysPastDue <= 0 || silence == TouchpointSilence.None) return TouchpointSilence.None;
        return silence switch
        {
            TouchpointSilence.Escalate => daysPastDue >= TouchpointParameters.EscalateAfterDays ? TouchpointSilence.Escalate : TouchpointSilence.Remind,
            TouchpointSilence.Expire => daysPastDue >= TouchpointParameters.ExpireAfterDays ? TouchpointSilence.Expire : TouchpointSilence.Remind,
            _ => TouchpointSilence.Remind,
        };
    }

    /// <summary>True when today is one of the reminder days before the due date (the ladder is days before due, for example 7, 3, 1 and 0).</summary>
    public static bool ReminderDue(DateOnly due, DateOnly today, IReadOnlyList<int> ladder) => ladder.Contains(due.DayNumber - today.DayNumber);
}

/// <summary>What happens when a resident says nothing past the due date.</summary>
public static class TouchpointSilence
{
    public const string None = "NONE";
    public const string Remind = "REMIND";
    public const string Escalate = "ESCALATE";
    public const string Expire = "EXPIRE";

    public static readonly IReadOnlyList<string> All = [None, Remind, Escalate, Expire];
}
