namespace CampusInsights.Api.Contracts;

public sealed record AutomationChoiceData(string Kind, string Code, string Label);
public sealed record AutomationRoleData(string Code, string Label);
public sealed record AutomationData(Guid Id, string Title, string TriggerLabel, string ActionTitle, IReadOnlyList<string> Checklist, string NotifyRoleLabel, string State,
    string CreatedByName, string? SwitchedByName, bool CanSwitchOn, bool CanSwitchOff);
public sealed record AutomationDraftData(Guid Id, string AutomationTitle, string ActionTitle, IReadOnlyList<string> Checklist, string PropertyName, string SourceText, DateTime CreatedAtUtc);
public sealed record AutomationList(IReadOnlyList<AutomationData> Items, IReadOnlyList<AutomationDraftData> Drafts, IReadOnlyList<AutomationChoiceData> Triggers,
    IReadOnlyList<AutomationRoleData> Roles, bool CanManage);
public sealed record AutomationRequest(string? Title, string? TriggerKind, string? TriggerCode, string? ActionTitle, IReadOnlyList<string>? Checklist, string? NotifyRole);
public sealed record AutomationSwitchRequest(bool On);
public sealed record AutomationDryRunData(int Days, int Times, int Properties, IReadOnlyList<string> Examples);
public sealed record AutomationUsedData(Guid ActionId);
