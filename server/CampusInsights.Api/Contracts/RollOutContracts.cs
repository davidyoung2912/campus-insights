namespace CampusInsights.Api.Contracts;

/// <summary>Counts cover the properties the reader can see; Hidden says how many more there are.</summary>
public sealed record RollOutSummary(Guid Id, string Title, string Code, string PriorityCode, DateOnly? DueDate, string LeadName, bool IsMine, int Total, int Done, int Blocked, int Late, int Open, int Hidden);

public sealed record RollOutRow(Guid PropertyId, string PropertyName, Guid ActionId, string StatusCode, string? OwnerName, DateOnly? DueDate, bool Late, DateTime? CompletedAtUtc);

public sealed record RollOutDetail(RollOutSummary Summary, string? Description, IReadOnlyList<RollOutRow> Rows);

public sealed record RollOutCreateRequest(string? Title, string? Description, string? PriorityCode, DateOnly? DueDate, IReadOnlyList<Guid>? PropertyIds);
