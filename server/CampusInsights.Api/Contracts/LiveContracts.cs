namespace CampusInsights.Api.Contracts;

public sealed record LiveChange(string Kind, Guid? SubjectId, DateTime AtUtc);

public sealed record LiveChangeFeed(IReadOnlyList<LiveChange> Items, string Cursor, bool More);
