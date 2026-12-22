namespace CampusInsights.Api.Contracts;

public sealed record SlackInstallationData(string WorkspaceName, string Status, string Scopes, DateTime InstalledAtUtc, DateTime? RevokedAtUtc);
public sealed record SlackQueueData(int Pending, int Sent, int Failed, int Unconfirmed, int? OldestPendingSeconds, string? LastError);
public sealed record SlackBindingData(Guid BindingId, string Channel, string Purpose, string? Scope, string Categories, string? MinSeverity, string Status, int Pending, int Failed, bool AllowActions);
public sealed record SlackPolicyData(string EventCode, string Label, bool Enabled, string? MinSeverity);
public sealed record SlackProblemData(Guid OutboxId, string Channel, string Kind, string Reference, string Status, int Attempts, string? Error, DateTime CreatedAtUtc);
public sealed record SlackHealthData(bool Simulated, string Notice, bool SwitchedOff, SlackInstallationData? Installation, SlackQueueData Queue,
    IReadOnlyList<SlackBindingData> Bindings, IReadOnlyList<SlackPolicyData> Policies, IReadOnlyList<SlackProblemData> Problems, IReadOnlyList<SlackPropertyData>? TurnProperties = null);
public sealed record SlackPropertyData(Guid PropertyId, string Name);

public sealed record SlackChannelData(string Name, bool HasApp, bool Archived, int Messages, string? SharedWith = null);
/// <summary><paramref name="Blocks"/> is the Block Kit JSON exactly as it would have been sent. <paramref name="ReplyTo"/> is the message a thread reply sits under.</summary>
public sealed record SlackMessageData(Guid MessageId, DateTime PostedAtUtc, string Text, string Blocks, Guid? ReplyTo, bool OnlyYou, bool Edited, string? Author = null, string? Preview = null);
public sealed record SlackMemberData(Guid UserId, string Name);
public sealed record SlackFaultData(string Code, int? Remaining);
/// <summary><paramref name="CanSteer"/>: may see every channel and set faults. <paramref name="ActAs"/> is empty unless the person may press as another member.</summary>
public sealed record SlackWorkspaceData(string Notice, IReadOnlyList<SlackChannelData> Channels, string? Channel, IReadOnlyList<SlackMessageData> Messages, IReadOnlyList<SlackFaultData> Faults,
    bool CanSteer, IReadOnlyList<SlackMemberData> ActAs, string? Modal = null, string? Home = null, IReadOnlyList<SlackMemberData>? ViewAs = null);
public sealed record SlackBackfillData(int Cards);

/// <summary>Sharing a record (SL3). <see cref="RequestId"/> makes a second send of the same share do nothing.</summary>
public sealed record SlackShareRequest(string SubjectType, Guid SubjectId, Guid ChannelId, string? Note, Guid? RequestId);
public sealed record SlackTargetData(Guid ChannelId, string Name, string Purpose);
public sealed record SlackTargetsData(string Notice, IReadOnlyList<SlackTargetData> Channels);
public sealed record SlackPreviewData(string Channel, string FallbackText, string BlocksJson);
/// <summary>One message about a record in a channel the reader can see.</summary>
public sealed record SlackReferenceData(string Channel, bool Shared, string? SharedBy, string Status, DateTime At);
public sealed record SlackReferencesData(string Notice, IReadOnlyList<SlackReferenceData> Messages);

public sealed record SlackSwitchRequest(bool Off);
public sealed record SlackBindingRequest(string? Status, string? MinSeverity, bool? AllowActions = null);
public sealed record SlackPolicyRequest(bool Enabled, string? MinSeverity);
public sealed record SlackInstallationRequest(bool Installed);
public sealed record SlackFaultRequest(int? Remaining);

public sealed record SlackPressRequest(Guid? MessageId, string? ActionId, Guid? AsUserId);
/// <summary><paramref name="Status"/> is what the receiver answered: 200, or 401 for a signature or timestamp it refused.</summary>
public sealed record SlackPressData(int Status, int Deliveries);
public sealed record SlackLinkData(string Notice, bool Linked, string? WorkspaceName, DateTime? LinkedAtUtc);
public sealed record SlackConnectData(string State, string WorkspaceName);
public sealed record SlackConsentData(string Code);
/// <summary>Typed into the pretend workspace: a message, or a command when it starts with /campus (SL4).</summary>
public sealed record SlackMessageRequest(string? Channel, string? Text, Guid? AsUserId);
public sealed record SlackShortcutRequest(Guid? MessageId, string? CallbackId, Guid? AsUserId);
/// <summary><paramref name="Values"/> is block id to the value entered.</summary>
public sealed record SlackViewRequest(IReadOnlyDictionary<string, string>? Values, Guid? AsUserId);
/// <summary><paramref name="Errors"/> is block id to what is wrong; empty when the form was taken.</summary>
public sealed record SlackViewResult(int Status, IReadOnlyDictionary<string, string> Errors);
public sealed record SlackHomeRequest(Guid? AsUserId);
public sealed record SlackTurnChannelRequest(Guid? PropertyId, DateOnly? ExpiresOn);
public sealed record SlackStateRequest(string? State);
public sealed record SlackCompleteRequest(string? State, string? Code);

/// <summary>A Slack channel shared with an outside organisation. <see cref="Status"/> is PROPOSED, APPROVED, REVOKED or ENDED.</summary>
public sealed record SlackExternalView(Guid ShareId, string Organisation, string OrganisationType, string Channel, string Scope, string Status, DateOnly ExpiresOn,
    string RequestedBy, string? DecidedBy, string? RevokedBy, bool CanApprove, bool CanRevoke);
public sealed record SlackExternalOrganisation(Guid OrganisationId, string Name, string Type);
public sealed record SlackExternalData(string Notice, IReadOnlyList<SlackExternalView> Shares, IReadOnlyList<SlackExternalOrganisation> Organisations, bool CanPropose, DateOnly LatestEnd);
public sealed record SlackExternalRequest(Guid OrganisationId, string? Scope, DateOnly? ExpiresOn);
