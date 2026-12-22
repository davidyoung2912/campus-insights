using CampusInsights.Api.Domain;
using Dapper;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Data;

public sealed class DecisionRow
{
    public string Source { get; set; } = ""; public string? ReviewCode { get; set; } public string Title { get; set; } = ""; public string? Detail { get; set; } public string? PropertyName { get; set; }
    public string DecidedByName { get; set; } = ""; public DateTime DecidedDate { get; set; } public string OutcomeCode { get; set; } = ""; public Guid? ActionId { get; set; }
}

/// <summary>A follow with what is needed to check it. The property key stays on the server.</summary>
public sealed class FollowCheckRow
{
    public long FollowKey { get; set; } public long AppUserKey { get; set; } public string KindCode { get; set; } = ""; public string? MeasureCode { get; set; } public long? PropertyKey { get; set; }
    public string Title { get; set; } = ""; public decimal? LastValue { get; set; } public int? LastCount { get; set; } public string? LastText { get; set; }
    public int OpenExceptions { get; set; } public string? ActionStatus { get; set; } public Guid? ActionId { get; set; }
}

public sealed class WinRow
{
    public Guid ActionId { get; set; } public string Title { get; set; } = ""; public string MeasureCode { get; set; } = ""; public decimal BaselineValue { get; set; } public long PropertyKey { get; set; } public string PropertyName { get; set; } = "";
}

public sealed record MinutesLine(string Title, string? Detail, bool IsAction, string DecidedByName);
public sealed record MinutesRow(string PackTitle, IReadOnlyList<MinutesLine> Lines);

/// <summary>Storage for R8. Every read applies the caller's access in SQL.</summary>
public interface ITeamworkStore
{
    Task<NoteThreadData?> ThreadAsync(long userKey, DateTime now, bool canPortfolio, Guid annotationId, CancellationToken ct);
    /// <summary>False when the note is not visible. A mention of someone who cannot see the note's property is ignored.</summary>
    Task<bool> ReplyAsync(long userKey, DateTime now, bool canPortfolio, Guid annotationId, string body, IReadOnlyList<Guid> mentions, CancellationToken ct);
    Task<bool> ResolveAsync(long userKey, DateTime now, bool canPortfolio, Guid annotationId, bool resolved, CancellationToken ct);

    Task<ViewShareData?> SharesAsync(long userKey, Guid viewId, CancellationToken ct);
    Task<bool> SetSharesAsync(long userKey, Guid viewId, IReadOnlyList<Guid> userIds, IReadOnlyList<string> roleCodes, CancellationToken ct);

    Task<IReadOnlyList<CollectionData>> CollectionsAsync(long userKey, CancellationToken ct);
    Task CreateCollectionAsync(long userKey, DateTime now, string title, string? roleCode, CancellationToken ct);
    Task<bool> AddItemAsync(long userKey, Guid collectionId, string title, string route, int max, CancellationToken ct);
    Task<bool> RemoveItemAsync(long userKey, Guid collectionId, Guid itemId, CancellationToken ct);
    Task<bool> RemoveCollectionAsync(long userKey, Guid collectionId, CancellationToken ct);

    Task<IReadOnlyList<DecisionRow>> DecisionsAsync(long userKey, DateTime now, Guid? propertyId, DateTime? since, CancellationToken ct);
    /// <summary>False when the property, meeting pack or action named is not the caller's to use.</summary>
    Task<bool> DecideAsync(long userKey, DateTime now, DateOnly today, RecordDecisionRequest request, CancellationToken ct);
    Task<MinutesRow?> MinutesAsync(long userKey, Guid packId, DateOnly date, CancellationToken ct);

