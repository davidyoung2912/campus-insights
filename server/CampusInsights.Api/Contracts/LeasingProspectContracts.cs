namespace CampusInsights.Api.Contracts;

public sealed record StartVerificationRequest(string? Channel, string? Phone);

/// <summary>The simulated message, shown because nothing is sent. The code is in the message and is not stored in readable form.</summary>
public sealed record VerificationStarted(string Channel, string Target, DateTime ExpiresAtUtc, string SimulatedMessage, string Note);

public sealed record ConfirmVerificationRequest(string? Channel, string? Code);

public sealed record ContactChoicesRequest(string? FollowUp, string? Phone, bool Consent, string? ConsentVersion);

public sealed record ApplyRequest(Guid? PropertyId);

/// <summary>What the simulated application system reports: IN_REVIEW, LEASE_SIGNED or WITHDRAWN.</summary>
public sealed record SimulatedReportRequest(string? Status);

public sealed record ProspectContactData(string FollowUp, string? PhoneMasked, bool PhoneVerified, string ConsentVersion, bool ConsentCurrent, DateTime ConsentAtUtc);

/// <summary>An earlier lead made with the same email, linked once the email is verified, with the choice and wording version it was made under.</summary>
public sealed record ProspectLeadData(string PropertyName, DateTime CreatedAtUtc, string FollowUp, string ConsentVersion, string SourceLabel);

public sealed record ProspectSavedData(Guid PropertyId, string PropertyName, DateTime SavedAtUtc, string? Label, string? Note);

public sealed record SavedNoteRequest(string? Label, string? Note);

/// <summary>LSG9. The optional marketing choice, apart from tour and application messages, and the preferred move-in term.</summary>
public sealed record ProspectPreferencesRequest(bool MarketingOptIn, string? PreferredTerm);

public sealed record ProspectPreferencesData(bool MarketingOptIn, DateTime? MarketingChangedAtUtc, string? PreferredTerm, string RetentionNote);

public sealed record ProspectHandoffData(
    Guid Id, Guid PropertyId, string PropertyName, string Reference, string SourceLabel, string Status, string StatusLabel, string StatusNote, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, IReadOnlyList<string> CanReport);

public sealed record ProspectInvitationData(string Code, string PropertyName, DateTime IssuedAtUtc, string Message, IReadOnlyList<string> Carries);

/// <summary>The signed-in prospect's own page. A prospect is not a resident: nothing here reads a lease or a resident record.</summary>
public sealed record ProspectData(
    string GivenName, string EmailMasked, bool EmailVerified, DateTime? EmailVerifiedAtUtc, string StatusLabel, ProspectContactData? Contact, string ConsentText, string ConsentVersion,
    IReadOnlyList<ProspectLeadData> Leads, IReadOnlyList<ProspectSavedData> Saved, int MaxSaved, ProspectHandoffData? Handoff, ProspectInvitationData? Invitation,
    bool CanApply, string? ApplyBlocked, string HandoffNote, ProspectPreferencesData Preferences);
