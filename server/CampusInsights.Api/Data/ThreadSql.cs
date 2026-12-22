using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>The one writer of `comm.Message`, shared by the thread store and the older comment endpoints (action comments, note replies, finding comments).</summary>
internal static class ThreadSql
{
    public sealed record NewMessage(long AuthorKey, string Type, string Text, DateTime Now)
    {
        public string Mark { get; init; } = "";
        public long? ParentKey { get; init; }
        public long? AskedOfKey { get; init; }
        public DateOnly? DueDate { get; init; }
    }

    public sealed class Added { public long Key { get; set; } public Guid Id { get; set; } public long ThreadKey { get; set; } }

    /// <summary>Adds a message to the internal thread on a record, making the thread if this is the first. The caller has checked access and holds the transaction.</summary>
    public static Task<Added> AppendAsync(DbConnection c, DbTransaction t, string subjectType, Guid subjectId, long? propertyKey, NewMessage m, CancellationToken ct) =>
        c.QuerySingleAsync<Added>(new CommandDefinition("""
            DECLARE @thread BIGINT = (SELECT ThreadKey FROM comm.Thread WITH (UPDLOCK, HOLDLOCK)
              WHERE SubjectTypeCode = @subjectType AND SubjectPublicId = @subjectId AND MarkText = @Mark AND SideCode = N'INTERNAL');
            IF @thread IS NULL
            BEGIN
              INSERT comm.Thread(SubjectTypeCode, SubjectPublicId, MarkText, SideCode, PropertyKey, CreatedAtUtc) VALUES(@subjectType, @subjectId, @Mark, N'INTERNAL', @propertyKey, @Now);
              SET @thread = SCOPE_IDENTITY();
            END;
            DECLARE @out TABLE(MessageKey BIGINT, PublicId UNIQUEIDENTIFIER);
            INSERT comm.Message(ThreadKey, ParentMessageKey, AuthorUserKey, TypeCode, BodyText, AskedOfUserKey, DueDate, CreatedAtUtc)
            OUTPUT inserted.MessageKey, inserted.PublicId INTO @out
            VALUES(@thread, @ParentKey, @AuthorKey, @Type, @Text, @AskedOfKey, @DueDate, @Now);
            SELECT MessageKey AS [Key], PublicId AS Id, @thread AS ThreadKey FROM @out;
            """, new { subjectType, subjectId, propertyKey, m.Mark, m.ParentKey, m.AuthorKey, m.Type, m.Text, m.AskedOfKey, m.DueDate, m.Now }, t, cancellationToken: ct));

    public static Task<Added> CommentAsync(DbConnection c, DbTransaction t, string subjectType, Guid subjectId, long? propertyKey, long userKey, string text, DateTime now, CancellationToken ct) =>
        AppendAsync(c, t, subjectType, subjectId, propertyKey, new NewMessage(userKey, MessageTypes.Comment, text, now), ct);
}
