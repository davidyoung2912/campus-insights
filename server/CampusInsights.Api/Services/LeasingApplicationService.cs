using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using P = CampusInsights.Api.Domain.LeasingPartyRules;
using R = CampusInsights.Api.Domain.LeasingApplicationRules;

namespace CampusInsights.Api.Services;

public interface ILeasingApplicationService
{
    Task<ApplicantWorkspace> GetAsync(UserRecord user, CancellationToken ct);
    Task<ApplicantWorkspace> SaveDetailsAsync(UserRecord user, ApplicationDetailsRequest request, CancellationToken ct);
    Task<ApplicantWorkspace> StartIdentityAsync(UserRecord user, CancellationToken ct);
    Task<ApplicantWorkspace> ReportIdentityAsync(UserRecord user, IdentityReportRequest request, CancellationToken ct);
    Task<ApplicantWorkspace> AddDocumentAsync(UserRecord user, ApplicationDocumentRequest request, CancellationToken ct);
    Task<ApplicantWorkspace> ReviewDocumentAsync(UserRecord user, Guid documentId, DocumentReviewRequest request, CancellationToken ct);
    Task<ApplicantWorkspace> SubmitAsync(UserRecord user, CancellationToken ct);
    Task<ApplicantWorkspace> ReportStatusAsync(UserRecord user, ApplicationStatusRequest request, CancellationToken ct);
    Task<ApplicantWorkspace> AskAsync(UserRecord user, ApplicationQuestionRequest request, CancellationToken ct);
    Task<CreatedPartyInvitation> InviteAsync(UserRecord user, PartyInviteRequest request, CancellationToken ct);
    Task<ApplicantWorkspace> RemovePartyAsync(UserRecord user, Guid partyId, CancellationToken ct);
    Task<ApplicantWorkspace> PayAsync(UserRecord user, string feeCode, CancellationToken ct);
    Task<ApplicantWorkspace> SignAsync(UserRecord user, SignatureReportRequest request, CancellationToken ct);
}

/// <summary>
/// LSG10. An applicant reads and changes only their own application (the token is the key). Nothing private is returned until the simulated identity check says VERIFIED, and no write but the
/// identity check and a question is accepted before then. The identity service, the property's document review and the application system are simulated by the report calls. Audited with codes only.
/// </summary>
public sealed class LeasingApplicationService(ILeasingApplicationStore store, ILeasingPartyStore partyStore, ILeasingProspectStore prospects, IAuditLog audit, IClock clock) : ILeasingApplicationService
{
    private const string IdentitySource = "Identity service (simulated)";
    private const string PropertySource = "Property leasing team (simulated)";
    private const string SystemSource = "Application system (simulated)";
    private const string Applicant = "You";

    private sealed record Party(LeasingPartyRow Row, string Status, bool Ready, int Done, int Steps);

    private sealed record Loaded(ApplicationRow Row, IReadOnlyList<RequirementRow> Requirements, IReadOnlyList<LeasingDocumentRow> Documents, IReadOnlyList<LeasingEventRow> Events, ApplicationFacts Facts)
    {
        public IReadOnlyList<Party> Parties { get; init; } = [];
        public IReadOnlyList<FeeRow> Fees { get; init; } = [];
        public IReadOnlyList<PaymentRow> Payments { get; init; } = [];
        public IReadOnlyList<SignatureRow> Signatures { get; init; } = [];
        public string? LeaseBlocked { get; init; }
        public IReadOnlyList<ApplicationRequirement> Rules { get; } = LeasingApplicationService.Rules(Requirements);
    }

