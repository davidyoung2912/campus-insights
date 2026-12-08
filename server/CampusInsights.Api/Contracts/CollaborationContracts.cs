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

public sealed record ShareRecipientData(Guid UserId, string DisplayName);
public sealed record ShareRequest(Guid? UserId, string? Route, string? Note);
public sealed record ShareResultData(string RecipientName);

public sealed record ApprovalItemData(string KindCode, string Title, string Detail, string RequestedByName, DateTime RequestedAtUtc, string Route);
public sealed record ApprovalInboxData(IReadOnlyList<ApprovalItemData> Items);
