namespace CampusInsights.Api.Contracts;

// The community manager's workspace (LVP6). One property at a time, from the manager's own grants. Residents are never named; a count small enough to point at a person is words, not a number.
public sealed record LivingManagerChoiceData(string Code, string Label);
public sealed record LivingManagerPropertyData(Guid Id, string Name);
public sealed record LivingManagerDirectoryData(Guid Id, string Title, string Detail, string Owner, DateOnly Effective, DateOnly Review, string State, bool ReviewDue);
public sealed record LivingManagerEventData(Guid Id, string Kind, string Title, string Place, DateOnly Date, string Time, int Going, int? Capacity, bool Cancelled);
public sealed record LivingManagerClosureData(Guid Id, DateOnly From, DateOnly To, string Reason);
public sealed record LivingManagerAmenityData(Guid Id, string Name, int Capacity, int BookingsAhead, int Waiting, int Released, IReadOnlyList<LivingManagerClosureData> Closures);
public sealed record LivingManagerRecoveryData(Guid Id, string Category, string Reason, DateOnly Opened, int DaysOpen, string State, string? Reply);
public sealed record LivingManagerLowRatingData(string Category, int Rating, string? Note, DateOnly Reported);
public sealed record LivingManagerCallbackData(Guid Id, string Topic, string Unit, string Urgency, DateTime AtUtc);
public sealed record LivingManagerPulseData(Guid Id, string Question, DateTime AtUtc, int Sent, string Answered, int? ResponsePercent, decimal? AverageRating);
public sealed record LivingManagerDutyData(Guid Id, string Title, string Place, DateOnly Due, string DueTime, string State, string? EscalationNote, string? Evidence);
public sealed record LivingManagerShiftRequestData(Guid ShiftId, string Name, DateOnly Date, string Time, string Kind, string Note, string State);
public sealed record LivingManagerHandoffData(Guid Id, string Priority, string Text, string From, string? AcknowledgedBy, bool CanAcknowledge, DateTime AtUtc);
public sealed record LivingManagerConcernData(Guid Id, string Category, string Place, string Urgency, bool Danger, DateTime AtUtc);
public sealed record LivingManagerAnnouncementData(Guid Id, string Title, string Body, string Audience, string State, DateTime AtUtc);
public sealed record LivingManagerNoticeFlagData(string Kind, string? Notice, string Note, DateTime AtUtc);
public sealed record LivingManagerBroadcastData(string Title, string State, int AudienceSize, DateTime AtUtc);
public sealed record LivingManagerLifecycleData(string Code, string Label, int DaysBefore, string Anchor, string Suppression, bool Paused, string Due);
public sealed record LivingManagerPatternData(string Source, string Label, string Count);
public sealed record LivingManagerFindingData(string Code, string Title, string Basis, string? HandedTo);
public sealed record LivingManagerActionData(Guid Id, string Label);
public sealed record LivingManagerUpdateData(Guid Id, string YouSaid, string WeDid, string Action, string State);
/// <summary>A measure in words, with its figures where it is a share. All three are absent when the words say the measure is unavailable.</summary>
public sealed record LivingManagerMeasureData(string Label, string Value, string Definition, decimal? Percent = null, int? Numerator = null, int? Denominator = null);

public sealed record LivingManagerWorkspaceData(Guid PropertyId, string PropertyName, IReadOnlyList<LivingManagerPropertyData> Properties, string StaffName, DateOnly AsOf,
    IReadOnlyList<LivingManagerDirectoryData> Directory, IReadOnlyList<LivingManagerChoiceData> EventKinds, IReadOnlyList<LivingManagerEventData> Events,
    IReadOnlyList<LivingManagerChoiceData> ClosureReasons, IReadOnlyList<LivingManagerAmenityData> Amenities,
    IReadOnlyList<LivingManagerRecoveryData> Recovery, IReadOnlyList<LivingManagerLowRatingData> LowRatings, IReadOnlyList<LivingManagerCallbackData> Callbacks,
    IReadOnlyList<LivingManagerPulseData> Pulses,
    string? AssistantName, IReadOnlyList<LivingManagerDutyData> Duties, IReadOnlyList<LivingManagerShiftRequestData> ShiftRequests, IReadOnlyList<LivingManagerHandoffData> Handoffs, IReadOnlyList<LivingManagerConcernData> Concerns,
    IReadOnlyList<LivingManagerAnnouncementData> Announcements, IReadOnlyList<LivingManagerNoticeFlagData> NoticeFlags, IReadOnlyList<LivingManagerBroadcastData> Broadcasts,
    IReadOnlyList<LivingManagerLifecycleData> Lifecycle, IReadOnlyList<LivingManagerPatternData> Patterns, IReadOnlyList<LivingManagerFindingData> Findings, IReadOnlyList<LivingManagerChoiceData> FindingOwners,
    IReadOnlyList<LivingManagerActionData> CompletedActions, IReadOnlyList<LivingManagerUpdateData> Updates, IReadOnlyList<LivingManagerMeasureData> Measures, string Note);

public sealed record AddLivingManagerEntryRequest(string? Title, string? Detail, string? Owner, DateOnly? Effective, DateOnly? Review);
public sealed record AddLivingManagerEventRequest(string? Kind, string? Title, string? Detail, string? Place, DateOnly? Date, int StartMinute, int DurationMinutes, int? Capacity);
public sealed record AddLivingManagerClosureRequest(Guid AmenityId, DateOnly? From, DateOnly? To, string? Reason);
public sealed record ReplyLivingManagerRecoveryRequest(string? Reply, bool Close);
public sealed record AddLivingManagerPulseRequest(string? Question);
public sealed record AddLivingManagerDutyRequest(string? Title, string? Purpose, string? Place, DateOnly? Due, int DueMinute, bool EvidenceRequired);
public sealed record DecideLivingManagerShiftRequest(string? Decision);
public sealed record DecideLivingManagerAnnouncementRequest(bool Approve);
public sealed record SetLivingManagerLifecycleRequest(bool Paused);
public sealed record HandLivingManagerFindingRequest(string? Owner);
public sealed record AddLivingManagerUpdateRequest(string? YouSaid, string? WeDid, Guid ActionId);
