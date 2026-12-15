namespace CampusInsights.Api.Contracts;

/// <summary>One piece of evidence a partner submitted for an obligation: a title and a reference code to a document held elsewhere, never a link. No person is named. ReturnReason is a fixed sentence.</summary>
public sealed record ConnectEvidenceData(Guid Id, string Title, string ReferenceCode, string Status, string StatusLabel, DateOnly SubmittedOn, DateOnly? ReviewedOn, string? ReturnReason);

/// <summary>
/// One obligation of the agreement from the warehouse. IsComplete follows P3-001 (status and evidence both complete in the warehouse). Timing is DONE, OVERDUE, DUE_SOON or UPCOMING against
/// the as-of date. Accepted evidence is shown beside the obligation and does not complete it. CanSubmitEvidence says whether the signed-in partner may add evidence now.
/// </summary>
public sealed record ConnectObligationData(
    string Code, string Name, DateOnly DueDate, string Status, string EvidenceStatus, bool IsComplete, string Timing, string TimingLabel, bool CanSubmitEvidence,
    string? SubmitBlockedReason, IReadOnlyList<ConnectEvidenceData> Submissions);

/// <summary>Minutes, a decision or a remediation step shared under the agreement, with its owner on the Campus side or the partner's side.</summary>
public sealed record ConnectRecordData(
    Guid Id, string Kind, string KindTitle, string? ObligationCode, string Title, string OwnerSide, string OwnerTitle, DateOnly? DueDate, string? Note, string Status, string Timing, string TimingLabel,
    DateOnly CreatedOn, DateOnly? DoneOn);

/// <summary>One dated line of the reporting calendar: an open obligation or an open record with a due date, soonest first. Reference is the obligation code or the record's kind.</summary>
public sealed record ConnectCalendarItemData(DateOnly Date, string Kind, string Title, string? Reference, string? OwnerSide, string Timing, string TimingLabel);

/// <summary>Counts for the head of the register. WaitingForReview counts submissions not yet reviewed.</summary>
public sealed record ConnectObligationCountsData(int Total, int Complete, int Overdue, int DueSoon, int WaitingForReview, int OpenRecords);

/// <summary>The register, calendar and records under one agreement (CON4).</summary>
public sealed record ConnectObligationsData(
    Guid AgreementId, string AgreementCode, DateOnly AsOfDate, ConnectObligationCountsData Counts, IReadOnlyList<ConnectObligationData> Obligations,
    IReadOnlyList<ConnectRecordData> Records, IReadOnlyList<ConnectCalendarItemData> Calendar, string Note);

public sealed record SubmitConnectEvidenceRequest(string? Title, string? ReferenceCode);

/// <summary>One agreement as Campus staff see its register. CanRecord is false (and Reason says why) when access is not in force or obligations are not permitted.</summary>
public sealed record ConnectStaffObligationAgreementData(
    Guid AgreementId, string OrganizationName, string AgreementCode, string PropertyName, string State, string StateLabel, bool CanRecord, string? Reason, ConnectObligationsData Register);

public sealed record ConnectStaffObligationsData(DateOnly AsOfDate, IReadOnlyList<ConnectStaffObligationAgreementData> Agreements, string Note);

/// <summary>Reason is one of NOT_READABLE, WRONG_ITEM, INCOMPLETE, OUT_OF_DATE.</summary>
public sealed record ReturnConnectEvidenceRequest(string? Reason);

/// <summary>Kind is MINUTES, DECISION or REMEDIATION; OwnerSide is CAMPUS or PARTNER. ObligationCode, DueDate and Note are optional; the note is at most 200 plain characters with no address or link.</summary>
public sealed record CreateConnectRecordRequest(Guid? AgreementId, string? Kind, string? OwnerSide, string? ObligationCode, string? Title, DateOnly? DueDate, string? Note);
