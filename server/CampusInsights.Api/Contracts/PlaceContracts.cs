namespace CampusInsights.Api.Contracts;

/// <summary>A place in the list: a property, region or project by public id, or a duty by code.</summary>
public sealed record PlaceSummary(string Kind, Guid? Id, string? DutyCode, string Name, int Conversations, DateTime? LastAtUtc, bool Archived);
public sealed record PlaceList(IReadOnlyList<PlaceSummary> Places, IReadOnlyList<PlaceThreadType> ThreadTypes);
public sealed record PlaceThreadType(string Code, string Label);

public sealed record PlacePerson(string DutyCode, string DutyLabel, string PlaceName, string Name, string? BackupName);
public sealed record PlaceCase(Guid Id, string Title, string Stage, string PropertyName, DateOnly? NextDate);
public sealed record PlaceDate(string Kind, string Title, DateOnly Date, string Route);
public sealed record PlaceNote(Guid Id, string Text, string AuthorName, DateTime CreatedAtUtc);
public sealed record PlaceThread(Guid Id, string Type, string Title, string StartedByName, DateTime StartedAtUtc, int Messages, DateTime? LastAtUtc);

/// <summary>The front page of a place (ROM-03): useful before anyone posts.</summary>
public sealed record PlacePage(PlaceSummary Place, bool CanPost, bool CanArchive, IReadOnlyList<PlacePerson> People, IReadOnlyList<PlaceCase> Cases,
    IReadOnlyList<PlaceDate> Dates, IReadOnlyList<PlaceNote> Notes, IReadOnlyList<string> SlackChannels, IReadOnlyList<PlaceThread> Threads);

public sealed record PlaceThreadRequest(string? Kind, Guid? PlaceId, string? DutyCode, string? Type, string? Title);
public sealed record PlaceArchiveRequest(Guid PlaceId);
public sealed record PlaceThreadHeader(Guid Id, string Type, string Title, bool CanPost, PlaceSummary Place);
