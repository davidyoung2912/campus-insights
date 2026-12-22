namespace CampusInsights.Api.Contracts;

public sealed record SupportChoice(string Code, string Label);

/// <summary>LSG12. A prospect's share: chosen places and, optionally, one of their own tours, for a named supporter address, for a limited time.</summary>
public sealed record CreateShareRequest(string? SupporterEmail, int? Days, IReadOnlyList<Guid>? PropertyIds, bool IncludeNotes, bool IncludePlanLinks, Guid? TourReference, string? TourNotes, bool AllowCallbackLink);

public sealed record ShareNotesRequest(string? TourNotes);
public sealed record FamilyConfirmRequest(bool Confirm);
public sealed record SupporterPartyRequest(int? Attendees, string? Arrival, string? AccessNeed);
public sealed record CallbackRequest(Guid? PropertyId, string? Topic, string? Note, string? Preference, string? Phone, Guid? LinkShareId);
public sealed record SupporterPreferencesRequest(IReadOnlyList<string>? Categories, string? Channel);

public sealed record FamilyHandoverData(string Status, string StatusLabel, string Note, string? Reference);

public sealed record SharedPlaceData(Guid PropertyId, string PropertyName, string Headline, string CampusName, decimal? FromMonthlyRate, string? Label, string? Note, IReadOnlyList<string> FloorPlans);

/// <summary>The shared tour as a supporter reads it: where and when, never the student's contact details or access need.</summary>
public sealed record SharedTourData(Guid PropertyId, string PropertyName, DateOnly Date, string DayLabel, string TimeLabel, string? HostName, string Status, string MeetingNote, int PartySize);

public sealed record SupporterPartyData(int Attendees, string? Arrival, string? AccessNeed);

public sealed record SupporterShareData(
    Guid Id, string SharedBy, DateTime ExpiresAtUtc, IReadOnlyList<string> Scope, IReadOnlyList<SharedPlaceData> Places, SharedTourData? Tour, string? TourNotes, bool AllowsCallbackLink,
    SupporterPartyData? Party, FamilyHandoverData Family);

public sealed record CallbackData(Guid Id, string PropertyName, string TopicLabel, string? Note, string Preference, bool Linked, DateTime CreatedAtUtc);

public sealed record PreferenceChangeData(IReadOnlyList<string> Categories, string Channel, DateTime ChangedAtUtc);

public sealed record SupporterPreferencesData(IReadOnlyList<string> Categories, string Channel, IReadOnlyList<PreferenceChangeData> History);

/// <summary>A message that would have been sent. It is worked out when read; nothing is sent.</summary>
public sealed record SupportNoticeData(DateOnly Date, string Category, string Text, string Channel);

public sealed record SupportChoicesData(IReadOnlyList<SupportChoice> Arrivals, IReadOnlyList<SupportChoice> AccessNeeds, IReadOnlyList<SupportChoice> Topics, IReadOnlyList<SupportChoice> Categories, IReadOnlyList<SupportChoice> Channels, int NoteMaxLength);

public sealed record SupporterHomeData(IReadOnlyList<SupporterShareData> Shares, IReadOnlyList<CallbackData> Callbacks, SupporterPreferencesData Preferences, IReadOnlyList<SupportNoticeData> Notices, SupportChoicesData Choices, string Note);

public sealed record MoveInGuideData(string Arrival, string Parking, string Loading, string Services, DateOnly ReviewedOn);

public sealed record SupportPlanData(string Code, string Name, IReadOnlyList<int> LeaseMonths, decimal? MonthlyRatePerBed, DateOnly? RateAsOf);

public sealed record SupportPropertyData(Guid PropertyId, string PropertyName, IReadOnlyList<SupportPlanData> Plans, IReadOnlyList<LeasingFactData> Facts, MoveInGuideData? MoveIn, string RateBasis);

public sealed record CostLineData(string Label, decimal Amount, string Basis);

public sealed record CostEstimateData(string PropertyName, string PlanName, int Months, decimal MonthlyRatePerBed, DateOnly? RateAsOf, IReadOnlyList<CostLineData> Lines, decimal EstimateTotal, decimal? Deposit, IReadOnlyList<string> NotIncluded, string Note);

public sealed record OwnerShareData(
    Guid Id, string SupporterEmail, string Status, string StatusLabel, DateTime CreatedAtUtc, DateTime ExpiresAtUtc, IReadOnlyList<string> Scope, IReadOnlyList<string> Places, string? TourLabel, string? TourNotes,
    IReadOnlyList<DateOnly> OpenedOn, FamilyHandoverData Family);

public sealed record ShareOptionData(Guid Id, string Label);

public sealed record ProspectShareList(IReadOnlyList<OwnerShareData> Shares, IReadOnlyList<ShareOptionData> Places, IReadOnlyList<ShareOptionData> Tours, IReadOnlyList<CallbackData> Callbacks, int MaxActive, int DefaultDays, int MaxDays, string Note);
