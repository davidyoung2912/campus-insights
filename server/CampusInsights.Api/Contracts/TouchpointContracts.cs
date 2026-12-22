namespace CampusInsights.Api.Contracts;

/// <summary>
/// One touchpoint as the resident sees it. <see cref="Id"/> is the public id; no internal key is carried. <see cref="Allowed"/> is what the resident may do now (the server's
/// lifecycle rules), so the client offers only those buttons. <see cref="DaysToDue"/> is negative once the due date has passed.
/// </summary>
public sealed record TouchpointItemData(
    Guid Id, string TemplateCode, string Kind, string Category, string StageCode, string Title, string Body, string Status,
    DateOnly IssuedOn, DateOnly? DueOn, int? DaysToDue, bool NeedsYou, bool Unseen, IReadOnlyList<string> Allowed,
    string? Issuer, DateOnly? RelevantUntil, bool PastRelevance, Guid? ReplacedById, string? ReplacedByTitle);

/// <summary>Counts over every touchpoint, whatever filter the list used.</summary>
public sealed record TouchpointCountsData(int All, int NeedsYou, int Unseen, int Open, int Done);

public sealed record TouchpointListData(IReadOnlyList<TouchpointItemData> Items, TouchpointCountsData Counts);

/// <summary>What the bell and Home need: how many things wait for the resident, how many are unopened, and the three soonest.</summary>
public sealed record TouchpointSummaryData(int NeedsYou, int Unseen, IReadOnlyList<TouchpointItemData> Top);

/// <summary>The exact words of an acknowledgement and the version they were sent with.</summary>
public sealed record TouchpointAckData(string Code, string Version, string Title, string Text);

public sealed record TouchpointEventData(string Code, DateTime OccurredAtUtc, string Channel, string Actor);

public sealed record TouchpointDetailData(TouchpointItemData Item, TouchpointAckData? Ack, string? ResponseText, int? Rating, IReadOnlyList<TouchpointEventData> Events);

/// <summary>One answer to a touchpoint. <see cref="Action"/> is one of SEE, ACKNOWLEDGE, DISPUTE, COMPLETE, DECLINE, EXTEND, ANSWER, SKIP or DISMISS; the other fields apply to some actions only.</summary>
public sealed record TouchpointRespondRequest(string Action, string? AckVersion, bool? Confirmed, string? Reason, int? Rating);

public sealed record NotificationPrefItemData(string Category, string Channel, bool On, bool Locked);

public sealed record NotificationCategoryData(string Code, string Label, string Description, int? WeeklyCap);

public sealed record NotificationChannelData(string Code, string Label, bool Simulated);

public sealed record NotificationPrefsData(
    IReadOnlyList<NotificationPrefItemData> Preferences, int QuietStartMinute, int QuietEndMinute,
    IReadOnlyList<NotificationCategoryData> Categories, IReadOnlyList<NotificationChannelData> Channels);

public sealed record NotificationPrefItemRequest(string Category, string Channel, bool On);

public sealed record NotificationPrefsRequest(IReadOnlyList<NotificationPrefItemRequest> Preferences, int QuietStartMinute, int QuietEndMinute);

public sealed record DeliveryEntryData(Guid TouchpointId, string Title, string Category, string Channel, string Outcome, bool Simulated, DateOnly On, int Hour);

/// <summary>What would have been sent under the resident's current choices. Nothing is sent anywhere; <see cref="Note"/> says so.</summary>
public sealed record DeliveryLogData(IReadOnlyList<DeliveryEntryData> Entries, string Note);
