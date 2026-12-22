namespace CampusInsights.Api.Contracts;

/// <summary>A text pass for the person at the desk. It is not a key and holds no room detail.</summary>
public sealed record FamilyArrivalPassData(string Reference, string Name, string? PropertyName, DateOnly Date, int StartMinute);

public sealed record FamilyDelegateArrivalData(
    string? PropertyName, IReadOnlyList<FamilyNoticeData> Notices, bool AppointmentShared, FamilyAppointmentData? Appointment, FamilyArrivalPassData? Pass, string Note);

/// <summary>State is OPEN, RELEASED or EXPIRED. The code is present only while open.</summary>
public sealed record FamilyPickupData(Guid Id, string ItemLabel, string? Code, string State, DateTime ExpiresAtUtc, DateTime? ReleasedAtUtc);

public sealed record FamilyPickupsData(bool Shared, IReadOnlyList<FamilyPickupData> Pickups, string Note);

public sealed record FamilyStatusFieldData(string Code, string Label, bool Shared, string Value, DateTime? UpdatedAtUtc);

public sealed record FamilyStatusData(IReadOnlyList<FamilyStatusFieldData> Fields, string Note);

public sealed record FamilyDelayData(string ReasonLabel, DateOnly ExpectedDate, int ExpectedMinute, DateTime ReportedAtUtc);

public sealed record FamilyDelayReasonData(string Code, string Label);

public sealed record FamilyDelayViewData(bool Shared, IReadOnlyList<FamilyDelayReasonData> Reasons, FamilyDelayData? Current, DateOnly Today, int MaxDays, string Note);

public sealed record ReportFamilyDelayRequest(string? ReasonCode, DateOnly? ExpectedDate, int? ExpectedMinute);

public sealed record FamilyReceiptEntryData(string Text, DateTime AtUtc);

public sealed record FamilyReceiptData(IReadOnlyList<FamilyReceiptEntryData> Entries, string Note);

/// <summary>The person's own contact number. The code is shown here because nothing is sent.</summary>
public sealed record FamilyVerificationData(string? Phone, DateTime? VerifiedAtUtc, string? PendingPhone, string? ShownCode, DateTime? CodeExpiresAtUtc, string Note);

public sealed record StartFamilyVerificationRequest(string? Phone);

public sealed record ConfirmFamilyVerificationRequest(string? Code);

public sealed record FamilyContactNoticeData(
    IReadOnlyList<FamilyContactCategoryData> Categories, IReadOnlyList<FamilyChannelData> Channels, IReadOnlyList<FamilyNoticeData> Notices, string Note);

public sealed record FamilyPickupItemData(string Code, string Label);

/// <summary>A pickup the resident named, on their Family access page. The resident never sees the code.</summary>
public sealed record FamilyResidentPickupData(Guid Id, Guid ShareId, string ItemLabel, string State, DateTime ExpiresAtUtc);

public sealed record FamilyResidentDelayData(string Person, string ReasonLabel, DateOnly ExpectedDate, int ExpectedMinute, DateTime ReportedAtUtc);

public sealed record FamilyResidentDelegateData(
    IReadOnlyList<FamilyPickupItemData> Items, IReadOnlyList<FamilyResidentPickupData> Pickups, IReadOnlyList<FamilyResidentDelayData> Delays, string Note);

public sealed record NameFamilyPickupRequest(string? ItemCode);

/// <summary>A pickup waiting at the desk, without its code.</summary>
public sealed record DeskDelegatePickupData(Guid Id, string ItemLabel, string Delegate, string Resident, string Unit, DateTime ExpiresAtUtc);

public sealed record DeskDelegatePickupsData(IReadOnlyList<DeskDelegatePickupData> Waiting, string Note);

public sealed record ReleaseDelegatePickupRequest(string? Code);
