using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>An incident as the service decides on it. Keys stay inside the server.</summary>
public sealed class IncidentRef
{
    public long Key { get; set; }
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Severity { get; set; } = "";
    public string State { get; set; } = "";
    public DateTime DeclaredAtUtc { get; set; }
    public DateTime? ReportDueAtUtc { get; set; }
    public string? StatusText { get; set; }
    public string? StatusState { get; set; }
    public long? StatusByKey { get; set; }
    public long LeadKey { get; set; }
}

public sealed record IncidentRoleRef(long Holder, long? OfferedTo);
public sealed record IncidentProperty(long Key, Guid Id, string Name);

public interface IIncidentStore
{
    Task<IReadOnlyList<IncidentProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<IncidentSummary>> ListAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Null when it does not exist or none of its properties is this person's.</summary>
    Task<IncidentRef?> FindAsync(long userKey, DateTime now, Guid id, CancellationToken ct);
    Task<IncidentDetail> DetailAsync(IncidentRef incident, long userKey, DateTime now, bool canWrite, bool canManage, CancellationToken ct);
    Task<Guid> DeclareAsync(long userKey, DateTime now, IncidentDeclareRequest request, IReadOnlyList<IncidentProperty> properties, CancellationToken ct);
    Task<IncidentRoleRef?> RoleAsync(long incidentKey, string role, CancellationToken ct);
    /// <summary>False when the person cannot see any of the incident's properties or is not staff.</summary>
    Task<bool> OfferAsync(IncidentRef incident, string role, long userKey, Guid toUserId, DateTime now, CancellationToken ct);
    Task AcceptAsync(IncidentRef incident, string role, long userKey, DateTime now, CancellationToken ct);
    Task LogAsync(long incidentKey, long userKey, string kind, string text, DateTime now, CancellationToken ct);
    Task AddTaskAsync(long incidentKey, long userKey, string role, string title, DateTime now, CancellationToken ct);
    Task<bool> TickAsync(long incidentKey, long userKey, Guid taskId, bool done, DateTime now, CancellationToken ct);
    Task ReportAsync(IncidentRef incident, long userKey, IncidentReportRequest report, DateTime now, CancellationToken ct);
    Task<bool> SafeAsync(long incidentKey, long userKey, DateTime now, CancellationToken ct);
    Task WriteStatusAsync(IncidentRef incident, long userKey, string text, DateTime now, CancellationToken ct);
    Task<bool> ApproveStatusAsync(long incidentKey, long userKey, DateTime now, CancellationToken ct);
    Task SeverityAsync(IncidentRef incident, long userKey, string severity, DateTime now, CancellationToken ct);
    Task StandDownAsync(IncidentRef incident, long userKey, DateTime now, CancellationToken ct);
    Task ReviewAsync(IncidentRef incident, long userKey, IncidentReviewRequest review, DateOnly followUpDue, DateTime now, CancellationToken ct);
    /// <summary>Approved lines for open incidents at this person's properties.</summary>
    Task<IReadOnlyList<IncidentStatusLine>> StatusAsync(long userKey, DateTime now, bool resident, CancellationToken ct);
    /// <summary>Flags late reports and tells the lead about urgent resident reports. Returns how many were told.</summary>
    Task<int> SweepAsync(DateTime now, CancellationToken ct);
}

public sealed class DapperIncidentStore(IDbConnectionFactory db, ICommHub hub) : IIncidentStore
{
    private const string Staff = "u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode IN(N'EMPLOYEE', N'LIVING_STAFF')";
    /// <summary>At least one of the incident's properties is this person's.</summary>
    private const string Mine = "EXISTS(SELECT 1 FROM app.IncidentProperty ip JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = ip.PropertyKey WHERE ip.IncidentKey = i.IncidentKey)";

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
    private static string RouteFor(string? domain, Guid id) => domain == AccessRules.LivingStaff ? "/living/team/incidents" : $"/work/incidents/{id:D}";

