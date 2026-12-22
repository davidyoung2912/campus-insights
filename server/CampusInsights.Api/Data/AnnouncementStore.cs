using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>An announcement as one person may act on it. Keys stay in the data layer and the service.</summary>
public sealed class AnnouncementRecord
{
    public long Key { get; set; }
    public Guid Id { get; set; }
    public string Audience { get; set; } = "";
    public string Scope { get; set; } = "";
    public long? PropertyKey { get; set; }
    public long? RegionKey { get; set; }
    public string ScopeName { get; set; } = "";
    public string? DutyCode { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateOnly EffectiveDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public bool NeedsConfirm { get; set; }
    public string? SourceType { get; set; }
    public string? SourceText { get; set; }
    public bool PostToSlack { get; set; }
    public string State { get; set; } = "";
    public long ByKey { get; set; }
    public string ByName { get; set; } = "";
    public bool Addressed { get; set; }
    public bool Confirmed { get; set; }
    /// <summary>The person's access covers every property in the announcement's scope.</summary>
    public bool Covers { get; set; }
}

public sealed record NewAnnouncement(string Audience, string Scope, long? PropertyKey, long? RegionKey, string? DutyCode, string Title, string Body,
    DateOnly Effective, DateOnly Expiry, bool NeedsConfirm, bool PostToSlack, string? SourceType, string? SourceText, string State);

/// <summary>A property or region in the person's scope. The key never leaves the server.</summary>
public sealed record ScopedPlace(long Key, Guid Id, string Name);

public interface IAnnouncementStore
{
    Task<IReadOnlyList<ScopedPlace>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Regions the person sees every active property of.</summary>
    Task<IReadOnlyList<ScopedPlace>> RegionsAsync(long userKey, DateTime now, CancellationToken ct);
    Task<bool> CoversCompanyAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>What was addressed to the person, what they wrote and what waits for their approval.</summary>
    Task<IReadOnlyList<AnnouncementRecord>> ListAsync(long userKey, DateTime now, DateOnly today, bool approver, CancellationToken ct);
    Task<AnnouncementRecord?> FindAsync(long userKey, DateTime now, Guid id, CancellationToken ct);
    Task<IReadOnlyList<AnnouncementCoverage>> CoverageAsync(long key, CancellationToken ct);
    Task<IReadOnlyList<AnnouncementQuestionData>> QuestionsAsync(long key, long userKey, bool answers, CancellationToken ct);
    Task<Guid> CreateAsync(long userKey, DateTime now, DateOnly today, NewAnnouncement request, CancellationToken ct);
    Task<bool> DecideAsync(long userKey, DateTime now, DateOnly today, AnnouncementRecord row, bool approve, CancellationToken ct);
    Task ConfirmAsync(long userKey, DateTime now, long key, CancellationToken ct);
    Task<int> RemindAsync(long userKey, DateTime now, DateOnly today, AnnouncementRecord row, CancellationToken ct);
    Task WithdrawAsync(long key, CancellationToken ct);
    Task AskAsync(long userKey, DateTime now, AnnouncementRecord row, string text, CancellationToken ct);
    /// <summary>False when there is no such unanswered question on this announcement.</summary>
    Task<bool> AnswerAsync(long userKey, DateTime now, AnnouncementRecord row, Guid questionId, string text, CancellationToken ct);
}

public sealed class DapperAnnouncementStore(IDbConnectionFactory db, ICommHub hub) : IAnnouncementStore
{
    private const string Staff = "u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode IN(N'EMPLOYEE', N'LIVING_STAFF', N'LEASING_STAFF')";

    private const string InScope = "p.IsActive = 1 AND (@PropertyKey IS NULL OR p.PropertyKey = @PropertyKey) AND (@RegionKey IS NULL OR p.RegionKey = @RegionKey)";

    /// <summary>How many properties of the scope on the row the user `u` or @userKey may not see: none means their access covers it.</summary>
    private const string Uncovered = """
        NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.IsActive = 1 AND (n.PropertyKey IS NULL OR p.PropertyKey = n.PropertyKey) AND (n.RegionKey IS NULL OR p.RegionKey = n.RegionKey)
          AND p.PropertyKey NOT IN(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now)))
        """;