    private async Task<Loaded?> LoadAsync(UserRecord user, CancellationToken ct)
    {
        var row = await store.CurrentAsync(user.Id, ct);
        if (row is null) return null;
        var requirements = await store.RequirementsAsync(row.PropertyKey, row.ApplicantTypeCode, ct);
        var documents = await store.DocumentsAsync(row.Key, ct);
        var events = await store.EventsAsync(row.Key, ct);
        var latest = Latest(documents);
        var stage = events.Count > 0 ? events[0].StatusCode : R.Started;
        var open = row.HandoffStatusCode is LeasingProspectRules.HandedOff or LeasingProspectRules.InReview && stage != R.Declined;
        var facts = new ApplicationFacts(row.ApplicantTypeCode, row.TermCode, row.RoomPreferenceCode, row.LeaseMonths, row.FirstTimeRenter, row.IdentityStateCode, row.CreatedAtUtc,
            row.SubmittedAtUtc, stage, open, latest);

        var parties = new List<Party>();
        foreach (var p in await partyStore.PartiesAsync(row.Key, ct))
        {
            var status = P.EffectiveStatus(p.StatusCode, p.ExpiresAtUtc, clock.UtcNow);
            if (status != P.Accepted) { parties.Add(new Party(p, status, false, 0, 0)); continue; }
            var type = p.KindCode == P.Guarantor ? "WORKING" : p.ApplicantTypeCode;
            var rules = P.PartyDocuments(p.KindCode, Rules(await store.RequirementsAsync(row.PropertyKey, type, ct)));
            var sent = Latest(await partyStore.PartyDocumentsAsync(p.Key, ct));
            var tasks = P.PartyTasks(p.KindCode, p.IdentityStateCode, p.ApplicantTypeCode, rules, sent, P.NotSigned, stage).Where(t => t.Requirement.Code != "SIGNATURE").ToList();
            parties.Add(new Party(p, status, P.PartyReady(p.KindCode, p.IdentityStateCode, p.ApplicantTypeCode, rules, sent), tasks.Count(t => t.Status == R.Completed), tasks.Count));
        }
        var fees = await partyStore.FeesAsync(row.PropertyKey, ct);
        var payments = await partyStore.PaymentsAsync(row.Key, ct);
        var signatures = await partyStore.SignaturesAsync(row.Key, ct);
        string FeeStateOf(string code) => P.FeeState(code, payments.Any(x => x.FeeCode == code), R.DetailsDone(facts), stage);
        var mine = signatures.FirstOrDefault(s => s.PartyKey is null)?.StatusCode ?? P.NotSigned;
        var guarantor = parties.FirstOrDefault(p => p.Row.KindCode == P.Guarantor);
        var waiting = parties.FirstOrDefault(p => p.Row.KindCode == P.CoApplicant && p.Status != P.Expired && !p.Ready);
        facts = facts with
        {
            FeeState = fees.Any(f => f.FeeCode == P.ApplicationFee) ? FeeStateOf(P.ApplicationFee) : null,
            PartyWaiting = waiting is null ? null : waiting.Status == P.Pending
                ? "Your co-applicant has not accepted yet. Wait, or withdraw the invitation." : "Your co-applicant has not finished their part.",
            GuarantorInvited = guarantor is not null && guarantor.Status != P.Expired,
            GuarantorReady = guarantor?.Ready == true,
            Signature = mine,
        };
        var accepted = parties.Where(p => p.Status == P.Accepted).ToList();
        var signers = accepted.Select(p => new SignerState(P.KindLabel(p.Row.KindCode), signatures.FirstOrDefault(s => s.PartyKey == p.Row.Key)?.StatusCode ?? P.NotSigned))
            .Prepend(new SignerState("You", mine)).ToList();
        var blockedLease = P.LeaseBlocked(Rules(requirements).Any(r => r.Kind == "GUARANTOR"), accepted.Any(p => p.Row.KindCode == P.Guarantor && p.Ready), accepted.All(p => p.Ready),
            parties.Any(p => p.Status == P.Pending), signers, fees.Any(f => f.FeeCode == P.SecurityDeposit) && !payments.Any(x => x.FeeCode == P.SecurityDeposit));
        return new Loaded(row, requirements, documents, events, facts) { Parties = parties, Fees = fees, Payments = payments, Signatures = signatures, LeaseBlocked = blockedLease };
    }

    private static IReadOnlyList<ApplicationRequirement> Rules(IReadOnlyList<RequirementRow> rows) =>
        rows.Select(r => new ApplicationRequirement(r.RequirementCode, r.KindCode, r.TitleText, r.ExplainText, r.SourceText, r.OwnerCode, r.DueDays)).ToList();

    private static Dictionary<string, string> Latest(IReadOnlyList<LeasingDocumentRow> documents) =>
        documents.GroupBy(d => d.RequirementCode).ToDictionary(g => g.Key, g => g.MaxBy(d => d.VersionNumber)!.StatusCode, StringComparer.Ordinal);

