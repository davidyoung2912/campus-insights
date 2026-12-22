namespace CampusInsights.Api.Contracts;

/// <summary>One comment or reply on an approved package. Side is PARTNER or CAMPUS; no person is named. ReplyToId is set on a Campus reply.</summary>
public sealed record ConnectCommentData(Guid Id, string Side, string SideLabel, string Note, DateOnly On, Guid? ReplyToId);

/// <summary>An approved package in the evidence room with its comment thread. CanComment says whether the signed-in partner may add one now; CommentBlockedReason says why not.</summary>
public sealed record ConnectRoomPackageData(Guid Id, string Title, DateOnly AsOfDate, DateOnly? ApprovedOn, IReadOnlyList<ConnectCommentData> Comments, bool CanComment, string? CommentBlockedReason, string? ReplyNote = null);

/// <summary>Evidence Campus staff accepted for an obligation: a title and a reference code, never a link or a file. The obligation is named by its business code and name.</summary>
public sealed record ConnectRoomEvidenceData(string ObligationCode, string ObligationName, string Title, string ReferenceCode, DateOnly ReviewedOn);

/// <summary>The evidence room of one agreement (CON6): approved packages with comments, and accepted evidence. Packages is empty when the agreement or the role does not permit them.</summary>
public sealed record ConnectRoomData(
    Guid AgreementId, string AgreementCode, DateOnly AsOfDate, IReadOnlyList<ConnectRoomPackageData> Packages, IReadOnlyList<ConnectRoomEvidenceData> Evidence, bool PackagesShown, string Note);

public sealed record AddConnectCommentRequest(string? Note);

public sealed record ReplyConnectCommentRequest(string? Note);

/// <summary>A comment waiting for a Campus reply, for staff.</summary>
public sealed record ConnectWaitingCommentData(Guid Id, Guid PackageId, string PackageTitle, string Note, DateOnly On);

/// <summary>One approved package as published: when, and who approved it (a staff name, never shown to a partner).</summary>
public sealed record ConnectPublicationData(Guid PackageId, string Title, DateOnly? ApprovedOn, string? ApprovedByName, int Comments);

/// <summary>One access event: the partner role, what it did and when. Never what was read, never a name.</summary>
public sealed record ConnectAccessEventData(string RoleLabel, string KindLabel, DateTime AtUtc);

/// <summary>One agreement as staff audit it: review standing, publications, comments waiting for a reply and the recent access trail. Only agreements the staff user reaches through the agreement grant appear.</summary>
public sealed record ConnectAuditAgreementData(
    Guid AgreementId, string OrganizationName, string AgreementCode, string PropertyName, string State, string StateLabel, DateOnly NextReviewDate, DateOnly? LastReviewedOn,
    string ReviewStanding, int RoomOpens, int CommentsAdded, IReadOnlyList<ConnectWaitingCommentData> Waiting, IReadOnlyList<ConnectPublicationData> Publications,
    IReadOnlyList<ConnectAccessEventData> Events);

public sealed record ConnectAuditData(DateOnly AsOfDate, int WindowDays, IReadOnlyList<ConnectAuditAgreementData> Agreements, string Note);
