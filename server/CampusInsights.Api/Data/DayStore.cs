using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record DayProperty(long Key, Guid Id, string Name);

/// <summary>A day book entry or check as the service acts on it. Keys stay inside the server.</summary>
public sealed class DayEntryRef
{
    public long Key { get; set; }
    public Guid PropertyId { get; set; }
    public long PropertyKey { get; set; }
    public long ByKey { get; set; }
    public long? ToKey { get; set; }
    public bool Acknowledged { get; set; }
    public bool Done { get; set; }
}

public sealed class DayCheckRef
{
    public long Key { get; set; }
    public Guid PropertyId { get; set; }
    public long PropertyKey { get; set; }
    public string Cadence { get; set; } = "";
}

public sealed record NewDayEntry(long PropertyKey, string Type, string DutyCode, string? UnitCode, string Text, DateOnly Due);

public interface IDayStore
{
    Task<IReadOnlyList<DayProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<DayBoard> BoardAsync(long userKey, DateTime now, DateOnly today, DayProperty property, IReadOnlyList<DayPlace> properties, bool canWrite, CancellationToken ct);
    Task<Guid> AddEntryAsync(long userKey, DateTime now, NewDayEntry entry, CancellationToken ct);
    Task<DayEntryRef?> EntryAsync(long userKey, DateTime now, Guid entryId, CancellationToken ct);
    /// <summary>False when the person named cannot see the property.</summary>
    Task<bool> PassAsync(long userKey, DateTime now, Guid entryId, DayEntryRef entry, string dutyCode, Guid? toUserId, CancellationToken ct);
    Task<bool> AcknowledgeAsync(long userKey, DateTime now, Guid entryId, DayEntryRef entry, CancellationToken ct);
    Task DoneAsync(long userKey, DateTime now, long entryKey, CancellationToken ct);
    Task<int> CheckCountAsync(long propertyKey, CancellationToken ct);
    Task AddCheckAsync(long userKey, DateOnly today, long propertyKey, string title, string cadence, string dutyCode, CancellationToken ct);
    Task<DayCheckRef?> CheckAsync(long userKey, DateTime now, Guid checkId, CancellationToken ct);
    Task TickAsync(long userKey, DateTime now, long checkKey, DateOnly period, bool done, CancellationToken ct);
    Task RemoveCheckAsync(DateOnly today, long checkKey, CancellationToken ct);
}