    private static IReadOnlyList<ApplicationChoice> Choices(IReadOnlyDictionary<string, string> map) => map.Select(x => new ApplicationChoice(x.Key, x.Value)).ToList();

    private static ApplicationOptionsData Options() => new(
        Choices(R.ApplicantTypes), Choices(R.Terms), Choices(R.RoomPreferences), R.LeaseMonthChoices, Choices(R.Samples),
        R.ReplaceReasons.Select(x => new ApplicationChoice(x.Key, x.Value.Reason)).ToList(), Choices(R.QuestionTopics));

    private static IReadOnlyList<ApplicationExplanationData> Explanations() => R.Explanations.Select(x => new ApplicationExplanationData(x.Code, x.Title, x.Text)).ToList();

    public async Task<ApplicantWorkspace> GetAsync(UserRecord user, CancellationToken ct)
    {
        var emailVerified = (await prospects.ProfileAsync(user.Id, ct))?.EmailVerifiedAtUtc is not null;
        var a = await LoadAsync(user, ct);
        if (a is null)
            return new ApplicantWorkspace(false, "You have no application yet. Hand off from the Apply page and it appears here.", null, null, null, false, null, null, null, null, emailVerified,
                null, true, "There is no application to show.", null, [], [], [], [], false, null, [], Explanations(), R.ExplanationNote, R.TermsVersion, Options(), R.HandoffNote);

        var f = a.Facts;
        var locked = f.Identity != R.Verified;
        var identity = new ApplicationIdentityData(f.Identity, R.IdentityLabel(f.Identity), R.IdentityNote(f.Identity), f.Open && emailVerified && R.CanStartIdentity(f.Identity),
            f.Open ? R.IdentityReports(f.Identity).Select(s => new ApplicationChoice(s, R.IdentityLabel(s))).ToList() : []);
        var note = f.Open ? "This is your open application."
            : f.Stage == R.LeaseExecuted ? "Your lease is signed. See the move-in page." : "This application is closed. You can hand off again from the Apply page.";
        var lockedNote = !locked ? "" : emailVerified ? "Check who you are to see your checklist, documents, status and messages." : "Verify your email address on the Me page, then check who you are.";
        var messages = locked ? [] : await store.MessagesAsync(a.Row.Key, ct);

        var tasks = locked ? [] : R.Tasks(a.Rules, f)
            .Select(t => new ApplicationTaskData(t.Requirement.Code, t.Requirement.Title, t.Requirement.Explain, t.Requirement.Source, t.Requirement.Owner, t.Status, t.Note, t.DueDate)).ToList();
        var documents = locked ? [] : a.Rules.Where(r => r.Kind == R.Document).Select(r =>
        {
            var versions = a.Documents.Where(d => d.RequirementCode == r.Code).OrderByDescending(d => d.VersionNumber).ToList();
            var canSubmit = f.Open && R.CanReview(f.Stage) && (versions.Count == 0 || versions[0].StatusCode == R.DocReplace);
            return new ApplicationDocumentData(r.Code, r.Title, canSubmit, versions.Select(d => Version(d, f)).ToList());
        }).ToList();
        var timeline = locked ? [] : a.Events.Select(e => new ApplicationEventData(e.StatusCode, R.StageLabel(e.StatusCode), e.SourceStatusText, e.SourceText, e.ObservedAtUtc)).ToList();
        var blocked = locked ? null : R.SubmitBlocked(a.Rules, f);

        return new ApplicantWorkspace(true, note, a.Row.PropertyId, a.Row.PropertyName, a.Row.ReferenceCode, f.Open, locked ? null : f.Stage, locked ? null : R.StageLabel(f.Stage),
            f.StartedAtUtc, locked ? null : f.SubmittedAtUtc, emailVerified, identity, locked, lockedNote,
            locked ? null : new ApplicationDetailsData(f.ApplicantType, f.Term, f.RoomPreference, f.LeaseMonths, f.FirstTimeRenter, f.Open && f.SubmittedAtUtc is null),
            tasks, documents, timeline,
            messages.Select(m => new ApplicationMessageData(m.KindCode, KindLabel(m.KindCode), m.FromText, m.TitleText, m.BodyText, m.CreatedAtUtc)).ToList(),
            !locked && blocked is null, blocked,
            !locked && f.Open && f.SubmittedAtUtc is not null ? R.SourceReports(f.Stage, a.LeaseBlocked is null).Select(s => new ApplicationChoice(s, R.StageLabel(s))).ToList() : [],
            Explanations(), R.ExplanationNote, R.TermsVersion, Options(), R.HandoffNote)
        {
            StagesAhead = locked || !f.Open ? [] : R.Ahead(f.Stage).Select(s => new ApplicationChoice(s, R.AheadLabel(s))).ToList(),
            Parties = locked ? [] : a.Parties.Select(p => PartyData(p, f)).ToList(),
            CanInvite = locked ? [] : new[] { P.CoApplicant, P.Guarantor }
                .Where(k => P.CanInvite(k, f.Open, f.SubmittedAtUtc, f.Stage) && !a.Parties.Any(p => p.Row.KindCode == k && p.Status != P.Expired))
                .Select(k => new ApplicationChoice(k, P.KindLabel(k))).ToList(),
            Fees = locked ? [] : a.Fees.Select(x => Fee(x, a)).ToList(),
            Signatures = locked ? [] : Signatures(a),
            CanSign = !locked && f.Open && P.CanSign(f.Stage, f.Signature),
            LeaseBlocked = !locked && f.Stage == R.LeasePreparation ? a.LeaseBlocked : null,
            Transition = locked || f.Stage != R.LeaseExecuted ? null : await TransitionAsync(user, ct),
        };
    }

