using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A pack the reader is on: theirs, or one they were added to.</summary>
public sealed class MeetingRow
{
    public long PackKey { get; set; }
    public Guid PackId { get; set; }
    public string Title { get; set; } = "";
    public DateTime NextMeetingDate { get; set; }
    public bool IsOwner { get; set; }
    public bool IsFacilitator { get; set; }
    /// <summary>The facilitator runs it; the owner always may.</summary>
    public bool CanRun => IsOwner || IsFacilitator;
}

public interface IMeetingStore
{
    Task<MeetingRow?> FindAsync(long userKey, Guid packId, CancellationToken ct);
    Task<IReadOnlyList<MeetingPerson>> AttendeesAsync(long packKey, CancellationToken ct);
    Task<IReadOnlyList<DecisionPerson>> PeopleAsync(long userKey, CancellationToken ct);
    Task<IReadOnlyList<MeetingTopicData>> TopicsAsync(long packKey, CancellationToken ct);
    Task<IReadOnlySet<Guid>> KnownSubjectsAsync(long packKey, CancellationToken ct);
    /// <summary>What could go on the agenda, most important first, limited to what this person can see.</summary>
    Task<IReadOnlyList<MeetingRules.Suggestion>> FoundAsync(long userKey, DateTime now, DateOnly today, MeetingRow pack, CancellationToken ct);
    Task<IReadOnlyList<MeetingActionData>> OpenActionsAsync(long userKey, DateTime now, DateOnly today, long packKey, CancellationToken ct);
    Task<bool> SetAttendeesAsync(MeetingRow pack, long userKey, DateTime now, IReadOnlyList<Guid> attendeeIds, Guid? facilitatorId, CancellationToken ct);
    Task<bool> AddTopicAsync(long packKey, long userKey, DateTime now, string title, string source, Guid? subjectId, string? route, string state, int max, CancellationToken ct);
    Task<bool> SetTopicAsync(long packKey, Guid topicId, string state, CancellationToken ct);
    Task OrderTopicsAsync(long packKey, IReadOnlyList<Guid> topicIds, CancellationToken ct);
    Task AfterHeldAsync(MeetingRow pack, long userKey, DateTime now, DateOnly heldOn, IReadOnlyList<Guid> absentIds, CancellationToken ct);
    Task<int> SweepAsync(DateTime now, DateOnly today, CancellationToken ct);
}

public sealed class DapperMeetingStore(IDbConnectionFactory db, ICommHub hub) : IMeetingStore
{
    private const string Staff = "u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE'";

    /// <summary>Whether @userKey owns pack `m` or is on it now.</summary>
    internal const string OnPack = """
        (m.OwnerUserKey = @userKey OR EXISTS(SELECT 1 FROM app.MeetingAttendee t WHERE t.MeetingPackKey = m.MeetingPackKey AND t.AppUserKey = @userKey AND t.RemovedAtUtc IS NULL))
        """;

    /// <summary>Whether @userKey owns pack `m` or facilitates it.</summary>
    internal const string Runs = """
        (m.OwnerUserKey = @userKey OR EXISTS(SELECT 1 FROM app.MeetingAttendee t WHERE t.MeetingPackKey = m.MeetingPackKey AND t.AppUserKey = @userKey AND t.RemovedAtUtc IS NULL AND t.RoleCode = N'FACILITATOR'))
        """;

