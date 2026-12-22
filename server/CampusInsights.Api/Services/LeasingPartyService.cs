using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using P = CampusInsights.Api.Domain.LeasingPartyRules;
using R = CampusInsights.Api.Domain.LeasingApplicationRules;

namespace CampusInsights.Api.Services;

public interface ILeasingPartyService
{
    /// <summary>What an invitee reviews. Anonymous: the token is the only thing that opens it.</summary>
    Task<PartyInvitationPreview> PreviewAsync(string token, CancellationToken ct);
    Task<AcceptPartyInvitationResult> AcceptAsync(string token, AcceptPartyInvitationRequest request, CancellationToken ct);
    Task<PartyWorkspace> GetAsync(UserRecord user, CancellationToken ct);
    Task<PartyWorkspace> StartIdentityAsync(UserRecord user, CancellationToken ct);
    Task<PartyWorkspace> ReportIdentityAsync(UserRecord user, IdentityReportRequest request, CancellationToken ct);
    Task<PartyWorkspace> SaveDetailsAsync(UserRecord user, PartyDetailsRequest request, CancellationToken ct);
    Task<PartyWorkspace> AddDocumentAsync(UserRecord user, ApplicationDocumentRequest request, CancellationToken ct);
    Task<PartyWorkspace> ReviewDocumentAsync(UserRecord user, Guid documentId, DocumentReviewRequest request, CancellationToken ct);
    Task<PartyWorkspace> SignAsync(UserRecord user, SignatureReportRequest request, CancellationToken ct);
}

/// <summary>
/// LSG11. A co-applicant or guarantor reads and changes only their own part (the token is the key): the property, where the application stands, their own identity check, documents and signature.
/// Nothing of the applicant's beyond a first name is returned. An invitation's token opens exactly one invitation and only its hash is stored. Audited with codes only.
/// </summary>
public sealed class LeasingPartyService(ILeasingPartyStore store, ILeasingApplicationStore applications, IPasswordHasher hasher, IAuditLog audit, IClock clock) : ILeasingPartyService
{
    private const string Note = "Identity check, document review and signature belong to other services. Here they are simulated: the buttons marked simulated act as them.";

    public async Task<PartyInvitationPreview> PreviewAsync(string token, CancellationToken ct)
    {
        var row = await store.FindInvitationAsync(FamilyInvitationRules.HashToken(token), ct) ?? throw ApiException.NotFound("This invitation was not found.");
        var status = P.EffectiveStatus(row.StatusCode, row.ExpiresAtUtc, clock.UtcNow);
        var masked = FamilyInvitationRules.MaskEmail(row.InviteeEmail);
        return new PartyInvitationPreview(row.KindCode, P.KindLabel(row.KindCode), row.PropertyName, row.ApplicantName, status, row.ExpiresAtUtc, masked,
            P.WillSee(row.KindCode), P.WillNotSee(), $"Nothing was sent to {masked}; this is a demonstration, so the link was given to the applicant to pass on.");
    }

    public async Task<AcceptPartyInvitationResult> AcceptAsync(string token, AcceptPartyInvitationRequest request, CancellationToken ct)
    {
        var errors = P.CheckAcceptance(request.DisplayName, request.Password, request.Confirmed);
        if (errors.Count > 0) throw ApiException.Invalid(errors: new Dictionary<string, string[]>(errors));
        var result = await store.AcceptAsync(FamilyInvitationRules.HashToken(token), request.DisplayName!.Trim(), hasher.Hash(request.Password!), clock.UtcNow, ct);
        switch (result.Outcome)
        {
            case AcceptOutcome.NotFound: throw ApiException.NotFound("This invitation was not found.");
            case AcceptOutcome.NotPending: throw ApiException.Conflict("This invitation is no longer open. Ask the person who invited you for a new one.");
            case AcceptOutcome.EmailTaken: throw ApiException.Conflict("An account already uses this email. Ask the leasing team for help.");
        }
        await audit.WriteAsync(result.Identifier!, "LEASING_PARTY_ACCEPTED", "LeasingParty", result.PublicId, AuditOutcome.Success, new { kind = result.KindCode }, ct);
        return new AcceptPartyInvitationResult(result.Identifier!, P.KindLabel(result.KindCode!), result.PropertyName!);
    }

