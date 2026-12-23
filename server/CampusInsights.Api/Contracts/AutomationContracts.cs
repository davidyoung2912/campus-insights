namespace CampusInsights.Api.Contracts;

public sealed record AutomationChoiceData(string Kind, string Code, string Label);
public sealed record AutomationRoleData(string Code, string Label);
public sealed record AutomationData(Guid Id, string Title, string TriggerLabel, string ActionTitle, IReadOnlyList<string> Checklist, string NotifyRoleLabel, string State,
    string CreatedByName, string? SwitchedByName, bool CanSwitchOn, bool CanSwitchOff, string? AnalysisAddress = null);
/// <summary>One time an automation made a draft, whether it is still open or not.</summary>
public sealed record AutomationFireData(string AutomationTitle, string PropertyName, DateTime CreatedAtUtc, string State);
public sealed record AutomationDraftData(Guid Id, string AutomationTitle, string ActionTitle, IReadOnlyList<string> Checklist, string PropertyName, string SourceText, DateTime CreatedAtUtc);
public sealed record AutomationList(IReadOnlyList<AutomationData> Items, IReadOnlyList<AutomationDraftData> Drafts, IReadOnlyList<AutomationChoiceData> Triggers,
    IReadOnlyList<AutomationRoleData> Roles, bool CanManage)
{
    /// <summary>The latest drafts made, in any state, newest first.</summary>
    public IReadOnlyList<AutomationFireData> History { get; init; } = [];
}
/// <summary>A figure to watch from DataScope: codes, member keys, a limit, and the screen's address to open it again.</summary>
public sealed record AutomationWatch(string? Dataset, string? Measure, Domain.DataScope.SpecFilter[]? Filters, string? Basis, string? Direction, decimal? Threshold, string? Address);
/// <summary>With <c>Watch</c> given, the trigger kind and code are taken from it.</summary>
public sealed record AutomationRequest(string? Title, string? TriggerKind, string? TriggerCode, string? ActionTitle, IReadOnlyList<string>? Checklist, string? NotifyRole, AutomationWatch? Watch = null);
public sealed record AutomationSwitchRequest(bool On);
public sealed record AutomationDryRunData(int Days, int Times, int Properties, IReadOnlyList<string> Examples);
public sealed record AutomationUsedData(Guid ActionId);