    private static ApplicationPartyData PartyData(Party p, ApplicationFacts f) => new(
        p.Row.PublicId, p.Row.KindCode, P.KindLabel(p.Row.KindCode), FamilyInvitationRules.MaskEmail(p.Row.InviteeEmail), p.Status,
        p.Status == P.Pending ? "Invitation not accepted yet." : p.Status == P.Expired ? "The invitation expired. Send a new one."
            : p.Ready ? "Finished their part." : $"{p.Done} of {p.Steps} steps done.",
        f.Open && P.CanRemove(p.Status, f.SubmittedAtUtc));

    private static ApplicationFeeData Fee(FeeRow x, Loaded a)
    {
        var paid = a.Payments.FirstOrDefault(p => p.FeeCode == x.FeeCode);
        var state = P.FeeState(x.FeeCode, paid is not null, R.DetailsDone(a.Facts), a.Facts.Stage);
        if (state == P.FeeDue && !a.Facts.Open) state = P.FeeNotYet;
        return new ApplicationFeeData(x.FeeCode, x.LabelText, x.DetailText, paid?.Amount ?? x.Amount, "USD", state, paid?.ReferenceCode, paid?.PaidAtUtc);
    }

    private static List<ApplicationSignatureData> Signatures(Loaded a)
    {
        ApplicationSignatureData Of(string signer, long? partyKey, bool you)
        {
            var s = a.Signatures.FirstOrDefault(x => x.PartyKey == partyKey);
            var status = s?.StatusCode ?? P.NotSigned;
            return new ApplicationSignatureData(signer, status, P.SignatureLabel(status), s?.ReferenceCode, s?.ObservedAtUtc, you);
        }
        return a.Parties.Where(p => p.Status == P.Accepted).Select(p => Of(P.KindLabel(p.Row.KindCode), p.Row.Key, false)).Prepend(Of("You", null, true)).ToList();
    }

    private async Task<ApplicationTransitionData?> TransitionAsync(UserRecord user, CancellationToken ct)
    {
        if (await prospects.LatestHandoffAsync(user.Id, ct) is not { } handoff) return null;
        if (await prospects.InvitationAsync(user.Id, handoff.PublicId, ct) is not { } invitation) return null;
        return new ApplicationTransitionData(invitation.CodeText, invitation.PropertyName, invitation.IssuedAtUtc, LeasingProspectRules.InvitationCarries,
            [
                "Keep this code. Campus Living recognises it when the property team connects your lease to your resident account.",
                "You do not enter your details again. The demonstration creates no resident account from it.",
                "A co-applicant gets their own resident account from the property's own records.",
            ]);
    }

