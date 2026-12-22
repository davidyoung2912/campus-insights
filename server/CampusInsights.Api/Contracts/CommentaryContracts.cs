namespace CampusInsights.Api.Contracts;

public sealed record CommentaryPrevious(string What, string? Doing, string Status);

/// <summary>One place, subject and period: the block if written, with its figures for a money subject.</summary>
public sealed record CommentarySlot(Guid? Id, string SubjectCode, string SubjectLabel, bool Required, string? Status, string? What, string? Why, string? Doing, string? Help,
    string? AuthorName, string? ReviewerName, string? ReturnQuestion, decimal? Actual, decimal? Budget, decimal? ReviewedActual, decimal? ReviewedBudget, bool Changed,
    string? SuggestedWhat, CommentaryPrevious? Previous, bool CanWrite, bool CanReview, bool CanLock);

public sealed record CommentaryPlace(string Level, Guid PlaceId, string Name, Guid? RegionId, IReadOnlyList<string> Readers, IReadOnlyList<CommentarySlot> Slots);
public sealed record CommentaryBoard(DateOnly PeriodStart, IReadOnlyList<DateOnly> Periods, IReadOnlyList<CommentaryPlace> Places);
public sealed record CommentaryRequest(string? Level, Guid PlaceId, DateOnly? PeriodStart, string? SubjectCode, string? What, string? Why, string? Doing, string? Help);
public sealed record CommentaryReturnRequest(string? Question);

public sealed record PackBlockData(Guid Id, string PropertyName, DateOnly PeriodStart, string SubjectLabel, string What, string? Why, string? Doing, bool Chosen);
public sealed record PackBlockList(IReadOnlyList<PackBlockData> Items, bool CanChange);
public sealed record PackBlockRequest(IReadOnlyList<Guid>? BlockIds);
