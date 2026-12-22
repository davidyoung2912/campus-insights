using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ILeasingProspectService
{
    Task<ProspectData> GetAsync(UserRecord user, CancellationToken ct);
    Task<VerificationStarted> StartVerificationAsync(UserRecord user, StartVerificationRequest request, CancellationToken ct);
    Task<ProspectData> ConfirmVerificationAsync(UserRecord user, ConfirmVerificationRequest request, CancellationToken ct);
    Task<ProspectData> SaveContactAsync(UserRecord user, ContactChoicesRequest request, CancellationToken ct);
    Task<ProspectData> SavePlaceAsync(UserRecord user, Guid propertyId, CancellationToken ct);
    Task<ProspectData> RemovePlaceAsync(UserRecord user, Guid propertyId, CancellationToken ct);
    Task<ProspectData> ApplyAsync(UserRecord user, ApplyRequest request, CancellationToken ct);
    Task<ProspectData> ReportAsync(UserRecord user, Guid handoffId, SimulatedReportRequest request, CancellationToken ct);
    Task<ProspectData> NotePlaceAsync(UserRecord user, Guid propertyId, SavedNoteRequest request, CancellationToken ct);
    Task<ProspectData> SavePreferencesAsync(UserRecord user, ProspectPreferencesRequest request, CancellationToken ct);
    Task<ProspectData> ForgetAsync(UserRecord user, CancellationToken ct);
    Task<ProspectTourList> ToursAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// LSG5. A prospect reads and changes only their own rows (the token is the key). Verification is simulated: the code is shown, nothing is sent, and only a hash is kept. Saving a place,
/// contact choices and the hand-off need a verified email; the hand-off also needs choices saved under the current consent wording. An earlier lead made with the same email is linked only
/// after that email is verified. The application system is simulated, so its status moves only when it reports; a lease report issues a Campus Living invitation that carries what is already
/// known and creates no resident account (that needs a lease and a resident record in the property's own systems). Every change is audited with codes only.
/// </summary>
public sealed class LeasingProspectService(ILeasingProspectStore store, ILeasingPublicStore publicStore, ILeasingPublicService publicPages, IAuditLog audit, IClock clock) : ILeasingProspectService
{
    private const string HandoffNote = "The application page is simulated. Screening, the lease and payment stay with their own systems, and a status appears below only when that system reports one. In this demonstration the buttons act as that system.";

    public async Task<ProspectData> GetAsync(UserRecord user, CancellationToken ct)
    {
        var profile = await store.ProfileAsync(user.Id, ct) ?? new ProspectProfileRow();
        var verified = profile.EmailVerifiedAtUtc is not null;
        // An earlier lead is linked to the person only once the address is verified: until then it is just text someone typed.
        var leads = verified ? await store.LeadsAsync(LeasingLeadRules.NormalizeEmail(user.EmailAddress), ct) : [];
        var saved = await store.SavedAsync(user.Id, ct);
        var handoff = await store.LatestHandoffAsync(user.Id, ct);
        var invitation = handoff is { StatusCode: LeasingProspectRules.LeaseSigned } ? await store.InvitationAsync(user.Id, handoff.PublicId, ct) : null;

        ProspectContactData? contact = profile.FollowUpCode is null || profile.ConsentVersion is null || profile.ConsentAtUtc is null ? null
            : new(profile.FollowUpCode, profile.PhoneText is null ? null : LeasingProspectRules.MaskPhone(profile.PhoneText), profile.PhoneVerifiedAtUtc is not null,
                profile.ConsentVersion, profile.ConsentVersion == LeasingLeadRules.ConsentVersion, profile.ConsentAtUtc.Value);
        var blocked = !verified ? "Verify your email address first."
            : contact is not { ConsentCurrent: true } ? "Save your contact choices first."
            : handoff is not null && LeasingProspectRules.IsOpen(handoff.StatusCode) ? "You already have an application handed off."
            : saved.Count == 0 ? "Save a place first, or choose one when you hand off."
            : null;
        return new ProspectData(
            user.DisplayName, LeasingLeadRules.Mask(user.EmailAddress), verified, profile.EmailVerifiedAtUtc, verified ? "Verified prospect" : "Not verified yet", contact,
            LeasingLeadRules.ConsentText, LeasingLeadRules.ConsentVersion,
            leads.Select(l => new ProspectLeadData(l.PropertyName, l.CreatedAtUtc, l.FollowUpCode, l.ConsentVersion, LeasingProspectRules.SourceLabel(l.SourceCode))).ToList(),
            saved.Select(s => new ProspectSavedData(s.PropertyId, s.PropertyName, s.SavedAtUtc, s.LabelText, s.NoteText)).ToList(), LeasingProspectRules.MaxSaved,
            handoff is null ? null : new ProspectHandoffData(handoff.PublicId, handoff.PropertyId, handoff.PropertyName, handoff.ReferenceCode, LeasingProspectRules.SourceLabel(handoff.SourceCode),
                handoff.StatusCode, LeasingProspectRules.StatusLabel(handoff.StatusCode), LeasingProspectRules.StatusNote(handoff.StatusCode), handoff.CreatedAtUtc, handoff.UpdatedAtUtc,
                LeasingProspectRules.Reports.Where(r => LeasingProspectRules.CanReport(handoff.StatusCode, r)).ToList()),
            invitation is null ? null : new ProspectInvitationData(invitation.CodeText, invitation.PropertyName, invitation.IssuedAtUtc,
                "Campus Living will recognise this code when the property team connects your lease to your resident account. You do not enter your details again. The demonstration creates no resident account from it.",
                LeasingProspectRules.InvitationCarries),
            blocked is null, blocked, HandoffNote,
            new ProspectPreferencesData(profile.MarketingOptIn, profile.MarketingAtUtc, profile.PreferredTermCode, LeasingDiscoveryRules.RetentionNote));
    }

    public async Task<VerificationStarted> StartVerificationAsync(UserRecord user, StartVerificationRequest request, CancellationToken ct)
    {
        var errors = LeasingProspectRules.CheckStart(request.Channel, request.Phone);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var channel = request.Channel!;
        var target = channel == LeasingProspectRules.Email ? LeasingLeadRules.NormalizeEmail(user.EmailAddress) : request.Phone!.Trim();
        var masked = channel == LeasingProspectRules.Email ? LeasingLeadRules.Mask(target) : LeasingProspectRules.MaskPhone(target);
        var code = LeasingProspectRules.NewCode();
        var now = clock.UtcNow;
        var expires = now.Add(LeasingProspectRules.CodeLife);
        if (!await store.StartVerificationAsync(user.Id, channel, target, LeasingProspectRules.HashCode(code, user.PublicId, channel), now, expires, LeasingProspectRules.StartsPerDay, ct))
            throw ApiException.RateLimited("You have asked for enough codes today. Try again tomorrow.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_VERIFY_STARTED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { channel }, ct);
        return new VerificationStarted(channel, masked, expires, LeasingProspectRules.SimulatedMessage(channel, masked, code),
            "Nothing was sent. The message is shown here because this is a demonstration. Only a one-way hash of the code is kept.");
    }

    public async Task<ProspectData> ConfirmVerificationAsync(UserRecord user, ConfirmVerificationRequest request, CancellationToken ct)
    {
        var errors = LeasingProspectRules.CheckConfirm(request.Channel, request.Code);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var outcome = await store.ConfirmAsync(user.Id, request.Channel!, LeasingProspectRules.HashCode(request.Code!, user.PublicId, request.Channel!), clock.UtcNow, LeasingProspectRules.MaxAttempts, ct);
        switch (outcome)
        {
            case ConfirmOutcome.NoCode: throw ApiException.Conflict("There is no code waiting, or it has run out. Ask for a new one.");
            case ConfirmOutcome.TooMany: throw ApiException.Conflict("Too many wrong tries for this code. Ask for a new one.");
            case ConfirmOutcome.Wrong: throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["code"] = ["That code is not right. Check the message and try again."] });
        }
        await audit.WriteAsync(user.ExternalSubject, "LEASING_VERIFIED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { channel = request.Channel }, ct);
        return await GetAsync(user, ct);
    }

    private async Task RequireVerifiedAsync(UserRecord user, CancellationToken ct)
    {
        var profile = await store.ProfileAsync(user.Id, ct);
        if (profile?.EmailVerifiedAtUtc is null) throw ApiException.Conflict("Verify your email address first.");
    }

    public async Task<ProspectData> SaveContactAsync(UserRecord user, ContactChoicesRequest request, CancellationToken ct)
    {
        var errors = LeasingProspectRules.CheckContact(request.FollowUp, request.Phone, request.Consent, request.ConsentVersion);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await RequireVerifiedAsync(user, ct);
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        await store.SaveContactAsync(user.Id, request.FollowUp!, phone, LeasingLeadRules.ConsentVersion, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "LEASING_CONTACT_SAVED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { followUp = request.FollowUp, consent = LeasingLeadRules.ConsentVersion }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectData> SavePlaceAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        await RequireVerifiedAsync(user, ct);
        var property = await publicStore.FindPropertyAsync(propertyId, ct) ?? throw ApiException.NotFound("That property was not found.");
        if (await store.SavePlaceAsync(user.Id, property.Key, clock.UtcNow, LeasingProspectRules.MaxSaved, ct) == SaveOutcome.Full)
            throw ApiException.Conflict($"You can keep {LeasingProspectRules.MaxSaved} places. Remove one to save another.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_PLACE_SAVED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { property = propertyId }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectData> RemovePlaceAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        await store.RemovePlaceAsync(user.Id, propertyId, ct);
        await audit.WriteAsync(user.ExternalSubject, "LEASING_PLACE_REMOVED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { property = propertyId }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectData> NotePlaceAsync(UserRecord user, Guid propertyId, SavedNoteRequest request, CancellationToken ct)
    {
        var errors = LeasingDiscoveryRules.CheckPlaceNote(request.Label, request.Note);
        if (errors.Count > 0) throw ApiException.Invalid(errors: new Dictionary<string, string[]>(errors));
        await RequireVerifiedAsync(user, ct);
        var label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim();
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (!await store.NotePlaceAsync(user.Id, propertyId, label, note, ct)) throw ApiException.NotFound("You have not saved that place.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_PLACE_NOTED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { property = propertyId }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectData> SavePreferencesAsync(UserRecord user, ProspectPreferencesRequest request, CancellationToken ct)
    {
        var errors = LeasingDiscoveryRules.CheckPreferences(request.PreferredTerm);
        if (errors.Count > 0) throw ApiException.Invalid(errors: new Dictionary<string, string[]>(errors));
        var term = string.IsNullOrEmpty(request.PreferredTerm) ? null : request.PreferredTerm;
        // Opting out never waits for verification; opting in does.
        if (request.MarketingOptIn) await RequireVerifiedAsync(user, ct);
        await store.SavePreferencesAsync(user.Id, request.MarketingOptIn, term, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "LEASING_PREFERENCES_SAVED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { marketing = request.MarketingOptIn }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectData> ForgetAsync(UserRecord user, CancellationToken ct)
    {
        await store.ForgetSavedDetailsAsync(user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "LEASING_DETAILS_DELETED", "LeasingProspect", user.PublicId, AuditOutcome.Success, new { }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectTourList> ToursAsync(UserRecord user, CancellationToken ct)
    {
        // Only a verified address opens the bookings made with it: until then it is just text someone typed.
        var verified = (await store.ProfileAsync(user.Id, ct))?.EmailVerifiedAtUtc is not null;
        var tours = verified ? await publicPages.ToursForVerifiedEmailAsync(user.EmailAddress, ct) : [];
        return new ProspectTourList(verified, tours,
            verified ? "Tours booked with your verified email address. To move or cancel one, use its reference below." : "Verify your email address on the Me page to see the tours booked with it.");
    }

    public async Task<ProspectData> ApplyAsync(UserRecord user, ApplyRequest request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var profile = await store.ProfileAsync(user.Id, ct);
        if (profile?.EmailVerifiedAtUtc is null) throw ApiException.Conflict("Verify your email address first.");
        if (profile.ConsentVersion != LeasingLeadRules.ConsentVersion || profile.FollowUpCode is null) throw ApiException.Conflict("Save your contact choices first.");
        var propertyId = request.PropertyId;
        if (propertyId is null) propertyId = (await store.SavedAsync(user.Id, ct)).FirstOrDefault()?.PropertyId;
        if (propertyId is null) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["propertyId"] = ["Choose a place to apply for."] });
        var property = await publicStore.FindPropertyAsync(propertyId.Value, ct) ?? throw ApiException.NotFound("That property was not found.");
        // Where the prospect first came from is kept as a code, from the oldest lead made with the same email.
        var leads = await store.LeadsAsync(LeasingLeadRules.NormalizeEmail(user.EmailAddress), ct);
        var source = LeasingProspectRules.Attribution(leads.Select(l => (l.SourceCode, l.CreatedAtUtc)));
        var id = Guid.NewGuid();
        if (!await store.CreateHandoffAsync(user.Id, property.Key, source, id, LeasingProspectRules.Reference(id), LeasingLeadRules.ConsentVersion, now, ct))
            throw ApiException.Conflict("You already have an application handed off. Wait for its report, or withdraw it first.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_HANDOFF", "LeasingHandoff", id, AuditOutcome.Success, new { property = propertyId, source }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ProspectData> ReportAsync(UserRecord user, Guid handoffId, SimulatedReportRequest request, CancellationToken ct)
    {
        if (request.Status is null || !LeasingProspectRules.Reports.Contains(request.Status))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["status"] = ["Choose a status the application system can report."] });
        var code = request.Status == LeasingProspectRules.LeaseSigned ? LeasingProspectRules.InvitationCode(Guid.NewGuid()) : null;
        var outcome = await store.ReportAsync(user.Id, handoffId, request.Status, code, clock.UtcNow, LeasingProspectRules.CanReport, ct);
        if (outcome == ReportOutcome.NotFound) throw ApiException.NotFound("That application was not found.");
        if (outcome == ReportOutcome.NotAllowed) throw ApiException.Conflict("The application system cannot report that from where the application is now.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_HANDOFF_REPORTED", "LeasingHandoff", handoffId, AuditOutcome.Success, new { status = request.Status }, ct);
        return await GetAsync(user, ct);
    }
}
