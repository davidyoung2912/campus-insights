using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Conversations, read only.</summary>
public interface IThreadReader
{
    Task<ThreadView> ReadAsync(UserRecord user, IReadOnlySet<string> have, string? subjectType, Guid subjectId, string? mark, CancellationToken ct);
}

public interface IThreadService : IThreadReader
{
    Task<IReadOnlyList<ThreadMark>> MarksAsync(UserRecord user, IReadOnlySet<string> have, Guid propertyId, CancellationToken ct);
    Task<ThreadView> PostAsync(UserRecord user, IReadOnlySet<string> have, ThreadPostRequest request, CancellationToken ct);
    Task EditAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, ThreadEditRequest request, CancellationToken ct);
    Task WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, CancellationToken ct);
    Task ReactAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, string code, bool on, CancellationToken ct);
    Task<ThreadView> StandsAsync(UserRecord user, IReadOnlySet<string> have, ThreadStandsRequest request, CancellationToken ct);
    Task MarkReadAsync(UserRecord user, IReadOnlySet<string> have, ThreadReadRequest request, CancellationToken ct);
    Task<ThreadPresence> PresenceAsync(UserRecord user, IReadOnlySet<string> have, ThreadPresenceRequest request, CancellationToken ct);
}

/// <summary>Internal threads (collaboration C2b). A thread grants nothing: every call asks whether this person may still see the record, and a record they may not see is "not found".</summary>
public sealed class ThreadService(IThreadStore store, IClock clock, IAuditLog audit, Presence presence) : IThreadService
{
    public async Task<ThreadView> ReadAsync(UserRecord user, IReadOnlySet<string> have, string? subjectType, Guid subjectId, string? mark, CancellationToken ct)
    {
        var subject = await SubjectAsync(user, have, subjectType, subjectId, mark, ct);
        return await store.ReadAsync(subject, user.Id, clock.UtcNow, clock.Today, CanPost(subject, have), ct);
    }

    public async Task<IReadOnlyList<ThreadMark>> MarksAsync(UserRecord user, IReadOnlySet<string> have, Guid propertyId, CancellationToken ct)
    {
        // Seeing the property is what lets a person see the marks on its charts.
        await SubjectAsync(user, have, ThreadSubjects.Property, propertyId, null, ct);
        return await store.MarksAsync(propertyId, ct);
    }

    public async Task<ThreadView> PostAsync(UserRecord user, IReadOnlySet<string> have, ThreadPostRequest r, CancellationToken ct)
    {
        var subject = await SubjectAsync(user, have, r.SubjectType, r.SubjectId, r.Mark, ct);
        if (!CanPost(subject, have)) throw ApiException.Forbidden();
        var mentions = r.MentionUserIds?.Distinct().ToList() ?? [];
        if (ThreadRules.MessageProblem(ThreadSides.Internal, r.Type, r.Text, r.AskedOfUserId is not null, r.DueDate, mentions.Count, clock.Today) is { } problem) throw Invalid("text", problem);
        var (id, refused) = await store.PostAsync(subject, user.Id, clock.UtcNow, new ThreadDraft(r.Type!, r.Text!.Trim(), r.ReplyToId, r.AskedOfUserId, r.DueDate, mentions)
        {
            Watching = presence.Others(Presence.RecordOf(subject.Type, subject.Id, subject.Mark), user.Id, clock.UtcNow).Select(x => x.UserKey).ToList(),
        }, ct);
        if (refused is not null) throw Invalid("text", refused);
        // The text is not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "THREAD_MESSAGE_ADDED", subject.Type, subject.Id, AuditOutcome.Success, new { messageId = id, type = r.Type }, ct);
        return await store.ReadAsync(subject, user.Id, clock.UtcNow, clock.Today, true, ct);
    }

