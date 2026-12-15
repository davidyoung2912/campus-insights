namespace CampusInsights.Api.Contracts;

/// <summary>A floor plan as a prospect reads it: a name and its shape. No rent, no availability and no count of units (those are LSG2).</summary>
public sealed record LeasingFloorPlanData(string Code, string Name, int Bedrooms, decimal Bathrooms, int BedsPerUnit);

public sealed record LeasingAmenityData(string Code, string Label);

/// <summary>One property in the public list. Public id, names and words only; no internal key, no revenue, no occupancy.</summary>
public sealed record PublicPropertySummary(
    Guid Id, string Name, string CampusName, string UniversityName, string MarketName, string PropertyType, string Headline, string? WalkNote, int? OpenedYear,
    IReadOnlyList<LeasingAmenityData> Amenities, IReadOnlyList<int> BedroomOptions);

public sealed record LeasingPropertyDetail(
    Guid Id, string Name, string CampusName, string UniversityName, string MarketName, string PropertyType, string Headline, string Summary, string? WalkNote, int? OpenedYear,
    IReadOnlyList<LeasingAmenityData> Amenities, IReadOnlyList<LeasingFloorPlanData> FloorPlans, string AvailabilityNote);

public sealed record LeasingPublicList(IReadOnlyList<PublicPropertySummary> Properties, IReadOnlyList<LeasingAmenityData> AmenityChoices, IReadOnlyList<string> Terms, string Note);

/// <summary>A short-lived signed token for the simulated bot check, with the consent wording and its version the form must show.</summary>
public sealed record LeadChallengeData(string Token, string ConsentVersion, string ConsentText, int MinimumSeconds);

public sealed record CreateLeasingLeadRequest(
    Guid? PropertyId, string? GivenName, string? Email, string? Phone, string? FollowUp, string? MoveInTerm, bool Consent, string? ConsentVersion, string? Challenge, string? Website);

/// <summary>What the visitor is told. A new lead and a repeat of the same email and property get the same words, so the form never says whether an address was seen before. The reference is the lead's public id, to quote to a person; the email is masked.</summary>
public sealed record LeasingLeadReceipt(Guid Reference, string PropertyName, string EmailMasked, string FollowUp, string Message);