    public async Task<CreatedPartyInvitation> InviteAsync(UserRecord user, PartyInviteRequest request, CancellationToken ct)
    {
        if (!P.IsKind(request.Kind)) throw Field("kind", "Choose a co-applicant or a guarantor.");
        if (!FamilyInvitationRules.LooksLikeEmail(request.Email)) throw Field("email", "Enter a valid email address.");
        var email = LeasingLeadRules.NormalizeEmail(request.Email!);
        if (email == LeasingLeadRules.NormalizeEmail(user.EmailAddress)) throw Field("email", "Use the other person's email address, not your own.");
        var a = await RequireAsync(user, verified: true, ct);
        if (!P.CanInvite(request.Kind!, a.Facts.Open, a.Facts.SubmittedAtUtc, a.Facts.Stage)) throw ApiException.Conflict("It is too late to add that person to this application.");
        var token = FamilyInvitationRules.NewToken();
        var id = Guid.NewGuid();
        var now = clock.UtcNow;
        var expires = now.AddDays(P.InvitationDays);
        if (!await partyStore.InviteAsync(a.Row.Key, request.Kind!, email, FamilyInvitationRules.HashToken(token), id, expires, now, ct))
            throw ApiException.Conflict($"There is already a {P.KindLabel(request.Kind!).ToLowerInvariant()} on this application.");
        await AuditAsync(user, "LEASING_PARTY_INVITED", new { kind = request.Kind }, ct);
        return new CreatedPartyInvitation(id, token, "/leasing/invite/" + token, expires);
    }

