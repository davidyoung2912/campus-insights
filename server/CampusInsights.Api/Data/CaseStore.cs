using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A case as one person may see it. Keys stay in the data layer and the service.</summary>
public sealed class CaseFileRow
{
    public long CaseKey { get; set; }
    public Guid CaseId { get; set; }
    public long PropertyKey { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string CurrencyCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string StageCode { get; set; } = "";
    public long LeadUserKey { get; set; }
    public Guid LeadId { get; set; }
    public string LeadName { get; set; } = "";
    public long? OfferedUserKey { get; set; }
    public string? OfferedName { get; set; }
    public string? StandsText { get; set; }
    public Guid? TurnUserId { get; set; }
    public string? TurnName { get; set; }
    public DateOnly? NextDate { get; set; }
    public string? CauseText { get; set; }
    public bool IsCauseUnknown { get; set; }
    public string? OutcomeCode { get; set; }
    public string? OutcomeText { get; set; }
    public decimal? StakeAmount { get; set; }
    public string? StakeBasisText { get; set; }
    public int OpenBlockers { get; set; }
    public DateTime OpenedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
}

public sealed record CaseLinkRef(string SubjectType, Guid SubjectId);
public sealed record NewCase(long PropertyKey, string Title, string? TemplateCode, string SourceType, CaseLinkRef? Source, IReadOnlyList<string> DutyCodes);
public sealed record CaseStageChange(string Stage, string? Cause, bool CauseUnknown, string? Outcome, string? OutcomeText);
public enum CaseWrite { Ok, NoPerson, Full, Exists, NotFound }

public interface ICaseStore
{
    Task<IReadOnlyList<CaseProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>The key of a property the person can see, or null.</summary>
    Task<long?> PropertyKeyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    Task<IReadOnlyList<CaseFileRow>> ListAsync(long userKey, DateTime now, bool closed, Guid? propertyId, CaseLinkRef? containing, CancellationToken ct);
    Task<CaseFileRow?> FindAsync(long userKey, DateTime now, Guid caseId, CancellationToken ct);
    Task<IReadOnlyList<CaseLinkRef>> LinksAsync(long caseKey, CancellationToken ct);
    Task<string?> StatusAsync(CaseLinkRef link, CancellationToken ct);
    Task<IReadOnlyList<CaseParticipantData>> ParticipantsAsync(long caseKey, CancellationToken ct);
    /// <summary>The case's own events and the history of the linked records given, newest first.</summary>
    Task<IReadOnlyList<CaseTimelineEntry>> TimelineAsync(long caseKey, IReadOnlyCollection<CaseLinkRef> visible, CancellationToken ct);
    /// <summary>Staff who can see the property and hold the permission.</summary>
    Task<IReadOnlyList<CasePerson>> PeopleAsync(long propertyKey, DateTime now, string permission, CancellationToken ct);
    /// <summary>Open records at the property that could be linked. Findings only for their audience.</summary>
    Task<IReadOnlyList<(string SubjectType, Guid SubjectId, string Title, string? ReviewCode)>> CandidatesAsync(long userKey, long propertyKey, long caseKey, CancellationToken ct);

