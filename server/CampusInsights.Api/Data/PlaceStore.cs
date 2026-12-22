using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A place one person may see. Keys never leave the data layer and the service.</summary>
public sealed class PlaceRef
{
    public string Kind { get; set; } = "";
    public Guid? Id { get; set; }
    public string? DutyCode { get; set; }
    public string Name { get; set; } = "";
    public long? RoomKey { get; set; }
    public long? PropertyKey { get; set; }
    public long? RegionKey { get; set; }
    public long? ProjectKey { get; set; }
    public bool Archived { get; set; }
}

public interface IPlaceStore
{
    /// <summary>Every place this person belongs to today (ROM-01). Projects only when asked for.</summary>
    Task<IReadOnlyList<PlaceSummary>> ListAsync(long userKey, DateTime now, bool projects, CancellationToken ct);
    /// <summary>The place, or null when it does not exist or this person does not belong to it.</summary>
    Task<PlaceRef?> FindAsync(long userKey, DateTime now, string kind, Guid? id, string? dutyCode, CancellationToken ct);
    Task<PlacePage> PageAsync(long userKey, DateTime now, DateOnly today, PlaceRef place, bool canPost, bool canArchive, CancellationToken ct);
    Task<Guid> StartThreadAsync(long userKey, DateTime now, PlaceRef place, string type, string title, CancellationToken ct);
    /// <summary>The thread and the place it is in, when this person belongs to the place.</summary>
    Task<(PlaceThread Thread, PlaceRef Place)?> ThreadAsync(long userKey, DateTime now, Guid threadId, CancellationToken ct);
    Task ArchiveAsync(long userKey, DateTime now, PlaceRef place, CancellationToken ct);
}

public sealed class DapperPlaceStore(IDbConnectionFactory db) : IPlaceStore
{
    /// <summary>Starting values, untuned.</summary>
    private const int DaysAhead = 14, MostRows = 20;

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    private sealed class CaseRow
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = "";
        public string Stage { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public DateOnly? NextDate { get; set; }
    }

    private sealed class CountRow
    {
        public string Kind { get; set; } = "";
        public Guid? Id { get; set; }
        public string? DutyCode { get; set; }
        public int Conversations { get; set; }
        public DateTime? LastAtUtc { get; set; }
        public bool Archived { get; set; }
    }

    private const string Counts = """
        SELECT r.KindCode AS Kind, COALESCE(p.PublicId, g.PublicId, j.PublicId) AS Id, r.DutyCode, COUNT(t.RoomThreadKey) AS Conversations, MAX(t.StartedAtUtc) AS LastAtUtc,
          CAST(CASE WHEN r.ArchivedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Archived
        FROM app.Room r LEFT JOIN app.RoomThread t ON t.RoomKey = r.RoomKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey LEFT JOIN dw.DimRegion g ON g.RegionKey = r.RegionKey LEFT JOIN dw.DimProject j ON j.ProjectKey = r.ProjectKey
        GROUP BY r.KindCode, p.PublicId, g.PublicId, j.PublicId, r.DutyCode, r.ArchivedAtUtc
        """;

    public async Task<IReadOnlyList<PlaceSummary>> ListAsync(long userKey, DateTime now, bool projects, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now };
        var places = (await c.QueryAsync<(string Kind, Guid Id, string Name)>(new CommandDefinition("""
            SELECT N'REGION' AS Kind, g.PublicId AS Id, g.RegionName AS Name FROM dw.DimRegion g
            WHERE EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.RegionKey = g.RegionKey)
            UNION ALL SELECT N'PROPERTY', p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            """, args, cancellationToken: ct))).ToList();
        if (projects)
            places.AddRange(await c.QueryAsync<(string, Guid, string)>(new CommandDefinition(
                "SELECT N'PROJECT', j.PublicId, j.ProjectName FROM app.fnAllowedProject(@userKey, @now) a JOIN dw.DimProject j ON j.ProjectKey = a.ProjectKey", args, cancellationToken: ct)));
        var counts = (await c.QueryAsync<CountRow>(new CommandDefinition(Counts, cancellationToken: ct))).ToList();

        PlaceSummary Make(string kind, Guid? id, string? duty, string name)
        {
            var n = counts.FirstOrDefault(x => x.Kind == kind && x.Id == id && x.DutyCode == duty);
            return new PlaceSummary(kind, id, duty, name, n?.Conversations ?? 0, n?.LastAtUtc is { } at ? Utc(at) : null, n?.Archived ?? false);
        }

