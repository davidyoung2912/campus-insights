using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ConnectCommentRow
{
    public Guid AgreementId { get; set; }
    public Guid PackageId { get; set; }
    public Guid Id { get; set; }
    public string Side { get; set; } = "";
    public Guid? ReplyToId { get; set; }
    public string Note { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    /// <summary>A Campus publication on the package (C9) rather than a comment; a withdrawn one answers nothing.</summary>
    public bool Published { get; set; }
    public bool Withdrawn { get; set; }
}

public sealed class ConnectAccessEventRow
{
    public Guid AgreementId { get; set; }
    public string RoleCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
}

public interface IConnectRoomStore
{
    /// <summary>Every comment and reply on the approved packages of the named agreements, oldest first. The caller has already checked the agreements are the person's own or in the staff user's scope.</summary>
    Task<IReadOnlyList<ConnectCommentRow>> CommentsAsync(IReadOnlyCollection<Guid> agreementIds, CancellationToken ct);
    /// <summary>Adds a partner comment to an approved package of the agreement. NotFound when the package is not an approved one of that agreement; Conflict when too many comments already wait.</summary>
    Task<PartnerResult> AddCommentAsync(long userKey, DateTime now, Guid agreementId, Guid packageId, string role, string note, CancellationToken ct);
    /// <summary>Answers a waiting partner comment in the staff user's scope. NotFound outside scope; Conflict when it is not a partner comment or already has a reply.</summary>
    Task<PartnerResult> ReplyAsync(long staffKey, DateTime now, Guid commentId, string note, CancellationToken ct);
    Task RecordAccessAsync(long userKey, DateTime now, Guid agreementId, string role, string kind, CancellationToken ct);
    /// <summary>Access events of the named agreements since a time, newest first, at most <paramref name="limit"/> in all, with the full counts by kind.</summary>
    Task<(IReadOnlyList<ConnectAccessEventRow> Recent, IReadOnlyList<(Guid AgreementId, string Kind, int Count)> Counts)> EventsAsync(IReadOnlyCollection<Guid> agreementIds, DateTime sinceUtc, int limit, CancellationToken ct);
}

/// <summary>
/// Connect evidence room comments and the access trail (CON6). Every write re-checks its state under a row lock; a staff reply resolves the agreement through
/// <c>app.fnAllowedAgreement</c>, so an agreement outside their grants is simply not found. Keys stay in this layer.
/// </summary>
public sealed class DapperConnectRoomStore(IDbConnectionFactory db) : IConnectRoomStore
{
    public async Task<IReadOnlyList<ConnectCommentRow>> CommentsAsync(IReadOnlyCollection<Guid> agreementIds, CancellationToken ct)
    {
        if (agreementIds.Count == 0) return [];
        var ids = agreementIds.Distinct().ToArray();
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ConnectCommentRow>(new CommandDefinition("""
            SELECT ca.PublicId AS AgreementId, k.PublicId AS PackageId, m.PublicId AS Id, m.SideCode AS Side, r.PublicId AS ReplyToId, m.NoteText AS Note, m.CreatedAtUtc, CAST(0 AS BIT) AS Published, CAST(0 AS BIT) AS Withdrawn
            FROM app.ConnectComment m
            JOIN app.ConnectPackage k ON k.ConnectPackageKey = m.ConnectPackageKey
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            LEFT JOIN app.ConnectComment r ON r.ConnectCommentKey = m.ReplyToCommentKey
            WHERE ca.PublicId IN @ids AND k.StatusCode = N'APPROVED'
            UNION ALL
            SELECT ca.PublicId, k.PublicId, x.PublicId, N'CAMPUS', NULL,
              CASE WHEN x.WithdrawnAtUtc IS NOT NULL THEN N'(withdrawn)' WHEN x.ReplyByDate IS NULL THEN x.BodyText ELSE CONCAT(x.BodyText, N' Please reply by ', FORMAT(x.ReplyByDate, N'd MMM', N'en-GB'), N'.') END,
              x.PublishedAtUtc, CAST(1 AS BIT), CAST(CASE WHEN x.WithdrawnAtUtc IS NULL THEN 0 ELSE 1 END AS BIT)
            FROM app.Publication x
            JOIN app.ConnectPackage k ON k.ConnectPackageKey = x.ConnectPackageKey
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            WHERE ca.PublicId IN @ids AND k.StatusCode = N'APPROVED'
            ORDER BY CreatedAtUtc
            """, new { ids }, cancellationToken: ct))).ToList();
    }

    public async Task<PartnerResult> AddCommentAsync(long userKey, DateTime now, Guid agreementId, Guid packageId, string role, string note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var p = await c.QuerySingleOrDefaultAsync<(long PackageKey, long AgreementKey)?>(new CommandDefinition("""
            SELECT k.ConnectPackageKey, k.ConnectAgreementKey
            FROM app.ConnectPackage k WITH (UPDLOCK)
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            WHERE k.PublicId = @packageId AND ca.PublicId = @agreementId AND k.StatusCode = N'APPROVED'
            """, new { packageId, agreementId }, tx, cancellationToken: ct));
        if (p is not { } pk) return PartnerResult.NotFound;
        var waiting = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.ConnectComment m
            WHERE m.ConnectPackageKey = @pkey AND m.SideCode = N'PARTNER'
              AND NOT EXISTS (SELECT 1 FROM app.ConnectComment r WHERE r.ReplyToCommentKey = m.ConnectCommentKey)
              AND NOT EXISTS (SELECT 1 FROM app.Publication x WHERE x.ConnectPackageKey = m.ConnectPackageKey AND x.WithdrawnAtUtc IS NULL AND x.PublishedAtUtc > m.CreatedAtUtc)
            """, new { pkey = pk.PackageKey }, tx, cancellationToken: ct));
        if (ConnectRoomRules.CommentProblem(waiting) is not null) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectComment(ConnectPackageKey, SideCode, ReplyToCommentKey, AuthorUserKey, NoteText, CreatedAtUtc) VALUES(@pkey, N'PARTNER', NULL, @userKey, @note, @now);
            INSERT INTO app.ConnectAccessEvent(ConnectAgreementKey, UserKey, RoleCode, KindCode, OccurredAtUtc) VALUES(@akey, @userKey, @role, N'COMMENT_ADDED', @now);
            """, new { pkey = pk.PackageKey, akey = pk.AgreementKey, userKey, note, role, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> ReplyAsync(long staffKey, DateTime now, Guid commentId, string note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var m = await c.QuerySingleOrDefaultAsync<(long CommentKey, long PackageKey, string Side, bool Answered)?>(new CommandDefinition("""
            SELECT m.ConnectCommentKey, m.ConnectPackageKey, m.SideCode,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM app.ConnectComment r WHERE r.ReplyToCommentKey = m.ConnectCommentKey) THEN 1 ELSE 0 END AS BIT)
            FROM app.ConnectComment m WITH (UPDLOCK)
            JOIN app.ConnectPackage k ON k.ConnectPackageKey = m.ConnectPackageKey
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            WHERE m.PublicId = @commentId AND k.StatusCode = N'APPROVED'
              AND EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@staffKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            """, new { commentId, staffKey, now }, tx, cancellationToken: ct));
        if (m is not { } row) return PartnerResult.NotFound;
        if (ConnectRoomRules.ReplyProblem(row.Side, row.Answered) is not null) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectComment(ConnectPackageKey, SideCode, ReplyToCommentKey, AuthorUserKey, NoteText, CreatedAtUtc) VALUES(@pkey, N'CAMPUS', @ckey, @staffKey, @note, @now)
            """, new { pkey = row.PackageKey, ckey = row.CommentKey, staffKey, note, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task RecordAccessAsync(long userKey, DateTime now, Guid agreementId, string role, string kind, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectAccessEvent(ConnectAgreementKey, UserKey, RoleCode, KindCode, OccurredAtUtc)
            SELECT ca.ConnectAgreementKey, @userKey, @role, @kind, @now FROM app.ConnectAgreement ca WHERE ca.PublicId = @agreementId
            """, new { userKey, role, kind, now, agreementId }, cancellationToken: ct));
    }

    public async Task<(IReadOnlyList<ConnectAccessEventRow> Recent, IReadOnlyList<(Guid AgreementId, string Kind, int Count)> Counts)> EventsAsync(
        IReadOnlyCollection<Guid> agreementIds, DateTime sinceUtc, int limit, CancellationToken ct)
    {
        if (agreementIds.Count == 0) return ([], []);
        var ids = agreementIds.Distinct().ToArray();
        await using var c = await db.OpenAsync(ct);
        var recent = (await c.QueryAsync<ConnectAccessEventRow>(new CommandDefinition("""
            SELECT TOP (@limit) ca.PublicId AS AgreementId, e.RoleCode, e.KindCode, e.OccurredAtUtc
            FROM app.ConnectAccessEvent e JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = e.ConnectAgreementKey
            WHERE ca.PublicId IN @ids AND e.OccurredAtUtc >= @sinceUtc
            ORDER BY e.OccurredAtUtc DESC, e.ConnectAccessEventKey DESC
            """, new { ids, sinceUtc, limit }, cancellationToken: ct))).ToList();
        var counts = (await c.QueryAsync<(Guid AgreementId, string Kind, int Count)>(new CommandDefinition("""
            SELECT ca.PublicId, e.KindCode, COUNT(*)
            FROM app.ConnectAccessEvent e JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = e.ConnectAgreementKey
            WHERE ca.PublicId IN @ids AND e.OccurredAtUtc >= @sinceUtc
            GROUP BY ca.PublicId, e.KindCode
            """, new { ids, sinceUtc }, cancellationToken: ct))).ToList();
        return (recent, counts);
    }
}
