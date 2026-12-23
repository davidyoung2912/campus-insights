namespace CampusInsights.Api.Contracts;

public sealed record ApplicationChoice(string Code, string Label);

public sealed record ApplicationDetailsRequest(string? ApplicantType, string? Term, string? RoomPreference, int? LeaseMonths, bool FirstTimeRenter);

/// <summary>What the simulated identity service reports: VERIFIED, NEEDS_REVIEW or FAILED.</summary>
public sealed record IdentityReportRequest(string? State);

public sealed record ApplicationDocumentRequest(string? RequirementCode, string? SampleCode);

/// <summary>What the simulated property review reports: ACCEPTED, or REPLACE_REQUESTED with a fixed reason.</summary>
public sealed record DocumentReviewRequest(string? Outcome, string? ReasonCode);

/// <summary>What the simulated application system reports: AWAITING_THIRD_PARTY, APPROVED, DECLINED, LEASE_PREPARATION or LEASE_EXECUTED.</summary>
public sealed record ApplicationStatusRequest(string? Status);

public sealed record ApplicationQuestionRequest(string? Topic, string? Note);

public sealed record ApplicationIdentityData(string State, string Label, string Note, bool CanStart, IReadOnlyList<ApplicationChoice> CanReport);

public sealed record ApplicationDetailsData(string? ApplicantType, string? Term, string? RoomPreference, int? LeaseMonths, bool FirstTimeRenter, bool CanEdit);

public sealed record ApplicationTaskData(string Code, string Title, string Explain, string Source, string Owner, string Status, string Note, DateOnly? DueDate);

public sealed record ApplicationDocumentVersionData(
    Guid Id, int Version, string SampleLabel, string Reference, string Status, string StatusLabel, string? Reason, string? Instructions, DateTime SubmittedAtUtc, DateTime? ReviewedAtUtc, bool CanReview);

public sealed record ApplicationDocumentData(string RequirementCode, string Title, bool CanSubmit, IReadOnlyList<ApplicationDocumentVersionData> Versions);

public sealed record ApplicationEventData(string Status, string Label, string SourceStatus, string Source, DateTime ObservedAtUtc);

public sealed record ApplicationMessageData(string Kind, string KindLabel, string From, string Title, string Body, DateTime CreatedAtUtc);

public sealed record ApplicationExplanationData(string Code, string Title, string Text);

public sealed record ApplicationOptionsData(
    IReadOnlyList<ApplicationChoice> ApplicantTypes, IReadOnlyList<ApplicationChoice> Terms, IReadOnlyList<ApplicationChoice> RoomPreferences, IReadOnlyList<int> LeaseMonths,
    IReadOnlyList<ApplicationChoice> Samples, IReadOnlyList<ApplicationChoice> ReplaceReasons, IReadOnlyList<ApplicationChoice> QuestionTopics);

/// <summary>
/// The applicant's own workspace. Until the identity check succeeds only the property, the reference, the identity state and the general explanations are filled: the checklist,
/// documents, timeline and messages stay empty and <c>locked</c> says why.
/// </summary>
public sealed record ApplicantWorkspace(
    bool HasApplication, string Note, Guid? PropertyId, string? PropertyName, string? Reference, bool Open, string? Stage, string? StageLabel, DateTime? StartedAtUtc, DateTime? SubmittedAtUtc,
    bool EmailVerified, ApplicationIdentityData? Identity, bool Locked, string LockedNote, ApplicationDetailsData? Details,
    IReadOnlyList<ApplicationTaskData> Tasks, IReadOnlyList<ApplicationDocumentData> Documents, IReadOnlyList<ApplicationEventData> Timeline, IReadOnlyList<ApplicationMessageData> Messages,
    bool CanSubmit, string? SubmitBlocked, IReadOnlyList<ApplicationChoice> CanReport, IReadOnlyList<ApplicationExplanationData> Explanations, string ExplanationNote, string ExplanationsVersion,
    ApplicationOptionsData Options, string SimulationNote)
{
    /// <summary>The stages that can still follow where the application is now, in order. None is promised: an application can also be turned down or withdrawn.</summary>
    public IReadOnlyList<ApplicationChoice> StagesAhead { get; init; } = [];
    public IReadOnlyList<ApplicationPartyData> Parties { get; init; } = [];
    public IReadOnlyList<ApplicationChoice> CanInvite { get; init; } = [];
    public IReadOnlyList<ApplicationFeeData> Fees { get; init; } = [];
    public IReadOnlyList<ApplicationSignatureData> Signatures { get; init; } = [];
    public bool CanSign { get; init; }
    public string? LeaseBlocked { get; init; }
    public ApplicationTransitionData? Transition { get; init; }
}

/// <summary>An invited person as the applicant sees them: who, whether they accepted and whether they have finished. Never their documents or details.</summary>
public sealed record ApplicationPartyData(Guid Id, string Kind, string KindLabel, string Email, string Status, string Progress, bool CanRemove);

/// <summary>A published fee. State is DUE, PAID or NOT_YET; the reference is what the simulated payment page confirmed.</summary>
public sealed record ApplicationFeeData(string Code, string Title, string Detail, decimal Amount, string Currency, string State, string? Reference, DateTime? PaidAtUtc);

public sealed record ApplicationSignatureData(string Signer, string Status, string StatusLabel, string? Reference, DateTime? ObservedAtUtc, bool IsYou);

/// <summary>Filled only once the application system has reported a signed lease.</summary>
public sealed record ApplicationTransitionData(string Code, string PropertyName, DateTime IssuedAtUtc, IReadOnlyList<string> Carries, IReadOnlyList<string> NextSteps);

public sealed record PartyInviteRequest(string? Kind, string? Email);

/// <summary>What the simulated signature service reports: SIGNED or DECLINED.</summary>
public sealed record SignatureReportRequest(string? Outcome);

public sealed record CreatedPartyInvitation(Guid Id, string Token, string Path, DateTime ExpiresAtUtc);

public sealed record PartyInvitationPreview(
    string Kind, string KindLabel, string PropertyName, string ApplicantName, string Status, DateTime ExpiresAtUtc, string InviteeEmailMasked,
    IReadOnlyList<string> WillSee, IReadOnlyList<string> WillNotSee, string SimulationNote);

public sealed record AcceptPartyInvitationRequest(string? DisplayName, string? Password, bool Confirmed);

public sealed record AcceptPartyInvitationResult(string SignInIdentifier, string KindLabel, string PropertyName);

public sealed record PartyDetailsRequest(string? ApplicantType);

/// <summary>A co-applicant's or guarantor's own workspace. Until their identity check succeeds only the identity state is filled.</summary>
public sealed record PartyWorkspace(
    bool HasPart, string Note, string? Kind, string? KindLabel, string? PropertyName, string? InvitedBy, bool Open, string? Stage, string? StageLabel, DateTime? SubmittedAtUtc,
    ApplicationIdentityData? Identity, bool Locked, string LockedNote, string? ApplicantType, bool CanChooseType,
    IReadOnlyList<ApplicationTaskData> Tasks, IReadOnlyList<ApplicationDocumentData> Documents, IReadOnlyList<ApplicationEventData> Timeline,
    IReadOnlyList<ApplicationSignatureData> Signatures, bool CanSign,
    IReadOnlyList<ApplicationExplanationData> Explanations, string ExplanationNote, string ExplanationsVersion, ApplicationOptionsData Options, string SimulationNote);