    Task<IReadOnlyList<FollowData>> FollowsAsync(long userKey, DateTime now, CancellationToken ct);
    Task<bool> FollowAsync(long userKey, DateTime now, string kind, Guid? propertyId, Guid? actionId, string? measure, int max, CancellationToken ct);
    Task<bool> UnfollowAsync(long userKey, Guid followId, CancellationToken ct);
    Task<IReadOnlyList<FollowCheckRow>> FollowChecksAsync(DateTime now, CancellationToken ct);
    Task RecordCheckAsync(long followKey, decimal? value, int? count, string? text, DateTime now, CancellationToken ct);
    Task NotifyAsync(long userKey, string title, string summary, string route, Guid? relatedId, DateTime now, CancellationToken ct);

    Task<IReadOnlyList<SinceItemData>> NowYoursAsync(long userKey, DateTime now, DateTime since, CancellationToken ct);
    Task<IReadOnlyList<SinceItemData>> MovedAsync(long userKey, DateTime now, DateTime since, CancellationToken ct);
    Task<IReadOnlyList<WinRow>> WinCandidatesAsync(long userKey, DateTime now, DateTime since, CancellationToken ct);
}

public sealed class DapperTeamworkStore(IDbConnectionFactory db, ICommHub hub) : ITeamworkStore
{
    private sealed class ActionKeys { public long ActionItemKey { get; set; } public long PropertyKey { get; set; } }

    private const string NoteVisible = """
        a.PublicId = @annotationId AND a.RemovedAtUtc IS NULL
          AND ((a.PropertyKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = a.PropertyKey))
            OR (a.PropertyKey IS NULL AND a.ReportDefinitionKey IS NULL AND @canPortfolio = 1)
            OR EXISTS(SELECT 1 FROM app.ReportDefinition r WHERE r.ReportDefinitionKey = a.ReportDefinitionKey AND (r.AppUserKey = @userKey
                OR EXISTS(SELECT 1 FROM app.ReportRecipient rr WHERE rr.ReportDefinitionKey = r.ReportDefinitionKey AND rr.RecipientUserKey = @userKey AND rr.StatusCode = N'APPROVED'))))
        """;

    private sealed class NoteRef { public long AnnotationKey { get; set; } public long? PropertyKey { get; set; } public long AuthorUserKey { get; set; } public Guid? PropertyId { get; set; } public string BodyText { get; set; } = ""; }

    private static Task<NoteRef?> NoteAsync(System.Data.Common.DbConnection c, long userKey, DateTime now, bool canPortfolio, Guid annotationId, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<NoteRef?>(new CommandDefinition($"""
            SELECT a.AnnotationKey, a.PropertyKey, a.AuthorUserKey, p.PublicId AS PropertyId, a.BodyText
            FROM app.Annotation a LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE {NoteVisible}
            """, new { userKey, now, canPortfolio = canPortfolio ? 1 : 0, annotationId }, cancellationToken: ct));

    public async Task<NoteThreadData?> ThreadAsync(long userKey, DateTime now, bool canPortfolio, Guid annotationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var note = await NoteAsync(c, userKey, now, canPortfolio, annotationId, ct);
        if (note is null) return null;
        var replies = (await c.QueryAsync<NoteReplyData>(new CommandDefinition("""
            SELECT u.DisplayName AS AuthorName, CASE WHEN m.WithdrawnAtUtc IS NULL THEN m.BodyText ELSE N'(withdrawn)' END AS Body, m.CreatedAtUtc
            FROM comm.Thread t JOIN comm.Message m ON m.ThreadKey = t.ThreadKey JOIN app.AppUser u ON u.AppUserKey = m.AuthorUserKey
            WHERE t.SubjectTypeCode = N'NOTE' AND t.SubjectPublicId = @annotationId AND t.MarkText = N'' AND t.SideCode = N'INTERNAL' ORDER BY m.CreatedAtUtc, m.MessageKey
            """, new { annotationId }, cancellationToken: ct))).Select(r => r with { CreatedAtUtc = DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc) }).ToList();
        var resolver = await c.QuerySingleOrDefaultAsync<string?>(new CommandDefinition("SELECT u.DisplayName FROM app.AnnotationResolution x JOIN app.AppUser u ON u.AppUserKey = x.ResolvedByUserKey WHERE x.AnnotationKey = @key",
            new { key = note.AnnotationKey }, cancellationToken: ct));
        return new NoteThreadData(replies, resolver is not null, resolver);
    }