    private sealed record Loaded(LeasingPartyRow Party, PartyApplicationRow Application, IReadOnlyList<ApplicationRequirement> Rules, IReadOnlyList<LeasingDocumentRow> Documents,
        IReadOnlyList<LeasingEventRow> Events, string Stage, bool Open, SignatureRow? Signature)
    {
        public bool Verified => Party.IdentityStateCode == R.Verified;
        public string SignatureStatus => Signature?.StatusCode ?? P.NotSigned;
    }

    private async Task<Loaded?> LoadAsync(UserRecord user, CancellationToken ct)
    {
        if (await store.CurrentPartyAsync(user.Id, ct) is not { } party) return null;
        if (await store.ApplicationForPartyAsync(party.ApplicationKey, ct) is not { } application) return null;
        var type = party.KindCode == P.Guarantor ? "WORKING" : party.ApplicantTypeCode;
        var rows = await applications.RequirementsAsync(application.PropertyKey, type, ct);
        var rules = P.PartyDocuments(party.KindCode, rows.Select(r => new ApplicationRequirement(r.RequirementCode, r.KindCode, r.TitleText, r.ExplainText, r.SourceText, r.OwnerCode, r.DueDays)).ToList());
        // A co-applicant who has not said what describes them has no document list yet.
        if (party.KindCode == P.CoApplicant && party.ApplicantTypeCode is null) rules = [];
        var events = await applications.EventsAsync(party.ApplicationKey, ct);
        var stage = events.Count > 0 ? events[0].StatusCode : R.Started;
        var open = application.HandoffStatusCode is LeasingProspectRules.HandedOff or LeasingProspectRules.InReview && stage != R.Declined;
        var signature = (await store.SignaturesAsync(party.ApplicationKey, ct)).FirstOrDefault(s => s.PartyKey == party.Key);
        return new Loaded(party, application, rules, await store.PartyDocumentsAsync(party.Key, ct), events, stage, open, signature);
    }

    private static IReadOnlyList<ApplicationChoice> Choices(IReadOnlyDictionary<string, string> map) => map.Select(x => new ApplicationChoice(x.Key, x.Value)).ToList();

    private static ApplicationOptionsData Options() => new(
        Choices(R.ApplicantTypes), [], [], [], Choices(R.Samples), R.ReplaceReasons.Select(x => new ApplicationChoice(x.Key, x.Value.Reason)).ToList(), []);

    private static IReadOnlyList<ApplicationExplanationData> Explanations() => R.Explanations.Select(x => new ApplicationExplanationData(x.Code, x.Title, x.Text)).ToList();

