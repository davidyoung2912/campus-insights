namespace CampusInsights.Api.Contracts;

public sealed record MeasurePoint(DateOnly Date, decimal? Value);
/// <summary>The change observed after an action, never proof the action caused it. A point whose date has not arrived is absent.</summary>
public sealed record ActionMeasureData(string MeasureCode, string Label, string Unit, MeasurePoint Baseline, MeasurePoint? After30, MeasurePoint? After90);
public sealed record HandoffData(Guid HandoffId, string FromName, string ToName, string? Note, string StatusCode, DateTime CreatedAtUtc, bool CanDecide);
public sealed record InfoRequestData(Guid RequestId, string AskedByName, string AskedOfName, string Question, string? Answer, DateTime CreatedAtUtc, bool CanAnswer);
public sealed record FollowThroughData(Guid ActionId, ActionMeasureData? Measure, IReadOnlyList<HandoffData> Handoffs, IReadOnlyList<InfoRequestData> Requests, string? TeamRoleCode, bool CanClaim, bool CanHandOff);

public sealed record MeasureRequest(string? MeasureCode);
public sealed record HandoffRequest(Guid? UserId, string? Note);
public sealed record HandoffDecisionRequest(bool? Accept);
public sealed record InfoRequestCreate(Guid? UserId, string? Question);
public sealed record InfoAnswerRequest(string? Answer);
public sealed record TeamRequest(string? RoleCode);
public sealed record QueueItemData(Guid ActionId, string Title, string PriorityCode, DateOnly? DueDate, string PropertyName, string RoleCode);
public sealed record TeamQueueData(IReadOnlyList<QueueItemData> Items);

public sealed record SnapshotSummary(Guid SnapshotId, string Title, string Dashboard, DateOnly AsOfDate, string StatusCode, string CreatedByName, string? ApprovedByName, bool CanApprove, bool CanDiscard);
public sealed record SnapshotListData(IReadOnlyList<SnapshotSummary> Items);
public sealed record SnapshotDetailData(SnapshotSummary Summary, IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, IReadOnlyList<string> Notes);
public sealed record SnapshotCreateRequest(string? Title, string? Dashboard, string? Widget, IReadOnlyDictionary<string, System.Text.Json.JsonElement>? Filters);
