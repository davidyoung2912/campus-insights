using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The briefing on Home (Winston everywhere, X4). Rules, not a model: each item is one sentence from data the person can already see, with the rule that raised it, so nothing here
/// claims a cause. Starting values are named constants and UNTUNED.
/// </summary>
public static class WinstonBriefingParameters
{
    public const int MaxItems = 5;
    /// <summary>Actions due within this many days (after today) are "due soon".</summary>
    public const int DueSoonDays = 3;
    /// <summary>How many open exceptions of each of the two top severities get their own item.</summary>
    public const int ExceptionItemsPerSeverity = 2;
    public const int MaxTitleChars = 80;
}

public static class BriefingKinds
{
    public const string CreateAction = "CREATE_ACTION";
}

/// <summary>An item of the briefing. <c>Code</c> is stable while the situation is the same (so a dismissal holds) and changes when it changes (so it comes back). Ids are public GUIDs.</summary>
public sealed record BriefingItem(string Code, string Severity, string Text, string Rule, string? Route, string? Proposal = null, Guid? ExceptionId = null, Guid? PropertyId = null, string? Subject = null);

public static class WinstonBriefingRules
{
    private static string Short(string s)
    {
        var clean = new string(s.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return clean.Length > WinstonBriefingParameters.MaxTitleChars ? clean[..WinstonBriefingParameters.MaxTitleChars] + "…" : clean;
    }

    /// <summary>
    /// Critical then high exceptions, overdue actions, then actions due soon, at most <see cref="WinstonBriefingParameters.MaxItems"/>. <paramref name="critical"/> and <paramref name="high"/> are the
    /// person's open exceptions of that severity, already scoped; <paramref name="myActions"/> are the actions assigned to them. A finished action never counts.
    /// </summary>
    public static IReadOnlyList<BriefingItem> Build(IReadOnlyList<ExceptionSummary> critical, IReadOnlyList<ExceptionSummary> high, IReadOnlyList<ActionItem> myActions, DateOnly today, bool canCreateAction)
    {
        var items = new List<BriefingItem>();
        string? Proposal() => canCreateAction ? BriefingKinds.CreateAction : null;

        BriefingItem Exception(ExceptionSummary e, string label, string rule) =>
            new($"EXCEPTION:{e.ExceptionId}", label == "Critical" ? "CRITICAL" : "HIGH", $"{label}: {Short(e.Title)}{(e.PropertyName is null ? "" : $" at {Short(e.PropertyName)}")}.", rule,
                $"/work/exceptions/{e.ExceptionId}", Proposal(), e.ExceptionId, e.PropertyId, Short(e.Title));

        items.AddRange(critical.Take(WinstonBriefingParameters.ExceptionItemsPerSeverity).Select(e => Exception(e, "Critical", "An open exception rated CRITICAL in your scope.")));
        items.AddRange(high.Take(WinstonBriefingParameters.ExceptionItemsPerSeverity).Select(e => Exception(e, "High", "An open exception rated HIGH in your scope.")));

        var live = myActions.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).ToList();
        var overdue = live.Where(a => a.DueDate is { } d && d < today).OrderBy(a => a.DueDate).ToList();
        if (overdue.Count > 0)
        {
            var oldest = overdue[0];
            items.Add(new BriefingItem($"ACTIONS_OVERDUE:{overdue.Count}", "HIGH",
                overdue.Count == 1 ? $"One of your actions is overdue: \"{Short(oldest.Title)}\", due {oldest.DueDate:yyyy-MM-dd}." : $"{overdue.Count} of your actions are overdue; the oldest is \"{Short(oldest.Title)}\", due {oldest.DueDate:yyyy-MM-dd}.",
                "An action assigned to you with a due date before today that is not completed.", overdue.Count == 1 ? $"/work/actions/{oldest.ActionId}" : "/work?tab=actions&view=mine"));
        }
        var soon = live.Where(a => a.DueDate is { } d && d >= today && d <= today.AddDays(WinstonBriefingParameters.DueSoonDays)).OrderBy(a => a.DueDate).ToList();
        if (soon.Count > 0)
            items.Add(new BriefingItem($"ACTIONS_DUE_SOON:{soon.Count}", "MEDIUM",
                soon.Count == 1 ? $"One of your actions is due by {soon[0].DueDate:yyyy-MM-dd}: \"{Short(soon[0].Title)}\"." : $"{soon.Count} of your actions are due within {WinstonBriefingParameters.DueSoonDays} days; the first is \"{Short(soon[0].Title)}\".",
                $"An action assigned to you due within {WinstonBriefingParameters.DueSoonDays} days.", soon.Count == 1 ? $"/work/actions/{soon[0].ActionId}" : "/work?tab=actions&view=mine"));

        return items.Take(WinstonBriefingParameters.MaxItems).ToList();
    }
}