    public async Task<PartyWorkspace> GetAsync(UserRecord user, CancellationToken ct)
    {
        var a = await LoadAsync(user, ct);
        if (a is null)
            return new PartyWorkspace(false, "You are not on an application.", null, null, null, null, false, null, null, null, null, true, "There is no application to show.", null, false,
                [], [], [], [], false, Explanations(), R.ExplanationNote, R.TermsVersion, Options(), Note);

        var identityState = a.Party.IdentityStateCode;
        var locked = !a.Verified;
        var identity = new ApplicationIdentityData(identityState, R.IdentityLabel(identityState), R.IdentityNote(identityState), a.Open && R.CanStartIdentity(identityState),
            a.Open ? R.IdentityReports(identityState).Select(s => new ApplicationChoice(s, R.IdentityLabel(s))).ToList() : []);
        var latest = a.Documents.GroupBy(d => d.RequirementCode).ToDictionary(g => g.Key, g => g.MaxBy(d => d.VersionNumber)!.StatusCode, StringComparer.Ordinal);
        var label = P.KindLabel(a.Party.KindCode);
        var note = a.Open ? $"You are the {label.ToLowerInvariant()} on this application." : a.Stage == R.LeaseExecuted ? "The lease is signed." : "This application is closed.";

        var tasks = locked ? [] : P.PartyTasks(a.Party.KindCode, identityState, a.Party.ApplicantTypeCode, a.Rules, latest, a.SignatureStatus, a.Stage)
            .Select(t => new ApplicationTaskData(t.Requirement.Code, t.Requirement.Title, t.Requirement.Explain, t.Requirement.Source, t.Requirement.Owner, t.Status, t.Note, t.DueDate)).ToList();
        var documents = locked ? [] : a.Rules.Select(r =>
        {
            var versions = a.Documents.Where(d => d.RequirementCode == r.Code).OrderByDescending(d => d.VersionNumber).ToList();
            var canSubmit = a.Open && R.CanReview(a.Stage) && (versions.Count == 0 || versions[0].StatusCode == R.DocReplace);
            return new ApplicationDocumentData(r.Code, r.Title, canSubmit, versions.Select(d => Version(d, a)).ToList());
        }).ToList();
        var timeline = locked ? [] : a.Events.Select(e => new ApplicationEventData(e.StatusCode, R.StageLabel(e.StatusCode), e.SourceStatusText, e.SourceText == "You" ? "The applicant" : e.SourceText, e.ObservedAtUtc)).ToList();
        var signatures = locked ? (IReadOnlyList<ApplicationSignatureData>)[] :
            [new ApplicationSignatureData("You", a.SignatureStatus, P.SignatureLabel(a.SignatureStatus), a.Signature?.ReferenceCode, a.Signature?.ObservedAtUtc, true)];

        return new PartyWorkspace(true, note, a.Party.KindCode, label, a.Application.PropertyName, a.Application.ApplicantName, a.Open, locked ? null : a.Stage, locked ? null : R.StageLabel(a.Stage),
            locked ? null : a.Application.SubmittedAtUtc, identity, locked, locked ? "Check who you are to see your checklist and documents." : "", a.Party.ApplicantTypeCode,
            !locked && a.Open && a.Party.KindCode == P.CoApplicant && a.Application.SubmittedAtUtc is null,
            tasks, documents, timeline, signatures, !locked && a.Open && P.CanSign(a.Stage, a.SignatureStatus),
            Explanations(), R.ExplanationNote, R.TermsVersion, Options(), Note);
    }

    private static ApplicationDocumentVersionData Version(LeasingDocumentRow d, Loaded a)
    {
        var reason = d.ReasonCode is not null && R.ReplaceReasons.TryGetValue(d.ReasonCode, out var words) ? words : default;
        var label = d.StatusCode switch { R.DocAccepted => "Accepted", R.DocReplace => "Replacement asked for", _ => "Waiting for review" };
        return new ApplicationDocumentVersionData(d.PublicId, d.VersionNumber, R.Samples.TryGetValue(d.SampleCode, out var s) ? s : d.SampleCode, d.ReferenceCode, d.StatusCode, label,
            reason.Reason, reason.Instructions, d.SubmittedAtUtc, d.ReviewedAtUtc, a.Open && R.CanReview(a.Stage) && d.StatusCode == R.DocSubmitted);
    }

    private async Task<Loaded> RequireAsync(UserRecord user, bool verified, CancellationToken ct)
    {
        var a = await LoadAsync(user, ct) ?? throw ApiException.NotFound("You are not on an application.");
        if (!a.Open) throw ApiException.Conflict("This application is closed.");
        if (verified && !a.Verified) throw ApiException.Conflict("Check who you are first.");
        return a;
    }

