namespace CampusInsights.Api.Contracts;

/// <summary>
/// One readiness item as the resident sees it. <see cref="Allowed"/> is what the resident may do now (the server's rules); <see cref="ReferenceCode"/> is a business code (a simulated-portal
/// receipt, a policy or guarantor reference), never a document. No internal key is carried.
/// </summary>
public sealed record ReadinessItemData(string Code, string Group, string Kind, string Label, string Why, bool Required, string Status, string? ReferenceCode, IReadOnlyList<string> Allowed);

public sealed record ReadinessGroupData(string Code, string Label, IReadOnlyList<ReadinessItemData> Items);

/// <summary>Required items done over required items. <see cref="Percent"/> is null when nothing is required, never 0.</summary>
public sealed record ReadinessProgressData(int Done, int Total, int? Percent, bool Ready);

public sealed record ReadinessData(ReadinessProgressData Progress, IReadOnlyList<ReadinessGroupData> Groups, string PortalNote);

/// <summary>One action on a readiness item: START, COMPLETE, REFERENCE or RESET. <see cref="ReferenceCode"/> applies to REFERENCE only.</summary>
public sealed record ReadinessActRequest(string Action, string? ReferenceCode);

/// <summary>A move-in slot. <see cref="Id"/> is the slot's public id, the only identifier a move-in route carries.</summary>
public sealed record ArrivalSlotData(Guid Id, DateOnly Date, int StartMinute, int EndMinute, int Capacity, int Remaining, bool Mine, bool Full);

public sealed record ArrivalBookingData(Guid SlotId, DateOnly Date, int StartMinute, int EndMinute, string PassCode, int LoadingEndMinute);

public sealed record ArrivalData(DateOnly MoveInDate, int DaysToMoveIn, DateOnly Today, int LoadingMinutes, ArrivalBookingData? Booking, IReadOnlyList<ArrivalSlotData> Slots, string PassNote);

public sealed record ArrivalBookRequest(Guid SlotId);

public sealed record InspectionAreaData(string Code, string Label, string? Condition, string? Note, string? PhotoCode);

public sealed record InspectionPhotoData(string Code, string Label);

public sealed record InspectionData(IReadOnlyList<InspectionAreaData> Areas, IReadOnlyList<InspectionPhotoData> Photos, int Answered, int Total, int Defects, bool Submitted, bool CanSubmit, string Note);

public sealed record InspectionSaveRequest(string Condition, string? Note, string? PhotoCode);
