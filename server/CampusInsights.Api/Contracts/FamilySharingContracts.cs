namespace CampusInsights.Api.Contracts;

public sealed record FamilyShareTopicData(string Code, string Label, string Explanation, IReadOnlyList<string> Roles);

/// <summary>One person the resident shares with, or has invited. The id is the relationship's or the invitation's public id.</summary>
public sealed record FamilyShareData(
    Guid Id, string Kind, string RelationshipCode, string RelationshipName, string Person, string? Purpose, string Status, IReadOnlyList<string> Topics,
    DateTime SinceUtc, DateOnly? LastDay, bool EndsAtMoveIn);

public sealed record FamilyAccessEntryData(string Person, string RelationshipName, string What, DateTime OccurredAtUtc);

/// <summary>The resident's "Family access" page. Today is the real date that access expiry is measured by.</summary>
public sealed record FamilySharingData(
    IReadOnlyList<FamilyShareData> Shares, IReadOnlyList<FamilyShareTopicData> Topics, IReadOnlyList<FamilyAccessEntryData> Log,
    DateOnly Today, DateOnly MoveInDate, int SupporterMaxDays, int DelegateMaxDays, string Note,
    IReadOnlyList<FamilyTaskChoiceData> TaskChoices, IReadOnlyList<FamilyAssignedTaskData> Tasks, DateOnly TaskToday, int TaskMaxDays);

public sealed record CreateFamilyShareRequest(string? RelationshipCode, string? Email, IReadOnlyList<string>? Topics, string? Purpose, DateOnly? LastDay, bool EndsAtMoveIn);

public sealed record UpdateFamilyShareRequest(IReadOnlyList<string>? Topics, string? Purpose, DateOnly? LastDay, bool EndsAtMoveIn);

/// <summary>What a supporter or delegate is shown about their own access. It names no resident.</summary>
public sealed record FamilyScopeData(
    string RelationshipCode, string RelationshipName, string? PropertyName, string? Purpose, string Source, DateTime SinceUtc, DateOnly? LastDay, bool EndsAtMoveIn,
    IReadOnlyList<FamilyShareTopicData> Shared, IReadOnlyList<FamilyShareTopicData> NotShared, IReadOnlyList<string> Never, string Note);