    public async Task<bool> ReplyAsync(long userKey, DateTime now, bool canPortfolio, Guid annotationId, string body, IReadOnlyList<Guid> mentions, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var note = await NoteAsync(c, userKey, now, canPortfolio, annotationId, ct);
        if (note is null) return false;
        await using (var tx = await c.BeginTransactionAsync(ct))
        {
            await ThreadSql.CommentAsync(c, tx, ThreadSubjects.Note, annotationId, note.PropertyKey, userKey, body, now, ct);
            await tx.CommitAsync(ct);
        }
        // Notices go only about a property note, and only to people who can see that property; the text itself is not copied into them.
        if (note.PropertyKey is { } property)
        {
            var route = $"/me/team?propertyId={note.PropertyId:D}&note={annotationId:D}";
            var told = (await c.QueryAsync<(long UserKey, bool Mentioned)>(new CommandDefinition("""
                SELECT u.AppUserKey AS UserKey, CAST(CASE WHEN u.PublicId IN @mentions THEN 1 ELSE 0 END AS BIT) AS Mentioned
                FROM app.AppUser u
                WHERE u.AppUserKey <> @userKey AND u.UserStatusCode = N'ACTIVE' AND (u.AppUserKey = @author OR u.PublicId IN @mentions)
                  AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @property)
                """, new { userKey, now, author = note.AuthorUserKey, mentions = mentions.Count == 0 ? new[] { Guid.Empty } : mentions.ToArray(), property }, cancellationToken: ct))).ToList();
            foreach (var group in told.GroupBy(x => x.Mentioned))
                await hub.PublishAsync(c, null, new CommMessage(group.Key ? "NOTE_MENTION" : "NOTE_REPLY", group.Select(x => x.UserKey).ToList(),
                    group.Key ? "You were mentioned on a note" : "Your note has a reply", "Open the team page to read it.", now) { PropertyKey = property, Route = route, ActorUserKey = userKey }, ct);
        }
        return true;
    }

    public async Task<bool> ResolveAsync(long userKey, DateTime now, bool canPortfolio, Guid annotationId, bool resolved, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var note = await NoteAsync(c, userKey, now, canPortfolio, annotationId, ct);
        if (note is null) return false;
        await c.ExecuteAsync(new CommandDefinition(resolved
            ? "INSERT INTO app.AnnotationResolution(AnnotationKey, ResolvedByUserKey, ResolvedAtUtc) SELECT @key, @userKey, @now WHERE NOT EXISTS(SELECT 1 FROM app.AnnotationResolution WHERE AnnotationKey = @key)"
            : "DELETE FROM app.AnnotationResolution WHERE AnnotationKey = @key", new { key = note.AnnotationKey, userKey, now }, cancellationToken: ct));
        return true;
    }

    private static Task<long?> OwnViewAsync(System.Data.Common.DbConnection c, long userKey, Guid viewId, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT SavedViewKey FROM app.SavedView WHERE PublicId = @viewId AND AppUserKey = @userKey", new { userKey, viewId }, cancellationToken: ct));

    public async Task<ViewShareData?> SharesAsync(long userKey, Guid viewId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await OwnViewAsync(c, userKey, viewId, ct) is not { } key) return null;
        var users = (await c.QueryAsync<Guid>(new CommandDefinition("SELECT u.PublicId FROM app.SavedViewShare s JOIN app.AppUser u ON u.AppUserKey = s.AppUserKey WHERE s.SavedViewKey = @key", new { key }, cancellationToken: ct))).ToList();
        var roles = (await c.QueryAsync<string>(new CommandDefinition("SELECT RoleCode FROM app.SavedViewShare WHERE SavedViewKey = @key AND RoleCode IS NOT NULL", new { key }, cancellationToken: ct))).ToList();
        return new ViewShareData(users, roles);
    }