    private static ApiException Moved() => ApiException.Conflict("Your application changed. Reload the page and try again.");

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });

    private Task AuditAsync(UserRecord user, string code, object detail, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LeasingParty", user.PublicId, AuditOutcome.Success, detail, ct);

    public async Task<PartyWorkspace> StartIdentityAsync(UserRecord user, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: false, ct);
        if (!R.CanStartIdentity(a.Party.IdentityStateCode)) throw ApiException.Conflict("A check is already under way or done.");
        if (!await store.SetPartyIdentityAsync(a.Party.Key, a.Party.IdentityStateCode, R.Pending, ct)) throw Moved();
        await AuditAsync(user, "LEASING_IDENTITY_STARTED", new { }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<PartyWorkspace> ReportIdentityAsync(UserRecord user, IdentityReportRequest request, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: false, ct);
        if (request.State is null || !R.IdentityReports(a.Party.IdentityStateCode).Contains(request.State)) throw Field("state", "The identity service cannot report that now.");
        if (!await store.SetPartyIdentityAsync(a.Party.Key, a.Party.IdentityStateCode, request.State, ct)) throw Moved();
        await AuditAsync(user, "LEASING_IDENTITY_REPORTED", new { state = request.State }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<PartyWorkspace> SaveDetailsAsync(UserRecord user, PartyDetailsRequest request, CancellationToken ct)
    {
        if (request.ApplicantType is null || !R.ApplicantTypes.ContainsKey(request.ApplicantType)) throw Field("applicantType", "Choose what best describes you.");
        var a = await RequireAsync(user, verified: true, ct);
        if (a.Party.KindCode != P.CoApplicant || a.Application.SubmittedAtUtc is not null) throw ApiException.Conflict("These details cannot be changed now.");
        await store.SetPartyTypeAsync(a.Party.Key, request.ApplicantType, ct);
        await AuditAsync(user, "LEASING_APPLICATION_DETAILS", new { applicantType = request.ApplicantType }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<PartyWorkspace> AddDocumentAsync(UserRecord user, ApplicationDocumentRequest request, CancellationToken ct)
    {
        if (request.SampleCode is null || !R.Samples.ContainsKey(request.SampleCode)) throw Field("sampleCode", "Choose a sample document.");
        var a = await RequireAsync(user, verified: true, ct);
        var requirement = a.Rules.FirstOrDefault(r => r.Code == request.RequirementCode) ?? throw Field("requirementCode", "That document is not on your checklist.");
        if (!R.CanReview(a.Stage)) throw ApiException.Conflict("A decision has been reported, so documents can no longer be sent.");
        var id = Guid.NewGuid();
        if (!await store.AddPartyDocumentAsync(a.Party.Key, requirement.Code, request.SampleCode, id, R.DocumentReference(id), clock.UtcNow, ct))
            throw ApiException.Conflict("That document is already waiting for review or accepted.");
        await AuditAsync(user, "LEASING_DOCUMENT_SENT", new { requirement = requirement.Code }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<PartyWorkspace> ReviewDocumentAsync(UserRecord user, Guid documentId, DocumentReviewRequest request, CancellationToken ct)
    {
        if (request.Outcome is not (R.DocAccepted or R.DocReplace)) throw Field("outcome", "Choose accepted or replacement asked for.");
        var replace = request.Outcome == R.DocReplace;
        if (replace && (request.ReasonCode is null || !R.ReplaceReasons.ContainsKey(request.ReasonCode))) throw Field("reasonCode", "Choose a reason.");
        var a = await RequireAsync(user, verified: true, ct);
        if (a.Documents.All(d => d.PublicId != documentId)) throw ApiException.NotFound("That document was not found.");
        if (!R.CanReview(a.Stage)) throw ApiException.Conflict("A decision has been reported, so documents can no longer be reviewed.");
        if (!await store.ReviewPartyDocumentAsync(a.Party.Key, documentId, request.Outcome!, replace ? request.ReasonCode : null, clock.UtcNow, ct))
            throw ApiException.Conflict("That document is not waiting for review.");
        await AuditAsync(user, "LEASING_DOCUMENT_REVIEWED", new { outcome = request.Outcome }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<PartyWorkspace> SignAsync(UserRecord user, SignatureReportRequest request, CancellationToken ct)
    {
        if (request.Outcome is not (P.Signed or P.SignatureDeclined)) throw Field("outcome", "Choose signed or declined.");
        var a = await RequireAsync(user, verified: true, ct);
        if (!P.CanSign(a.Stage, a.SignatureStatus)) throw ApiException.Conflict("There is nothing for you to sign now.");
        if (!await store.SignAsync(a.Party.ApplicationKey, a.Party.Key, request.Outcome!, P.SignatureReference(Guid.NewGuid()), clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_SIGNATURE_REPORTED", new { outcome = request.Outcome }, ct);
        return await GetAsync(user, ct);
    }
}