        return places.OrderBy(p => RoomRules.Kinds.ToList().IndexOf(p.Kind)).ThenBy(p => p.Name).Select(p => Make(p.Kind, p.Id, null, p.Name))
            .Concat(ResponsibilityRules.Duties.Select(d => Make(RoomRules.Duty, null, d.Code, d.Label))).ToList();
    }

    public async Task<PlaceRef?> FindAsync(long userKey, DateTime now, string kind, Guid? id, string? dutyCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, id, dutyCode };
        PlaceRef? place = kind switch
        {
            RoomRules.Property => await c.QuerySingleOrDefaultAsync<PlaceRef>(new CommandDefinition("""
                SELECT p.PublicId AS Id, p.PropertyName AS Name, p.PropertyKey, r.RoomKey
                FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey LEFT JOIN app.Room r ON r.PropertyKey = p.PropertyKey
                WHERE p.PublicId = @id
                """, args, cancellationToken: ct)),
            RoomRules.Region => await c.QuerySingleOrDefaultAsync<PlaceRef>(new CommandDefinition("""
                SELECT g.PublicId AS Id, g.RegionName AS Name, g.RegionKey, r.RoomKey
                FROM dw.DimRegion g LEFT JOIN app.Room r ON r.RegionKey = g.RegionKey
                WHERE g.PublicId = @id AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.RegionKey = g.RegionKey)
                """, args, cancellationToken: ct)),
            RoomRules.Project => await c.QuerySingleOrDefaultAsync<PlaceRef>(new CommandDefinition("""
                SELECT j.PublicId AS Id, j.ProjectName AS Name, j.ProjectKey, r.RoomKey, CAST(CASE WHEN r.ArchivedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Archived
                FROM dw.DimProject j JOIN app.fnAllowedProject(@userKey, @now) a ON a.ProjectKey = j.ProjectKey LEFT JOIN app.Room r ON r.ProjectKey = j.ProjectKey
                WHERE j.PublicId = @id
                """, args, cancellationToken: ct)),
            RoomRules.Duty when ResponsibilityRules.IsDuty(dutyCode) => new PlaceRef
            {
                DutyCode = dutyCode,
                Name = ResponsibilityRules.Label(dutyCode!),
                RoomKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT RoomKey FROM app.Room WHERE DutyCode = @dutyCode", args, cancellationToken: ct)),
            },
            _ => null,
        };
        if (place is not null) place.Kind = kind;
        return place;
    }

    /// <summary>The properties a place covers that this person may see: its own, its region's, or all of theirs for a duty.</summary>
    private const string Covered = """
        SELECT p.PropertyKey, p.PropertyName, p.RegionKey FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        WHERE (@PropertyKey IS NULL OR p.PropertyKey = @PropertyKey) AND (@RegionKey IS NULL OR p.RegionKey = @RegionKey) AND @ProjectKey IS NULL
        """;

    public async Task<PlacePage> PageAsync(long userKey, DateTime now, DateOnly today, PlaceRef place, bool canPost, bool canArchive, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, today, until = today.AddDays(DaysAhead), most = MostRows, place.PropertyKey, place.RegionKey, place.ProjectKey, place.DutyCode, place.RoomKey };

        // Who is responsible (ROM-01: read from the map every time, so a person who leaves a role leaves the page).
        var rows = (await c.QueryAsync<(string Duty, int Level, string PlaceName, string Name, string? Backup)>(new CommandDefinition($"""
            WITH covered AS ({Covered})
            SELECT x.DutyCode, CASE x.ScopeTypeCode WHEN N'PROPERTY' THEN 0 WHEN N'REGION' THEN 1 ELSE 2 END,
              COALESCE(p.PropertyName, g.RegionName, N'Company'), u.DisplayName, b.DisplayName
            FROM app.Responsibility x JOIN app.AppUser u ON u.AppUserKey = x.PrimaryUserKey LEFT JOIN app.AppUser b ON b.AppUserKey = x.BackupUserKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey LEFT JOIN dw.DimRegion g ON g.RegionKey = x.RegionKey
            WHERE x.EffectiveStartUtc <= @now AND (x.EffectiveEndUtc IS NULL OR x.EffectiveEndUtc > @now) AND @ProjectKey IS NULL
              AND (@DutyCode IS NULL OR x.DutyCode = @DutyCode)
              AND (x.ScopeTypeCode = N'ORGANIZATION'
                OR x.PropertyKey IN(SELECT PropertyKey FROM covered) AND (@PropertyKey IS NOT NULL OR @DutyCode IS NOT NULL)
                OR x.RegionKey IN(SELECT RegionKey FROM covered))
            """, args, cancellationToken: ct))).ToList();
        // A property or region page shows the nearest person for each duty; a duty page shows everyone who holds it.
        var people = (place.DutyCode is null ? rows.GroupBy(r => r.Duty).Select(g => g.OrderBy(r => r.Level).First()) : rows.OrderBy(r => r.Level).ThenBy(r => r.PlaceName))
            .Select(r => new PlacePerson(r.Duty, ResponsibilityRules.Label(r.Duty), r.PlaceName, r.Name, r.Backup)).Take(MostRows * 2).ToList();

        var cases = place.DutyCode is not null || place.ProjectKey is not null ? [] : (await c.QueryAsync<CaseRow>(new CommandDefinition($"""
            WITH covered AS ({Covered})
            SELECT TOP (@most) k.PublicId AS Id, k.Title, k.StageCode AS Stage, v.PropertyName, k.NextDate
            FROM app.CaseFile k JOIN covered v ON v.PropertyKey = k.PropertyKey
            WHERE k.StageCode <> N'CLOSED' ORDER BY k.UpdatedAtUtc DESC
            """, args, cancellationToken: ct))).Select(k => new PlaceCase(k.Id, k.Title, k.Stage, k.PropertyName, k.NextDate)).ToList();

        var dates = place.DutyCode is not null ? [] : (await c.QueryAsync<(string Kind, Guid Id, string Title, DateOnly Date)>(new CommandDefinition($"""
            WITH covered AS ({Covered})
            SELECT TOP (@most) d.Kind, d.Id, d.Title, d.Date FROM (
              SELECT N'ACTION' AS Kind, a.PublicId AS Id, a.Title, a.DueDate AS Date FROM app.ActionItem a
              WHERE a.CompletedAtUtc IS NULL AND a.DueDate BETWEEN @today AND @until AND (a.PropertyKey IN(SELECT PropertyKey FROM covered) OR a.ProjectKey = @ProjectKey)
              UNION ALL
              SELECT N'CASE', k.PublicId, k.Title, k.NextDate FROM app.CaseFile k
              WHERE k.StageCode <> N'CLOSED' AND k.NextDate BETWEEN @today AND @until AND k.PropertyKey IN(SELECT PropertyKey FROM covered)) d
            ORDER BY d.Date, d.Title
            """, args, cancellationToken: ct))).Select(d => new PlaceDate(d.Kind, d.Title, d.Date, d.Kind == "ACTION" ? $"/work/actions/{d.Id:D}" : $"/work/cases/{d.Id:D}")).ToList();

        // Notes pinned to a property the page covers (a report's private notes are never here).
        var notes = place.PropertyKey is null ? [] : (await c.QueryAsync<(Guid Id, string Text, string Author, DateTime At)>(new CommandDefinition("""
            SELECT TOP (5) n.PublicId, n.BodyText, u.DisplayName, n.CreatedAtUtc FROM app.Annotation n JOIN app.AppUser u ON u.AppUserKey = n.AuthorUserKey
            WHERE n.PropertyKey = @PropertyKey AND n.RemovedAtUtc IS NULL AND n.ReportDefinitionKey IS NULL ORDER BY n.CreatedAtUtc DESC
            """, args, cancellationToken: ct))).Select(n => new PlaceNote(n.Id, n.Text, n.Author, Utc(n.At))).ToList();

        var channels = (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT ChannelName FROM comm.SlackChannelBinding
            WHERE StatusCode = N'ACTIVE' AND (PropertyKey = @PropertyKey OR RegionKey = @RegionKey AND PropertyKey IS NULL OR DutyCode = @DutyCode AND PropertyKey IS NULL AND RegionKey IS NULL)
            ORDER BY ChannelName
            """, args, cancellationToken: ct))).ToList();

        var threads = (await c.QueryAsync<PlaceThread>(new CommandDefinition(ThreadSql + " WHERE t.RoomKey = @RoomKey ORDER BY COALESCE(m.LastAtUtc, t.StartedAtUtc) DESC", args, cancellationToken: ct)))
            .Select(AsUtc).ToList();

        var summary = new PlaceSummary(place.Kind, place.Id, place.DutyCode, place.Name, threads.Count, threads.Count == 0 ? null : threads.Max(t => t.LastAtUtc ?? t.StartedAtUtc), place.Archived);
        return new PlacePage(summary, canPost, canArchive, people, cases, dates, notes, channels, threads);
    }

    private const string ThreadSql = """
        SELECT t.PublicId AS Id, t.TypeCode AS [Type], t.Title, u.DisplayName AS StartedByName, t.StartedAtUtc, COALESCE(m.Messages, 0) AS Messages, m.LastAtUtc
        FROM app.RoomThread t JOIN app.AppUser u ON u.AppUserKey = t.StartedByUserKey
        OUTER APPLY(SELECT COUNT(*) AS Messages, MAX(x.CreatedAtUtc) AS LastAtUtc FROM comm.Thread h JOIN comm.Message x ON x.ThreadKey = h.ThreadKey
          WHERE h.SubjectTypeCode = N'ROOM_THREAD' AND h.SubjectPublicId = t.PublicId AND x.WithdrawnAtUtc IS NULL) m
        """;

    private static PlaceThread AsUtc(PlaceThread t) => t with { StartedAtUtc = Utc(t.StartedAtUtc), LastAtUtc = t.LastAtUtc is { } at ? Utc(at) : null };

    private const string EnsureRoom = """
        IF NOT EXISTS(SELECT 1 FROM app.Room WITH (UPDLOCK, HOLDLOCK) WHERE KindCode = @Kind AND (PropertyKey = @PropertyKey OR RegionKey = @RegionKey OR ProjectKey = @ProjectKey OR DutyCode = @DutyCode))
          INSERT app.Room(KindCode, PropertyKey, RegionKey, DutyCode, ProjectKey) VALUES(@Kind, @PropertyKey, @RegionKey, @DutyCode, @ProjectKey);
        SELECT RoomKey FROM app.Room WHERE KindCode = @Kind AND (PropertyKey = @PropertyKey OR RegionKey = @RegionKey OR ProjectKey = @ProjectKey OR DutyCode = @DutyCode);
        """;

    private static object RoomArgs(PlaceRef p) => new { p.Kind, p.PropertyKey, p.RegionKey, p.DutyCode, p.ProjectKey };

    public async Task<Guid> StartThreadAsync(long userKey, DateTime now, PlaceRef place, string type, string title, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var roomKey = await c.ExecuteScalarAsync<long>(new CommandDefinition(EnsureRoom, RoomArgs(place), tx, cancellationToken: ct));
        var id = await c.ExecuteScalarAsync<Guid>(new CommandDefinition(
            "INSERT app.RoomThread(RoomKey, TypeCode, Title, StartedByUserKey, StartedAtUtc) OUTPUT inserted.PublicId VALUES(@roomKey, @type, @title, @userKey, @now)",
            new { roomKey, type, title, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<(PlaceThread Thread, PlaceRef Place)?> ThreadAsync(long userKey, DateTime now, Guid threadId, CancellationToken ct)
    {
        (string Kind, Guid? Id, string? DutyCode)? room;
        PlaceThread? thread;
        await using (var c = await db.OpenAsync(ct))
        {
            room = await c.QuerySingleOrDefaultAsync<(string, Guid?, string?)?>(new CommandDefinition("""
                SELECT r.KindCode, COALESCE(p.PublicId, g.PublicId, j.PublicId), r.DutyCode
                FROM app.RoomThread t JOIN app.Room r ON r.RoomKey = t.RoomKey
                LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey LEFT JOIN dw.DimRegion g ON g.RegionKey = r.RegionKey LEFT JOIN dw.DimProject j ON j.ProjectKey = r.ProjectKey
                WHERE t.PublicId = @threadId
                """, new { threadId }, cancellationToken: ct));
            thread = await c.QuerySingleOrDefaultAsync<PlaceThread>(new CommandDefinition(ThreadSql + " WHERE t.PublicId = @threadId", new { threadId }, cancellationToken: ct));
        }
        if (room is not { } r || thread is null) return null;
        var place = await FindAsync(userKey, now, r.Kind, r.Id, r.DutyCode, ct);
        return place is null ? null : (AsUtc(thread), place);
    }

    public async Task ArchiveAsync(long userKey, DateTime now, PlaceRef place, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var roomKey = await c.ExecuteScalarAsync<long>(new CommandDefinition(EnsureRoom, RoomArgs(place), tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.Room SET ArchivedAtUtc = @now, ArchivedByUserKey = @userKey WHERE RoomKey = @roomKey AND ArchivedAtUtc IS NULL",
            new { now, userKey, roomKey }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }
}
