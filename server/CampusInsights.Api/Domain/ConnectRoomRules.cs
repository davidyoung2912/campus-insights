namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Connect evidence room, comments and audit (CON6). Pure rules: a partner comment is a short plain note on an approved package, answered once by Campus staff; a comment with
/// no reply is waiting; an access event says that a partner role opened the room or commented, never what was read. Starting values are named constants and untuned.
/// </summary>
public static class ConnectRoomRules
{
    public const int Version = 1;

    /// <summary>A partner may have this many comments waiting for a reply on one package. A starting value, untuned.</summary>
    public const int MaxWaitingPerPackage = 3;

    /// <summary>The audit counts and lists the last this many days. A starting value, untuned.</summary>
    public const int AuditWindowDays = 30;

    /// <summary>The audit lists at most this many recent access events per agreement. A starting value, untuned.</summary>
    public const int RecentEventLimit = 20;

    public const string SidePartner = "PARTNER", SideCampus = "CAMPUS";
    public const string RoomOpened = "ROOM_OPENED", CommentAdded = "COMMENT_ADDED";

    public static string KindLabel(string kind) => kind switch { RoomOpened => "Opened the evidence room", CommentAdded => "Added a comment", _ => kind };

    public static string RoleLabel(string role) => role switch { "DIRECTOR" => "Housing director", "FACILITIES" => "Facilities representative", _ => role };

    /// <summary>A comment or a reply is required, at most 200 plain characters, with no email address or link.</summary>
    public static string? NoteProblem(string? note)
    {
        var t = note?.Trim();
        if (string.IsNullOrEmpty(t)) return "Write a short note.";
        return ConnectObligationRules.NoteProblem(t);
    }

    /// <summary>Why a partner cannot add a comment to a package now, or null.</summary>
    public static string? CommentProblem(int waitingOnThisPackage) =>
        waitingOnThisPackage >= MaxWaitingPerPackage
            ? $"{MaxWaitingPerPackage} of your comments on this package are still waiting for a reply. Wait for Campus to answer before adding another."
            : null;

    /// <summary>Why staff cannot reply to a comment, or null. One reply answers it; a reply is not itself replied to.</summary>
    public static string? ReplyProblem(string side, bool alreadyAnswered) =>
        side != SidePartner ? "Only a partner comment takes a reply."
        : alreadyAnswered ? "This comment already has a reply."
        : null;

    /// <summary>The standing of an agreement's periodic access review, in plain words.</summary>
    public static string ReviewStanding(string state, DateOnly nextReview, DateOnly today) => state switch
    {
        ConnectRules.Suspended => "Suspended by hand. No access review is running.",
        ConnectRules.Ended => "The agreement's access has ended.",
        ConnectRules.ReviewOverdue => $"The review was due {today.DayNumber - nextReview.DayNumber} days ago. Partners see nothing until it is recorded.",
        ConnectRules.ReviewDue => $"The review is due in {nextReview.DayNumber - today.DayNumber} days.",
        _ => $"The next review is in {nextReview.DayNumber - today.DayNumber} days.",
    };
}
