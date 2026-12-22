using CampusInsights.Api.Contracts;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A finding row with the evaluator that raised it (the service uses it to check the permission the evidence needs). The key stays here.</summary>
public sealed class MycroftFindingRow
{
    public Guid Id { get; set; }
    public string RuleCode { get; set; } = "";
    public string RuleName { get; set; } = "";
    public string EvaluatorCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Severity { get; set; } = "";
    public string State { get; set; } = "";
    public string? QualifiedReason { get; set; }
    public Guid? PropertyId { get; set; }
    public string? PropertyCode { get; set; }
    public string? PropertyName { get; set; }
    public string? EntityType { get; set; }
    public string? EntityCode { get; set; }
    public DateTime OpenedAtUtc { get; set; }
    public DateTime LastEvaluatedAtUtc { get; set; }
    public int OccurrenceCount { get; set; }
    public string? AudienceClass { get; set; }
    public int AudienceCount { get; set; }
    public int DeliveredCount { get; set; }
    public int AcknowledgedCount { get; set; }

    public MycroftFindingSummary ToSummary() => new(Id, RuleCode, RuleName, Title, Summary, Severity, State, QualifiedReason, PropertyId, PropertyCode, PropertyName, EntityType, EntityCode,
        DateTime.SpecifyKind(OpenedAtUtc, DateTimeKind.Utc), DateTime.SpecifyKind(LastEvaluatedAtUtc, DateTimeKind.Utc), OccurrenceCount, AudienceClass);
}

/// <summary>A finding a chart may mark (Phase 27 C4). The evaluator code is for the permission check and does not leave the service.</summary>
public sealed class ChartMarkerRow
{
    public Guid Id { get; set; }
    public string EvaluatorCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Severity { get; set; } = "";
    public string State { get; set; } = "";
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public DateTime OpenedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
}

public sealed class MycroftRuleRow
{
    public string RuleCode { get; set; } = "";
    public string RuleName { get; set; } = "";
    public string FamilyCode { get; set; } = "";
    public string SupportCode { get; set; } = "";
    public string StateCode { get; set; } = "";
    public string? OwnerRoleCode { get; set; }
    public string BuildPart { get; set; } = "";
    public string? Limitation { get; set; }
    public int? VersionNumber { get; set; }
    public string? VersionState { get; set; }
    public string? EvaluatorCode { get; set; }
    public string? ModeCode { get; set; }
    public string? TrustPolicy { get; set; }
    public int FindingsOpen { get; set; }
    public int FindingsTotal { get; set; }
    public DateTime? LastEvaluatedAtUtc { get; set; }
    public string? LastOutcome { get; set; }
}

/// <summary>What a person did when acknowledging: the resulting state and whether it was already done.</summary>
public sealed record AcknowledgeResult(string State, DateTime AtUtc, bool Already);