    private const string Columns = $"""
        SELECT n.AnnouncementKey AS [Key], n.PublicId AS Id, n.AudienceCode AS Audience, n.ScopeTypeCode AS Scope, n.PropertyKey, n.RegionKey,
          COALESCE(dp.PropertyName, dr.RegionName, N'Company') AS ScopeName, n.DutyCode, n.Title, n.BodyText AS Body, n.EffectiveDate, n.ExpiryDate, n.NeedsConfirm,
          n.SourceTypeCode AS SourceType, n.SourceText, n.PostToSlack, n.StateCode AS State, n.ByUserKey AS ByKey, w.DisplayName AS ByName,
          CAST(CASE WHEN k.AcknowledgementKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Addressed,
          CAST(CASE WHEN k.ConfirmedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Confirmed,
          CAST(CASE WHEN {Uncovered} THEN 1 ELSE 0 END AS BIT) AS Covers
        FROM app.Announcement n JOIN app.AppUser w ON w.AppUserKey = n.ByUserKey
        LEFT JOIN dw.DimProperty dp ON dp.PropertyKey = n.PropertyKey LEFT JOIN dw.DimRegion dr ON dr.RegionKey = n.RegionKey
        LEFT JOIN app.Acknowledgement k ON k.AnnouncementKey = n.AnnouncementKey AND k.AppUserKey = @userKey
        """;