    public async Task<ApplicantWorkspace> RemovePartyAsync(UserRecord user, Guid partyId, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: true, ct);
        var party = a.Parties.FirstOrDefault(p => p.Row.PublicId == partyId) ?? throw ApiException.NotFound("That person was not found.");
        if (!P.CanRemove(party.Status == P.Expired ? P.Pending : party.Status, a.Facts.SubmittedAtUtc))
            throw ApiException.Conflict("Your application has been sent, so this person can no longer be removed here. Ask the leasing team.");
        if (!await partyStore.RemoveAsync(a.Row.Key, partyId, clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_PARTY_REMOVED", new { kind = party.Row.KindCode }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> PayAsync(UserRecord user, string feeCode, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: true, ct);
        var fee = a.Fees.FirstOrDefault(x => x.FeeCode == feeCode) ?? throw ApiException.NotFound("That fee was not found.");
        if (Fee(fee, a).State != P.FeeDue) throw ApiException.Conflict("That fee cannot be paid now.");
        var reference = P.PaymentReference(Guid.NewGuid());
        // The amount is the property's published figure: nothing in the request can change it.
        if (!await partyStore.PayAsync(a.Row.Key, fee.FeeCode, fee.Amount, reference, clock.UtcNow, ct)) throw ApiException.Conflict("That fee is already paid.");
        await AuditAsync(user, "LEASING_FEE_PAID", new { fee = fee.FeeCode }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> SignAsync(UserRecord user, SignatureReportRequest request, CancellationToken ct)
    {
        if (request.Outcome is not (P.Signed or P.SignatureDeclined)) throw Field("outcome", "Choose signed or declined.");
        var a = await RequireAsync(user, verified: true, ct);
        if (!P.CanSign(a.Facts.Stage, a.Facts.Signature)) throw ApiException.Conflict("There is nothing for you to sign now.");
        if (!await partyStore.SignAsync(a.Row.Key, null, request.Outcome!, P.SignatureReference(Guid.NewGuid()), clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_SIGNATURE_REPORTED", new { outcome = request.Outcome }, ct);
        return await GetAsync(user, ct);
    }

    private static string KindLabel(string kind) => kind switch { R.Decision => "Decision", R.Request => "Request", R.Reminder => "Reminder", R.Question => "Your question", _ => kind };

    private static ApplicationDocumentVersionData Version(LeasingDocumentRow d, ApplicationFacts f)
    {
        var reason = d.ReasonCode is not null && R.ReplaceReasons.TryGetValue(d.ReasonCode, out var words) ? words : default;
        var label = d.StatusCode switch { R.DocAccepted => "Accepted", R.DocReplace => "Replacement asked for", _ => "Waiting for review" };
        return new ApplicationDocumentVersionData(d.PublicId, d.VersionNumber, R.Samples.TryGetValue(d.SampleCode, out var s) ? s : d.SampleCode, d.ReferenceCode, d.StatusCode, label,
            reason.Reason, reason.Instructions, d.SubmittedAtUtc, d.ReviewedAtUtc, f.Open && R.CanReview(f.Stage) && d.StatusCode == R.DocSubmitted);
    }

    private async Task<Loaded> RequireAsync(UserRecord user, bool verified, CancellationToken ct)
    {
        var a = await LoadAsync(user, ct) ?? throw ApiException.NotFound("You have no application.");
        if (!a.Facts.Open) throw ApiException.Conflict("This application is closed.");
        if (verified && a.Facts.Identity != R.Verified) throw ApiException.Conflict("Check who you are first.");
        return a;
    }

    private static ApiException Moved() => ApiException.Conflict("Your application changed. Reload the page and try again.");

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });

    private Task AuditAsync(UserRecord user, string code, object detail, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LeasingApplication", user.PublicId, AuditOutcome.Success, detail, ct);

    public async Task<ApplicantWorkspace> SaveDetailsAsync(UserRecord user, ApplicationDetailsRequest request, CancellationToken ct)
    {
        var errors = R.CheckDetails(request.ApplicantType, request.Term, request.RoomPreference, request.LeaseMonths);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var a = await RequireAsync(user, verified: true, ct);
        if (a.Facts.SubmittedAtUtc is not null) throw ApiException.Conflict("Your application has been sent, so these details can no longer be changed. Ask the leasing team.");
        if (!await store.SaveDetailsAsync(a.Row.Key, request.ApplicantType!, request.Term!, request.RoomPreference!, request.LeaseMonths!.Value, request.FirstTimeRenter, clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_APPLICATION_DETAILS", new { applicantType = request.ApplicantType }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> StartIdentityAsync(UserRecord user, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: false, ct);
        if ((await prospects.ProfileAsync(user.Id, ct))?.EmailVerifiedAtUtc is null) throw ApiException.Conflict("Verify your email address first.");
        if (!R.CanStartIdentity(a.Facts.Identity)) throw ApiException.Conflict("A check is already under way or done.");
        if (!await store.SetIdentityAsync(a.Row.Key, a.Facts.Identity, R.Pending, clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_IDENTITY_STARTED", new { }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> ReportIdentityAsync(UserRecord user, IdentityReportRequest request, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: false, ct);
        if (request.State is null || !R.IdentityReports(a.Facts.Identity).Contains(request.State)) throw Field("state", "The identity service cannot report that now.");
        if (!await store.SetIdentityAsync(a.Row.Key, a.Facts.Identity, request.State, clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_IDENTITY_REPORTED", new { state = request.State, source = IdentitySource }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> AddDocumentAsync(UserRecord user, ApplicationDocumentRequest request, CancellationToken ct)
    {
        if (request.SampleCode is null || !R.Samples.ContainsKey(request.SampleCode)) throw Field("sampleCode", "Choose a sample document.");
        var a = await RequireAsync(user, verified: true, ct);
        var requirement = a.Rules.FirstOrDefault(r => r.Kind == R.Document && r.Code == request.RequirementCode) ?? throw Field("requirementCode", "That document is not on your checklist.");
        if (!R.CanReview(a.Facts.Stage)) throw ApiException.Conflict("A decision has been reported, so documents can no longer be sent.");
        var id = Guid.NewGuid();
        // A correction on a sent application puts it back with the property.
        var then = a.Facts.Stage == R.ActionRequired ? new NewEvent(R.Submitted, "Correction received", Applicant) : null;
        if (!await store.AddDocumentAsync(a.Row.Key, requirement.Code, request.SampleCode, id, R.DocumentReference(id), then, clock.UtcNow, ct))
            throw ApiException.Conflict("That document is already waiting for review or accepted.");
        await AuditAsync(user, "LEASING_DOCUMENT_SENT", new { requirement = requirement.Code }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> ReviewDocumentAsync(UserRecord user, Guid documentId, DocumentReviewRequest request, CancellationToken ct)
    {
        if (request.Outcome is not (R.DocAccepted or R.DocReplace)) throw Field("outcome", "Choose accepted or replacement asked for.");
        var replace = request.Outcome == R.DocReplace;
        if (replace && (request.ReasonCode is null || !R.ReplaceReasons.ContainsKey(request.ReasonCode))) throw Field("reasonCode", "Choose a reason.");
        var a = await RequireAsync(user, verified: true, ct);
        var document = a.Documents.FirstOrDefault(d => d.PublicId == documentId) ?? throw ApiException.NotFound("That document was not found.");
        if (!R.CanReview(a.Facts.Stage)) throw ApiException.Conflict("A decision has been reported, so documents can no longer be reviewed.");
        var title = a.Rules.FirstOrDefault(r => r.Code == document.RequirementCode)?.Title ?? "A document";
        // Asking again for a document on a sent application means something is needed from the applicant.
        var then = replace && a.Facts.SubmittedAtUtc is not null && a.Facts.Stage != R.ActionRequired ? new NewEvent(R.ActionRequired, "Replacement requested", PropertySource) : null;
        var message = replace
            ? new NewMessage(R.Request, PropertySource, $"Please replace: {title}", $"{R.ReplaceReasons[request.ReasonCode!].Reason} {R.ReplaceReasons[request.ReasonCode!].Instructions}")
            : null;
        if (!await store.ReviewDocumentAsync(a.Row.Key, documentId, request.Outcome!, replace ? request.ReasonCode : null, then, message, clock.UtcNow, ct))
            throw ApiException.Conflict("That document is not waiting for review.");
        await AuditAsync(user, "LEASING_DOCUMENT_REVIEWED", new { outcome = request.Outcome, reason = replace ? request.ReasonCode : null }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> SubmitAsync(UserRecord user, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: true, ct);
        if (R.SubmitBlocked(a.Rules, a.Facts) is { } why) throw ApiException.Conflict(why);
        if (!await store.SubmitAsync(a.Row.Key, new NewEvent(R.Submitted, "Application sent", Applicant), clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_APPLICATION_SENT", new { }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> ReportStatusAsync(UserRecord user, ApplicationStatusRequest request, CancellationToken ct)
    {
        var a = await RequireAsync(user, verified: true, ct);
        if (request.Status is null || a.Facts.SubmittedAtUtc is null || !R.SourceReports(a.Facts.Stage, a.LeaseBlocked is null).Contains(request.Status)) throw Field("status", "The application system cannot report that from where the application is now.");
        var message = R.DecisionMessage(request.Status) is { } m ? new NewMessage(R.Decision, SystemSource, m.Title, m.Body) : null;
        if (!await store.ReportStatusAsync(a.Row.Key, a.Facts.Stage, new NewEvent(request.Status, R.StageLabel(request.Status), SystemSource), message, clock.UtcNow, ct)) throw Moved();
        await AuditAsync(user, "LEASING_APPLICATION_REPORTED", new { status = request.Status }, ct);
        return await GetAsync(user, ct);
    }

    public async Task<ApplicantWorkspace> AskAsync(UserRecord user, ApplicationQuestionRequest request, CancellationToken ct)
    {
        var errors = R.CheckQuestion(request.Topic, request.Note);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        // A question about a declined or closed application is still allowed: it is the contact route.
        var a = await LoadAsync(user, ct) ?? throw ApiException.NotFound("You have no application.");
        if (a.Facts.Identity != R.Verified) throw ApiException.Conflict("Check who you are first.");
        var now = clock.UtcNow;
        var note = request.Note?.Trim();
        var question = new NewMessage(R.Question, Applicant, R.QuestionTopics[request.Topic!], string.IsNullOrEmpty(note) ? "No note added." : note);
        if (!await store.AddQuestionAsync(a.Row.Key, question, R.QuestionsPerDay, now.AddHours(-24), now, ct))
            throw ApiException.RateLimited("You have asked enough questions today. Try again tomorrow.");
        await AuditAsync(user, "LEASING_APPLICATION_QUESTION", new { topic = request.Topic }, ct);
        return await GetAsync(user, ct);
    }
}
