namespace CampusInsights.Api.Contracts;

public sealed record ActionParticipantData(Guid UserId, string DisplayName, string RoleCode);
public sealed record ChecklistItemData(Guid ItemId, string Text, bool IsDone, string? DoneByName);
public sealed record ActionActivityData(DateTime AtUtc, string ByName, string ActivityCode, string? Detail);
public sealed record ActionCollaborationData(Guid ActionId, string KindCode, IReadOnlyList<ActionParticipantData> Participants, IReadOnlyList<ChecklistItemData> Checklist,
    IReadOnlyList<ActionActivityData> Activity);

public sealed record ActionKindRequest(string? KindCode);
public sealed record ParticipantRequest(Guid? UserId, string? RoleCode);
public sealed record ChecklistCreateRequest(string? Text);
public sealed record ChecklistUpdateRequest(bool? IsDone);
public sealed record EscalateRequest(string? ReasonCode);
public sealed record MentionRequest(IReadOnlyList<Guid>? UserIds);

/// <summary><c>CanSee</c> is false when the person lacks the area's permission or the property the link is about (ASK-05).</summary>
public sealed class ShareRecipientData
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool CanSee { get; set; } = true;
}
public sealed record ShareRequest(Guid? UserId, string? Route, string? Note);
public sealed record ShareResultData(string RecipientName);

public sealed record ApprovalItemData(string KindCode, string Title, string Detail, string RequestedByName, DateTime RequestedAtUtc, string Route,
    int AgeDays = 0, DateOnly? DueDate = null, string? Waiting = null);
public sealed record ApprovalInboxData(IReadOnlyList<ApprovalItemData> Items);
