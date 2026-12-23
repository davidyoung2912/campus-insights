using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

public sealed record InboxData(IReadOnlyList<InboxRow> NeedsMe, IReadOnlyList<InboxRow> Waiting, IReadOnlyList<InboxRow> ComingUp, IReadOnlyList<InboxRow> Info, IReadOnlyList<InboxRow> Snoozed);
/// <summary>MYW-07: counts and titles from the same lanes, by fixed rules. Nothing is sent.</summary>
public sealed record InboxSummaryData(string KindCode, DateOnly Date, int NeedsMe, int Overdue, int Waiting, int ComingUp, int Updates, IReadOnlyList<string> First);
public sealed record CollaborationHealthData(int Days, IReadOnlyList<HealthMeasure> Measures);
public sealed record SnoozeRequest(string? SubjectType, Guid SubjectId, DateTime UntilUtc);
public sealed record RemindRequest(string? SourceCode, Guid RowId);
public sealed record RemindData(string Name);
public sealed record ReadManyRequest(IReadOnlyList<Guid>? NotificationIds);
public sealed record ReadManyData(int Read);

public sealed record CommPreferenceData(string KindCode, string ChannelCode, string ModeCode);
public sealed record CommKindData(string KindCode, string Label);
public sealed record CommMuteData(string SubjectType, Guid SubjectId);
public sealed record CommSettingsData(IReadOnlyList<CommKindData> Kinds, IReadOnlyList<string> Channels, IReadOnlyList<CommPreferenceData> Preferences, int? QuietStartMinute, int? QuietEndMinute,
    IReadOnlyList<CommMuteData> Mutes);
public sealed record CommSettingsRequest(IReadOnlyList<CommPreferenceData>? Preferences, int? QuietStartMinute, int? QuietEndMinute);
public sealed record CommMuteRequest(string? SubjectType, Guid SubjectId);

public sealed record AbsenceData(Guid AbsenceId, string CoverName, DateOnly StartDate, DateOnly EndDate, bool Cancelled);
public sealed record CoverForData(string Name, DateOnly EndDate);
public sealed record CoverPersonData(Guid UserId, string DisplayName);
public sealed record CoverData(IReadOnlyList<AbsenceData> Absences, IReadOnlyList<CoverForData> CoveringFor, IReadOnlyList<CoverPersonData> People);
public sealed record CoverRequest(Guid CoverUserId, DateOnly StartDate, DateOnly EndDate);
public sealed record CoveredItemData(string Title, string CoverName, DateTime OccurredAtUtc, string? Route);
public sealed record CoverSummaryData(IReadOnlyList<CoveredItemData> Items);

/// <summary>HUB-07: who was told, when, how and with what result. Never the message text.</summary>
public sealed record DeliveryActivityData(string Name, string EventLabel, DateTime OccurredAtUtc, string ChannelCode, string OutcomeCode, bool Simulated, string ReasonCode);
public sealed record CommMeasuresData(int Days, IReadOnlyList<CommMeasure> Measures);

public sealed record HandoffPropertyData(Guid PropertyId, string Name);
public sealed record HandoffDutyData(string DutyCode, string Label);
public sealed record HandoffOptionsData(IReadOnlyList<HandoffPropertyData> Properties, IReadOnlyList<HandoffDutyData> Duties);
public sealed record DutyHandoffRequest(Guid PropertyId, string? DutyCode, string? Text);
public sealed record DutyHandoffReturnRequest(string? Reason);
