namespace CampusInsights.Api.Contracts;

/// <summary>A floor plan as a prospect reads it: a name and its shape. Rent and open beds are in <see cref="LeasingAvailability"/> (LSG2).</summary>
public sealed record LeasingFloorPlanData(string Code, string Name, int Bedrooms, decimal Bathrooms, int BedsPerUnit, string? RoomType, IReadOnlyList<int> LeaseMonths);

public sealed record LeasingAmenityData(string Code, string Label);

/// <summary>One property in the public list. Public id, names and words only; no internal key, no revenue, no occupancy.</summary>
public sealed record PublicPropertySummary(
    Guid Id, string Name, string CampusName, string UniversityName, string MarketName, string PropertyType, string Headline, string? WalkNote, int? OpenedYear,
    IReadOnlyList<LeasingAmenityData> Amenities, IReadOnlyList<int> BedroomOptions, string AvailabilityStatus,
    decimal? FromMonthlyRate, IReadOnlyList<string> RoomTypes, IReadOnlyList<int> LeaseMonths, IReadOnlyList<string> Features);

public sealed record LeasingPropertyDetail(
    Guid Id, string Name, string CampusName, string UniversityName, string MarketName, string PropertyType, string Headline, string Summary, string? WalkNote, int? OpenedYear,
    IReadOnlyList<LeasingAmenityData> Amenities, IReadOnlyList<LeasingFloorPlanData> FloorPlans, string AvailabilityNote, LeasingAvailability Availability,
    DateOnly? ReviewedOn, IReadOnlyList<LeasingFactData> Facts, IReadOnlyList<LeasingNearbyData> Nearby, IReadOnlyList<LeasingPropertyAnswer> Answers);

/// <summary>LSG9. One published fact with its review date. A fee carries its period (ONCE or MONTHLY) and is never added into a total.</summary>
public sealed record LeasingFactData(string Topic, string TopicLabel, string Code, string Label, string Detail, decimal? Amount, string? Period, DateOnly ReviewedOn);

/// <summary>A nearby place with estimated minutes, who estimated it and when it was reviewed. No safety or quality score.</summary>
public sealed record LeasingNearbyData(string Kind, string Name, int? WalkMinutes, int? TransitMinutes, string Source, DateOnly ReviewedOn);

/// <summary>An approved answer about this property; Topic names the facts it rests on.</summary>
public sealed record LeasingPropertyAnswer(string Topic, string Question, string Answer, DateOnly ReviewedOn);

/// <summary>LSG2. One floor plan's estimate: a status always, a count only when there is a usable property count, and the published rate only when in force. Never a total cost and never a revenue assumption.</summary>
public sealed record LeasingPlanAvailability(string FloorPlanCode, string Status, string StatusLabel, int? OpenBeds, decimal? MonthlyRatePerBed, DateOnly? RateAsOf);

/// <summary>Availability for one move-in term, with the date of the property count it rests on ("as of"), a confidence label, the rent basis in words and what to do next (ASK a person, or join the WAITLIST).</summary>
public sealed record LeasingAvailability(string TermLabel, DateOnly? AsOf, string Confidence, string ConfidenceLabel, string Status, string StatusLabel, IReadOnlyList<LeasingPlanAvailability> Plans, string RateBasis, string Action);

public sealed record LeasingPublicList(IReadOnlyList<PublicPropertySummary> Properties, IReadOnlyList<LeasingAmenityData> AmenityChoices, IReadOnlyList<string> Terms, string Note);

/// <summary>A short-lived signed token for the simulated bot check, with the consent wording and its version the form must show.</summary>
public sealed record LeadChallengeData(string Token, string ConsentVersion, string ConsentText, int MinimumSeconds);

public sealed record CreateLeasingLeadRequest(
    Guid? PropertyId, string? GivenName, string? Email, string? Phone, string? FollowUp, string? MoveInTerm, bool Consent, string? ConsentVersion, string? Challenge, string? Website,
    string? CampaignCode = null, string? Variant = null);

/// <summary>What the visitor is told. A new lead and a repeat of the same email and property get the same words, so the form never says whether an address was seen before. The reference is the lead's public id, to quote to a person; the email is masked.</summary>
public sealed record LeasingLeadReceipt(Guid Reference, string PropertyName, string EmailMasked, string FollowUp, string Message);

/// <summary>LSG3. One approved answer: fixed words under a topic. NextPage names a page of the app to open next (search, property, tour or apply), never a route.</summary>
public sealed record LeasingAnswerData(string Code, string Topic, string TopicLabel, string Question, string Answer, string? NextPage);

public sealed record LeasingTopicData(string Code, string Label);

/// <summary>The approved answers with their version, the topics for a hand-off, how long a note may be, and the named place for a prospect assistant (Available is false: it is not built).</summary>
public sealed record LeasingAnswerList(string Version, IReadOnlyList<LeasingAnswerData> Answers, IReadOnlyList<LeasingTopicData> Topics, int NoteMaxLength, bool AssistantAvailable, string AssistantNote, string HandOffNote);

public sealed record CreateLeasingQuestionRequest(
    Guid? PropertyId, string? Topic, string? Note, string? GivenName, string? Email, string? Phone, string? FollowUp, bool Consent, string? ConsentVersion, string? Challenge, string? Website);

/// <summary>What the visitor is told. No reply time is promised. The reference is the question's public id; the email is masked.</summary>
public sealed record LeasingQuestionReceipt(Guid Reference, string TopicLabel, string EmailMasked, string FollowUp, string Message);
