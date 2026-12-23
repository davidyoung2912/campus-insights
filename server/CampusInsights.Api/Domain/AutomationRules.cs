namespace CampusInsights.Api.Domain;

/// <summary>
/// The automation builder (industry expansion V7d) composes only from listed triggers and two steps: draft an action with a checklist, and tell a role. It never creates, sends or
/// changes anything else; a person uses a draft. The limits are starting values, untuned.
/// </summary>
public static class AutomationRules
{
    public const string Exception = "EXCEPTION";
    public const string KnockOn = "KNOCKON";
    /// <summary>A figure watched from DataScope (docs/datascope-plan.md, DS9). Its code is the figure's.</summary>
    public const string Watch = "WATCH";
    public const string Draft = "DRAFT";
    public const string On = "ON";
    public const string Off = "OFF";

    public const int MaxTitle = 120;
    public const int MaxActionTitle = 160;
    public const int DryRunDays = 90;
    public const int MaxPerRun = 50;
    public const int DueDays = 7;

    public static readonly IReadOnlyList<(string Code, string Label)> Roles =
    [
        ("PROPERTY_MANAGER", "Property Manager"), ("REGIONAL_MANAGER", "Regional Manager"), ("LEASING_MANAGER", "Leasing Operations Manager"),
        ("FACILITIES", "Facilities"), ("FINANCE", "Finance"), ("ASSET_MANAGER", "Asset Manager"), ("COO", "Portfolio Operations Leader"),
    ];

    public static readonly IReadOnlyList<(string Code, string Label)> ExceptionTriggers =
    [
        ("OCCUPANCY_BELOW", "Occupancy falls below its limit"), ("PAST_DUE_ABOVE", "Past-due balances go above their limit"),
        ("OVERDUE_WORK_ORDERS_ABOVE", "Overdue work orders go above their limit"), ("TURNS_AT_RISK_ABOVE", "Turns at risk go above their limit"),
        ("PREVENTIVE_OVERDUE_ABOVE", "Preventive work falls behind"), ("DATASET_STATUS_AT_LEAST", "A data feed falls behind"),
    ];

    public static IReadOnlyList<(string Kind, string Code, string Label)> Triggers() =>
        ExceptionTriggers.Select(t => (Exception, t.Code, t.Label))
            .Concat(EarlyWarningRules.KnockOns.Select(k => (KnockOn, k.Code, k.Label))).ToList();

    public static IReadOnlyDictionary<string, string> Problems(string? title, string? kind, string? code, string? actionTitle, IReadOnlyList<string> checklist, string? role)
    {
        var e = new Dictionary<string, string>();
        if (title?.Trim() is not { Length: > 0 and <= MaxTitle }) e["title"] = $"Name it in at most {MaxTitle} characters.";
        // A watch is not chosen from the list: WatchRules checks it against the registry.
        if (kind != Watch && !Triggers().Any(t => t.Kind == kind && t.Code == code)) e["triggerCode"] = "Choose when it happens from the list.";
        if (actionTitle?.Trim() is not { Length: > 0 and <= MaxActionTitle }) e["actionTitle"] = $"Name the action in at most {MaxActionTitle} characters.";
        if (checklist.Count > CollaborationRules.MaxChecklistItems || checklist.Any(c => c.Length > CollaborationRules.MaxChecklistText))
            e["checklist"] = $"At most {CollaborationRules.MaxChecklistItems} steps of {CollaborationRules.MaxChecklistText} characters.";
        if (!Roles.Any(r => r.Code == role)) e["notifyRole"] = "Choose who is told.";
        return e;
    }

    /// <summary>Why it cannot be switched on by this person, or null.</summary>
    public static string? CannotSwitchOn(long userKey, long createdBy, string state) =>
        userKey == createdBy ? "Another person switches it on." : state == On ? "It is already on." : null;

    public static IReadOnlyList<string> Steps(string? text) => (text ?? "").Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
}
