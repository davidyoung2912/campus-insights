namespace CampusInsights.Api.Contracts;

/// <summary>What an invitee reviews before accepting. The property is a name; the resident is not named (a code and unit are never shown to the invitee either). No key, no token.</summary>
public sealed record FamilyInvitationPreview(
    string RelationshipCode, string RelationshipName, string? PropertyName, string Status, DateTime ExpiresAtUtc, string InviteeEmailMasked,
    IReadOnlyList<string> WillSee, IReadOnlyList<string> WillNotSee, string SimulatedMessage);

public sealed record AcceptFamilyInvitationRequest(string? DisplayName, string? Password, string? VerificationCode, bool Confirmed);

/// <summary>The accepted account signs in at Campus Family with the email the invitation was sent to. Nothing is signed in by accepting.</summary>
public sealed record AcceptFamilyInvitationResult(string SignInIdentifier, string RelationshipName, string? PropertyName);

public sealed record CreateFamilyInvitationRequest(string? ResidentAccountCode, string? RelationshipCode, string? InviteeEmail);

/// <summary>Returned once, to the person who offered the invitation. The token is part of the link; nothing is emailed.</summary>
public sealed record CreatedFamilyInvitation(Guid Id, string Token, string RelativeLink, DateTime ExpiresAtUtc);

/// <summary>A row of the staff support view. The email is masked; the resident is a business code and unit, as everywhere else.</summary>
public sealed record FamilyInvitationRow(
    Guid Id, string RelationshipCode, string RelationshipName, string ResidentAccountCode, string? PropertyName, string InviteeEmailMasked,
    string Status, DateTime CreatedAtUtc, DateTime ExpiresAtUtc, DateTime? AcceptedAtUtc);
