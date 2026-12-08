namespace CampusInsights.Api.Contracts;

// R8: replies on notes, view sharing, collections, decisions, follows, "since your last visit" and the report builder. Every id is a public GUID or a business code.

public sealed record NoteReplyData(string AuthorName, string Body, DateTime CreatedAtUtc);
public sealed record NoteThreadData(IReadOnlyList<NoteReplyData> Replies, bool IsResolved, string? ResolvedByName);
public sealed record NoteReplyRequest(string? Body, IReadOnlyList<Guid>? MentionUserIds);
public sealed record NoteResolveRequest(bool Resolved);

public sealed record ViewShareData(IReadOnlyList<Guid> UserIds, IReadOnlyList<string> RoleCodes);

public sealed record CollectionItemData(Guid ItemId, string Title, string Route);
public sealed record CollectionData(Guid CollectionId, string Title, string? TeamRoleCode, string OwnerName, bool IsOwner, IReadOnlyList<CollectionItemData> Items);
public sealed record CollectionListData(IReadOnlyList<CollectionData> Items);
public sealed record CollectionRequest(string? Title, string? TeamRoleCode);
public sealed record CollectionItemRequest(string? Title, string? Route);

public sealed record DecisionData(string Source, string Title, string? Detail, string? PropertyName, string DecidedByName, DateOnly DecidedDate, string OutcomeCode, Guid? ActionId);
public sealed record DecisionListData(IReadOnlyList<DecisionData> Items);
public sealed record RecordDecisionRequest(string? Title, string? Detail, Guid? PropertyId, Guid? MeetingPackId, Guid? ActionId);

public sealed record FollowData(Guid FollowId, string KindCode, string Title, string? MeasureCode, Guid? PropertyId, Guid? ActionId);
public sealed record FollowListData(IReadOnlyList<FollowData> Items);
public sealed record FollowRequest(string? KindCode, Guid? PropertyId, Guid? ActionId, string? MeasureCode);

public sealed record SinceItemData(string Title, string? Detail, string? Route);
public sealed record SinceData(DateTime SinceUtc, IReadOnlyList<SinceItemData> NowYours, IReadOnlyList<SinceItemData> Decided, IReadOnlyList<SinceItemData> Moved, IReadOnlyList<SinceItemData> Wins);

public sealed record BuilderMeasureData(string Code, string Label, string Unit);
public sealed record BuilderCatalogueData(IReadOnlyList<BuilderMeasureData> Measures, IReadOnlyList<string> Groupings, IReadOnlyList<string> Comparisons);
public sealed record BuilderColumnData(string Key, string Label, string Unit);
public sealed record BuilderRowData(string Name, IReadOnlyDictionary<string, decimal?> Values);
public sealed record BuilderResultData(DateOnly AsOfDate, string GroupBy, IReadOnlyList<BuilderColumnData> Columns, IReadOnlyList<BuilderRowData> Rows, string Basis);
