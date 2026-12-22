namespace CampusInsights.Api.Contracts;

/// <summary>A record staff may publish to. ClosedReason says why nothing new can be published; WaitingSinceUtc is their oldest message without a Campus reply.</summary>
public sealed record PublicationTarget(Guid Id, string Kind, string Title, string AudienceName, string? ClosedReason, DateTime? WaitingSinceUtc, DateTime? ReplyDueUtc, bool Late);
public sealed record PublicationSnapshotChoice(Guid Id, string Title, DateOnly AsOfDate);
public sealed record PublicationTargetsData(IReadOnlyList<PublicationTarget> Targets, IReadOnlyList<PublicationSnapshotChoice> Snapshots, int MaxText, string Note);

public sealed record PublicationNoteData(string FromName, bool FromStaff, string Text, DateTime AtUtc);
/// <summary>One thing said on a record: a publication (which has an id) or a message of the other side. Columns and Rows are the frozen snapshot of an owner publication.</summary>
public sealed record PublicationData(
    Guid? Id, string FromName, bool FromStaff, string? Title, string Text, DateTime AtUtc, bool Withdrawn, DateOnly? ReplyBy, DateOnly? AsOfDate,
    IReadOnlyList<string>? Columns, IReadOnlyList<IReadOnlyList<string>>? Rows, DateTime? AcknowledgedAtUtc, string? AcknowledgedByName, IReadOnlyList<PublicationNoteData> Notes, bool CanWithdraw);
public sealed record ExchangeData(PublicationTarget Target, IReadOnlyList<PublicationData> Items);
/// <summary>Exactly what the other side will read (EXT-01).</summary>
public sealed record PublicationPreview(string AudienceName, PublicationData Item, string? SharedChannel = null);

public sealed record OwnerPublication(string VehicleName, PublicationData Item, bool CanAcknowledge, string? ReplyNote);
public sealed record OwnerPublicationsData(IReadOnlyList<OwnerPublication> Items);

public sealed record PublishRequest(string? Kind, Guid TargetId, string? Title, string? Text, DateOnly? ReplyBy, Guid? SnapshotId);
public sealed record PublicationNoteRequest(string? Text);