    public async Task<IReadOnlyList<IncidentProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long Key, Guid Id, string Name)>(new CommandDefinition(
                "SELECT p.PropertyKey, p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName",
                new { userKey, now }, cancellationToken: ct)))
            .Select(x => new IncidentProperty(x.Key, x.Id, x.Name)).ToList();
    }

    private sealed class TaskRow
    {
        public Guid Id { get; set; }
        public string Phase { get; set; } = "";
        public string Role { get; set; } = "";
        public string Title { get; set; } = "";
        public DateOnly? Due { get; set; }
        public bool Done { get; set; }
        public string? DoneBy { get; set; }
    }

    private sealed class SummaryRow
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = "";
        public string Type { get; set; } = "";
        public string Severity { get; set; } = "";
        public string State { get; set; } = "";
        public string Properties { get; set; } = "";
        public DateTime DeclaredAtUtc { get; set; }
        public bool ReportLate { get; set; }
        public bool CheckWaiting { get; set; }
    }

    private static IncidentSummary Summary(SummaryRow r) => new(r.Id, IncidentRules.Reference(r.Id), r.Title, r.Type, r.Severity, r.State,
        r.Properties.Split('|', StringSplitOptions.RemoveEmptyEntries), Utc(r.DeclaredAtUtc), r.ReportLate, r.CheckWaiting);

    private const string SummarySelect = """
        SELECT TOP (50) i.PublicId AS Id, i.Title, i.TypeCode AS Type, i.SeverityCode AS Severity, i.StateCode AS State, i.DeclaredAtUtc,
          (SELECT STRING_AGG(p.PropertyName, N'|') WITHIN GROUP (ORDER BY p.PropertyName) FROM app.IncidentProperty x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey WHERE x.IncidentKey = i.IncidentKey) AS Properties,
          CAST(CASE WHEN i.StateCode = N'OPEN' AND i.ReportDueAtUtc <= @now THEN 1 ELSE 0 END AS BIT) AS ReportLate,
          CAST(CASE WHEN i.StateCode = N'OPEN' AND EXISTS(SELECT 1 FROM app.IncidentCheck k WHERE k.IncidentKey = i.IncidentKey AND k.AppUserKey = @userKey AND k.AnsweredAtUtc IS NULL) THEN 1 ELSE 0 END AS BIT) AS CheckWaiting
        FROM app.Incident i
        """;

    public async Task<IReadOnlyList<IncidentSummary>> ListAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SummaryRow>(new CommandDefinition(
            $"{SummarySelect} WHERE {Mine} ORDER BY CASE i.StateCode WHEN N'OPEN' THEN 0 WHEN N'STOOD_DOWN' THEN 1 ELSE 2 END, i.DeclaredAtUtc DESC",
            new { userKey, now }, cancellationToken: ct))).Select(Summary).ToList();
    }

    public async Task<IncidentRef?> FindAsync(long userKey, DateTime now, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<IncidentRef>(new CommandDefinition($"""
            SELECT i.IncidentKey AS [Key], i.PublicId AS Id, i.Title, i.TypeCode AS Type, i.SeverityCode AS Severity, i.StateCode AS State, i.DeclaredAtUtc, i.ReportDueAtUtc,
              i.StatusText, i.StatusStateCode AS StatusState, i.StatusByUserKey AS StatusByKey,
              ISNULL((SELECT r.AppUserKey FROM app.IncidentRole r WHERE r.IncidentKey = i.IncidentKey AND r.RoleCode = N'LEAD'), i.DeclaredByUserKey) AS LeadKey
            FROM app.Incident i WHERE i.PublicId = @id AND {Mine}
            """, new { userKey, now, id }, cancellationToken: ct));
    }

    public async Task<IncidentDetail> DetailAsync(IncidentRef incident, long userKey, DateTime now, bool canWrite, bool canManage, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { key = incident.Key, userKey, now };
        CommandDefinition Q(string sql) => new(sql, args, cancellationToken: ct);
        var summary = Summary(await c.QuerySingleAsync<SummaryRow>(Q($"{SummarySelect} WHERE i.IncidentKey = @key")));
        var lead = incident.LeadKey == userKey;
        var open = incident.State == IncidentStates.Open;

        var roleRows = (await c.QueryAsync<(string Code, long Holder, string HolderName, long? Offered, string? OfferedName)>(Q("""
            SELECT r.RoleCode, r.AppUserKey, h.DisplayName, r.OfferedToUserKey, o.DisplayName
            FROM app.IncidentRole r JOIN app.AppUser h ON h.AppUserKey = r.AppUserKey LEFT JOIN app.AppUser o ON o.AppUserKey = r.OfferedToUserKey
            WHERE r.IncidentKey = @key
            """))).ToDictionary(r => r.Code);
        var roles = IncidentRoles.All.Where(r => roleRows.ContainsKey(r.Code)).Select(r =>
        {
            var row = roleRows[r.Code];
            return new IncidentRoleView(r.Code, r.Label, row.HolderName, row.OfferedName, open && canWrite && IncidentRules.MayOffer(userKey, row.Holder, incident.LeadKey),
                open && IncidentRules.MayAccept(userKey, row.Offered));
        }).ToList();

        var tasks = (await c.QueryAsync<TaskRow>(Q("""
            SELECT t.PublicId AS Id, t.PhaseCode AS Phase, t.RoleCode AS Role, t.Title, t.DueDate AS Due,
              CAST(CASE WHEN t.DoneAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Done, u.DisplayName AS DoneBy
            FROM app.IncidentTask t LEFT JOIN app.AppUser u ON u.AppUserKey = t.DoneByUserKey WHERE t.IncidentKey = @key ORDER BY t.PhaseCode DESC, t.IncidentTaskKey
            """))).Select(t => new IncidentTaskView(t.Id, t.Phase, t.Role, t.Title, t.Due, t.Done, t.DoneBy)).ToList();
        var log = (await c.QueryAsync<(string Kind, string Text, string? By, DateTime At)>(Q("""
            SELECT TOP (200) l.KindCode, l.BodyText, u.DisplayName, l.AtUtc FROM app.IncidentLogEntry l LEFT JOIN app.AppUser u ON u.AppUserKey = l.ByUserKey
            WHERE l.IncidentKey = @key ORDER BY l.IncidentLogEntryKey DESC
            """))).Select(l => new IncidentLogView(l.Kind, l.Text, l.By, Utc(l.At))).ToList();
        var reports = (await c.QueryAsync<(int Number, string Happening, string Doing, string Next, string By, DateTime At)>(Q("""
            SELECT s.ReportNumber, s.HappeningText, s.DoingText, s.NextText, u.DisplayName, s.AtUtc FROM app.SituationReport s JOIN app.AppUser u ON u.AppUserKey = s.ByUserKey
            WHERE s.IncidentKey = @key ORDER BY s.ReportNumber DESC
            """))).Select(r => new IncidentReportView(r.Number, r.Happening, r.Doing, r.Next, r.By, Utc(r.At))).ToList();
        var checks = (await c.QueryAsync<(long User, string Name, bool Answered)>(Q("""
            SELECT k.AppUserKey, u.DisplayName, CAST(CASE WHEN k.AnsweredAtUtc IS NULL THEN 0 ELSE 1 END AS BIT)
            FROM app.IncidentCheck k JOIN app.AppUser u ON u.AppUserKey = k.AppUserKey WHERE k.IncidentKey = @key ORDER BY u.DisplayName
            """))).ToList();
        var check = new IncidentCheckView(checks.Count, checks.Count(k => k.Answered), open && checks.Any(k => k.User == userKey && !k.Answered),
            lead || canManage ? checks.Where(k => !k.Answered).Select(k => k.Name).ToList() : []);
        var review = (await c.QueryAsync<(string Well, string Change, string? Playbook, string By, DateTime At)>(Q("""
            SELECT r.WentWellText, r.ToChangeText, r.PlaybookText, u.DisplayName, r.AtUtc FROM app.IncidentReview r JOIN app.AppUser u ON u.AppUserKey = r.ByUserKey WHERE r.IncidentKey = @key
            """))).Select(r => new IncidentReviewView(r.Well, r.Change, r.Playbook, r.By, Utc(r.At))).SingleOrDefault();
        var people = canWrite && open
            ? (await c.QueryAsync<IncidentPerson>(Q($"""
                SELECT u.PublicId AS Id, u.DisplayName AS Name FROM app.AppUser u
                WHERE {Staff} AND EXISTS(SELECT 1 FROM app.IncidentProperty ip CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @now) al WHERE ip.IncidentKey = @key AND al.PropertyKey = ip.PropertyKey)
                ORDER BY u.DisplayName
                """))).ToList()
            : [];

        var writer = lead || roleRows.TryGetValue(IncidentRoles.Communications, out var comms) && comms.Holder == userKey;
        var status = new IncidentStatusView(incident.StatusText, incident.StatusState, open && canWrite && (writer || canManage),
            open && (canManage || lead) && IncidentRules.MayApproveStatus(userKey, incident.StatusByKey, incident.StatusState));
        var holdsRole = roleRows.Values.Any(r => r.Holder == userKey);
        return new IncidentDetail(summary, roles, tasks, log, reports, incident.ReportDueAtUtc is { } due && open ? Utc(due) : null, check, status, review, people,
            canWrite, open && canWrite && (holdsRole || canManage), canManage || lead);
    }

    private sealed record Told(long Key, string Domain);

    private async Task TellAsync(DbConnection c, DbTransaction tx, IReadOnlyCollection<long> users, string code, Guid id, string title, string text, long? actor, string? dedup, DateTime now, CancellationToken ct)
    {
        var told = users.Where(u => u != actor).Distinct().ToList();
        if (told.Count == 0) return;
        var domains = (await c.QueryAsync<Told>(new CommandDefinition("SELECT AppUserKey AS [Key], AccessDomainCode AS Domain FROM app.AppUser WHERE AppUserKey IN @told", new { told }, tx, cancellationToken: ct)))
            .GroupBy(u => u.Domain);
        var (propertyKey, severity) = await c.QuerySingleAsync<(long?, string)>(new CommandDefinition("""
            SELECT (SELECT MIN(p.PropertyKey) FROM app.IncidentProperty p WHERE p.IncidentKey = i.IncidentKey), i.SeverityCode FROM app.Incident i WHERE i.PublicId = @id
            """, new { id }, tx, cancellationToken: ct));
        foreach (var group in domains)
            await hub.PublishAsync(c, tx, new CommMessage(code, group.Select(u => u.Key).ToList(), title, text, now)
            {
                SubjectId = id, PropertyKey = propertyKey, Severity = severity, Route = RouteFor(group.Key, id), ActorUserKey = actor, DedupText = dedup is null ? null : $"{dedup}:{group.Key}",
            }, ct);
    }

    private static Task<int> WriteLogAsync(DbConnection c, DbTransaction? tx, long key, long? userKey, string kind, string text, DateTime now, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentLogEntry(IncidentKey, KindCode, BodyText, ByUserKey, AtUtc) VALUES(@key, @kind, @text, @userKey, @now)",
            new { key, userKey, kind, text, now }, tx, cancellationToken: ct));

    private static async Task<long?> DutyHolderAsync(DbConnection c, DbTransaction tx, long propertyKey, string duty, DateTime now, CancellationToken ct) =>
        await c.ExecuteScalarAsync<long?>(new CommandDefinition("SELECT TOP (1) AppUserKey FROM app.fnDutyCandidates(@propertyKey, @duty, @now) ORDER BY CandidateRank",
            new { propertyKey, duty, now }, tx, cancellationToken: ct));

    public async Task<Guid> DeclareAsync(long userKey, DateTime now, IncidentDeclareRequest r, IReadOnlyList<IncidentProperty> properties, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var title = r.Title!.Trim();
        var (key, id) = await c.QuerySingleAsync<(long, Guid)>(new CommandDefinition("""
            INSERT app.Incident(TypeCode, SeverityCode, Title, StateCode, DeclaredByUserKey, DeclaredAtUtc, ReportDueAtUtc)
            OUTPUT inserted.IncidentKey, inserted.PublicId
            VALUES(@Type, @Severity, @title, N'OPEN', @userKey, @now, @due)
            """, new { r.Type, r.Severity, title, userKey, now, due = now.AddMinutes(IncidentRules.ReportMinutes(r.Severity!)) }, tx, cancellationToken: ct));
        foreach (var p in properties)
            await c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentProperty(IncidentKey, PropertyKey) VALUES(@key, @Key2)", new { key, Key2 = p.Key }, tx, cancellationToken: ct));

        var holders = new List<long>();
        foreach (var role in IncidentRoles.All)
        {
            long? holder = null;
            if (role.DutyCode is not null) holder = await DutyHolderAsync(c, tx, properties[0].Key, role.DutyCode, now, ct);
            holders.Add(holder ?? userKey);
            await c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentRole(IncidentKey, RoleCode, AppUserKey, SinceUtc) VALUES(@key, @Code, @holder, @now)",
                new { key, role.Code, holder = holder ?? userKey, now }, tx, cancellationToken: ct));
        }
        foreach (var step in IncidentRules.Playbook(r.Type!))
            await c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentTask(IncidentKey, PhaseCode, StepCode, RoleCode, Title, CreatedAtUtc) VALUES(@key, N'DURING', @Code, @RoleCode, @Title, @now)",
                new { key, step.Code, step.RoleCode, step.Title, now }, tx, cancellationToken: ct));

        // INC-05: staff named for a duty at the properties themselves, and the four role holders.
        await c.ExecuteAsync(new CommandDefinition($"""
            INSERT app.IncidentCheck(IncidentKey, AppUserKey, AskedAtUtc)
            SELECT @key, u.AppUserKey, @now FROM app.AppUser u
            WHERE {Staff} AND (u.AppUserKey IN @holders OR EXISTS(SELECT 1 FROM app.IncidentProperty ip JOIN app.Responsibility s ON s.PropertyKey = ip.PropertyKey
                  AND s.EffectiveStartUtc <= @now AND (s.EffectiveEndUtc IS NULL OR s.EffectiveEndUtc > @now) WHERE ip.IncidentKey = @key AND u.AppUserKey IN(s.PrimaryUserKey, s.BackupUserKey)))
            """, new { key, holders, now }, tx, cancellationToken: ct));
        var asked = (await c.QueryAsync<long>(new CommandDefinition("SELECT AppUserKey FROM app.IncidentCheck WHERE IncidentKey = @key", new { key }, tx, cancellationToken: ct))).ToList();

        await WriteLogAsync(c, tx, key, userKey, "DECLARED", title, now, ct);
        var text = $"{IncidentRules.Reference(id)}: {IncidentRules.TypeLabel(r.Type!)}";
        await TellAsync(c, tx, holders, "INCIDENT_DECLARED", id, "An incident was declared and you hold a role", text, null, null, now, ct);
        await TellAsync(c, tx, asked, "INCIDENT_CHECK", id, "Are you reachable and safe to work?", text, userKey, null, now, ct);
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<IncidentRoleRef?> RoleAsync(long incidentKey, string role, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<(long Holder, long? Offered)?>(new CommandDefinition(
            "SELECT AppUserKey, OfferedToUserKey FROM app.IncidentRole WHERE IncidentKey = @incidentKey AND RoleCode = @role", new { incidentKey, role }, cancellationToken: ct));
        return row is { } r ? new IncidentRoleRef(r.Holder, r.Offered) : null;
    }

    public async Task<bool> OfferAsync(IncidentRef incident, string role, long userKey, Guid toUserId, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var to = await c.ExecuteScalarAsync<long?>(new CommandDefinition($"""
            SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @toUserId AND {Staff}
              AND EXISTS(SELECT 1 FROM app.IncidentProperty ip CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @now) al WHERE ip.IncidentKey = @Key AND al.PropertyKey = ip.PropertyKey)
            """, new { toUserId, now, incident.Key }, tx, cancellationToken: ct));
        if (to is null) return false;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.IncidentRole SET OfferedToUserKey = @to, OfferedAtUtc = @now WHERE IncidentKey = @Key AND RoleCode = @role",
            new { to, now, incident.Key, role }, tx, cancellationToken: ct));
        await WriteLogAsync(c, tx, incident.Key, userKey, "ROLE", $"Offered the {role.ToLowerInvariant()} role", now, ct);
        await TellAsync(c, tx, [to.Value], "INCIDENT_ROLE", incident.Id, "An incident role is being handed to you", IncidentRules.Reference(incident.Id), userKey, null, now, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task AcceptAsync(IncidentRef incident, string role, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.IncidentRole SET AppUserKey = @userKey, OfferedToUserKey = NULL, OfferedAtUtc = NULL, SinceUtc = @now
            WHERE IncidentKey = @Key AND RoleCode = @role AND OfferedToUserKey = @userKey
            """, new { userKey, now, incident.Key, role }, tx, cancellationToken: ct));
        if (rows == 1) await WriteLogAsync(c, tx, incident.Key, userKey, "ROLE", $"Took over the {role.ToLowerInvariant()} role", now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task LogAsync(long incidentKey, long userKey, string kind, string text, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await WriteLogAsync(c, null, incidentKey, userKey, kind, text, now, ct);
    }

    public async Task AddTaskAsync(long incidentKey, long userKey, string role, string title, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentTask(IncidentKey, PhaseCode, RoleCode, Title, CreatedAtUtc) VALUES(@incidentKey, N'DURING', @role, @title, @now)",
            new { incidentKey, role, title, now }, tx, cancellationToken: ct));
        await WriteLogAsync(c, tx, incidentKey, userKey, "TASK", $"Added a task: {title}", now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> TickAsync(long incidentKey, long userKey, Guid taskId, bool done, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var title = await c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            UPDATE app.IncidentTask SET DoneByUserKey = CASE WHEN @done = 1 THEN @userKey END, DoneAtUtc = CASE WHEN @done = 1 THEN @now END
            OUTPUT inserted.Title WHERE PublicId = @taskId AND IncidentKey = @incidentKey
            """, new { incidentKey, userKey, taskId, done, now }, tx, cancellationToken: ct));
        if (title is null) return false;
        await WriteLogAsync(c, tx, incidentKey, userKey, "TASK", $"{(done ? "Done" : "Reopened")}: {title}", now, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task ReportAsync(IncidentRef incident, long userKey, IncidentReportRequest r, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var number = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT app.SituationReport(IncidentKey, ReportNumber, HappeningText, DoingText, NextText, ByUserKey, AtUtc)
            OUTPUT inserted.ReportNumber
            SELECT @Key, ISNULL(MAX(ReportNumber), 0) + 1, @happening, @doing, @next, @userKey, @now FROM app.SituationReport WITH (UPDLOCK, HOLDLOCK) WHERE IncidentKey = @Key
            """, new { incident.Key, happening = r.Happening!.Trim(), doing = r.Doing!.Trim(), next = r.Next!.Trim(), userKey, now }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.Incident SET ReportDueAtUtc = @due WHERE IncidentKey = @Key",
            new { incident.Key, due = now.AddMinutes(IncidentRules.ReportMinutes(incident.Severity)) }, tx, cancellationToken: ct));
        await WriteLogAsync(c, tx, incident.Key, userKey, "REPORT", $"Situation report {number}", now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> SafeAsync(long incidentKey, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.IncidentCheck SET AnsweredAtUtc = @now WHERE IncidentKey = @incidentKey AND AppUserKey = @userKey AND AnsweredAtUtc IS NULL",
            new { incidentKey, userKey, now }, cancellationToken: ct)) == 1;
    }

    public async Task WriteStatusAsync(IncidentRef incident, long userKey, string text, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.Incident SET StatusText = @text, StatusStateCode = N'DRAFT', StatusByUserKey = @userKey, StatusApprovedByUserKey = NULL, StatusAtUtc = @now WHERE IncidentKey = @Key
            """, new { incident.Key, text, userKey, now }, tx, cancellationToken: ct));
        await WriteLogAsync(c, tx, incident.Key, userKey, "STATUS", "A status line was written and waits for approval", now, ct);
        await TellAsync(c, tx, [incident.LeadKey], "INCIDENT_STATUS_APPROVAL", incident.Id, "A status line is waiting for approval", IncidentRules.Reference(incident.Id), userKey, null, now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> ApproveStatusAsync(long incidentKey, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.Incident SET StatusStateCode = N'APPROVED', StatusApprovedByUserKey = @userKey, StatusAtUtc = @now
            WHERE IncidentKey = @incidentKey AND StatusStateCode = N'DRAFT' AND StatusByUserKey <> @userKey
            """, new { incidentKey, userKey, now }, tx, cancellationToken: ct));
        if (rows == 1) await WriteLogAsync(c, tx, incidentKey, userKey, "STATUS", "The status line was approved", now, ct);
        await tx.CommitAsync(ct);
        return rows == 1;
    }

    public async Task SeverityAsync(IncidentRef incident, long userKey, string severity, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.Incident SET SeverityCode = @severity, ReportDueAtUtc = @due WHERE IncidentKey = @Key",
            new { incident.Key, severity, due = now.AddMinutes(IncidentRules.ReportMinutes(severity)) }, tx, cancellationToken: ct));
        await WriteLogAsync(c, tx, incident.Key, userKey, "SEVERITY", $"Severity changed to {severity.ToLowerInvariant()}", now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task StandDownAsync(IncidentRef incident, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Incident SET StateCode = N'STOOD_DOWN', StoodDownAtUtc = @now, ReportDueAtUtc = NULL WHERE IncidentKey = @Key AND StateCode = N'OPEN'",
            new { incident.Key, now }, tx, cancellationToken: ct));
        if (rows == 1)
        {
            await WriteLogAsync(c, tx, incident.Key, userKey, "STOOD_DOWN", "The incident was stood down", now, ct);
            var told = (await c.QueryAsync<long>(new CommandDefinition("SELECT AppUserKey FROM app.IncidentCheck WHERE IncidentKey = @Key", new { incident.Key }, tx, cancellationToken: ct))).ToList();
            await TellAsync(c, tx, told, "INCIDENT_STOOD_DOWN", incident.Id, "An incident was stood down", IncidentRules.Reference(incident.Id), null, null, now, ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task ReviewAsync(IncidentRef incident, long userKey, IncidentReviewRequest r, DateOnly followUpDue, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("UPDATE app.Incident SET StateCode = N'CLOSED', ClosedAtUtc = @now WHERE IncidentKey = @Key AND StateCode = N'STOOD_DOWN'",
            new { incident.Key, now }, tx, cancellationToken: ct));
        if (rows != 1) return;
        await c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentReview(IncidentKey, WentWellText, ToChangeText, PlaybookText, ByUserKey, AtUtc) VALUES(@Key, @well, @change, @playbook, @userKey, @now)",
            new { incident.Key, well = r.WentWell!.Trim(), change = r.ToChange!.Trim(), playbook = string.IsNullOrWhiteSpace(r.Playbook) ? null : r.Playbook.Trim(), userKey, now }, tx, cancellationToken: ct));
        foreach (var title in r.FollowUps ?? [])
            await c.ExecuteAsync(new CommandDefinition("INSERT app.IncidentTask(IncidentKey, PhaseCode, RoleCode, Title, DueDate, CreatedAtUtc) VALUES(@Key, N'AFTER', N'RECORDS', @title, @due, @now)",
                new { incident.Key, title = title.Trim(), due = followUpDue.ToDateTime(TimeOnly.MinValue), now }, tx, cancellationToken: ct));
        await WriteLogAsync(c, tx, incident.Key, userKey, "REVIEW", "The review was recorded and the incident closed", now, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<IncidentStatusLine>> StatusAsync(long userKey, DateTime now, bool resident, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // A resident sees only an approved line. Staff see the line, or the title until there is one.
        var properties = resident ? "app.fnResidentSelf(@userKey)" : "app.fnAllowedProperty(@userKey, @now)";
        var rows = await c.QueryAsync<(Guid Id, string Property, string Severity, string Text)>(new CommandDefinition($"""
            SELECT i.PublicId, p.PropertyName, i.SeverityCode, {(resident ? "i.StatusText" : "ISNULL(CASE WHEN i.StatusStateCode = N'APPROVED' THEN i.StatusText END, i.Title)")}
            FROM app.Incident i JOIN app.IncidentProperty ip ON ip.IncidentKey = i.IncidentKey JOIN {properties} al ON al.PropertyKey = ip.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = ip.PropertyKey
            WHERE i.StateCode = N'OPEN'{(resident ? " AND i.StatusStateCode = N'APPROVED'" : "")}
            ORDER BY CASE i.SeverityCode WHEN N'CRITICAL' THEN 0 WHEN N'SERIOUS' THEN 1 ELSE 2 END, i.DeclaredAtUtc DESC
            """, new { userKey, now }, cancellationToken: ct));
        return rows.Select(r => new IncidentStatusLine(r.Id, IncidentRules.Reference(r.Id), r.Property, r.Severity, r.Text)).ToList();
    }

    public async Task<int> SweepAsync(DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var told = 0;
        var open = (await c.QueryAsync<IncidentRef>(new CommandDefinition("""
            SELECT i.IncidentKey AS [Key], i.PublicId AS Id, i.StateCode AS State, i.ReportDueAtUtc,
              ISNULL((SELECT r.AppUserKey FROM app.IncidentRole r WHERE r.IncidentKey = i.IncidentKey AND r.RoleCode = N'LEAD'), i.DeclaredByUserKey) AS LeadKey
            FROM app.Incident i WHERE i.StateCode = N'OPEN'
            """, transaction: tx, cancellationToken: ct))).ToList();
        foreach (var i in open)
        {
            var flagged = await c.ExecuteScalarAsync<DateTime?>(new CommandDefinition("SELECT ReportFlaggedAtUtc FROM app.Incident WHERE IncidentKey = @Key", new { i.Key }, tx, cancellationToken: ct));
            if (IncidentRules.ReportLate(i.State, i.ReportDueAtUtc, flagged, now))
            {
                await c.ExecuteAsync(new CommandDefinition("UPDATE app.Incident SET ReportFlaggedAtUtc = @now WHERE IncidentKey = @Key", new { i.Key, now }, tx, cancellationToken: ct));
                await TellAsync(c, tx, [i.LeadKey], "SITREP_DUE", i.Id, "A situation report is late", IncidentRules.Reference(i.Id), null, $"SITREP:{i.Id:N}:{i.ReportDueAtUtc:yyyyMMddHHmm}", now, ct);
                told++;
            }
            // An urgent resident report at an affected property reaches the lead once. The log remembers it by the request's public id.
            var urgent = (await c.QueryAsync<Guid>(new CommandDefinition("""
                SELECT q.PublicId FROM app.ResidentRequest q
                JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = q.ResidentProfileKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
                JOIN app.IncidentProperty ip ON ip.PropertyKey = a.PropertyKey AND ip.IncidentKey = @Key
                JOIN app.Incident i ON i.IncidentKey = ip.IncidentKey
                WHERE q.UrgencyCode = N'URGENT' AND q.StatusCode <> N'DONE' AND q.UpdatedAtUtc >= i.DeclaredAtUtc
                  AND NOT EXISTS(SELECT 1 FROM app.IncidentLogEntry l WHERE l.IncidentKey = @Key AND l.KindCode = N'ESCALATION' AND l.BodyText LIKE N'%' + CONVERT(NVARCHAR(36), q.PublicId) + N'%')
                """, new { i.Key }, tx, cancellationToken: ct))).ToList();
            foreach (var request in urgent)
            {
                await WriteLogAsync(c, tx, i.Key, null, "ESCALATION", $"Urgent resident report {request}", now, ct);
                await TellAsync(c, tx, [i.LeadKey], "RESIDENT_SAFETY", i.Id, "An urgent resident report during an incident", IncidentRules.Reference(i.Id), null, $"RESIDENT_SAFETY:{request:N}", now, ct);
                told++;
            }
        }
        await tx.CommitAsync(ct);
        return told;
    }
}