public sealed class DapperDayStore(IDbConnectionFactory db, ICommHub hub) : IDayStore
{
    private const string Staff = "u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode IN(N'EMPLOYEE', N'LIVING_STAFF', N'LEASING_STAFF')";
    private const string CanSee = "EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)";

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    public async Task<IReadOnlyList<DayProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long Key, Guid Id, string Name)>(new CommandDefinition(
                "SELECT p.PropertyKey, p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName",
                new { userKey, now }, cancellationToken: ct)))
            .Select(x => new DayProperty(x.Key, x.Id, x.Name)).ToList();
    }

    private sealed class EntryRow
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = "";
        public string DutyCode { get; set; } = "";
        public string? UnitCode { get; set; }
        public string Text { get; set; } = "";
        public DateOnly DueDate { get; set; }
        public long ByKey { get; set; }
        public string ByName { get; set; } = "";
        public DateTime CreatedAtUtc { get; set; }
        public long? ToKey { get; set; }
        public string? ToName { get; set; }
        public string? AckName { get; set; }
        public DateTime? AckAtUtc { get; set; }
        public bool Done { get; set; }
    }

    private sealed class CheckRow
    {
        public long Key { get; set; }
        public Guid Id { get; set; }
        public string Title { get; set; } = "";
        public string Cadence { get; set; } = "";
        public string DutyCode { get; set; } = "";
        public DateOnly StartDate { get; set; }
    }

    public async Task<DayBoard> BoardAsync(long userKey, DateTime now, DateOnly today, DayProperty property, IReadOnlyList<DayPlace> properties, bool canWrite, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new
        {
            userKey, now, today, propertyKey = property.Key, todayKey = today.Year * 10000 + today.Month * 100 + today.Day,
            start = today.ToDateTime(TimeOnly.MinValue), end = today.AddDays(1).ToDateTime(TimeOnly.MinValue), since = today.AddDays(-15),
        };
        CommandDefinition Q(string sql) => new(sql, args, cancellationToken: ct);

        var arrivals = await c.QuerySingleAsync<(int Booked, int Arrived)>(Q("""
            SELECT COUNT(*), COUNT(CASE WHEN ArrivedDate <= @today THEN 1 END) FROM dw.FactArrival
            WHERE PropertyKey = @propertyKey AND SlotStart >= @start AND SlotStart < @end AND BookedDate <= @today
            """));
        var tours = (await c.QueryAsync<(TimeSpan Time, int Visitors)>(Q(
                "SELECT SlotTime, COUNT(*) FROM app.LeasingTourBooking WHERE PropertyKey = @propertyKey AND SlotDate = @today AND StatusCode <> N'CANCELLED' GROUP BY SlotTime ORDER BY SlotTime")))
            .Select(t => new DayTour(TimeOnly.FromTimeSpan(t.Time), t.Visitors)).ToList();
        var urgent = (await c.QueryAsync<DayWork>(Q("""
            SELECT TOP (15) w.WorkOrderCode AS Code, w.PriorityCode AS Priority, w.CategoryCode AS Category, w.Summary, j.StatusCode AS VendorStatus
            FROM dw.FactWorkOrder w
            OUTER APPLY(SELECT TOP (1) x.StatusCode FROM app.CrewJob x WHERE x.WorkOrderKey = w.WorkOrderKey ORDER BY x.CrewJobKey DESC) j
            WHERE w.PropertyKey = @propertyKey AND w.PriorityCode IN(N'CRITICAL', N'HIGH') AND w.StatusCode <> N'CANCELLED'
              AND w.OpenedDateKey <= @todayKey AND (w.CompletedDateKey IS NULL OR w.CompletedDateKey > @todayKey)
            ORDER BY CASE w.PriorityCode WHEN N'CRITICAL' THEN 0 ELSE 1 END, w.OpenedDateKey, w.WorkOrderKey
            """))).ToList();
        var visits = (await c.QueryAsync<(string Code, string Window, string Status)>(Q("""
            SELECT w.WorkOrderCode, j.WindowCode AS [Window], j.StatusCode AS Status
            FROM app.CrewJob j JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
            WHERE w.PropertyKey = @propertyKey AND j.WindowDate = @today AND j.StatusCode <> N'DECLINED' ORDER BY j.WindowCode, w.WorkOrderCode
            """))).Select(v =>
        {
            var (start, end) = CrewJobRules.WindowMinutes(v.Window);
            return new DayVisit(v.Code, v.Window, v.Status, start, end);
        }).ToList();
        var deadlines = (await c.QueryAsync<(string Title, DateOnly Due)>(Q("""
                SELECT TOP (15) Title, DueDate FROM app.ActionItem WHERE PropertyKey = @propertyKey AND CompletedAtUtc IS NULL AND StatusCode <> N'CANCELLED' AND DueDate <= @today ORDER BY DueDate, ActionItemKey
                """))).Select(d => new DayDeadline(d.Title, d.Due, d.Due < today)).ToList();
        var cover = (await c.QueryAsync<(string Away, string Cover, DateOnly Until)>(Q($"""
                SELECT u.DisplayName, w.DisplayName, a.EndDate FROM app.Absence a
                JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey JOIN app.AppUser w ON w.AppUserKey = a.CoverUserKey
                WHERE a.CancelledAtUtc IS NULL AND a.StartDate <= @today AND a.EndDate >= @today AND {Staff} AND {CanSee}
                ORDER BY u.DisplayName
                """))).Select(x => new DayCover(x.Away, x.Cover, x.Until)).ToList();

        // Open entries, and those finished in the last fortnight so a receiver can see what became of them.
        var entries = (await c.QueryAsync<EntryRow>(Q("""
            SELECT TOP (60) e.PublicId AS Id, e.TypeCode AS [Type], e.DutyCode, e.UnitCode, e.BodyText AS [Text], e.DueDate, e.ByUserKey AS ByKey, b.DisplayName AS ByName, e.CreatedAtUtc,
              e.ToUserKey AS ToKey, t.DisplayName AS ToName, k.DisplayName AS AckName, e.AcknowledgedAtUtc AS AckAtUtc, CAST(CASE WHEN e.DoneAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Done
            FROM app.DayEntry e JOIN app.AppUser b ON b.AppUserKey = e.ByUserKey
            LEFT JOIN app.AppUser t ON t.AppUserKey = e.ToUserKey LEFT JOIN app.AppUser k ON k.AppUserKey = e.AcknowledgedByUserKey
            WHERE e.PropertyKey = @propertyKey AND (e.DoneAtUtc IS NULL OR e.DueDate >= @since)
            ORDER BY CASE WHEN e.DoneAtUtc IS NULL THEN 0 ELSE 1 END, e.DueDate, e.DayEntryKey
            """))).Select(e => new DayEntryData(e.Id, e.Type, e.DutyCode, ResponsibilityRules.Label(e.DutyCode), e.UnitCode, e.Text, e.DueDate, e.ByName, Utc(e.CreatedAtUtc),
                e.ToName, e.AckName, e.AckAtUtc is { } at ? Utc(at) : null, e.Done, !e.Done && e.DueDate < today,
                canWrite && !e.Done && e.AckName is null && e.ByKey != userKey && (e.ToKey is null || e.ToKey == userKey))).ToList();

        var rows = (await c.QueryAsync<CheckRow>(Q("""
            SELECT ChecklistKey AS [Key], PublicId AS Id, Title, CadenceCode AS Cadence, DutyCode, StartDate FROM app.Checklist
            WHERE PropertyKey = @propertyKey AND RemovedDate IS NULL ORDER BY CadenceCode, ChecklistKey
            """))).ToList();
        var ticks = rows.Count == 0 ? [] : (await c.QueryAsync<(long Key, DateOnly Period, string By)>(new CommandDefinition("""
            SELECT t.ChecklistKey, t.PeriodDate, u.DisplayName FROM app.ChecklistTick t JOIN app.AppUser u ON u.AppUserKey = t.ByUserKey
            WHERE t.ChecklistKey IN @keys AND t.PeriodDate >= @since
            """, new { keys = rows.Select(r => r.Key).ToArray(), args.since }, cancellationToken: ct))).ToList();
        var checks = rows.Select(r =>
        {
            var mine = ticks.Where(t => t.Key == r.Key).ToList();
            var period = DayRules.PeriodOf(r.Cadence, today);
            var tick = mine.FirstOrDefault(t => t.Period == period);
            return new DayCheck(r.Id, r.Title, r.Cadence, r.DutyCode, ResponsibilityRules.Label(r.DutyCode), tick.By is not null, tick.By,
                DayRules.Missed(r.Cadence, r.StartDate, today, mine.Select(t => t.Period).ToHashSet()));
        }).ToList();

        var people = (await c.QueryAsync<DayPerson>(new CommandDefinition(
            $"SELECT u.PublicId AS Id, u.DisplayName AS Name FROM app.AppUser u WHERE u.AppUserKey <> @userKey AND {Staff} AND {CanSee} ORDER BY u.DisplayName", args, cancellationToken: ct))).ToList();

        return new DayBoard(property.Id, property.Name, today, properties, canWrite, new DayArrivals(arrivals.Booked, arrivals.Arrived), tours, urgent, visits, deadlines, cover, entries, checks,
            ResponsibilityRules.Duties.Select(d => new DayChoice(d.Code, d.Label)).ToList(), DayRules.Types.Select(t => new DayChoice(t.Code, t.Label)).ToList(), people);
    }

    /// <summary>Who keeps a duty at the property today, never the person passing it on; null when nobody is named.</summary>
    private static Task<long?> KeeperAsync(DbConnection c, DbTransaction tx, long userKey, long propertyKey, string dutyCode, DateTime now, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"""
            SELECT TOP (1) u.AppUserKey
            FROM dw.DimProperty p
            JOIN app.Responsibility r ON r.DutyCode = @dutyCode AND (r.PropertyKey = p.PropertyKey OR r.RegionKey = p.RegionKey OR r.OrganizationKey IS NOT NULL)
              AND r.EffectiveStartUtc <= @now AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc > @now)
            CROSS APPLY(VALUES(r.PrimaryUserKey, 0), (r.BackupUserKey, 1)) v(UserKey, BackupRank)
            JOIN app.AppUser u ON u.AppUserKey = v.UserKey
            WHERE p.PropertyKey = @propertyKey AND u.AppUserKey <> @userKey AND {Staff} AND {CanSee}
            ORDER BY CASE r.ScopeTypeCode WHEN N'PROPERTY' THEN 0 WHEN N'REGION' THEN 1 ELSE 2 END, v.BackupRank, u.AppUserKey
            """, new { userKey, propertyKey, dutyCode, now }, tx, cancellationToken: ct));

    private async Task TellAsync(DbConnection c, DbTransaction tx, long userKey, long toKey, long propertyKey, Guid entryId, string text, DateTime now, CancellationToken ct)
    {
        var domain = await c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT AccessDomainCode FROM app.AppUser WHERE AppUserKey = @toKey", new { toKey }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("DAY_PASSED", [toKey], "Something in the day book was passed to you", text, now)
        {
            SubjectId = entryId, PropertyKey = propertyKey, Route = RouteFor(domain), ActorUserKey = userKey,
        }, ct);
    }

    private static string RouteFor(string? domain) => domain == AccessRules.LivingStaff ? "/living/team/day" : "/work/day";

    public async Task<Guid> AddEntryAsync(long userKey, DateTime now, NewDayEntry e, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        // A promise or a hand-over appears for whoever must keep it; a note waits to be read.
        var to = e.Type == DayRules.Note ? null : await KeeperAsync(c, tx, userKey, e.PropertyKey, e.DutyCode, now, ct);
        var id = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("""
            INSERT app.DayEntry(PropertyKey, TypeCode, DutyCode, UnitCode, BodyText, DueDate, ByUserKey, CreatedAtUtc, ToUserKey)
            OUTPUT inserted.PublicId VALUES(@PropertyKey, @Type, @DutyCode, @UnitCode, @Text, @Due, @userKey, @now, @to)
            """, new { e.PropertyKey, e.Type, e.DutyCode, e.UnitCode, e.Text, e.Due, userKey, now, to }, tx, cancellationToken: ct));
        if (to is { } toKey) await TellAsync(c, tx, userKey, toKey, e.PropertyKey, id, e.Text, now, ct);
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<DayEntryRef?> EntryAsync(long userKey, DateTime now, Guid entryId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<DayEntryRef>(new CommandDefinition("""
            SELECT e.DayEntryKey AS [Key], p.PublicId AS PropertyId, e.PropertyKey, e.ByUserKey AS ByKey, e.ToUserKey AS ToKey,
              CAST(CASE WHEN e.AcknowledgedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Acknowledged, CAST(CASE WHEN e.DoneAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Done
            FROM app.DayEntry e JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = e.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
            WHERE e.PublicId = @entryId
            """, new { userKey, now, entryId }, cancellationToken: ct));
    }

    public async Task<bool> PassAsync(long userKey, DateTime now, Guid entryId, DayEntryRef entry, string dutyCode, Guid? toUserId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        long? to;
        if (toUserId is { } id)
        {
            to = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                $"SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @id AND u.AppUserKey <> @userKey AND {Staff} AND {CanSee}",
                new { id, userKey, propertyKey = entry.PropertyKey, now }, tx, cancellationToken: ct));
            if (to is null) return false;
        }
        else to = await KeeperAsync(c, tx, userKey, entry.PropertyKey, dutyCode, now, ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.DayEntry SET DutyCode = @dutyCode, ToUserKey = @to, AcknowledgedByUserKey = NULL, AcknowledgedAtUtc = NULL WHERE DayEntryKey = @Key",
            new { dutyCode, to, entry.Key }, tx, cancellationToken: ct));
        if (to is { } toKey)
        {
            var text = await c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT BodyText FROM app.DayEntry WHERE DayEntryKey = @Key", new { entry.Key }, tx, cancellationToken: ct));
            await TellAsync(c, tx, userKey, toKey, entry.PropertyKey, entryId, text ?? "", now, ct);
        }
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> AcknowledgeAsync(long userKey, DateTime now, Guid entryId, DayEntryRef entry, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.DayEntry SET AcknowledgedByUserKey = @userKey, AcknowledgedAtUtc = @now WHERE DayEntryKey = @Key AND AcknowledgedAtUtc IS NULL AND ByUserKey <> @userKey",
            new { userKey, now, entry.Key }, tx, cancellationToken: ct));
        if (changed != 1) return false;
        var who = await c.QuerySingleAsync<(string Name, string Domain)>(new CommandDefinition(
            "SELECT a.DisplayName, b.AccessDomainCode FROM app.AppUser a CROSS JOIN app.AppUser b WHERE a.AppUserKey = @userKey AND b.AppUserKey = @ByKey",
            new { userKey, entry.ByKey }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("DAY_ACKNOWLEDGED", [entry.ByKey], $"{who.Name} acknowledged your day book entry", "", now)
        {
            SubjectId = entryId, PropertyKey = entry.PropertyKey, Route = RouteFor(who.Domain), ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task DoneAsync(long userKey, DateTime now, long entryKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.DayEntry SET DoneByUserKey = @userKey, DoneAtUtc = @now WHERE DayEntryKey = @entryKey AND DoneAtUtc IS NULL",
            new { userKey, now, entryKey }, cancellationToken: ct));
    }

    public async Task<int> CheckCountAsync(long propertyKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.Checklist WHERE PropertyKey = @propertyKey AND RemovedDate IS NULL", new { propertyKey }, cancellationToken: ct));
    }

    public async Task AddCheckAsync(long userKey, DateOnly today, long propertyKey, string title, string cadence, string dutyCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "INSERT app.Checklist(PropertyKey, Title, CadenceCode, DutyCode, StartDate, AddedByUserKey) VALUES(@propertyKey, @title, @cadence, @dutyCode, @today, @userKey)",
            new { propertyKey, title, cadence, dutyCode, today, userKey }, cancellationToken: ct));
    }

    public async Task<DayCheckRef?> CheckAsync(long userKey, DateTime now, Guid checkId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<DayCheckRef>(new CommandDefinition("""
            SELECT k.ChecklistKey AS [Key], p.PublicId AS PropertyId, k.PropertyKey, k.CadenceCode AS Cadence
            FROM app.Checklist k JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = k.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey
            WHERE k.PublicId = @checkId AND k.RemovedDate IS NULL
            """, new { userKey, now, checkId }, cancellationToken: ct));
    }

    public async Task TickAsync(long userKey, DateTime now, long checkKey, DateOnly period, bool done, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(done
                ? """
                  INSERT app.ChecklistTick(ChecklistKey, PeriodDate, ByUserKey, AtUtc)
                  SELECT @checkKey, @period, @userKey, @now WHERE NOT EXISTS(SELECT 1 FROM app.ChecklistTick WITH (UPDLOCK, HOLDLOCK) WHERE ChecklistKey = @checkKey AND PeriodDate = @period)
                  """
                : "DELETE FROM app.ChecklistTick WHERE ChecklistKey = @checkKey AND PeriodDate = @period",
            new { checkKey, period, userKey, now }, cancellationToken: ct));
    }

    public async Task RemoveCheckAsync(DateOnly today, long checkKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.Checklist SET RemovedDate = @today WHERE ChecklistKey = @checkKey", new { today, checkKey }, cancellationToken: ct));
    }
}
