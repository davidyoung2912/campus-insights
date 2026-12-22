namespace CampusInsights.Api.Contracts;

public sealed record ThreadPerson(Guid UserId, string DisplayName);
public sealed record ThreadReaction(string Code, int Count, bool Mine);
/// <summary>A withdrawn message keeps its place and author and has no text.</summary>
public sealed record ThreadMessage(Guid MessageId, Guid? ReplyToId, string Type, string AuthorName, string? Text, DateTime CreatedAtUtc, bool Edited, bool Withdrawn, bool Mine,
    string? AskedOfName, DateOnly? DueDate, bool OpenQuestion, IReadOnlyList<ThreadReaction> Reactions);
public sealed record ThreadView(string SubjectType, Guid SubjectId, string Side, string SubjectTitle, string? Stands, string? StandsByName, DateTime? StandsAtUtc,
    Guid? FirstUnreadId, bool CanPost, IReadOnlyList<ThreadMessage> Messages, IReadOnlyList<ThreadPerson> People)
{
    /// <summary>The other side of the record, when there is one, and what was said there. Read only here; replies go through that side's own screen.</summary>
    public string Mark { get; init; } = "";
    public string? SharedWith { get; init; }
    public IReadOnlyList<SharedMessage> Shared { get; init; } = [];
}
public sealed record SharedMessage(string FromName, bool FromStaff, string Text, DateTime AtUtc);
public sealed record ThreadPostRequest(string? SubjectType, Guid SubjectId, string? Type, string? Text, Guid? ReplyToId, Guid? AskedOfUserId, DateOnly? DueDate, IReadOnlyList<Guid>? MentionUserIds, string? Mark = null);
public sealed record ThreadEditRequest(string? Text);
public sealed record ThreadStandsRequest(string? SubjectType, Guid SubjectId, string? Text, string? Mark = null, DateTime? SeenAtUtc = null);
public sealed record ThreadReadRequest(string? SubjectType, Guid SubjectId, Guid MessageId, string? Mark = null);
/// <summary>Names of the other people with this conversation open.</summary>
public sealed record ThreadPresence(IReadOnlyList<string> Others);
public sealed record ThreadPresenceRequest(string? SubjectType, Guid SubjectId, string? Mark = null);
/// <summary>A chart point that has been talked about, and how often.</summary>
public sealed record ThreadMark(string Mark, int Count);
