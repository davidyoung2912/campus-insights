namespace CampusInsights.Api.Contracts;

public sealed record SlackInstallationData(string WorkspaceName, string Status, string Scopes, DateTime InstalledAtUtc, DateTime? RevokedAtUtc);
public sealed record SlackQueueData(int Pending, int Sent, int Failed, int Unconfirmed, int? OldestPendingSeconds, string? LastError);
public sealed record SlackBindingData(Guid BindingId, string Channel, string Purpose, string? Scope, string Categories, string? MinSeverity, string Status, int Pending, int Failed, bool AllowActions);
public sealed record SlackPolicyData(string EventCode, string Label, bool Enabled, string? MinSeverity);
public sealed record SlackProblemData(Guid OutboxId, string Channel, string Kind, string Reference, string Status, int Attempts, string? Error, DateTime CreatedAtUtc);
public sealed record SlackHealthData(bool Simulated, string Notice, bool SwitchedOff, SlackInstallationData? Installation, SlackQueueData Queue,
    IReadOnlyList<SlackBindingData> Bindings, IReadOnlyList<SlackPolicyData> Policies, IReadOnlyList<SlackProblemData> Problems);

public sealed record SlackChannelData(string Name, bool HasApp, bool Archived, int Messages);
/// <summary><paramref name="Blocks"/> is the Block Kit JSON exactly as it would have been sent. <paramref name="ReplyTo"/> is the message a thread reply sits under.</summary>
public sealed record SlackMessageData(Guid MessageId, DateTime PostedAtUtc, string Text, string Blocks, Guid? ReplyTo, bool OnlyYou, bool Edited);
public sealed record SlackMemberData(Guid UserId, string Name);
public sealed record SlackFaultData(string Code, int? Remaining);
/// <summary><paramref name="CanSteer"/>: may see every channel and set faults. <paramref name="ActAs"/> is empty unless the person may press as another member.</summary>
public sealed record SlackWorkspaceData(string Notice, IReadOnlyList<SlackChannelData> Channels, string? Channel, IReadOnlyList<SlackMessageData> Messages, IReadOnlyList<SlackFaultData> Faults,
    bool CanSteer, IReadOnlyList<SlackMemberData> ActAs);
public sealed record SlackBackfillData(int Cards);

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
public sealed record SlackStateRequest(string? State);
public sealed record SlackCompleteRequest(string? State, string? Code);