    Task<Guid> CreateAsync(long userKey, DateTime now, NewCase request, CancellationToken ct);
    Task UpdateAsync(long userKey, DateTime now, CaseFileRow row, CaseUpdateRequest change, long? turnUserKey, CancellationToken ct);
    Task<long?> PersonKeyAsync(long propertyKey, DateTime now, string permission, Guid userId, CancellationToken ct);
    Task StageAsync(long userKey, DateTime now, CaseFileRow row, CaseStageChange change, CancellationToken ct);
    Task<CaseWrite> OfferAsync(long userKey, DateTime now, CaseFileRow row, Guid toUserId, CancellationToken ct);
    /// <summary>The offered person accepts, or returns it with a reason.</summary>
    Task AnswerOfferAsync(long userKey, DateTime now, CaseFileRow row, bool accept, string? reason, CancellationToken ct);
    Task<CaseWrite> LinkAsync(long userKey, DateTime now, CaseFileRow row, CaseLinkRef link, CancellationToken ct);
    Task<bool> UnlinkAsync(long userKey, DateTime now, CaseFileRow row, CaseLinkRef link, CancellationToken ct);
    Task<CaseWrite> AddParticipantAsync(long userKey, DateTime now, CaseFileRow row, Guid userId, string dutyCode, CancellationToken ct);
    Task<bool> RemoveParticipantAsync(long userKey, DateTime now, CaseFileRow row, Guid userId, CancellationToken ct);
}

public sealed class DapperCaseStore(IDbConnectionFactory db, ICommHub hub) : ICaseStore
{
    /// <summary>Whether person `u` is staff with the permission who can see the property.</summary>
    internal const string Staff = """
        u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE'
        AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey AND pm.PermissionCode = @permission
              WHERE ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now))
        AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
        """;

    private const string Select = """
        SELECT k.CaseFileKey AS CaseKey, k.PublicId AS CaseId, k.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, c.CurrencyCode, k.Title, k.StageCode,
          k.LeadUserKey, l.PublicId AS LeadId, l.DisplayName AS LeadName, k.OfferedUserKey, o.DisplayName AS OfferedName, k.StandsText, t.PublicId AS TurnUserId, t.DisplayName AS TurnName,
          k.NextDate, k.CauseText, k.IsCauseUnknown, k.OutcomeCode, k.OutcomeText, k.StakeAmount, k.StakeBasisText,
          (SELECT COUNT(*) FROM app.Blocker b WHERE b.ItemTypeCode = N'CASE' AND b.ItemPublicId = k.PublicId AND b.ClearedAtUtc IS NULL) AS OpenBlockers, k.OpenedAtUtc, k.ClosedAtUtc
        FROM app.CaseFile k
        JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = k.PropertyKey
        JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey JOIN ref.Currency c ON c.CurrencyId = p.CurrencyId
        JOIN app.AppUser l ON l.AppUserKey = k.LeadUserKey
        LEFT JOIN app.AppUser o ON o.AppUserKey = k.OfferedUserKey
        LEFT JOIN app.AppUser t ON t.AppUserKey = k.TurnUserKey
        """;

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    private static CaseFileRow Fix(CaseFileRow r)
    {
        r.OpenedAtUtc = Utc(r.OpenedAtUtc);
        if (r.ClosedAtUtc is { } closed) r.ClosedAtUtc = Utc(closed);
        return r;
    }

