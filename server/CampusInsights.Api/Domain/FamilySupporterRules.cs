namespace CampusInsights.Api.Domain;

/// <summary>
/// The family supporter's pages (FAM7, docs/campus-family-personas-plan.md). Pure rules: the fixed tasks a resident may assign, the move-in progress shown without item names, the
/// supporter's own notification choices, questions to the property team and the approved answers. Everything private needs a live grant; nothing is sent. Starting values are untuned.
/// </summary>
public static class FamilySupporterRules
{
    /// <summary>The furthest ahead a task may be due, in days. A starting value, untuned.</summary>
    public const int MaxTaskDays = 180;

    public const int MinMessageLength = 10, MaxMessageLength = 300;

    /// <summary>The most questions one person may have waiting at a time. A starting value, untuned.</summary>
    public const int MaxOpenCases = 3;

    public const string Open = "OPEN", Done = "DONE";
    public const string Emergency = "SUPPORT_EMERGENCY", Service = "SUPPORT_SERVICE", Tasks = "SUPPORT_TASKS";

    public sealed record TaskChoice(string Code, string Title, string Instruction);

    public static readonly IReadOnlyList<TaskChoice> TaskChoices =
    [
        new("PLAN_TRAVEL", "Plan the journey", "Work out how you will get there and when you would need to leave."),
        new("CONFIRM_ARRIVAL", "Confirm you are coming", "Tell the resident whether you will be there on move-in day."),
        new("GATHER_SUPPLIES", "Gather permitted supplies", "Collect what the property allows you to bring, such as bedding and cleaning basics."),
        new("HELP_UNLOAD", "Help unload", "Be ready to help carry things from the loading area."),
    ];

    public static TaskChoice? FindTask(string? code) => TaskChoices.FirstOrDefault(t => t.Code == code);

    public static IReadOnlyDictionary<string, string[]> CheckAssign(string? taskCode, DateOnly? dueDate, DateOnly today)
    {
        var e = new Dictionary<string, string[]>();
        if (FindTask(taskCode) is null) e["taskCode"] = ["Choose a task from the list."];
        if (dueDate is not { } d) e["dueDate"] = ["Choose the day it is needed by."];
        else if (d < today) e["dueDate"] = ["The day cannot be in the past."];
        else if (d > today.AddDays(MaxTaskDays)) e["dueDate"] = [$"Choose a day within {MaxTaskDays} days."];
        return e;
    }

    public sealed record Category(string Code, string Title, string Explanation);

    /// <summary>What a supporter may choose to hear about. All are off until chosen.</summary>
    public static readonly IReadOnlyList<Category> Categories =
    [
        new(Emergency, "Building emergency notices", "Official emergency notices for the whole building. Not anything about the resident alone."),
        new(Service, "Building service notices", "Routine notices such as water or lift work."),
        new(Tasks, "Reminders about your tasks", "Tasks the resident gave you that are due soon or overdue."),
    ];

    public static readonly IReadOnlyList<(string Code, string Label)> Channels = [("EMAIL", "Email"), ("TEXT", "Text message"), ("PUSH", "App notification")];

    public const string DefaultChannel = "EMAIL";

    public static string ChannelLabel(string code) => Channels.FirstOrDefault(c => c.Code == code).Label ?? code;

    public static IReadOnlyDictionary<string, string[]> CheckContact(string category, bool? enabled, string? channel)
    {
        var e = new Dictionary<string, string[]>();
        if (Categories.All(c => c.Code != category)) e["category"] = ["That is not a notification you can choose about."];
        if (enabled is null) e["enabled"] = ["Say whether to turn this on or off."];
        if (Channels.All(c => c.Code != channel)) e["channel"] = ["Choose email, text message or app notification."];
        return e;
    }

    public static readonly IReadOnlyList<(string Code, string Label)> CaseTopics =
    [
        ("MOVE_IN", "Move-in day"), ("PROPERTY", "The building and area"), ("ACCESS", "My access"), ("OTHER", "Something else"),
    ];

    public static string CaseTopicLabel(string code) => CaseTopics.FirstOrDefault(t => t.Code == code).Label ?? code;