    public async Task<IReadOnlyList<ScopedPlace>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long Key, Guid Id, string Name)>(new CommandDefinition(
                "SELECT p.PropertyKey, p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName",
                new { userKey, now }, cancellationToken: ct)))
            .Select(x => new ScopedPlace(x.Key, x.Id, x.Name)).ToList();
    }

    public async Task<IReadOnlyList<ScopedPlace>> RegionsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long Key, Guid Id, string Name)>(new CommandDefinition("""
                SELECT g.RegionKey, g.PublicId, g.RegionName FROM dw.DimRegion g
                WHERE NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.RegionKey = g.RegionKey AND p.IsActive = 1
                  AND p.PropertyKey NOT IN(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now)))
                ORDER BY g.SortOrder
                """, new { userKey, now }, cancellationToken: ct)))
            .Select(x => new ScopedPlace(x.Key, x.Id, x.Name)).ToList();
    }

    public async Task<bool> CoversCompanyAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM dw.DimProperty p WHERE p.IsActive = 1 AND p.PropertyKey NOT IN(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now))",
            new { userKey, now }, cancellationToken: ct)) == 0;
    }

    public async Task<IReadOnlyList<AnnouncementRecord>> ListAsync(long userKey, DateTime now, DateOnly today, bool approver, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AnnouncementRecord>(new CommandDefinition($"""
            SELECT TOP (100) x.* FROM ({Columns}
              WHERE n.ByUserKey = @userKey
                OR (k.AcknowledgementKey IS NOT NULL AND n.StateCode = N'PUBLISHED' AND n.EffectiveDate <= @today AND n.ExpiryDate >= @today)
                OR (@approver = 1 AND n.StateCode = N'PENDING')) x
            WHERE x.ByKey = @userKey OR x.Addressed = 1 OR x.Covers = 1
            ORDER BY x.[Key] DESC
            """, new { userKey, now, today, approver }, cancellationToken: ct))).ToList();
    }

    public async Task<AnnouncementRecord?> FindAsync(long userKey, DateTime now, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<AnnouncementRecord>(new CommandDefinition(Columns + " WHERE n.PublicId = @id", new { userKey, now, id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AnnouncementCoverage>> CoverageAsync(long key, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(string Name, int Asked, int Confirmed)>(new CommandDefinition("""
                SELECT COALESCE(p.PropertyName, N'Several properties'), COUNT(*), COUNT(k.ConfirmedAtUtc)
                FROM app.Acknowledgement k LEFT JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey
                WHERE k.AnnouncementKey = @key GROUP BY p.PropertyName ORDER BY p.PropertyName
                """, new { key }, cancellationToken: ct)))
            .Select(x => new AnnouncementCoverage(x.Name, x.Asked, x.Confirmed, AnnouncementRules.Percent(x.Confirmed, x.Asked))).ToList();
    }

    public async Task<IReadOnlyList<AnnouncementQuestionData>> QuestionsAsync(long key, long userKey, bool answers, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // An answered question is shown to everyone it was sent to; an open one only to who asked it and who answers.
        return (await c.QueryAsync<(Guid Id, string Text, DateTime AskedAt, string? Answer, string? By, long AskedBy)>(new CommandDefinition("""
                SELECT q.PublicId, q.QuestionText, q.AskedAtUtc, q.AnswerText, u.DisplayName, q.AskedByUserKey
                FROM app.AnnouncementQuestion q LEFT JOIN app.AppUser u ON u.AppUserKey = q.AnsweredByUserKey
                WHERE q.AnnouncementKey = @key AND (@answers = 1 OR q.AnsweredAtUtc IS NOT NULL OR q.AskedByUserKey = @userKey)
                ORDER BY q.AnnouncementQuestionKey
                """, new { key, userKey, answers }, cancellationToken: ct)))
            .Select(x => new AnnouncementQuestionData(x.Id, x.Text, DateTime.SpecifyKind(x.AskedAt, DateTimeKind.Utc), x.Answer, x.By, x.AskedBy == userKey, answers && x.Answer is null))
            .ToList();
    }

    private sealed class Recipient
    {
        public long UserKey { get; set; }
        public string Domain { get; set; } = "";
        public long? OnlyPropertyKey { get; set; }
    }

    private static async Task<List<Recipient>> RecipientsAsync(DbConnection c, DbTransaction tx, long authorKey, long? propertyKey, long? regionKey, string? dutyCode, DateTime now, CancellationToken ct) =>
        (await c.QueryAsync<Recipient>(new CommandDefinition($"""
            SELECT u.AppUserKey AS UserKey, u.AccessDomainCode AS Domain, x.OnlyPropertyKey
            FROM app.AppUser u
            CROSS APPLY(SELECT COUNT(*) AS Properties, CASE WHEN COUNT(*) = 1 THEN MIN(p.PropertyKey) END AS OnlyPropertyKey
              FROM app.fnAllowedProperty(u.AppUserKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE {InScope}) x
            WHERE {Staff} AND x.Properties > 0 AND u.AppUserKey <> @authorKey
              AND (@dutyCode IS NULL OR EXISTS(SELECT 1 FROM app.Responsibility r WHERE r.DutyCode = @dutyCode AND (r.PrimaryUserKey = u.AppUserKey OR r.BackupUserKey = u.AppUserKey)
                AND r.EffectiveStartUtc <= @now AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc > @now)
                AND (r.ScopeTypeCode = N'ORGANIZATION' OR EXISTS(SELECT 1 FROM dw.DimProperty p WHERE {InScope} AND (p.PropertyKey = r.PropertyKey OR p.RegionKey = r.RegionKey)))))
            """, new { authorKey, PropertyKey = propertyKey, RegionKey = regionKey, dutyCode, now }, tx, cancellationToken: ct))).ToList();

    private static string RouteFor(string domain, Guid id) => domain switch
    {
        AccessRules.LivingStaff => "/living/team/announcements",
        AccessRules.LeasingStaff => "/leasing/team/announcements",
        _ => $"/work/announcements/{id:D}",
    };

    private sealed class PublishRow
    {
        public Guid Id { get; set; }
        public string Audience { get; set; } = "";
        public long? PropertyKey { get; set; }
        public long? RegionKey { get; set; }
        public string? DutyCode { get; set; }
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public DateOnly ExpiryDate { get; set; }
        public bool NeedsConfirm { get; set; }
        public bool PostToSlack { get; set; }
        public long ByKey { get; set; }
    }

    /// <summary>Staff are recorded and told; residents and families get it in the store they already read.</summary>
    private async Task PublishAsync(DbConnection c, DbTransaction tx, long key, DateTime now, DateOnly today, CancellationToken ct)
    {
        var n = await c.QuerySingleAsync<PublishRow>(new CommandDefinition("""
            SELECT PublicId AS Id, AudienceCode AS Audience, PropertyKey, RegionKey, DutyCode, Title, BodyText AS Body, ExpiryDate, NeedsConfirm, PostToSlack, ByUserKey AS ByKey
            FROM app.Announcement WHERE AnnouncementKey = @key
            """, new { key }, tx, cancellationToken: ct));
        if (n.Audience == AnnouncementRules.Staff)
        {
            var people = await RecipientsAsync(c, tx, n.ByKey, n.PropertyKey, n.RegionKey, n.DutyCode, now, ct);
            foreach (var p in people)
                await c.ExecuteAsync(new CommandDefinition(
                    "INSERT app.Acknowledgement(AnnouncementKey, AppUserKey, PropertyKey, AskedAtUtc) VALUES(@key, @UserKey, @OnlyPropertyKey, @now)",
                    new { key, p.UserKey, p.OnlyPropertyKey, now }, tx, cancellationToken: ct));
            foreach (var group in people.GroupBy(p => p.Domain))
                await hub.PublishAsync(c, tx, new CommMessage(n.NeedsConfirm ? "ANNOUNCEMENT_CONFIRM" : "ANNOUNCEMENT", group.Select(p => p.UserKey).ToList(), n.Title, n.Body, now)
                {
                    SubjectId = n.Id, PropertyKey = n.PropertyKey, Route = RouteFor(group.Key, n.Id), ActorUserKey = n.ByKey,
                    NoSlack = !n.PostToSlack, DedupText = $"ANNOUNCEMENT:{n.Id:N}:{group.Key}",
                }, ct);
            return;
        }

        var args = new { PropertyKey = n.PropertyKey, RegionKey = n.RegionKey, n.Title, n.Body, today, now, ends = n.ExpiryDate.AddDays(1).ToDateTime(TimeOnly.MinValue) };
        var sql = n.Audience == AnnouncementRules.Residents
            ? $"INSERT app.PropertyAnnouncement(PropertyKey, CategoryCode, Title, BodyText, PostedDate) SELECT p.PropertyKey, N'NOTICE', @Title, @Body, @today FROM dw.DimProperty p WHERE {InScope}"
            : $"INSERT app.FamilyPropertyNotice(PropertyKey, KindCode, Title, Body, PostedUtc, EndsUtc) SELECT p.PropertyKey, N'SERVICE', @Title, @Body, @now, CASE WHEN @ends > @now THEN @ends END FROM dw.DimProperty p WHERE {InScope}";
        await c.ExecuteAsync(new CommandDefinition(sql, args, tx, cancellationToken: ct));
    }

    public async Task<Guid> CreateAsync(long userKey, DateTime now, DateOnly today, NewAnnouncement r, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var (key, id) = await c.QuerySingleAsync<(long, Guid)>(new CommandDefinition("""
            INSERT app.Announcement(AudienceCode, ScopeTypeCode, PropertyKey, RegionKey, DutyCode, Title, BodyText, EffectiveDate, ExpiryDate, NeedsConfirm, SourceTypeCode, SourceText,
              PostToSlack, StateCode, ByUserKey, CreatedAtUtc)
            OUTPUT inserted.AnnouncementKey, inserted.PublicId
            VALUES(@Audience, @Scope, @PropertyKey, @RegionKey, @DutyCode, @Title, @Body, @Effective, @Expiry, @NeedsConfirm, @SourceType, @SourceText, @PostToSlack, @State, @userKey, @now)
            """, new { r.Audience, r.Scope, r.PropertyKey, r.RegionKey, r.DutyCode, r.Title, r.Body, r.Effective, r.Expiry, r.NeedsConfirm, r.SourceType, r.SourceText, r.PostToSlack, r.State, userKey, now },
            tx, cancellationToken: ct));
        if (r.State == AnnouncementRules.Published) await PublishAsync(c, tx, key, now, today, ct);
        else
        {
            // Up to three people who may approve: they see the whole scope and may act, and did not write it.
            var approvers = (await c.QueryAsync<long>(new CommandDefinition($"""
                SELECT TOP (3) u.AppUserKey FROM app.AppUser u
                WHERE u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE' AND u.AppUserKey <> @userKey
                  AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey AND pm.PermissionCode = @write
                    WHERE ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now))
                  AND NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE {InScope} AND p.PropertyKey NOT IN(SELECT PropertyKey FROM app.fnAllowedProperty(u.AppUserKey, @now)))
                ORDER BY u.AppUserKey
                """, new { userKey, now, write = Auth.PermissionCodes.ActionsWrite, r.PropertyKey, r.RegionKey }, tx, cancellationToken: ct))).ToList();
            await hub.PublishAsync(c, tx, new CommMessage("ANNOUNCEMENT_APPROVAL", approvers, "An announcement needs your approval", r.Title, now)
            {
                SubjectId = id, PropertyKey = r.PropertyKey, Route = $"/work/announcements/{id:D}", ActorUserKey = userKey,
            }, ct);
        }
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<bool> DecideAsync(long userKey, DateTime now, DateOnly today, AnnouncementRecord row, bool approve, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Announcement SET StateCode = @state, DecidedByUserKey = @userKey, DecidedAtUtc = @now WHERE AnnouncementKey = @Key AND StateCode = N'PENDING'",
            new { state = approve ? AnnouncementRules.Published : AnnouncementRules.Returned, userKey, now, row.Key }, tx, cancellationToken: ct));
        if (changed != 1) return false;
        if (approve) await PublishAsync(c, tx, row.Key, now, today, ct);
        else
            await hub.PublishAsync(c, tx, new CommMessage("ANNOUNCEMENT_RETURNED", [row.ByKey], "Your announcement was returned", row.Title, now)
            {
                SubjectId = row.Id, PropertyKey = row.PropertyKey, Route = $"/work/announcements/{row.Id:D}", ActorUserKey = userKey,
            }, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task ConfirmAsync(long userKey, DateTime now, long key, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Acknowledgement SET ConfirmedAtUtc = @now WHERE AnnouncementKey = @key AND AppUserKey = @userKey AND ConfirmedAtUtc IS NULL",
            new { now, key, userKey }, cancellationToken: ct));
    }

    public async Task<int> RemindAsync(long userKey, DateTime now, DateOnly today, AnnouncementRecord row, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        // One reminder a day, however often the button is pressed.
        var claimed = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Announcement SET RemindedAtUtc = @now WHERE AnnouncementKey = @Key AND (RemindedAtUtc IS NULL OR RemindedAtUtc < @since)",
            new { now, row.Key, since = now.AddHours(-24) }, tx, cancellationToken: ct));
        if (claimed != 1) return 0;
        var waiting = (await c.QueryAsync<(long UserKey, string Domain)>(new CommandDefinition(
            "SELECT u.AppUserKey, u.AccessDomainCode FROM app.Acknowledgement k JOIN app.AppUser u ON u.AppUserKey = k.AppUserKey WHERE k.AnnouncementKey = @Key AND k.ConfirmedAtUtc IS NULL",
            new { row.Key }, tx, cancellationToken: ct))).ToList();
        foreach (var group in waiting.GroupBy(p => p.Domain))
            await hub.PublishAsync(c, tx, new CommMessage("ANNOUNCEMENT_CONFIRM", group.Select(p => p.UserKey).ToList(), $"Reminder: {row.Title}", "Please read and confirm.", now)
            {
                SubjectId = row.Id, PropertyKey = row.PropertyKey, Route = RouteFor(group.Key, row.Id), ActorUserKey = userKey, NoSlack = true,
            }, ct);
        await tx.CommitAsync(ct);
        return waiting.Count;
    }

    public async Task WithdrawAsync(long key, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.Announcement SET StateCode = N'WITHDRAWN' WHERE AnnouncementKey = @key", new { key }, cancellationToken: ct));
    }

    public async Task AskAsync(long userKey, DateTime now, AnnouncementRecord row, string text, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "INSERT app.AnnouncementQuestion(AnnouncementKey, QuestionText, AskedByUserKey, AskedAtUtc) VALUES(@Key, @text, @userKey, @now)",
            new { row.Key, text, userKey, now }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("ANNOUNCEMENT_QUESTION", [row.ByKey], "A question about your announcement", text, now)
        {
            SubjectId = row.Id, PropertyKey = row.PropertyKey, Route = $"/work/announcements/{row.Id:D}", ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> AnswerAsync(long userKey, DateTime now, AnnouncementRecord row, Guid questionId, string text, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var asked = await c.QuerySingleOrDefaultAsync<(long UserKey, string Domain)?>(new CommandDefinition("""
            UPDATE q SET AnswerText = @text, AnsweredByUserKey = @userKey, AnsweredAtUtc = @now
            OUTPUT inserted.AskedByUserKey, u.AccessDomainCode
            FROM app.AnnouncementQuestion q JOIN app.AppUser u ON u.AppUserKey = q.AskedByUserKey
            WHERE q.PublicId = @questionId AND q.AnnouncementKey = @Key AND q.AnsweredAtUtc IS NULL
            """, new { text, userKey, now, questionId, row.Key }, tx, cancellationToken: ct));
        if (asked is not { } who) return false;
        await hub.PublishAsync(c, tx, new CommMessage("ANNOUNCEMENT_ANSWERED", [who.UserKey], "Your question was answered", text, now)
        {
            SubjectId = row.Id, PropertyKey = row.PropertyKey, Route = RouteFor(who.Domain, row.Id), ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
