namespace CampusInsights.Api.Contracts;

/// <summary>A property notice or instruction. Id is a public id; Kind is ARRIVAL, PARKING, LOADING, EMERGENCY or SERVICE. No key.</summary>
public sealed record FamilyNoticeData(Guid Id, string Kind, string KindTitle, string Title, string Body, DateTime PostedUtc);

/// <summary>A move-in checklist item. Items are addressed by their code; Status is OPEN or DONE; CanComplete is decided by the server.</summary>
public sealed record FamilyChecklistItemData(string Code, string Title, string Explanation, string Status, DateTime? DoneAtUtc, bool CanComplete);

/// <summary>
/// The move-in pages for one relationship. Arrival and Checklist are empty when the relationship's pages do not include them (an emergency contact sees notices only). There is no appointment:
/// sharing it is the resident's choice and is not built.
/// </summary>
public sealed record FamilyMoveInData(
    string RelationshipCode, string RelationshipName, string? PropertyName, DateOnly AsOfDate, bool ShowArrival, bool ShowChecklist,
    IReadOnlyList<FamilyNoticeData> Arrival, IReadOnlyList<FamilyChecklistItemData> Checklist, IReadOnlyList<FamilyNoticeData> Notices, string AppointmentNote, string Contact);

public sealed record FamilyNotificationCategoryData(string Code, string Title, string Explanation, bool Enabled, bool Locked);

public sealed record FamilyDeliveryLineData(string Category, string CategoryTitle, string Text, bool Sent, string Reason);

/// <summary>The person's own notification choices for one relationship, and what would be sent under them. Nothing is delivered by the demonstration.</summary>
public sealed record FamilyNotificationsData(string RelationshipCode, IReadOnlyList<FamilyNotificationCategoryData> Categories, IReadOnlyList<FamilyDeliveryLineData> Log, string Note);

public sealed record FamilyNotificationChangeRequest(bool? Enabled);