    public static IReadOnlyDictionary<string, string[]> CheckCase(string? topicCode, string? message)
    {
        var e = new Dictionary<string, string[]>();
        if (CaseTopics.All(t => t.Code != topicCode)) e["topicCode"] = ["Choose what it is about."];
        var m = message?.Trim() ?? "";
        if (m.Length < MinMessageLength || m.Length > MaxMessageLength) e["message"] = [$"Write {MinMessageLength} to {MaxMessageLength} characters."];
        else if (m.Any(c => char.IsControl(c) && c != '\n' && c != '\r')) e["message"] = ["The message cannot hold control characters."];
        else if (HasLongNumber(m)) e["message"] = ["Leave out card, account and identity numbers."];
        return e;
    }

    /// <summary>Twelve or more digits, with or without spaces or hyphens between them: a card or account number, never asked for here.</summary>
    public static bool HasLongNumber(string text)
    {
        var run = 0;
        foreach (var c in text)
        {
            if (char.IsAsciiDigit(c)) { if (++run >= 12) return true; }
            else if (c is not (' ' or '-')) run = 0;
        }
        return false;
    }

    /// <summary>A question's reference: FQ- and six characters that cannot be misread.</summary>
    public static string CaseReference(ReadOnlySpan<byte> random) => "FQ-" + ArrivalRules.PassCode(random)[3..];

    public sealed record Milestone(string Code, string Title, string State);

    /// <summary>The shared milestones: whether an arrival time is booked and how far the required checklist has got. No item is named and no lease or payment state is told apart.</summary>
    public static IReadOnlyList<Milestone> Progress(bool arrivalBooked, IReadOnlyDictionary<string, string> checklist)
    {
        var p = ReadinessRules.Progress(checklist);
        return
        [
            new("ARRIVAL", "Arrival time", arrivalBooked ? "Booked" : "Not booked yet"),
            new("CHECKLIST", "Move-in checklist", p.Total == 0 ? "Nothing to do" : p.Ready ? "Complete" : $"{p.Done} of {p.Total} steps done"),
        ];
    }

    public sealed record Answer(string Code, string Question, string Text, string Basis, bool Available);

    /// <summary>What the answers may rest on. A null list or value means the resident has not shared it.</summary>
    public sealed record Facts(
        IReadOnlyList<Milestone>? Progress, bool AppointmentShared, DateOnly? AppointmentDate, int? AppointmentMinute, int? OpenTasks,
        IReadOnlyList<string> ArrivalNotices, string AccessEnds);

    private const string Ask = "The resident has not shared this with you. They can, from Family access in Campus Living.";

    /// <summary>Fixed questions with fixed wording around one fact each, citing where it came from. There is no open question box and nothing is generated.</summary>
    public static IReadOnlyList<Answer> Answers(Facts f)
    {
        var parking = f.ArrivalNotices.Count > 0;
        return
        [
            new("ARRIVAL_INFO", "Where do I park and unload?", parking ? string.Join(" ", f.ArrivalNotices) : "The property has not posted arrival details yet.", "The property's own notices", parking),
            !f.AppointmentShared ? new("APPOINTMENT", "When is the arrival time?", Ask, "Arrival appointment (not shared)", false)
                : f.AppointmentDate is { } d && f.AppointmentMinute is { } min
                    ? new("APPOINTMENT", "When is the arrival time?", $"{d.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture)} at {min / 60:00}:{min % 60:00}.", "Shared by the resident", true)
                    : new("APPOINTMENT", "When is the arrival time?", "No arrival time has been booked yet.", "Shared by the resident", true),
            f.Progress is { } p ? new("PROGRESS", "How is the move going?", string.Join(" ", p.Select(m => $"{m.Title}: {m.State.ToLowerInvariant()}.")), "Shared by the resident", true)
                : new("PROGRESS", "How is the move going?", Ask, "Move-in progress (not shared)", false),
            f.OpenTasks is { } n ? new("TASKS", "What have I been asked to do?", n == 0 ? "Nothing is waiting for you." : $"{n} task{(n == 1 ? " is" : "s are")} waiting. Open Shared Document and Task Reminder to see {(n == 1 ? "it" : "them")}.", "Shared by the resident", true)
                : new("TASKS", "What have I been asked to do?", Ask, "Tasks you give them (not shared)", false),
            new("ACCESS", "How long can I see this?", f.AccessEnds, "Your access", true),
            new("PRIVATE", "Can I see the lease, payments or repairs?", "No. These are never shared with a family supporter.", "What is never shared", true),
        ];
    }
}