    public async Task<bool> SetSharesAsync(long userKey, Guid viewId, IReadOnlyList<Guid> userIds, IReadOnlyList<string> roleCodes, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT SavedViewKey FROM app.SavedView WHERE PublicId = @viewId AND AppUserKey = @userKey", new { userKey, viewId }, tx, cancellationToken: ct));
        if (key is null) return false;
        await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.SavedViewShare WHERE SavedViewKey = @key", new { key }, tx, cancellationToken: ct));
        if (userIds.Count > 0)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.SavedViewShare(SavedViewKey, AppUserKey) SELECT @key, u.AppUserKey FROM app.AppUser u WHERE u.PublicId IN @userIds AND u.UserStatusCode = N'ACTIVE'",
                new { key, userIds }, tx, cancellationToken: ct));
        if (roleCodes.Count > 0)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.SavedViewShare(SavedViewKey, RoleCode) SELECT @key, r.RoleCode FROM app.Role r WHERE r.RoleCode IN @roleCodes", new { key, roleCodes }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    private sealed class CollectionRowDb { public long CollectionKey { get; set; } public Guid CollectionId { get; set; } public string Title { get; set; } = ""; public string? TeamRoleCode { get; set; } public string OwnerName { get; set; } = ""; public bool IsOwner { get; set; } }
    private sealed class ItemRowDb { public long CollectionKey { get; set; } public Guid ItemId { get; set; } public string Title { get; set; } = ""; public string Route { get; set; } = ""; }

    private const string CollectionVisible = """
        (c.OwnerUserKey = @userKey OR EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.Role r ON r.RoleKey = ur.RoleKey WHERE ur.AppUserKey = @userKey AND r.RoleCode = c.TeamRoleCode))
        """;

    public async Task<IReadOnlyList<CollectionData>> CollectionsAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<CollectionRowDb>(new CommandDefinition($"""
            SELECT c.CollectionKey, c.PublicId AS CollectionId, c.Title, c.TeamRoleCode, u.DisplayName AS OwnerName, CAST(CASE WHEN c.OwnerUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsOwner
            FROM app.ViewCollection c JOIN app.AppUser u ON u.AppUserKey = c.OwnerUserKey WHERE {CollectionVisible} ORDER BY c.Title, c.CollectionKey
            """, new { userKey }, cancellationToken: ct))).ToList();
        var items = (await c.QueryAsync<ItemRowDb>(new CommandDefinition($"""
            SELECT i.CollectionKey, i.PublicId AS ItemId, i.Title, i.Route FROM app.ViewCollectionItem i JOIN app.ViewCollection c ON c.CollectionKey = i.CollectionKey
            WHERE {CollectionVisible} ORDER BY i.CollectionItemKey
            """, new { userKey }, cancellationToken: ct))).ToList();
        return rows.Select(r => new CollectionData(r.CollectionId, r.Title, r.TeamRoleCode, r.OwnerName, r.IsOwner,
            items.Where(i => i.CollectionKey == r.CollectionKey).Select(i => new CollectionItemData(i.ItemId, i.Title, i.Route)).ToList())).ToList();
    }

    public async Task CreateCollectionAsync(long userKey, DateTime now, string title, string? roleCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ViewCollection(OwnerUserKey, Title, TeamRoleCode, CreatedAtUtc) VALUES(@userKey, @title, @roleCode, @now)", new { userKey, title, roleCode, now }, cancellationToken: ct));
    }

    public async Task<bool> AddItemAsync(long userKey, Guid collectionId, string title, string route, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            INSERT INTO app.ViewCollectionItem(CollectionKey, Title, Route)
            SELECT c.CollectionKey, @title, @route FROM app.ViewCollection c WHERE c.PublicId = @collectionId AND {CollectionVisible}
              AND (SELECT COUNT(*) FROM app.ViewCollectionItem i WHERE i.CollectionKey = c.CollectionKey) < @max
            """, new { userKey, collectionId, title, route, max }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> RemoveItemAsync(long userKey, Guid collectionId, Guid itemId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            DELETE i FROM app.ViewCollectionItem i JOIN app.ViewCollection c ON c.CollectionKey = i.CollectionKey WHERE i.PublicId = @itemId AND c.PublicId = @collectionId AND {CollectionVisible}
            """, new { userKey, collectionId, itemId }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> RemoveCollectionAsync(long userKey, Guid collectionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ViewCollection WHERE PublicId = @collectionId AND OwnerUserKey = @userKey", new { userKey, collectionId }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<DecisionRow>> DecisionsAsync(long userKey, DateTime now, Guid? propertyId, DateTime? since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DecisionRow>(new CommandDefinition("""
            SELECT TOP (200) * FROM (
              SELECT CASE WHEN d.MeetingPackKey IS NULL THEN N'NOTED' ELSE N'MEETING' END AS Source, CAST(NULL AS NVARCHAR(30)) AS ReviewCode, d.Title, d.Detail, p.PropertyName, u.DisplayName AS DecidedByName,
                     d.DecidedDate, N'DECIDED' AS OutcomeCode, a.PublicId AS ActionId
              FROM app.Decision d JOIN app.AppUser u ON u.AppUserKey = d.DecidedByUserKey
              LEFT JOIN dw.DimProperty p ON p.PropertyKey = d.PropertyKey LEFT JOIN app.ActionItem a ON a.ActionItemKey = d.ActionItemKey
              WHERE (d.DecidedByUserKey = @userKey OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = d.PropertyKey)
                  OR EXISTS(SELECT 1 FROM app.DecisionRequest q WHERE q.DecisionKey = d.DecisionKey AND (q.RequestedByUserKey = @userKey
                    OR EXISTS(SELECT 1 FROM app.DecisionView w WHERE w.DecisionRequestKey = q.DecisionRequestKey AND w.AppUserKey = @userKey))))
                AND (@propertyId IS NULL OR p.PublicId = @propertyId)
              UNION ALL
              SELECT N'REVIEW', r.ReviewCode, r.Title, r.Note, p.PropertyName, u.DisplayName, r.DecidedDate, r.StatusCode, NULL
              FROM app.ReviewRecord r JOIN app.AppUser u ON u.AppUserKey = r.DecidedByUserKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
              WHERE r.StatusCode IN(N'APPROVED', N'REJECTED') AND r.DecidedDate IS NOT NULL
                AND (EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = r.PropertyKey)
                  OR EXISTS(SELECT 1 FROM app.fnAllowedProject(@userKey, @now) ap WHERE ap.ProjectKey = r.ProjectKey))
                AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            ) x
            WHERE (@since IS NULL OR x.DecidedDate >= CAST(@since AS DATE))
            ORDER BY x.DecidedDate DESC, x.Title
            """, new { userKey, now, propertyId, since }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> DecideAsync(long userKey, DateTime now, DateOnly today, RecordDecisionRequest r, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        long? property = null, pack = null, action = null;
        if (r.PropertyId is { } pid && (property = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @pid", new { userKey, now, pid }, cancellationToken: ct))) is null)
            return false;
        if (r.MeetingPackId is { } mid && (pack = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                $"SELECT m.MeetingPackKey FROM app.MeetingPack m WHERE m.PublicId = @mid AND {DapperMeetingStore.Runs}", new { userKey, mid }, cancellationToken: ct))) is null)
            return false;
        if (r.ActionId is { } aid && (action = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                "SELECT a.ActionItemKey FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @aid", new { userKey, now, aid }, cancellationToken: ct))) is null)
            return false;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.Decision(DecidedByUserKey, PropertyKey, MeetingPackKey, ActionItemKey, Title, Detail, DecidedDate) VALUES(@userKey, @property, @pack, @action, @title, @detail, @today)
            """, new { userKey, property, pack, action, title = r.Title!.Trim(), detail = r.Detail?.Trim(), today }, cancellationToken: ct));
        return true;
    }

    public async Task<MinutesRow?> MinutesAsync(long userKey, Guid packId, DateOnly date, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var title = await c.QuerySingleOrDefaultAsync<string?>(new CommandDefinition($"SELECT m.Title FROM app.MeetingPack m WHERE m.PublicId = @packId AND {DapperMeetingStore.OnPack}", new { userKey, packId }, cancellationToken: ct));
        if (title is null) return null;
        var lines = (await c.QueryAsync<MinutesLine>(new CommandDefinition("""
            SELECT d.Title, d.Detail, CAST(CASE WHEN d.ActionItemKey IS NULL THEN 0 ELSE 1 END AS BIT) AS IsAction, u.DisplayName AS DecidedByName
            FROM app.Decision d JOIN app.MeetingPack m ON m.MeetingPackKey = d.MeetingPackKey JOIN app.AppUser u ON u.AppUserKey = d.DecidedByUserKey
            WHERE m.PublicId = @packId AND d.DecidedDate = @date
              AND (d.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, SYSUTCDATETIME()) al WHERE al.PropertyKey = d.PropertyKey))
            ORDER BY d.DecisionKey
            """, new { userKey, packId, date }, cancellationToken: ct))).ToList();
        return new MinutesRow(title, lines);
    }

    public async Task<IReadOnlyList<FollowData>> FollowsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<FollowData>(new CommandDefinition("""
            SELECT f.PublicId AS FollowId, f.KindCode, COALESCE(a.Title, p.PropertyName) AS Title, f.MeasureCode, p.PublicId AS PropertyId, a.PublicId AS ActionId
            FROM app.Follow f JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = f.PropertyKey
            LEFT JOIN app.ActionItem a ON a.ActionItemKey = f.ActionItemKey
            WHERE f.AppUserKey = @userKey ORDER BY f.FollowKey DESC
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> FollowAsync(long userKey, DateTime now, string kind, Guid? propertyId, Guid? actionId, string? measure, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        long? property, action = null;
        if (kind == "ACTION")
        {
            var found = await c.QuerySingleOrDefaultAsync<ActionKeys>(new CommandDefinition(
                "SELECT a.ActionItemKey, a.PropertyKey FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId",
                new { userKey, now, actionId }, cancellationToken: ct));
            if (found is null) return false;
            (action, property) = (found.ActionItemKey, found.PropertyKey);
        }
        else
        {
            property = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId", new { userKey, now, propertyId }, cancellationToken: ct));
            if (property is null) return false;
        }
        // Following the same thing twice keeps the first follow.
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.Follow(AppUserKey, KindCode, PropertyKey, ActionItemKey, MeasureCode, CreatedAtUtc)
            SELECT @userKey, @kind, @property, @action, @measure, @now
            WHERE NOT EXISTS(SELECT 1 FROM app.Follow f WHERE f.AppUserKey = @userKey AND f.KindCode = @kind AND f.PropertyKey = @property
                    AND ISNULL(f.ActionItemKey, 0) = ISNULL(@action, 0) AND ISNULL(f.MeasureCode, N'') = ISNULL(@measure, N''))
              AND (SELECT COUNT(*) FROM app.Follow x WHERE x.AppUserKey = @userKey) < @max
            """, new { userKey, kind, property, action, measure, now, max }, cancellationToken: ct));
        return true;
    }

    public async Task<bool> UnfollowAsync(long userKey, Guid followId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.Follow WHERE PublicId = @followId AND AppUserKey = @userKey", new { userKey, followId }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<FollowCheckRow>> FollowChecksAsync(DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // A follower who has since lost the property or portfolio access is skipped.
        return (await c.QueryAsync<FollowCheckRow>(new CommandDefinition("""
            SELECT f.FollowKey, f.AppUserKey, f.KindCode, f.MeasureCode, f.PropertyKey, COALESCE(a.Title, p.PropertyName) AS Title, f.LastValue, f.LastCount, f.LastText,
                   (SELECT COUNT(*) FROM app.Exception e WHERE e.PropertyKey = f.PropertyKey AND e.StatusCode IN(N'OPEN', N'IN_PROGRESS')) AS OpenExceptions,
                   a.StatusCode AS ActionStatus, a.PublicId AS ActionId
            FROM app.Follow f JOIN app.AppUser u ON u.AppUserKey = f.AppUserKey AND u.UserStatusCode = N'ACTIVE'
            JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey LEFT JOIN app.ActionItem a ON a.ActionItemKey = f.ActionItemKey
            WHERE EXISTS(SELECT 1 FROM app.fnAllowedProperty(f.AppUserKey, @now) al WHERE al.PropertyKey = f.PropertyKey)
              AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey
                    WHERE ur.AppUserKey = f.AppUserKey AND pm.PermissionCode = N'PORTFOLIO.READ' AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now))
            """, new { now }, cancellationToken: ct))).ToList();
    }

    public async Task RecordCheckAsync(long followKey, decimal? value, int? count, string? text, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.Follow SET LastValue = @value, LastCount = @count, LastText = @text, LastCheckedAtUtc = @now WHERE FollowKey = @followKey",
            new { followKey, value, count, text, now }, cancellationToken: ct));
    }

    public async Task NotifyAsync(long userKey, string title, string summary, string route, Guid? relatedId, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await hub.PublishAsync(c, null, new CommMessage(relatedId is null ? "FOLLOW_PROPERTY" : "FOLLOW_ACTION", [userKey], title, summary, now) { SubjectId = relatedId, Route = route }, ct);
    }

    public async Task<IReadOnlyList<SinceItemData>> NowYoursAsync(long userKey, DateTime now, DateTime since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SinceItemData>(new CommandDefinition("""
            SELECT TOP (10) a.Title, p.PropertyName AS Detail, N'/work/actions/' + CONVERT(NVARCHAR(36), a.PublicId) AS Route
            FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE a.AssignedToUserKey = @userKey AND a.CreatedAtUtc >= @since AND a.StatusCode NOT IN(N'COMPLETED', N'CANCELLED')
            ORDER BY a.CreatedAtUtc DESC
            """, new { userKey, now, since }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<SinceItemData>> MovedAsync(long userKey, DateTime now, DateTime since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SinceItemData>(new CommandDefinition("""
            SELECT TOP (10) e.Title, p.PropertyName AS Detail, N'/work/exceptions/' + CONVERT(NVARCHAR(36), e.PublicId) AS Route
            FROM app.Exception e JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = e.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
            WHERE e.DetectedAtUtc >= @since
            ORDER BY e.DetectedAtUtc DESC
            """, new { userKey, now, since }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<WinRow>> WinCandidatesAsync(long userKey, DateTime now, DateTime since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<WinRow>(new CommandDefinition("""
            SELECT TOP (20) a.PublicId AS ActionId, a.Title, m.MeasureCode, m.BaselineValue, a.PropertyKey, p.PropertyName
            FROM app.ActionItem a JOIN app.ActionMeasure m ON m.ActionItemKey = a.ActionItemKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE a.StatusCode = N'COMPLETED' AND a.CompletedAtUtc >= @since AND m.BaselineValue IS NOT NULL
            ORDER BY a.CompletedAtUtc DESC
            """, new { userKey, now, since }, cancellationToken: ct))).ToList();
    }
}