/// <summary>
/// Reads and the one write a person makes about a finding (plan 6.3, 6.4). A person sees a finding only when they are in its audience and its property is still in their scope when they
/// ask: the scope function is joined in the query, so a revoked grant stops it showing at once. The administrator's reads ignore scope and are for the data administrator only.
/// </summary>
public interface IMycroftFindingReader
{
    Task<IReadOnlyList<MycroftFindingRow>> ListForUserAsync(long userKey, DateTime nowUtc, string scope, string? severity, int limit, CancellationToken ct);
    /// <summary>The findings of the monitors linked to a metric code that this person is in the audience of and whose property is in their scope now, newest first. Baselined findings are left out.</summary>
    Task<IReadOnlyList<ChartMarkerRow>> ChartMarkersAsync(long userKey, DateTime nowUtc, string metricCode, Guid? propertyId, int limit, CancellationToken ct);
    Task<MycroftFindingRow?> FindForUserAsync(long userKey, DateTime nowUtc, Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftEvidence>> EvidenceAsync(Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftFindingHistoryItem>> HistoryAsync(Guid findingId, CancellationToken ct);
    Task<AcknowledgeResult?> AcknowledgeAsync(long userKey, Guid findingId, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<MycroftFindingRow>> AdminListAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct);
    Task<IReadOnlyList<MycroftRuleRow>> RulesAsync(CancellationToken ct);
    Task<MycroftViewer?> ViewerAsync(long userKey, Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftFindingNote>> NotesAsync(Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftPerson>> PeopleAsync(long userKey, Guid findingId, CancellationToken ct);
    /// <summary>Saves a comment from someone in the audience and tells the rest of it. Null when the finding is not theirs.</summary>
    Task<string?> AddCommentAsync(long userKey, Guid findingId, string text, DateTime nowUtc, CancellationToken ct);
    Task<AssignOutcome?> AssignAsync(long userKey, Guid findingId, Guid assigneeId, string? note, DateTime nowUtc, CancellationToken ct);
}

/// <summary>What an assignment did. <c>Outcome</c> is OK, FORBIDDEN (the person cannot hand this on) or NOT_IN_AUDIENCE (the assignee cannot see the finding). <c>AssigneeName</c> is for the audit trail.</summary>
public sealed record AssignOutcome(string Outcome, string State, string? AssigneeName = null);

public sealed class DapperMycroftFindingReader(IDbConnectionFactory db, ICommHub hub) : IMycroftFindingReader
{
    public static readonly string[] ClosedStates = ["RECOVERED", "RESOLVED"];

    private const string Select = """
        SELECT f.PublicId AS Id, r.RuleCode, r.RuleName, v.EvaluatorCode, f.TitleText AS Title, f.SummaryText AS Summary, f.SeverityCode AS Severity, f.StateCode AS State, f.QualifiedReason,
               p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, f.EntityType, f.EntityCode, f.OpenedAtUtc, f.LastEvaluatedAtUtc, f.OccurrenceCount
        """;

    private const string From = """
        FROM mycroft.Finding f
        JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = f.MonitorRuleVersionKey
        JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
        """;

    private const string SeverityOrder = "CASE f.SeverityCode WHEN N'CRITICAL' THEN 4 WHEN N'HIGH' THEN 3 WHEN N'MODERATE' THEN 2 WHEN N'LOW' THEN 1 ELSE 0 END DESC, f.OpenedAtUtc DESC";

    private static string ScopeFilter(string scope) => scope switch
    {
        "recovered" => "f.StateCode IN @closed",
        "all" => "1 = 1",
        _ => "f.StateCode IN @live",
    };

    public async Task<IReadOnlyList<MycroftFindingRow>> ListForUserAsync(long userKey, DateTime nowUtc, string scope, string? severity, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftFindingRow>(new CommandDefinition($$"""
            {{Select}}, a.AudienceClassCode AS AudienceClass
            {{From}}
            JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey
            WHERE (f.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) ap WHERE ap.PropertyKey = f.PropertyKey))
              AND {{ScopeFilter(scope)}} AND (@severity IS NULL OR f.SeverityCode = @severity)
            ORDER BY {{SeverityOrder}}
            OFFSET 0 ROWS FETCH NEXT @limit ROWS ONLY
            """, new { userKey, nowUtc, severity, limit, live = FindingStates.Live.Where(s => s != FindingStates.Baselined).ToArray(), closed = ClosedStates }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<ChartMarkerRow>> ChartMarkersAsync(long userKey, DateTime nowUtc, string metricCode, Guid? propertyId, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ChartMarkerRow>(new CommandDefinition("""
            SELECT TOP (@limit) f.PublicId AS Id, v.EvaluatorCode, f.TitleText AS Title, f.SeverityCode AS Severity, f.StateCode AS State, p.PublicId AS PropertyId, p.PropertyName,
                   f.OpenedAtUtc, COALESCE(f.RecoveredAtUtc, f.ResolvedAtUtc) AS ClosedAtUtc
            FROM mycroft.ChartFindingLink l
            JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = l.MonitorRuleKey
            JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleKey = r.MonitorRuleKey
            JOIN mycroft.Finding f ON f.MonitorRuleVersionKey = v.MonitorRuleVersionKey
            JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
            WHERE l.MetricCode = @metricCode
              AND (f.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) ap WHERE ap.PropertyKey = f.PropertyKey))
              AND (@propertyId IS NULL OR p.PublicId = @propertyId)
              AND (f.StateCode IN @live OR f.StateCode IN @closed)
            ORDER BY f.OpenedAtUtc DESC
            """, new { userKey, nowUtc, metricCode, propertyId, limit, live = FindingStates.Live.Where(s => s != FindingStates.Baselined).ToArray(), closed = ClosedStates }, cancellationToken: ct)))
            .Select(m => { m.OpenedAtUtc = DateTime.SpecifyKind(m.OpenedAtUtc, DateTimeKind.Utc); if (m.ClosedAtUtc is { } d) m.ClosedAtUtc = DateTime.SpecifyKind(d, DateTimeKind.Utc); return m; }).ToList();
    }

    public async Task<MycroftFindingRow?> FindForUserAsync(long userKey, DateTime nowUtc, Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<MycroftFindingRow>(new CommandDefinition($$"""
            {{Select}}, a.AudienceClassCode AS AudienceClass
            {{From}}
            JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey
            WHERE f.PublicId = @findingId AND (f.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) ap WHERE ap.PropertyKey = f.PropertyKey))
            """, new { userKey, nowUtc, findingId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<MycroftEvidence>> EvidenceAsync(Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftEvidence>(new CommandDefinition("""
            SELECT e.EvidenceSequence AS Sequence, e.MetricCode, e.MetricVersionNumber AS MetricVersion, e.LabelText AS Label, e.ActualValue AS Actual, e.ThresholdValue AS Threshold, e.BaselineValue AS Baseline,
                   e.NumeratorValue AS Numerator, e.DenominatorValue AS Denominator, e.UnitCode AS Unit, e.PeriodText AS Period, e.AsOfUtc, e.FreshnessStatusCode AS Freshness,
                   e.CompletenessCode AS Completeness, e.LimitationText AS Limitation
            FROM mycroft.FindingEvidence e JOIN mycroft.Finding f ON f.FindingKey = e.FindingKey WHERE f.PublicId = @findingId ORDER BY e.EvidenceSequence DESC
            """, new { findingId }, cancellationToken: ct))).Select(e => e with { AsOfUtc = DateTime.SpecifyKind(e.AsOfUtc, DateTimeKind.Utc) }).ToList();
    }

    public async Task<IReadOnlyList<MycroftFindingHistoryItem>> HistoryAsync(Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftFindingHistoryItem>(new CommandDefinition("""
            SELECT h.FromStateCode AS FromState, h.ToStateCode AS ToState, h.SeverityCode AS Severity, h.ReasonCode AS Reason, h.OccurredAtUtc
            FROM mycroft.FindingHistory h JOIN mycroft.Finding f ON f.FindingKey = h.FindingKey WHERE f.PublicId = @findingId ORDER BY h.OccurredAtUtc DESC, h.FindingHistoryKey DESC
            """, new { findingId }, cancellationToken: ct))).Select(h => h with { OccurredAtUtc = DateTime.SpecifyKind(h.OccurredAtUtc, DateTimeKind.Utc) }).ToList();
    }

    private sealed class AckRow { public long FindingKey { get; set; } public string StateCode { get; set; } = ""; public string SeverityCode { get; set; } = ""; public string ClassCode { get; set; } = ""; }

    public async Task<AcknowledgeResult?> AcknowledgeAsync(long userKey, Guid findingId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        try
        {
            var f = await c.QueryFirstOrDefaultAsync<AckRow>(new CommandDefinition("""
                SELECT f.FindingKey, f.StateCode, f.SeverityCode, a.AudienceClassCode AS ClassCode
                FROM mycroft.Finding f JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey WHERE f.PublicId = @findingId
                """, new { userKey, findingId }, tx, cancellationToken: ct));
            if (f is null) { await tx.RollbackAsync(ct); return null; }
            var key = f.FindingKey; var state = f.StateCode; var severity = f.SeverityCode; var cls = f.ClassCode;

            var already = await c.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT CASE WHEN EXISTS(SELECT 1 FROM mycroft.FindingInteraction WHERE FindingKey = @key AND AppUserKey = @userKey AND InteractionCode = N'ACKNOWLEDGED') THEN 1 ELSE 0 END", new { key, userKey }, tx, cancellationToken: ct)) == 1;
            if (already) { await tx.CommitAsync(ct); return new AcknowledgeResult(state, nowUtc, true); }

            await c.ExecuteAsync(new CommandDefinition("INSERT mycroft.FindingInteraction(FindingKey, AppUserKey, InteractionCode, OccurredAtUtc) VALUES(@key, @userKey, N'ACKNOWLEDGED', @nowUtc)", new { key, userKey, nowUtc }, tx, cancellationToken: ct));
            await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.FindingAudience SET FirstSeenAtUtc = COALESCE(FirstSeenAtUtc, @nowUtc) WHERE FindingKey = @key AND AppUserKey = @userKey", new { key, userKey, nowUtc }, tx, cancellationToken: ct));

            // Only the people who own or act on a finding move it (an informed person acknowledging does not).
            if (cls is "OWNER" or "ACTION" && FindingStates.Acknowledgeable.Contains(state))
            {
                await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.Finding SET StateCode = N'ACKNOWLEDGED' WHERE FindingKey = @key", new { key }, tx, cancellationToken: ct));
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.FindingHistory(FindingKey, FromStateCode, ToStateCode, SeverityCode, ReasonCode, ActorUserKey, OccurredAtUtc) VALUES(@key, @state, N'ACKNOWLEDGED', @severity, N'ACKNOWLEDGED_BY_PERSON', @userKey, @nowUtc)
                    """, new { key, state, severity, userKey, nowUtc }, tx, cancellationToken: ct));
                state = FindingStates.Acknowledged;
            }
            await tx.CommitAsync(ct);
            return new AcknowledgeResult(state, nowUtc, false);
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<MycroftViewer?> ViewerAsync(long userKey, Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QueryFirstOrDefaultAsync<ViewerRow>(new CommandDefinition("""
            SELECT a.AudienceClassCode AS ClassCode,
                   CASE WHEN EXISTS(SELECT 1 FROM mycroft.FindingInteraction i WHERE i.FindingKey = f.FindingKey AND i.AppUserKey = @userKey AND i.InteractionCode = N'ACKNOWLEDGED') THEN 1 ELSE 0 END AS Acknowledged
            FROM mycroft.Finding f JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey WHERE f.PublicId = @findingId
            """, new { userKey, findingId }, cancellationToken: ct));
        return row is null ? null : new MycroftViewer(row.ClassCode, row.Acknowledged == 1, FindingWorkflow.CanAssign(row.ClassCode));
    }

    private sealed class ViewerRow { public string ClassCode { get; set; } = ""; public int Acknowledged { get; set; } }
    private sealed class AssigneeRow { public long Key { get; set; } public string Name { get; set; } = ""; }

    public async Task<IReadOnlyList<MycroftFindingNote>> NotesAsync(Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftFindingNote>(new CommandDefinition("""
            SELECT x.Kind, x.AuthorName, x.AssigneeName, x.Text, x.CreatedAtUtc FROM (
              SELECT n.KindCode AS Kind, au.DisplayName AS AuthorName, asg.DisplayName AS AssigneeName, n.BodyText AS Text, n.CreatedAtUtc, n.FindingNoteKey AS SortKey
              FROM mycroft.FindingNote n JOIN mycroft.Finding f ON f.FindingKey = n.FindingKey JOIN app.AppUser au ON au.AppUserKey = n.AuthorUserKey LEFT JOIN app.AppUser asg ON asg.AppUserKey = n.AssigneeUserKey
              WHERE f.PublicId = @findingId AND n.KindCode <> N'COMMENT'
              UNION ALL
              SELECT N'COMMENT', au.DisplayName, NULL, CASE WHEN m.WithdrawnAtUtc IS NULL THEN m.BodyText ELSE N'(withdrawn)' END, m.CreatedAtUtc, m.MessageKey
              FROM comm.Thread t JOIN comm.Message m ON m.ThreadKey = t.ThreadKey JOIN app.AppUser au ON au.AppUserKey = m.AuthorUserKey
              WHERE t.SubjectTypeCode = N'FINDING' AND t.SubjectPublicId = @findingId AND t.MarkText = N'' AND t.SideCode = N'INTERNAL') x
            ORDER BY x.CreatedAtUtc DESC, x.SortKey DESC
            """, new { findingId }, cancellationToken: ct))).Select(n => n with { CreatedAtUtc = DateTime.SpecifyKind(n.CreatedAtUtc, DateTimeKind.Utc) }).ToList();
    }

    public async Task<IReadOnlyList<MycroftPerson>> PeopleAsync(long userKey, Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftPerson>(new CommandDefinition("""
            SELECT u.PublicId AS UserId, u.DisplayName, a.RoleCode, a.AudienceClassCode AS AudienceClass
            FROM mycroft.FindingAudience a JOIN mycroft.Finding f ON f.FindingKey = a.FindingKey JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
            WHERE f.PublicId = @findingId AND a.AppUserKey <> @userKey AND u.UserStatusCode = N'ACTIVE' ORDER BY u.DisplayName
            """, new { findingId, userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<string?> AddCommentAsync(long userKey, Guid findingId, string text, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        try
        {
            var f = await c.QueryFirstOrDefaultAsync<AckRow>(new CommandDefinition("""
                SELECT f.FindingKey, f.StateCode, f.SeverityCode, a.AudienceClassCode AS ClassCode
                FROM mycroft.Finding f JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey WHERE f.PublicId = @findingId
                """, new { userKey, findingId }, tx, cancellationToken: ct));
            if (f is null) { await tx.RollbackAsync(ct); return null; }
            var propertyKey = await c.ExecuteScalarAsync<long?>(new CommandDefinition("SELECT PropertyKey FROM mycroft.Finding WHERE FindingKey = @key", new { key = f.FindingKey }, tx, cancellationToken: ct));
            await ThreadSql.CommentAsync(c, tx, ThreadSubjects.Finding, findingId, propertyKey, userKey, text, nowUtc, ct);
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT mycroft.ChangeFeed(AppUserKey, KindCode, EntityPublicId, CreatedAtUtc)
                SELECT a.AppUserKey, N'FINDING_COMMENTED', @findingId, @nowUtc FROM mycroft.FindingAudience a WHERE a.FindingKey = @key AND a.AppUserKey <> @userKey
                """, new { key = f.FindingKey, findingId, userKey, nowUtc }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return f.StateCode;
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private sealed class AssignRow { public long FindingKey { get; set; } public string StateCode { get; set; } = ""; public string SeverityCode { get; set; } = ""; public string ClassCode { get; set; } = ""; public string TitleText { get; set; } = ""; }

    public async Task<AssignOutcome?> AssignAsync(long userKey, Guid findingId, Guid assigneeId, string? note, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        try
        {
            var f = await c.QueryFirstOrDefaultAsync<AssignRow>(new CommandDefinition("""
                SELECT f.FindingKey, f.StateCode, f.SeverityCode, a.AudienceClassCode AS ClassCode, f.TitleText
                FROM mycroft.Finding f JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey WHERE f.PublicId = @findingId
                """, new { userKey, findingId }, tx, cancellationToken: ct));
            if (f is null) { await tx.RollbackAsync(ct); return null; }
            if (!FindingWorkflow.CanAssign(f.ClassCode)) { await tx.RollbackAsync(ct); return new AssignOutcome("FORBIDDEN", f.StateCode); }

            // The assignee must already be in the audience and active: handing a finding over never widens who can see it.
            var who = await c.QueryFirstOrDefaultAsync<AssigneeRow>(new CommandDefinition("""
                SELECT u.AppUserKey AS [Key], u.DisplayName AS Name FROM mycroft.FindingAudience a JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
                WHERE a.FindingKey = @key AND u.PublicId = @assigneeId AND u.UserStatusCode = N'ACTIVE'
                """, new { key = f.FindingKey, assigneeId }, tx, cancellationToken: ct));
            if (who is null) { await tx.RollbackAsync(ct); return new AssignOutcome("NOT_IN_AUDIENCE", f.StateCode); }

            await c.ExecuteAsync(new CommandDefinition("INSERT mycroft.FindingNote(FindingKey, AuthorUserKey, KindCode, AssigneeUserKey, BodyText, CreatedAtUtc) VALUES(@key, @userKey, N'ASSIGNMENT', @assignee, @note, @nowUtc)",
                new { key = f.FindingKey, userKey, assignee = who.Key, note, nowUtc }, tx, cancellationToken: ct));

            var state = FindingWorkflow.StateAfterAssignment(f.StateCode);
            if (state != f.StateCode)
            {
                await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.Finding SET StateCode = @state WHERE FindingKey = @key", new { state, key = f.FindingKey }, tx, cancellationToken: ct));
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.FindingHistory(FindingKey, FromStateCode, ToStateCode, SeverityCode, ReasonCode, ActorUserKey, OccurredAtUtc) VALUES(@key, @fromState, @state, @severity, N'ASSIGNED_BY_PERSON', @userKey, @nowUtc)
                    """, new { key = f.FindingKey, fromState = f.StateCode, state, severity = f.SeverityCode, userKey, nowUtc }, tx, cancellationToken: ct));
            }

            // The assignee is told in the bell and the feed; everyone else in the audience only sees that it changed.
            var bell = await hub.PublishAsync(c, tx, new CommMessage("MYCROFT_FINDING", [who.Key], "Assigned to you: " + f.TitleText, "This finding was handed to you.", nowUtc) { SubjectId = findingId, ActorUserKey = userKey }, ct);
            foreach (var (told, notificationKey) in bell)
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.NotificationDelivery(FindingKey, AppUserKey, ChannelCode, AppNotificationKey, StatusCode, CreatedAtUtc, DeliveredAtUtc) VALUES(@key, @told, N'BELL', @notificationKey, N'DELIVERED', @nowUtc, @nowUtc)
                    """, new { key = f.FindingKey, told, notificationKey, nowUtc }, tx, cancellationToken: ct));
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT mycroft.ChangeFeed(AppUserKey, KindCode, EntityPublicId, CreatedAtUtc)
                SELECT a.AppUserKey, CASE WHEN a.AppUserKey = @assignee THEN N'FINDING_ASSIGNED' ELSE N'FINDING_UPDATED' END, @findingId, @nowUtc
                FROM mycroft.FindingAudience a WHERE a.FindingKey = @key AND a.AppUserKey <> @userKey
                """, new { key = f.FindingKey, assignee = who.Key, findingId, userKey, nowUtc }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return new AssignOutcome("OK", state, who.Name);
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<IReadOnlyList<MycroftFindingRow>> AdminListAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftFindingRow>(new CommandDefinition($$"""
            {{Select}}, CAST(NULL AS NVARCHAR(10)) AS AudienceClass,
                   (SELECT COUNT(*) FROM mycroft.FindingAudience x WHERE x.FindingKey = f.FindingKey) AS AudienceCount,
                   (SELECT COUNT(*) FROM mycroft.NotificationDelivery d WHERE d.FindingKey = f.FindingKey AND d.StatusCode = N'DELIVERED') AS DeliveredCount,
                   (SELECT COUNT(DISTINCT i.AppUserKey) FROM mycroft.FindingInteraction i WHERE i.FindingKey = f.FindingKey AND i.InteractionCode = N'ACKNOWLEDGED') AS AcknowledgedCount
            {{From}}
            WHERE {{ScopeFilter(scope)}} AND (@severity IS NULL OR f.SeverityCode = @severity) AND (@ruleCode IS NULL OR r.RuleCode = @ruleCode)
            ORDER BY {{SeverityOrder}}
            OFFSET 0 ROWS FETCH NEXT @limit ROWS ONLY
            """, new { severity, ruleCode, limit, live = FindingStates.Live.ToArray(), closed = ClosedStates }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftRuleRow>> RulesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftRuleRow>(new CommandDefinition("""
            SELECT r.RuleCode, r.RuleName, r.FamilyCode, r.MonitorStatusCode AS SupportCode, r.StateCode, r.OwnerRoleCode, r.BuildPart, r.Limitation, v.VersionNumber, v.StateCode AS VersionState,
                   v.EvaluatorCode, v.EvaluationModeCode AS ModeCode, v.TrustPolicyCode AS TrustPolicy,
                   COALESCE(x.OpenCount, 0) AS FindingsOpen, COALESCE(x.TotalCount, 0) AS FindingsTotal, ev.LastEvaluatedAtUtc, ev.LastOutcome
            FROM mycroft.MonitorRule r
            LEFT JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleKey = r.MonitorRuleKey AND v.VersionNumber = r.CurrentVersionNumber
            OUTER APPLY(SELECT SUM(CASE WHEN f.StateCode IN @live THEN 1 ELSE 0 END) AS OpenCount, COUNT(*) AS TotalCount
                        FROM mycroft.Finding f JOIN mycroft.MonitorRuleVersion fv ON fv.MonitorRuleVersionKey = f.MonitorRuleVersionKey WHERE fv.MonitorRuleKey = r.MonitorRuleKey) x
            OUTER APPLY(SELECT TOP (1) er.CompletedAtUtc AS LastEvaluatedAtUtc, er.OutcomeCode AS LastOutcome
                        FROM mycroft.EvaluationRun er JOIN mycroft.MonitorRuleVersion ev2 ON ev2.MonitorRuleVersionKey = er.MonitorRuleVersionKey
                        WHERE ev2.MonitorRuleKey = r.MonitorRuleKey AND er.CompletedAtUtc IS NOT NULL ORDER BY er.CompletedAtUtc DESC) ev
            ORDER BY r.RuleCode
            """, new { live = FindingStates.Live.Where(s => s != FindingStates.Baselined).ToArray() }, cancellationToken: ct))).ToList();
    }
}