    public async Task EditAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, ThreadEditRequest r, CancellationToken ct)
    {
        var (message, subject) = await OwnMessageAsync(user, have, messageId, ct);
        var text = r.Text?.Trim() ?? "";
        if (text.Length == 0 || text.Length > ThreadRules.MaxLength(message.Side)) throw Invalid("text", $"Write 1 to {ThreadRules.MaxLength(message.Side)} characters.");
        await store.EditAsync(message.Key, text, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "THREAD_MESSAGE_EDITED", subject.Type, subject.Id, AuditOutcome.Success, new { messageId }, ct);
    }

    public async Task WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, CancellationToken ct)
    {
        var (message, subject) = await OwnMessageAsync(user, have, messageId, ct);
        await store.WithdrawAsync(message.Key, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "THREAD_MESSAGE_WITHDRAWN", subject.Type, subject.Id, AuditOutcome.Success, new { messageId }, ct);
    }

    public async Task ReactAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, string code, bool on, CancellationToken ct)
    {
        if (!Reactions.All.Contains(code)) throw Invalid("code", "Choose a reply from the list.");
        var (message, _) = await MessageAsync(user, have, messageId, ct);
        if (message.Withdrawn) throw ApiException.Conflict("That message was withdrawn.");
        await store.ReactAsync(message.Key, user.Id, code, on, clock.UtcNow, ct);
    }

    public async Task<ThreadView> StandsAsync(UserRecord user, IReadOnlySet<string> have, ThreadStandsRequest r, CancellationToken ct)
    {
        var subject = await SubjectAsync(user, have, r.SubjectType, r.SubjectId, r.Mark, ct);
        if (!CanPost(subject, have)) throw ApiException.Forbidden();
        if (ThreadRules.StandsProblem(r.Text) is { } problem) throw Invalid("text", problem);
        var text = string.IsNullOrWhiteSpace(r.Text) ? null : r.Text.Trim();
        var result = await store.StandsAsync(subject, user.Id, text, r.SeenAtUtc, clock.UtcNow, ct);
        if (result == StandsResult.NoThread) throw ApiException.Conflict("Start the conversation first.");
        if (result == StandsResult.Changed) throw ApiException.Conflict("Someone changed where this stands. Read their line and try again.");
        await audit.WriteAsync(user.ExternalSubject, "THREAD_STANDS_SET", subject.Type, subject.Id, AuditOutcome.Success, new { length = text?.Length ?? 0 }, ct);
        return await store.ReadAsync(subject, user.Id, clock.UtcNow, clock.Today, true, ct);
    }

    public async Task MarkReadAsync(UserRecord user, IReadOnlySet<string> have, ThreadReadRequest r, CancellationToken ct)
    {
        var subject = await SubjectAsync(user, have, r.SubjectType, r.SubjectId, r.Mark, ct);
        await store.MarkReadAsync(subject, user.Id, r.MessageId, clock.UtcNow, ct);
    }

    public async Task<ThreadPresence> PresenceAsync(UserRecord user, IReadOnlySet<string> have, ThreadPresenceRequest r, CancellationToken ct)
    {
        var subject = await SubjectAsync(user, have, r.SubjectType, r.SubjectId, r.Mark, ct);
        var record = Presence.RecordOf(subject.Type, subject.Id, subject.Mark);
        presence.Here(record, user.Id, user.DisplayName, clock.UtcNow);
        return new ThreadPresence(presence.Others(record, user.Id, clock.UtcNow).Select(x => x.Name).ToList());
    }

    /// <summary>Writing on an action needs the same permission as before threads.</summary>
    private static bool CanPost(ThreadSubject subject, IReadOnlySet<string> have) =>
        !subject.Closed && (subject.Type != ThreadSubjects.Action || have.Contains(PermissionCodes.ActionsWrite));

    private async Task<ThreadSubject> SubjectAsync(UserRecord user, IReadOnlySet<string> have, string? type, Guid id, string? mark, CancellationToken ct)
    {
        if (type is null || !ThreadSubjects.All.Contains(type)) throw Invalid("subjectType", "Choose a kind of record from the list.");
        mark ??= "";
        if (ThreadSubjects.MarkProblem(type, mark) is { } problem) throw Invalid("mark", problem);
        var subject = await store.SubjectAsync(user.Id, clock.UtcNow, type, id, ct);
        if (subject is null || !have.Contains(subject.Permission)) throw ApiException.NotFound();
        subject.Mark = mark;
        return subject;
    }

    private async Task<(ThreadMessageRef, ThreadSubject)> MessageAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, CancellationToken ct)
    {
        var message = await store.MessageAsync(messageId, ct);
        if (message is null || message.Side != ThreadSides.Internal) throw ApiException.NotFound();
        return (message, await SubjectAsync(user, have, message.SubjectType, message.SubjectId, message.Mark, ct));
    }

    private async Task<(ThreadMessageRef, ThreadSubject)> OwnMessageAsync(UserRecord user, IReadOnlySet<string> have, Guid messageId, CancellationToken ct)
    {
        var (message, subject) = await MessageAsync(user, have, messageId, ct);
        if (subject.Closed) throw ApiException.Conflict("This page is archived and read only.");
        return ThreadRules.CanChange(message.AuthorKey, user.Id, message.Withdrawn) ? (message, subject) : throw ApiException.Forbidden("Only its author can change a message that has not been withdrawn.");
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