    public async Task<IReadOnlyList<CaseProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(Guid Id, string Name)>(new CommandDefinition(
            "SELECT p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey ORDER BY p.PropertyName",
            new { userKey, now }, cancellationToken: ct))).Select(p => new CaseProperty(p.Id, p.Name)).ToList();
    }

    public async Task<long?> PropertyKeyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId",
            new { userKey, now, propertyId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CaseFileRow>> ListAsync(long userKey, DateTime now, bool closed, Guid? propertyId, CaseLinkRef? containing, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var sql = Select + """
             WHERE (CASE WHEN k.StageCode = N'CLOSED' THEN 1 ELSE 0 END = @closed OR @type IS NOT NULL) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
              AND (@type IS NULL OR EXISTS(SELECT 1 FROM app.CaseLink x WHERE x.CaseFileKey = k.CaseFileKey AND x.SubjectTypeCode = @type AND x.SubjectPublicId = @id AND x.RemovedAtUtc IS NULL))
            ORDER BY CASE WHEN k.NextDate IS NULL THEN 1 ELSE 0 END, k.NextDate, k.OpenedAtUtc DESC, k.CaseFileKey
            """;
        return (await c.QueryAsync<CaseFileRow>(new CommandDefinition(sql,
            new { userKey, now, closed = closed ? 1 : 0, propertyId, type = containing?.SubjectType, id = containing?.SubjectId }, cancellationToken: ct))).Select(Fix).ToList();
    }

    public async Task<CaseFileRow?> FindAsync(long userKey, DateTime now, Guid caseId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<CaseFileRow>(new CommandDefinition(Select + " WHERE k.PublicId = @caseId", new { userKey, now, caseId }, cancellationToken: ct));
        return row is null ? null : Fix(row);
    }

    public async Task<IReadOnlyList<CaseLinkRef>> LinksAsync(long caseKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(string Type, Guid Id)>(new CommandDefinition(
            "SELECT SubjectTypeCode, SubjectPublicId FROM app.CaseLink WHERE CaseFileKey = @caseKey AND RemovedAtUtc IS NULL ORDER BY CaseLinkKey",
            new { caseKey }, cancellationToken: ct))).Select(x => new CaseLinkRef(x.Type, x.Id)).ToList();
    }

    public async Task<string?> StatusAsync(CaseLinkRef link, CancellationToken ct)
    {
        var sql = link.SubjectType switch
        {
            ThreadSubjects.Exception => "SELECT StatusCode FROM app.Exception WHERE PublicId = @id",
            ThreadSubjects.Action => "SELECT StatusCode FROM app.ActionItem WHERE PublicId = @id",
            ThreadSubjects.Finding => "SELECT StateCode FROM mycroft.Finding WHERE PublicId = @id",
            ThreadSubjects.Review => "SELECT StatusCode FROM app.ReviewRecord WHERE PublicId = @id",
            ThreadSubjects.CrewJob => "SELECT StatusCode FROM app.CrewJob WHERE PublicId = @id",
            _ => null,
        };
        if (sql is null) return null;
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(sql, new { id = link.SubjectId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CaseParticipantData>> ParticipantsAsync(long caseKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(Guid Id, string Name, string Duty)>(new CommandDefinition("""
            SELECT u.PublicId, u.DisplayName, x.DutyCode FROM app.CaseParticipant x JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey
            WHERE x.CaseFileKey = @caseKey AND x.RemovedAtUtc IS NULL ORDER BY u.DisplayName, u.AppUserKey
            """, new { caseKey }, cancellationToken: ct))).Select(x => new CaseParticipantData(x.Id, x.Name, x.Duty, ResponsibilityRules.Label(x.Duty))).ToList();
    }

    public async Task<IReadOnlyList<CaseTimelineEntry>> TimelineAsync(long caseKey, IReadOnlyCollection<CaseLinkRef> visible, CancellationToken ct)
    {
        Guid[] Ids(string type)
        {
            var ids = visible.Where(x => x.SubjectType == type).Select(x => x.SubjectId).ToArray();
            return ids.Length == 0 ? [Guid.Empty] : ids;
        }
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(string Kind, string? Text, string ByName, DateTime At)>(new CommandDefinition("""
            SELECT TOP (200) * FROM (
              SELECT e.KindCode AS Kind, e.DetailText AS [Text], u.DisplayName AS ByName, e.AtUtc AS [At]
              FROM app.CaseEvent e JOIN app.AppUser u ON u.AppUserKey = e.ByUserKey WHERE e.CaseFileKey = @caseKey
              UNION ALL
              SELECT N'ACTION', a.Title + N': ' + CASE v.ActivityCode WHEN N'STATUS' THEN N'now ' + LOWER(REPLACE(ISNULL(v.Detail, N''), N'_', N' '))
                       WHEN N'ASSIGNED' THEN N'assigned to ' + ISNULL(v.Detail, N'someone') ELSE LOWER(REPLACE(v.ActivityCode, N'_', N' ')) END, u.DisplayName, v.CreatedAtUtc
              FROM app.ActionActivity v JOIN app.ActionItem a ON a.ActionItemKey = v.ActionItemKey JOIN app.AppUser u ON u.AppUserKey = v.AppUserKey WHERE a.PublicId IN @actions
              UNION ALL
              SELECT N'EXCEPTION', x2.Title + N': owned by ' + o.DisplayName, ISNULL(b.DisplayName, N'Campus One'), x.AssignedAtUtc
              FROM app.ExceptionAssignment x JOIN app.Exception x2 ON x2.ExceptionKey = x.ExceptionKey JOIN app.AppUser o ON o.AppUserKey = x.OwnerUserKey
              LEFT JOIN app.AppUser b ON b.AppUserKey = x.AssignedByUserKey WHERE x2.PublicId IN @exceptions
            ) t ORDER BY [At] DESC
            """, new { caseKey, actions = Ids(ThreadSubjects.Action), exceptions = Ids(ThreadSubjects.Exception) }, cancellationToken: ct)))
            .Select(x => new CaseTimelineEntry(x.Kind, x.Text ?? "", x.ByName, Utc(x.At))).ToList();
    }

    public async Task<IReadOnlyList<CasePerson>> PeopleAsync(long propertyKey, DateTime now, string permission, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(Guid Id, string Name)>(new CommandDefinition(
            $"SELECT u.PublicId, u.DisplayName FROM app.AppUser u WHERE {Staff} ORDER BY u.DisplayName, u.AppUserKey", new { propertyKey, now, permission }, cancellationToken: ct)))
            .Select(x => new CasePerson(x.Id, x.Name)).ToList();
    }

    public async Task<long?> PersonKeyAsync(long propertyKey, DateTime now, string permission, Guid userId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await PersonAsync(c, null, propertyKey, now, permission, userId, ct);
    }

    private static Task<long?> PersonAsync(DbConnection c, DbTransaction? tx, long propertyKey, DateTime now, string permission, Guid userId, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @userId AND {Staff}",
            new { propertyKey, now, permission, userId }, tx, cancellationToken: ct));

    public async Task<IReadOnlyList<(string SubjectType, Guid SubjectId, string Title, string? ReviewCode)>> CandidatesAsync(long userKey, long propertyKey, long caseKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(string Type, Guid Id, string Title, string? Review)>(new CommandDefinition("""
            SELECT t.[Type], t.Id, t.Title, t.Review FROM (
              SELECT * FROM (SELECT TOP (50) N'EXCEPTION' AS [Type], PublicId AS Id, Title, CAST(NULL AS NVARCHAR(30)) AS Review FROM app.Exception WHERE PropertyKey = @propertyKey AND StatusCode IN(N'OPEN', N'IN_PROGRESS') ORDER BY ExceptionKey DESC) w
              UNION ALL
              SELECT * FROM (SELECT TOP (50) N'ACTION' AS [Type], PublicId AS Id, Title, CAST(NULL AS NVARCHAR(30)) AS Review FROM app.ActionItem WHERE PropertyKey = @propertyKey AND StatusCode IN(N'OPEN', N'IN_PROGRESS', N'BLOCKED') ORDER BY ActionItemKey DESC) x
              UNION ALL
              SELECT * FROM (SELECT TOP (50) N'FINDING' AS [Type], f.PublicId AS Id, f.TitleText AS Title, CAST(NULL AS NVARCHAR(30)) AS Review FROM mycroft.Finding f
                JOIN mycroft.FindingAudience fa ON fa.FindingKey = f.FindingKey AND fa.AppUserKey = @userKey
                WHERE f.PropertyKey = @propertyKey AND f.StateCode IN(N'ACTIVE', N'ESCALATED', N'REOPENED') ORDER BY f.FindingKey DESC) y
              UNION ALL
              SELECT * FROM (SELECT TOP (50) N'REVIEW' AS [Type], PublicId AS Id, Title, ReviewCode AS Review FROM app.ReviewRecord WHERE PropertyKey = @propertyKey AND StatusCode IN(N'PENDING', N'REVIEWED', N'OPEN') ORDER BY ReviewRecordKey DESC) z
            ) t
            WHERE NOT EXISTS(SELECT 1 FROM app.CaseLink l WHERE l.CaseFileKey = @caseKey AND l.SubjectPublicId = t.Id AND l.RemovedAtUtc IS NULL)
            """, new { userKey, propertyKey, caseKey }, cancellationToken: ct))).Select(x => (x.Type, x.Id, x.Title, x.Review)).ToList();
    }

    private static Task EventAsync(DbConnection c, DbTransaction tx, long caseKey, string kind, string detail, long userKey, DateTime now, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition(
            "INSERT app.CaseEvent(CaseFileKey, KindCode, DetailText, ByUserKey, AtUtc) VALUES(@caseKey, @kind, LEFT(@detail, 500), @userKey, @now); UPDATE app.CaseFile SET UpdatedAtUtc = @now WHERE CaseFileKey = @caseKey;",
            new { caseKey, kind, detail, userKey, now }, tx, cancellationToken: ct));

    private static Task<string> NameAsync(DbConnection c, DbTransaction tx, long userKey, CancellationToken ct) =>
        c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT DisplayName FROM app.AppUser WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct))!;

    private static string Route(Guid caseId) => $"/work/cases/{caseId:D}";

    private Task NotifyAsync(DbConnection c, DbTransaction tx, string code, long to, long actor, Guid caseId, long propertyKey, string title, string summary, DateTime now, CancellationToken ct) =>
        to == actor ? Task.CompletedTask : hub.PublishAsync(c, tx, new CommMessage(code, [to], title, summary, now)
        {
            SubjectId = caseId, PropertyKey = propertyKey, Route = Route(caseId), ActorUserKey = actor,
        }, ct);

    public async Task<Guid> CreateAsync(long userKey, DateTime now, NewCase n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var (key, id) = await c.QuerySingleAsync<(long, Guid)>(new CommandDefinition("""
            INSERT app.CaseFile(PropertyKey, Title, TemplateCode, SourceTypeCode, LeadUserKey, OpenedByUserKey, OpenedAtUtc, UpdatedAtUtc)
            OUTPUT inserted.CaseFileKey, inserted.PublicId
            VALUES(@PropertyKey, @Title, @TemplateCode, @SourceType, @userKey, @userKey, @now, @now)
            """, new { n.PropertyKey, n.Title, n.TemplateCode, n.SourceType, userKey, now }, tx, cancellationToken: ct));
        await EventAsync(c, tx, key, "OPENED", "Case opened", userKey, now, ct);
        if (n.Source is { } source) await InsertLinkAsync(c, tx, key, source, userKey, now, ct);
        foreach (var duty in n.DutyCodes)
        {
            var person = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
                SELECT TOP (1) d.AppUserKey FROM app.fnDutyCandidates(@PropertyKey, @duty, @now) d
                WHERE d.AppUserKey <> @userKey AND NOT EXISTS(SELECT 1 FROM app.CaseParticipant x WHERE x.CaseFileKey = @key AND x.AppUserKey = d.AppUserKey AND x.RemovedAtUtc IS NULL)
                ORDER BY d.CandidateRank
                """, new { n.PropertyKey, duty, now, userKey, key }, tx, cancellationToken: ct));
            if (person is not { } p) continue;
            await InsertParticipantAsync(c, tx, key, p, duty, userKey, now, ct);
            await NotifyAsync(c, tx, "CASE_ADDED", p, userKey, id, n.PropertyKey, "You were added to a case", n.Title, now, ct);
        }
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task UpdateAsync(long userKey, DateTime now, CaseFileRow row, CaseUpdateRequest r, long? turnUserKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CaseFile SET Title = @Title, StandsText = @Stands, TurnUserKey = @turnUserKey, NextDate = @NextDate, StakeAmount = @StakeAmount, StakeBasisText = @StakeBasis
            WHERE CaseFileKey = @CaseKey
            """, new { r.Title, r.Stands, turnUserKey, r.NextDate, r.StakeAmount, r.StakeBasis, row.CaseKey }, tx, cancellationToken: ct));
        await EventAsync(c, tx, row.CaseKey, "STANDS", r.Stands is { } stands && stands != row.StandsText ? "Where it stands: " + stands : "Details updated", userKey, now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task StageAsync(long userKey, DateTime now, CaseFileRow row, CaseStageChange s, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var closed = s.Stage == CaseRules.Closed;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CaseFile SET StageCode = @Stage, CauseText = @Cause, IsCauseUnknown = @CauseUnknown, OutcomeCode = @Outcome, OutcomeText = @OutcomeText, ClosedAtUtc = @closedAt
            WHERE CaseFileKey = @CaseKey
            """, new { s.Stage, s.Cause, s.CauseUnknown, s.Outcome, s.OutcomeText, closedAt = closed ? now : (DateTime?)null, row.CaseKey }, tx, cancellationToken: ct));
        await EventAsync(c, tx, row.CaseKey, "STAGE", $"Moved to {s.Stage.ToLowerInvariant()}", userKey, now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<CaseWrite> OfferAsync(long userKey, DateTime now, CaseFileRow row, Guid toUserId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var to = await PersonAsync(c, tx, row.PropertyKey, now, Auth.PermissionCodes.ActionsWrite, toUserId, ct);
        if (to is not { } key || key == row.LeadUserKey) return CaseWrite.NoPerson;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.CaseFile SET OfferedUserKey = @key WHERE CaseFileKey = @CaseKey", new { key, row.CaseKey }, tx, cancellationToken: ct));
        await EventAsync(c, tx, row.CaseKey, "LEAD", "Lead offered to " + await NameAsync(c, tx, key, ct), userKey, now, ct);
        await NotifyAsync(c, tx, "CASE_LEAD_OFFER", key, userKey, row.CaseId, row.PropertyKey, "A case is being handed to you", row.Title, now, ct);
        await tx.CommitAsync(ct);
        return CaseWrite.Ok;
    }

    public async Task AnswerOfferAsync(long userKey, DateTime now, CaseFileRow row, bool accept, string? reason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition(accept
            ? "UPDATE app.CaseFile SET LeadUserKey = @userKey, OfferedUserKey = NULL WHERE CaseFileKey = @CaseKey AND OfferedUserKey = @userKey"
            : "UPDATE app.CaseFile SET OfferedUserKey = NULL WHERE CaseFileKey = @CaseKey AND OfferedUserKey = @userKey", new { userKey, row.CaseKey }, tx, cancellationToken: ct));
        if (changed != 1) return;
        var name = await NameAsync(c, tx, userKey, ct);
        await EventAsync(c, tx, row.CaseKey, "LEAD", accept ? name + " took the lead" : $"{name} returned the lead: {reason}", userKey, now, ct);
        await NotifyAsync(c, tx, "CASE_LEAD_ANSWERED", row.LeadUserKey, userKey, row.CaseId, row.PropertyKey, $"{name} {(accept ? "took the lead on" : "returned")} a case", row.Title, now, ct);
        await tx.CommitAsync(ct);
    }

    private static Task InsertLinkAsync(DbConnection c, DbTransaction tx, long caseKey, CaseLinkRef link, long userKey, DateTime now, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition(
            "INSERT app.CaseLink(CaseFileKey, SubjectTypeCode, SubjectPublicId, AddedByUserKey, AddedAtUtc) VALUES(@caseKey, @SubjectType, @SubjectId, @userKey, @now)",
            new { caseKey, link.SubjectType, link.SubjectId, userKey, now }, tx, cancellationToken: ct));

    private static Task InsertParticipantAsync(DbConnection c, DbTransaction tx, long caseKey, long person, string duty, long userKey, DateTime now, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition(
            "INSERT app.CaseParticipant(CaseFileKey, AppUserKey, DutyCode, AddedByUserKey, AddedAtUtc) VALUES(@caseKey, @person, @duty, @userKey, @now)",
            new { caseKey, person, duty, userKey, now }, tx, cancellationToken: ct));

    private static string Word(string subjectType) => subjectType switch
    {
        ThreadSubjects.Exception => "an exception", ThreadSubjects.Action => "an action", ThreadSubjects.Finding => "a finding",
        ThreadSubjects.Review => "a review record", ThreadSubjects.Note => "a note", _ => "a vendor job",
    };

    public async Task<CaseWrite> LinkAsync(long userKey, DateTime now, CaseFileRow row, CaseLinkRef link, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var (count, has) = await c.QuerySingleAsync<(int, int)>(new CommandDefinition("""
            SELECT COUNT(*), ISNULL(SUM(CASE WHEN SubjectTypeCode = @SubjectType AND SubjectPublicId = @SubjectId THEN 1 ELSE 0 END), 0)
            FROM app.CaseLink WITH (UPDLOCK, HOLDLOCK) WHERE CaseFileKey = @CaseKey AND RemovedAtUtc IS NULL
            """, new { link.SubjectType, link.SubjectId, row.CaseKey }, tx, cancellationToken: ct));
        if (has > 0) return CaseWrite.Exists;
        if (count >= CaseRules.MaxLinks) return CaseWrite.Full;
        await InsertLinkAsync(c, tx, row.CaseKey, link, userKey, now, ct);
        await EventAsync(c, tx, row.CaseKey, "LINK", "Added " + Word(link.SubjectType), userKey, now, ct);
        await tx.CommitAsync(ct);
        return CaseWrite.Ok;
    }

    public async Task<bool> UnlinkAsync(long userKey, DateTime now, CaseFileRow row, CaseLinkRef link, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var n = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.CaseLink SET RemovedAtUtc = @now WHERE CaseFileKey = @CaseKey AND SubjectTypeCode = @SubjectType AND SubjectPublicId = @SubjectId AND RemovedAtUtc IS NULL",
            new { now, row.CaseKey, link.SubjectType, link.SubjectId }, tx, cancellationToken: ct));
        if (n == 0) return false;
        await EventAsync(c, tx, row.CaseKey, "LINK", "Removed " + Word(link.SubjectType), userKey, now, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<CaseWrite> AddParticipantAsync(long userKey, DateTime now, CaseFileRow row, Guid userId, string dutyCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var person = await PersonAsync(c, tx, row.PropertyKey, now, Auth.PermissionCodes.PortfolioRead, userId, ct);
        if (person is not { } key) return CaseWrite.NoPerson;
        var (count, has) = await c.QuerySingleAsync<(int, int)>(new CommandDefinition("""
            SELECT COUNT(*), ISNULL(SUM(CASE WHEN AppUserKey = @key THEN 1 ELSE 0 END), 0) FROM app.CaseParticipant WITH (UPDLOCK, HOLDLOCK) WHERE CaseFileKey = @CaseKey AND RemovedAtUtc IS NULL
            """, new { key, row.CaseKey }, tx, cancellationToken: ct));
        if (has > 0) return CaseWrite.Exists;
        if (count >= CaseRules.MaxParticipants) return CaseWrite.Full;
        await InsertParticipantAsync(c, tx, row.CaseKey, key, dutyCode, userKey, now, ct);
        await EventAsync(c, tx, row.CaseKey, "PEOPLE", $"Added {await NameAsync(c, tx, key, ct)} for {ResponsibilityRules.Label(dutyCode)}", userKey, now, ct);
        await NotifyAsync(c, tx, "CASE_ADDED", key, userKey, row.CaseId, row.PropertyKey, "You were added to a case", row.Title, now, ct);
        await tx.CommitAsync(ct);
        return CaseWrite.Ok;
    }

    public async Task<bool> RemoveParticipantAsync(long userKey, DateTime now, CaseFileRow row, Guid userId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            UPDATE x SET RemovedAtUtc = @now OUTPUT inserted.AppUserKey FROM app.CaseParticipant x JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey
            WHERE x.CaseFileKey = @CaseKey AND u.PublicId = @userId AND x.RemovedAtUtc IS NULL
            """, new { now, row.CaseKey, userId }, tx, cancellationToken: ct));
        if (key is not { } person) return false;
        await EventAsync(c, tx, row.CaseKey, "PEOPLE", "Removed " + await NameAsync(c, tx, person, ct), userKey, now, ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
