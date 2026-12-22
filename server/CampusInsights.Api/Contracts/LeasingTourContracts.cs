namespace CampusInsights.Api.Contracts;

/// <summary>One bookable staffed tour time. Date and start time identify it; there is no slot id. PlacesLeft is how many more tours may start then.</summary>
public sealed record TourSlotData(DateOnly Date, string DayLabel, string StartTime, string TimeLabel, int PlacesLeft);

public sealed record TourOffer(Guid PropertyId, string PropertyName, IReadOnlyList<TourSlotData> Slots, int Minutes, string Note, string FallbackNote);

public sealed record CreateTourRequest(
    Guid? PropertyId, DateOnly? SlotDate, string? StartTime, string? GivenName, string? Email, string? Phone, string? FollowUp, bool Consent, string? ConsentVersion, string? Challenge, string? Website,
    int? PartySize = null, string? AccessNeed = null);

/// <summary>The reference and the email address it was made with are what open a booking again.</summary>
public sealed record TourEmailRequest(string? Email);

public sealed record RescheduleTourRequest(string? Email, DateOnly? SlotDate, string? StartTime);

public sealed record TourReminderData(string When, string How);

/// <summary>A booking as its owner sees it. Status is BOOKED, CANCELLED, ATTENDED, NO_SHOW or PAST. Reminders are what would be sent; nothing is sent.</summary>
public sealed record TourBookingData(
    Guid Reference, Guid PropertyId, string PropertyName, DateOnly SlotDate, string DayLabel, string StartTime, string TimeLabel, int Minutes, string Status, string StatusLabel, bool CanChange,
    int ReschedulesLeft, string EmailMasked, string FollowUp, IReadOnlyList<TourReminderData> Reminders, string ReminderNote, string Message,
    int PartySize, string? AccessNeed, string? HostName);

/// <summary>LSG9. A verified prospect's own tour bookings, those made with their account's email address.</summary>
public sealed record ProspectTourList(bool Verified, IReadOnlyList<TourBookingData> Tours, string Note);
