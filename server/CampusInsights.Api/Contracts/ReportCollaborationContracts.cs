namespace CampusInsights.Api.Contracts;

// Report recipients and delivery, meeting packs (Phase 16 part E). Public ids and names only.

public sealed record RecipientData(Guid RecipientId, Guid ReportId, string ReportName, Guid RecipientUserId, string RecipientName, string StatusCode, string RequestedByName, DateTime RequestedAtUtc,
    string? ApprovedByName, DateTime? ApprovedAtUtc, bool CanApprove);
public sealed record RecipientListData(IReadOnlyList<RecipientData> Items);
public sealed record RecipientAddRequest(Guid? RecipientUserId);

public sealed record DeliveryData(string RecipientName, string ChannelCode, DateTime QueuedAtUtc, string StatusCode, string? FailureCode);
public sealed record DeliveryListData(IReadOnlyList<DeliveryData> Items);

public sealed record AgendaItemData(int Position, string Title, string? ViewRoute, Guid? ReportId, bool Covered = false);
public sealed record AgendaCoveredRequest(IReadOnlyList<int>? Positions);
public sealed record MeetingHeldData(DateOnly HeldOn, string HeldByName, string? Notes);
public sealed record MeetingPackData(Guid PackId, string Title, string CadenceCode, DateOnly NextMeetingDate, bool IsActive, IReadOnlyList<AgendaItemData> Items, IReadOnlyList<MeetingHeldData> Held, bool IsOwner = true, bool CanRun = true);
public sealed record MeetingPackListData(IReadOnlyList<MeetingPackData> Items);
public sealed record AgendaItemRequest(string? Title, string? ViewRoute, Guid? ReportId);
public sealed record MeetingPackRequest(string? Title, string? CadenceCode, DateOnly? NextMeetingDate, bool? IsActive, IReadOnlyList<AgendaItemRequest>? Items);
public sealed record MeetingHeldRequest(DateOnly? HeldOn, string? Notes, IReadOnlyList<Guid>? AbsentIds = null);
