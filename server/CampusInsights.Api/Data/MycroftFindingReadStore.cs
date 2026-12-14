using CampusInsights.Api.Contracts;
using CampusInsights.Api.Mycroft.Findings;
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
    Task<MycroftFindingRow?> FindForUserAsync(long userKey, DateTime nowUtc, Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftEvidence>> EvidenceAsync(Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftFindingHistoryItem>> HistoryAsync(Guid findingId, CancellationToken ct);
    Task<AcknowledgeResult?> AcknowledgeAsync(long userKey, Guid findingId, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<MycroftFindingRow>> AdminListAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct);
    Task<IReadOnlyList<MycroftRuleRow>> RulesAsync(CancellationToken ct);
}

public sealed class DapperMycroftFindingReader(IDbConnectionFactory db) : IMycroftFindingReader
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
            WHERE EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) ap WHERE ap.PropertyKey = f.PropertyKey)
              AND {{ScopeFilter(scope)}} AND (@severity IS NULL OR f.SeverityCode = @severity)
            ORDER BY {{SeverityOrder}}
            OFFSET 0 ROWS FETCH NEXT @limit ROWS ONLY
            """, new { userKey, nowUtc, severity, limit, live = FindingStates.Live.Where(s => s != FindingStates.Baselined).ToArray(), closed = ClosedStates }, cancellationToken: ct))).ToList();
    }

    public async Task<MycroftFindingRow?> FindForUserAsync(long userKey, DateTime nowUtc, Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<MycroftFindingRow>(new CommandDefinition($$"""
            {{Select}}, a.AudienceClassCode AS AudienceClass
            {{From}}
            JOIN mycroft.FindingAudience a ON a.FindingKey = f.FindingKey AND a.AppUserKey = @userKey
            WHERE f.PublicId = @findingId AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) ap WHERE ap.PropertyKey = f.PropertyKey)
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
