using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilyInvitationService
{
    /// <summary>What the invitee reviews. Anonymous: the token is the only thing that opens it.</summary>
    Task<FamilyInvitationPreview> PreviewAsync(string token, CancellationToken ct);
    Task<AcceptFamilyInvitationResult> AcceptAsync(string token, AcceptFamilyInvitationRequest request, CancellationToken ct);
    Task<CreatedFamilyInvitation> CreateAsync(UserRecord by, CreateFamilyInvitationRequest request, CancellationToken ct);
    /// <summary>The staff support view. Reading it is audited.</summary>
    Task<IReadOnlyList<FamilyInvitationRow>> ListAsync(UserRecord by, CancellationToken ct);
    Task RevokeAsync(UserRecord by, Guid invitationId, CancellationToken ct);
}

/// <summary>
/// FAM1. A token opens exactly one invitation; a wrong, used, revoked or expired token answers the same way as one that never existed (404 for unknown, 409 with the state for the rest, so the
/// invitee can be told what to do). Acceptance creates the invitee's own account and the relationship in one transaction. Every staff action and every acceptance is audited, and no audit
/// record holds the token, the password or an internal key.
/// </summary>
public sealed class FamilyInvitationService(IFamilyInvitationStore store, IPasswordHasher hasher, IAuditLog audit, IClock clock) : IFamilyInvitationService
{
    public async Task<FamilyInvitationPreview> PreviewAsync(string token, CancellationToken ct)
    {
        var row = await store.FindAsync(FamilyInvitationRules.HashToken(token), ct) ?? throw ApiException.NotFound("This invitation was not found.");
        var rule = ConstituentCatalog.Find("family", row.RelationshipCode) ?? throw ApiException.NotFound("This invitation was not found.");
        var status = FamilyInvitationRules.EffectiveStatus(row.Status, row.ExpiresAtUtc, clock.UtcNow);
        return new FamilyInvitationPreview(row.RelationshipCode, rule.Name, row.PropertyName, status, row.ExpiresAtUtc, FamilyInvitationRules.MaskEmail(row.InviteeEmail),
            [.. FamilyInvitationRules.WillSee(row.RelationshipCode), .. FamilySharingRules.Topics.Where(t => (row.TopicCodes ?? "").Split(',').Contains(t.Code)).Select(t => "Shared with you: " + t.Label)],
            FamilyInvitationRules.WillNotSee(),
            $"Simulated message to {FamilyInvitationRules.MaskEmail(row.InviteeEmail)}: your Campus Family code is {FamilyInvitationRules.DemoVerificationCode}. Nothing was sent; this is a demonstration.");
    }

    public async Task<AcceptFamilyInvitationResult> AcceptAsync(string token, AcceptFamilyInvitationRequest request, CancellationToken ct)
    {
        var errors = FamilyInvitationRules.CheckAcceptance(request.DisplayName, request.Password, request.VerificationCode, request.Confirmed);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var hash = FamilyInvitationRules.HashToken(token);
        var found = await store.FindAsync(hash, ct) ?? throw ApiException.NotFound("This invitation was not found.");
        var result = await store.AcceptAsync(hash, request.DisplayName!.Trim(), hasher.Hash(request.Password!), clock.UtcNow, ct);
        switch (result.Outcome)
        {
            case AcceptOutcome.NotFound: throw ApiException.NotFound("This invitation was not found.");
            case AcceptOutcome.NotPending: throw ApiException.Conflict("This invitation is no longer open. Ask the property team for a new one.");
            case AcceptOutcome.EmailTaken: throw ApiException.Conflict("An account already uses this email. Sign in instead, or ask the property team for help.");
        }
        await audit.WriteAsync(result.Identifier!, "FAMILY_INVITATION_ACCEPTED", "Invitation", found.PublicId, AuditOutcome.Success, new { relationship = result.RelationshipCode }, ct);
        var rule = ConstituentCatalog.Find("family", result.RelationshipCode!)!;
        return new AcceptFamilyInvitationResult(result.Identifier!, rule.Name, result.PropertyName);
    }

    public async Task<CreatedFamilyInvitation> CreateAsync(UserRecord by, CreateFamilyInvitationRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.ResidentAccountCode)) errors["residentAccountCode"] = ["Enter the resident's account code."];
        if (!FamilyInvitationRules.CanInvite(request.RelationshipCode)) errors["relationshipCode"] = ["Choose a guarantor, an authorized payer or an emergency contact."];
        if (!FamilyInvitationRules.LooksLikeEmail(request.InviteeEmail)) errors["inviteeEmail"] = ["Enter a valid email address."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var token = FamilyInvitationRules.NewToken();
        var expires = FamilyInvitationRules.ExpiryFrom(clock.UtcNow);
        var made = await store.CreateAsync(by.Id, request.ResidentAccountCode!.Trim(), request.RelationshipCode!, request.InviteeEmail!, FamilyInvitationRules.HashToken(token), expires, ct);
        if (!made.ResidentFound) throw ApiException.NotFound("No resident with that account code has a Campus Living profile.");
        if (made.Duplicate) throw ApiException.Conflict("A pending invitation for this person and relationship already exists.");
        await audit.WriteAsync(by.ExternalSubject, "FAMILY_INVITATION_CREATED", "Invitation", made.PublicId, AuditOutcome.Success, new { relationship = request.RelationshipCode }, ct);
        return new CreatedFamilyInvitation(made.PublicId!.Value, token, "/family/invite/" + token, expires);
    }

    public async Task<IReadOnlyList<FamilyInvitationRow>> ListAsync(UserRecord by, CancellationToken ct)
    {
        var rows = await store.ListAsync(ct);
        await audit.WriteAsync(by.ExternalSubject, "FAMILY_INVITATIONS_VIEWED", "Invitation", null, AuditOutcome.Success, new { count = rows.Count }, ct);
        var now = clock.UtcNow;
        return rows.Select(r => new FamilyInvitationRow(r.PublicId, r.RelationshipCode, ConstituentCatalog.Find("family", r.RelationshipCode)?.Name ?? r.RelationshipCode,
            r.ResidentAccountCode, r.PropertyName, FamilyInvitationRules.MaskEmail(r.InviteeEmail), FamilyInvitationRules.EffectiveStatus(r.Status, r.ExpiresAtUtc, now),
            r.CreatedAtUtc, r.ExpiresAtUtc, r.AcceptedAtUtc)).ToList();
    }

    public async Task RevokeAsync(UserRecord by, Guid invitationId, CancellationToken ct)
    {
        var outcome = await store.RevokeAsync(invitationId, clock.UtcNow, ct);
        if (outcome == RevokeOutcome.NotFound) throw ApiException.NotFound();
        if (outcome == RevokeOutcome.Nothing) throw ApiException.Conflict("There is nothing to revoke: the invitation has already ended.");
        await audit.WriteAsync(by.ExternalSubject, outcome == RevokeOutcome.InvitationRevoked ? "FAMILY_INVITATION_REVOKED" : "FAMILY_RELATIONSHIP_REVOKED", "Invitation", invitationId, AuditOutcome.Success, null, ct);
    }
}
