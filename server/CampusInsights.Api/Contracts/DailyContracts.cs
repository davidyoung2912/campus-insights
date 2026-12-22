namespace CampusInsights.Api.Contracts;

/// <summary>One charge line. Amounts are money figures (fine to show); no key is carried. <see cref="Explanation"/> is a plain sentence the server writes.</summary>
public sealed record ChargeLineData(string TypeCode, string Label, DateOnly DueDate, decimal Amount, decimal Paid, decimal Open, string Status, string Explanation);

/// <summary>Due is everything open and due by today (overdue included); upcoming is open and due within the next 30 days. A stand-in hand-off, never a payment.</summary>
public sealed record BalanceData(DateOnly AsOf, decimal Due, decimal Overdue, decimal Upcoming, IReadOnlyList<ChargeLineData> Lines, string HandOffNote);

public sealed record RequestCategoryData(string Code, string Label);

public sealed record RequestStepData(string Code, string Label, bool Reached);

public sealed record RequestData(Guid Id, string Category, string CategoryLabel, string Description, string Status, DateOnly Created, DateOnly WindowFrom, DateOnly WindowTo,
    bool PermissionToEnter, bool HasPets, string? PhotoCode, int? Rating, bool FollowUp, bool CanRate, bool CanAdvance, IReadOnlyList<RequestStepData> Steps,
    string Urgency, string UrgencyLabel, string? LocationLabel, string ContactLabel, DateOnly? UpdatedOn, IReadOnlyList<RequestNoteData> Notes, bool CanClarify, bool CanReopen, RecoveryData? Recovery);
public sealed record RequestNoteData(bool FromTeam, string Kind, string Text, DateOnly Date);
public sealed record RecoveryData(string Status, string Reason, string? Reply, DateOnly Opened);
public sealed record RequestNoteRequest(string Kind, string Text);
public sealed record StillNotFixedRequest(string Reason);

/// <summary>A defect found at move-in inspection, offered as a starting point for a request. Kept apart from the request itself.</summary>
public sealed record RequestSuggestionData(string AreaCode, string AreaLabel, string Category, string Note, string? PhotoCode);

public sealed record RequestsData(IReadOnlyList<RequestData> Items, IReadOnlyList<RequestCategoryData> Categories, IReadOnlyList<InspectionPhotoData> Photos,
    IReadOnlyList<RequestSuggestionData> Suggestions, int MaxDescription, string Note,
    IReadOnlyList<RequestCategoryData> Urgencies, IReadOnlyList<RequestCategoryData> Locations, IReadOnlyList<RequestCategoryData> Contacts, string EmergencyNote, int MaxRequestNote);

public sealed record NewRequestRequest(string Category, string Description, bool PermissionToEnter, bool HasPets, string? PhotoCode, string? Urgency = null, string? Location = null, string? Contact = null);

public sealed record RateRequestRequest(int Rating, string? Note);

public sealed record PackageData(Guid Id, string Carrier, DateOnly Received, string Status, string? PickupCode, string? Shelf, int DaysWaiting, bool CollectSoon, DateOnly? PickedUp, PackageIssueData? Issue, bool CanReport);
public sealed record PackageIssueData(string Code, string Label, string Status, string? Reply);
public sealed record PackageIssueRequest(string Code, string? Note);

public sealed record PackagesData(IReadOnlyList<PackageData> Items, int Waiting, string Note, IReadOnlyList<RequestCategoryData> IssueTypes);

public sealed record GuestPassData(Guid Id, string GuestName, DateOnly VisitDate, int Nights, string Code, string Status);

public sealed record GuestsData(DateOnly Today, IReadOnlyList<GuestPassData> Items, int Active, int MaxActive, int MaxNights, int AdvanceDays, string Note);

public sealed record NewGuestRequest(string GuestName, DateOnly VisitDate, int Nights);

public sealed record AmenitySlotData(int StartMinute, int EndMinute, int Remaining, bool Mine, bool Full, bool Past, bool Waiting);

public sealed record AmenityDayData(DateOnly Date, IReadOnlyList<AmenitySlotData> Slots);

public sealed record AmenityData(Guid Id, string Code, string Label, int Capacity, IReadOnlyList<AmenityDayData> Days, string? Rules, string? Accessibility);

public sealed record AmenityBookingData(Guid Id, Guid AmenityId, string AmenityLabel, DateOnly Date, int StartMinute, int EndMinute, string Status);

public sealed record AmenitiesData(DateOnly Today, IReadOnlyList<AmenityData> Amenities, IReadOnlyList<AmenityBookingData> Bookings, int MaxUpcoming, int ReleaseMinutes, string Note, IReadOnlyList<AmenityWaitData> Waitlist, int MaxWaitlist);
public sealed record AmenityWaitData(Guid Id, Guid AmenityId, string AmenityLabel, DateOnly Date, int StartMinute, int EndMinute, bool PlaceOpen);

public sealed record AmenityBookRequest(Guid AmenityId, DateOnly Date, int StartMinute);