    public async Task<MeetingRow?> FindAsync(long userKey, Guid packId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<MeetingRow>(new CommandDefinition($"""
            SELECT m.MeetingPackKey AS PackKey, m.PublicId AS PackId, m.Title, m.NextMeetingDate,
              CAST(CASE WHEN m.OwnerUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsOwner,
              CAST(CASE WHEN EXISTS(SELECT 1 FROM app.MeetingAttendee f WHERE f.MeetingPackKey = m.MeetingPackKey AND f.AppUserKey = @userKey AND f.RemovedAtUtc IS NULL AND f.RoleCode = N'FACILITATOR') THEN 1 ELSE 0 END AS BIT) AS IsFacilitator
            FROM app.MeetingPack m WHERE m.PublicId = @packId AND {OnPack}
            """, new { userKey, packId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<MeetingPerson>> AttendeesAsync(long packKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MeetingPerson>(new CommandDefinition("""
            SELECT u.PublicId AS Id, u.DisplayName AS Name, CAST(CASE WHEN t.RoleCode = N'FACILITATOR' THEN 1 ELSE 0 END AS BIT) AS IsFacilitator
            FROM app.MeetingAttendee t JOIN app.AppUser u ON u.AppUserKey = t.AppUserKey WHERE t.MeetingPackKey = @packKey AND t.RemovedAtUtc IS NULL ORDER BY u.DisplayName
            """, new { packKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DecisionPerson>> PeopleAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DecisionPerson>(new CommandDefinition(
            $"SELECT TOP (300) u.PublicId AS Id, u.DisplayName AS Name FROM app.AppUser u WHERE {Staff} AND u.AppUserKey <> @userKey ORDER BY u.DisplayName", new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MeetingTopicData>> TopicsAsync(long packKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MeetingTopicData>(new CommandDefinition("""
            SELECT t.PublicId AS Id, t.Title, t.SourceCode AS Source, t.StateCode AS State, t.Route, t.CarriedCount, u.DisplayName AS AddedByName
            FROM app.MeetingTopic t JOIN app.AppUser u ON u.AppUserKey = t.AddedByUserKey
            WHERE t.MeetingPackKey = @packKey AND t.StateCode <> N'DROPPED' AND t.ClosedOn IS NULL ORDER BY t.Position, t.MeetingTopicKey
            """, new { packKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlySet<Guid>> KnownSubjectsAsync(long packKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // A dealt-with subject may be suggested again once it has been closed at a meeting; a dropped one stays dropped.
        return (await c.QueryAsync<Guid>(new CommandDefinition(
            "SELECT SubjectPublicId FROM app.MeetingTopic WHERE MeetingPackKey = @packKey AND SubjectPublicId IS NOT NULL AND (ClosedOn IS NULL OR StateCode = N'DROPPED')",
            new { packKey }, cancellationToken: ct))).ToHashSet();
    }

    public async Task<IReadOnlyList<MeetingRules.Suggestion>> FoundAsync(long userKey, DateTime now, DateOnly today, MeetingRow pack, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(int SortNo, string Source, Guid Id, string Title, string Route)>(new CommandDefinition("""
            DECLARE @since DATE = ISNULL((SELECT MAX(HeldOn) FROM app.MeetingHeld WHERE MeetingPackKey = @PackKey), DATEADD(DAY, -@changeDays, @today));
            SELECT TOP (60) * FROM (
              SELECT 1 AS SortNo, N'DECISION' AS Source, r.PublicId AS Id, r.Title, N'/work/decision-requests/' + LOWER(CONVERT(NVARCHAR(36), r.PublicId)) AS Route
              FROM app.DecisionRequest r WHERE r.StatusCode IN(N'OPEN', N'RETURNED') AND r.NeededByDate <= @next
                AND (r.RequestedByUserKey = @userKey OR r.DeciderUserKey = @userKey OR EXISTS(SELECT 1 FROM app.DecisionView w WHERE w.DecisionRequestKey = r.DecisionRequestKey AND w.AppUserKey = @userKey))
              UNION ALL
              SELECT CASE WHEN x.Escalated = 1 THEN 2 ELSE 4 END, CASE WHEN x.Escalated = 1 THEN N'ESCALATION' ELSE N'OVERDUE' END, a.PublicId, a.Title,
                     N'/work/actions/' + LOWER(CONVERT(NVARCHAR(36), a.PublicId))
              FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
              CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM app.ActionActivity v WHERE v.ActionItemKey = a.ActionItemKey AND v.ActivityCode = N'ESCALATED') THEN 1 ELSE 0 END AS Escalated) x
              WHERE a.StatusCode NOT IN(N'COMPLETED', N'CANCELLED') AND (x.Escalated = 1 OR a.DueDate < @today)
              UNION ALL
              SELECT 3, N'CASE', k.PublicId, k.Title, N'/work/cases/' + LOWER(CONVERT(NVARCHAR(36), k.PublicId))
              FROM app.CaseFile k JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = k.PropertyKey WHERE k.StageCode <> N'CLOSED'
              UNION ALL
              SELECT 5, N'CHANGE', e.PublicId, e.Title, N'/work?tab=exceptions'
              FROM app.Exception e JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = e.PropertyKey
              WHERE e.StatusCode IN(N'OPEN', N'IN_PROGRESS') AND e.DetectedAtUtc >= CAST(@since AS DATETIME2(3)) AND e.DetectedAtUtc <= @now
            ) found ORDER BY SortNo, Title
            """, new { userKey, now, today, pack.PackKey, next = pack.NextMeetingDate, changeDays = MeetingRules.ChangeDays }, cancellationToken: ct));
        return rows.Select(r => new MeetingRules.Suggestion(r.Source, r.Id, r.Title.Length > MeetingRules.MaxTitle ? r.Title[..MeetingRules.MaxTitle] : r.Title, r.Route)).ToList();
    }

    public async Task<IReadOnlyList<MeetingActionData>> OpenActionsAsync(long userKey, DateTime now, DateOnly today, long packKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MeetingActionData>(new CommandDefinition("""
            SELECT DISTINCT a.PublicId AS Id, a.Title, a.DueDate, u.DisplayName AS OwnerName, CAST(CASE WHEN a.DueDate < @today THEN 1 ELSE 0 END AS BIT) AS Late
            FROM app.Decision d JOIN app.ActionItem a ON a.ActionItemKey = d.ActionItemKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
            LEFT JOIN app.AppUser u ON u.AppUserKey = a.AssignedToUserKey
            WHERE d.MeetingPackKey = @packKey AND a.StatusCode NOT IN(N'COMPLETED', N'CANCELLED')
            ORDER BY a.DueDate, a.Title
            """, new { userKey, now, today, packKey }, cancellationToken: ct))).ToList();
    }

    private Task TellAsync(DbConnection c, DbTransaction t, string code, IReadOnlyCollection<long> to, string title, string summary, Guid packId, long? actor, DateTime now, string? dedup, CancellationToken ct)
        => hub.PublishAsync(c, t, new CommMessage(code, to, title, summary, now) { SubjectId = packId, Route = "/me/meetings", ActorUserKey = actor, DedupText = dedup }, ct);

    public async Task<bool> SetAttendeesAsync(MeetingRow pack, long userKey, DateTime now, IReadOnlyList<Guid> attendeeIds, Guid? facilitatorId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var people = (await c.QueryAsync<(long Key, Guid Id)>(new CommandDefinition(
            $"SELECT u.AppUserKey, u.PublicId FROM app.AppUser u WHERE u.PublicId IN @ids AND u.AppUserKey <> @userKey AND {Staff}",
            new { ids = attendeeIds.Count == 0 ? [Guid.Empty] : attendeeIds.ToArray(), userKey }, t, cancellationToken: ct))).ToList();
        if (people.Count != attendeeIds.Count) return false;
        var before = (await c.QueryAsync<long>(new CommandDefinition("SELECT AppUserKey FROM app.MeetingAttendee WHERE MeetingPackKey = @PackKey AND RemovedAtUtc IS NULL",
            new { pack.PackKey }, t, cancellationToken: ct))).ToHashSet();
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.MeetingAttendee SET RemovedAtUtc = @now WHERE MeetingPackKey = @PackKey AND RemovedAtUtc IS NULL", new { pack.PackKey, now }, t, cancellationToken: ct));
        foreach (var (key, id) in people)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.MeetingAttendee(MeetingPackKey, AppUserKey, RoleCode, AddedAtUtc) VALUES(@PackKey, @key, @role, @now)",
                new { pack.PackKey, key, role = id == facilitatorId ? MeetingRules.Facilitator : MeetingRules.Attendee, now }, t, cancellationToken: ct));
        var added = people.Select(p => p.Key).Where(k => !before.Contains(k)).ToList();
        if (added.Count > 0) await TellAsync(c, t, "MEETING_INVITED", added, "You were added to a meeting", pack.Title, pack.PackId, userKey, now, null, ct);
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<bool> AddTopicAsync(long packKey, long userKey, DateTime now, string title, string source, Guid? subjectId, string? route, string state, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.MeetingTopic(MeetingPackKey, Title, SourceCode, SubjectPublicId, Route, StateCode, Position, AddedByUserKey, AddedAtUtc)
            SELECT @packKey, @title, @source, @subjectId, @route, @state,
                   ISNULL((SELECT MAX(Position) FROM app.MeetingTopic WHERE MeetingPackKey = @packKey), 0) + 1, @userKey, @now
            WHERE (SELECT COUNT(*) FROM app.MeetingTopic WHERE MeetingPackKey = @packKey AND StateCode <> N'DROPPED' AND ClosedOn IS NULL) < @max
            """, new { packKey, title, source, subjectId, route, state, userKey, now, max }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> SetTopicAsync(long packKey, Guid topicId, string state, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.MeetingTopic SET StateCode = @state WHERE MeetingPackKey = @packKey AND PublicId = @topicId AND ClosedOn IS NULL",
            new { packKey, topicId, state }, cancellationToken: ct)) > 0;
    }

    public async Task OrderTopicsAsync(long packKey, IReadOnlyList<Guid> topicIds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        for (var i = 0; i < topicIds.Count; i++)
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.MeetingTopic SET Position = @position WHERE MeetingPackKey = @packKey AND PublicId = @id",
                new { packKey, id = topicIds[i], position = i + 1 }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
    }

    /// <summary>Carries what was not finished, closes what was, and tells the attendees. Someone marked absent is told how much touches their own work.</summary>
    public async Task AfterHeldAsync(MeetingRow pack, long userKey, DateTime now, DateOnly heldOn, IReadOnlyList<Guid> absentIds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var day = heldOn.ToDateTime(TimeOnly.MinValue);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.MeetingTopic SET ClosedOn = @day WHERE MeetingPackKey = @PackKey AND StateCode = N'DONE' AND ClosedOn IS NULL;
            UPDATE app.MeetingTopic SET CarriedCount = CarriedCount + 1 WHERE MeetingPackKey = @PackKey AND StateCode = N'ACCEPTED' AND ClosedOn IS NULL;
            """, new { pack.PackKey, day }, t, cancellationToken: ct));
        var on = (await c.QueryAsync<(long Key, Guid Id)>(new CommandDefinition("""
            SELECT u.AppUserKey, u.PublicId FROM app.AppUser u JOIN app.MeetingPack m ON m.MeetingPackKey = @PackKey
            WHERE u.AppUserKey = m.OwnerUserKey OR EXISTS(SELECT 1 FROM app.MeetingAttendee a WHERE a.MeetingPackKey = @PackKey AND a.AppUserKey = u.AppUserKey AND a.RemovedAtUtc IS NULL)
            """, new { pack.PackKey }, t, cancellationToken: ct))).ToList();
        var absent = on.Where(p => absentIds.Contains(p.Id)).Select(p => p.Key).ToHashSet();
        var present = on.Select(p => p.Key).Where(k => k != userKey && !absent.Contains(k)).ToList();
        var summary = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{pack.Title}, {heldOn:d MMM yyyy}.");
        if (present.Count > 0) await TellAsync(c, t, "MEETING_MINUTES", present, "Minutes are ready", summary, pack.PackId, userKey, now, $"MEETING_MINUTES:{pack.PackId:D}:{heldOn:yyyyMMdd}", ct);
        foreach (var person in absent)
        {
            var (affect, mine) = await c.QuerySingleAsync<(int Affect, int Mine)>(new CommandDefinition("""
                SELECT COUNT(*),
                  ISNULL(SUM(CASE WHEN a.AssignedToUserKey = @person THEN 1 ELSE 0 END), 0)
                FROM app.Decision d LEFT JOIN app.ActionItem a ON a.ActionItemKey = d.ActionItemKey
                WHERE d.MeetingPackKey = @PackKey AND d.DecidedDate = @day
                  AND (a.AssignedToUserKey = @person OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@person, @now) al WHERE al.PropertyKey = d.PropertyKey))
                """, new { pack.PackKey, day, person, now }, t, cancellationToken: ct));
            await TellAsync(c, t, "MEETING_ABSENT", [person], "What you missed at a meeting",
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{summary} {affect} recorded that touch your work, {mine} given to you."),
                pack.PackId, userKey, now, $"MEETING_ABSENT:{pack.PackId:D}:{heldOn:yyyyMMdd}", ct);
        }
        await t.CommitAsync(ct);
    }

    /// <summary>The day before, everyone on an active meeting is told the pre-read is ready.</summary>
    public async Task<int> SweepAsync(DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var tomorrow = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var rows = (await c.QueryAsync<(Guid PackId, string Title, long UserKey)>(new CommandDefinition("""
            SELECT m.PublicId, m.Title, a.AppUserKey FROM app.MeetingPack m
            JOIN app.MeetingAttendee a ON a.MeetingPackKey = m.MeetingPackKey AND a.RemovedAtUtc IS NULL
            WHERE m.IsActive = 1 AND m.NextMeetingDate = @tomorrow
            UNION SELECT m.PublicId, m.Title, m.OwnerUserKey FROM app.MeetingPack m
            WHERE m.IsActive = 1 AND m.NextMeetingDate = @tomorrow AND EXISTS(SELECT 1 FROM app.MeetingAttendee a WHERE a.MeetingPackKey = m.MeetingPackKey AND a.RemovedAtUtc IS NULL)
            """, new { tomorrow }, cancellationToken: ct))).ToList();
        foreach (var pack in rows.GroupBy(r => (r.PackId, r.Title)))
        {
            await using var t = await c.BeginTransactionAsync(ct);
            await TellAsync(c, t, "MEETING_PREREAD", pack.Select(r => r.UserKey).ToList(), "Your meeting is tomorrow", pack.Key.Title, pack.Key.PackId, null, now,
                $"MEETING_PREREAD:{pack.Key.PackId:D}:{tomorrow:yyyyMMdd}", ct);
            await t.CommitAsync(ct);
        }
        return rows.Count;
    }
}
