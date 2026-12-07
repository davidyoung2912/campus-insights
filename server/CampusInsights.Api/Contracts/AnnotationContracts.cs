namespace CampusInsights.Api.Contracts;

// Annotations and search (Phase 16 part E). Public ids and names only.

public sealed record AnnotationData(Guid AnnotationId, string AuthorName, Guid? PropertyId, string? PropertyName, string? MetricCode, DateOnly? PeriodMonthStartDate, Guid? ReportId, string Body,
    DateTime CreatedAtUtc, bool CanRemove);
public sealed record AnnotationListData(IReadOnlyList<AnnotationData> Items);
public sealed record AnnotationCreateRequest(Guid? PropertyId, string? MetricCode, DateOnly? PeriodMonthStartDate, Guid? ReportId, string? Body);

public sealed record SearchHit(string Kind, Guid? Id, string Title, string? Subtitle, string Route);
public sealed record SearchData(string Query, IReadOnlyList<SearchHit> Hits, IReadOnlyList<string> KindsSearched);
