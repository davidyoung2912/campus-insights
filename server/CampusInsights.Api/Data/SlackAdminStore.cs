using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>The administrator's view of the product's side of Slack. Nothing here reads the pretend workspace.</summary>
public interface ISlackAdminStore
{
    Task<SlackHealthData> HealthAsync(DateTime nowUtc, CancellationToken ct);
    Task SetSwitchAsync(bool off, long userKey, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetBindingAsync(Guid bindingId, string status, string? minSeverity, bool? allowActions, DateTime nowUtc, CancellationToken ct);
    /// <summary>The channels a person's places give them: every organisation-wide one, and the property and region ones they can see.</summary>
    Task<IReadOnlySet<string>> VisibleChannelsAsync(long userKey, bool all, DateTime nowUtc, CancellationToken ct);
    Task SetPolicyAsync(string eventCode, bool enabled, string? minSeverity, long userKey, DateTime nowUtc, CancellationToken ct);
    Task<bool> ReplayAsync(Guid outboxId, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetInstalledAsync(bool installed, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Cards for open records that already had a hub event, for a demonstration. Returns how many were added.</summary>
    Task<int> BackfillAsync(SlackOptions options, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackAdminStore(IDbConnectionFactory connections) : ISlackAdminStore
{
    /// <summary>Untuned: the most events one backfill reads.</summary>
    public const int BackfillLimit = 50;
    /// <summary>Untuned: the most problem rows the health screen lists.</summary>
    public const int ProblemLimit = 20;

    private static readonly string[] PostedEvents = ["EXCEPTION_OWNER", "EXCEPTION", "EXCEPTION_OVERDUE", "MYCROFT_FINDING", "DATA_FEED"];

    private sealed class InstallationRow
    {
        public string WorkspaceName { get; set; } = "";
        public string StatusCode { get; set; } = "";
        public string ScopesText { get; set; } = "";
        public DateTime InstalledAtUtc { get; set; }
        public DateTime? RevokedAtUtc { get; set; }
    }

    private sealed class QueueRow
    {
        public int Pending { get; set; }
        public int Sent { get; set; }
        public int Failed { get; set; }
        public int Unconfirmed { get; set; }
        public DateTime? Oldest { get; set; }
        public string? LastError { get; set; }
    }

    private sealed class BindingRow
    {
        public Guid PublicId { get; set; }
        public string ChannelName { get; set; } = "";
        public string PurposeCode { get; set; } = "";
        public string? Scope { get; set; }
        public string CategoriesText { get; set; } = "";
        public string? MinSeverityCode { get; set; }
        public string StatusCode { get; set; } = "";
        public bool AllowActions { get; set; }
        public int Pending { get; set; }
        public int Failed { get; set; }
    }

    private sealed class PolicyRow
    {
        public string EventCode { get; set; } = "";
        public bool IsEnabled { get; set; }
        public string? MinSeverityCode { get; set; }
    }

    private sealed class ProblemRow
    {
        public Guid PublicId { get; set; }
        public string ChannelName { get; set; } = "";
        public string CardKindCode { get; set; } = "";
        public Guid? SubjectPublicId { get; set; }
        public string StatusCode { get; set; } = "";
        public int AttemptCount { get; set; }
        public string? LastErrorCode { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    private sealed class EventRow
    {
        public long EventKey { get; set; }
        public string EventCode { get; set; } = "";
        public Guid? SubjectPublicId { get; set; }
        public long? PropertyKey { get; set; }
        public string? SeverityCode { get; set; }
    }

    public async Task<SlackHealthData> HealthAsync(DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var installation = await c.QuerySingleOrDefaultAsync<InstallationRow>(new CommandDefinition(
            "SELECT TOP(1) WorkspaceName, StatusCode, ScopesText, InstalledAtUtc, RevokedAtUtc FROM comm.SlackInstallation ORDER BY SlackInstallationKey", cancellationToken: ct));
        var queue = await c.QuerySingleAsync<QueueRow>(new CommandDefinition("""
            SELECT COALESCE(SUM(CASE WHEN StatusCode = N'PENDING' THEN 1 ELSE 0 END), 0) AS Pending, COALESCE(SUM(CASE WHEN StatusCode = N'SENT' THEN 1 ELSE 0 END), 0) AS Sent,
              COALESCE(SUM(CASE WHEN StatusCode = N'FAILED' THEN 1 ELSE 0 END), 0) AS Failed, COALESCE(SUM(CASE WHEN StatusCode = N'UNCONFIRMED' THEN 1 ELSE 0 END), 0) AS Unconfirmed,
              MIN(CASE WHEN StatusCode = N'PENDING' THEN CreatedAtUtc END) AS Oldest,
              (SELECT TOP(1) LastErrorCode FROM comm.SlackOutbox WHERE LastErrorCode IS NOT NULL ORDER BY SlackOutboxKey DESC) AS LastError
            FROM comm.SlackOutbox
            """, cancellationToken: ct));
        var bindings = await c.QueryAsync<BindingRow>(new CommandDefinition("""
            SELECT b.PublicId, b.ChannelName, b.PurposeCode, COALESCE(p.PropertyCode, r.RegionCode, b.DutyCode) AS Scope, b.CategoriesText, b.MinSeverityCode, b.StatusCode, b.AllowActions,
              (SELECT COUNT(*) FROM comm.SlackOutbox o WHERE o.SlackChannelBindingKey = b.SlackChannelBindingKey AND o.StatusCode = N'PENDING') AS Pending,
              (SELECT COUNT(*) FROM comm.SlackOutbox o WHERE o.SlackChannelBindingKey = b.SlackChannelBindingKey AND o.StatusCode IN(N'FAILED', N'UNCONFIRMED')) AS Failed
            FROM comm.SlackChannelBinding b
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
            LEFT JOIN dw.DimRegion r ON r.RegionKey = b.RegionKey
            ORDER BY b.ChannelName
            """, cancellationToken: ct));
        var policies = (await c.QueryAsync<PolicyRow>(new CommandDefinition("SELECT EventCode, IsEnabled, MinSeverityCode FROM comm.NotificationPolicy", cancellationToken: ct)))
            .ToDictionary(p => p.EventCode, StringComparer.Ordinal);
        var problems = await c.QueryAsync<ProblemRow>(new CommandDefinition("""
            SELECT TOP(@ProblemLimit) o.PublicId, COALESCE(b.ChannelName, N'direct message') AS ChannelName, o.CardKindCode, o.SubjectPublicId, o.StatusCode, o.AttemptCount, o.LastErrorCode, o.CreatedAtUtc
            FROM comm.SlackOutbox o JOIN comm.SlackChannelBinding b ON b.SlackChannelBindingKey = o.SlackChannelBindingKey
            WHERE o.StatusCode IN(N'FAILED', N'UNCONFIRMED') OR (o.StatusCode = N'PENDING' AND o.LastErrorCode IS NOT NULL)
            ORDER BY o.SlackOutboxKey DESC
            """, new { ProblemLimit }, cancellationToken: ct));
        var off = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM comm.Switch WHERE ScopeCode = N'CHANNEL' AND TargetCode = N'SLACK'", cancellationToken: ct)) > 0;

        return new SlackHealthData(true, "", off,
            installation is null ? null : new SlackInstallationData(installation.WorkspaceName, installation.StatusCode, installation.ScopesText, installation.InstalledAtUtc, installation.RevokedAtUtc),
            new SlackQueueData(queue.Pending, queue.Sent, queue.Failed, queue.Unconfirmed, queue.Oldest is { } oldest ? Math.Max(0, (int)(nowUtc - oldest).TotalSeconds) : null, queue.LastError),
            bindings.Select(b => new SlackBindingData(b.PublicId, b.ChannelName, b.PurposeCode, b.Scope, b.CategoriesText, b.MinSeverityCode, b.StatusCode, b.Pending, b.Failed, b.AllowActions)).ToList(),
            PostedEvents.Select(code => new SlackPolicyData(code, CommCatalog.Find(code)!.Label, !policies.TryGetValue(code, out var p) || p.IsEnabled, policies.GetValueOrDefault(code)?.MinSeverityCode)).ToList(),
            problems.Select(p => new SlackProblemData(p.PublicId, p.ChannelName, p.CardKindCode, SlackRules.Reference(p.CardKindCode, p.SubjectPublicId), p.StatusCode, p.AttemptCount, p.LastErrorCode, p.CreatedAtUtc)).ToList());
    }

    public async Task SetSwitchAsync(bool off, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(off
            ? """
              INSERT comm.Switch(ScopeCode, TargetCode, ChangedByUserKey, ChangedAtUtc)
              SELECT N'CHANNEL', N'SLACK', @userKey, @nowUtc WHERE NOT EXISTS(SELECT 1 FROM comm.Switch WHERE ScopeCode = N'CHANNEL' AND TargetCode = N'SLACK')
              """
            : "DELETE comm.Switch WHERE ScopeCode = N'CHANNEL' AND TargetCode = N'SLACK'", new { userKey, nowUtc }, cancellationToken: ct));
    }

    public async Task<IReadOnlySet<string>> VisibleChannelsAsync(long userKey, bool all, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT b.ChannelName FROM comm.SlackChannelBinding b
            WHERE @all = 1 OR b.PurposeCode NOT IN(N'PROPERTY', N'REGION', N'TURN', N'CONNECT')
              OR (b.PurposeCode = N'CONNECT' AND EXISTS(SELECT 1 FROM comm.SlackExternalShare s WHERE s.SlackChannelBindingKey = b.SlackChannelBindingKey AND @userKey IN(s.RequestedByUserKey, s.DecidedByUserKey)))
              OR (b.PurposeCode IN(N'PROPERTY', N'TURN') AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) a WHERE a.PropertyKey = b.PropertyKey))
              OR (b.PurposeCode = N'REGION' AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.RegionKey = b.RegionKey))
            """, new { userKey, all, nowUtc }, cancellationToken: ct))).ToHashSet(StringComparer.Ordinal);
    }

    public async Task<bool> SetBindingAsync(Guid bindingId, string status, string? minSeverity, bool? allowActions, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE comm.SlackChannelBinding SET StatusCode = @status, MinSeverityCode = @minSeverity, AllowActions = COALESCE(@allowActions, AllowActions), UpdatedAtUtc = @nowUtc WHERE PublicId = @bindingId",
            new { bindingId, status, minSeverity, allowActions, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task SetPolicyAsync(string eventCode, bool enabled, string? minSeverity, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE comm.NotificationPolicy WITH (UPDLOCK, SERIALIZABLE) SET IsEnabled = @enabled, MinSeverityCode = @minSeverity, ChangedByUserKey = @userKey, ChangedAtUtc = @nowUtc WHERE EventCode = @eventCode;
            IF @@ROWCOUNT = 0
              INSERT comm.NotificationPolicy(EventCode, IsEnabled, MinSeverityCode, ChangedByUserKey, ChangedAtUtc) VALUES(@eventCode, @enabled, @minSeverity, @userKey, @nowUtc);
            """, new { eventCode, enabled, minSeverity, userKey, nowUtc }, cancellationToken: ct));
    }

    public async Task<bool> ReplayAsync(Guid outboxId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE comm.SlackOutbox SET StatusCode = N'PENDING', AttemptCount = 0, NextAttemptAtUtc = @nowUtc, LastErrorCode = NULL
            WHERE PublicId = @outboxId AND StatusCode IN(N'FAILED', N'UNCONFIRMED', N'PENDING')
            """, new { outboxId, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> SetInstalledAsync(bool installed, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(installed
            ? "UPDATE comm.SlackInstallation SET StatusCode = N'INSTALLED', RevokedAtUtc = NULL, InstalledByUserKey = @userKey, InstalledAtUtc = @nowUtc"
            : "UPDATE comm.SlackInstallation SET StatusCode = N'REVOKED', RevokedAtUtc = @nowUtc", new { userKey, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<int> BackfillAsync(SlackOptions options, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var events = (await c.QueryAsync<EventRow>(new CommandDefinition("""
            SELECT TOP(@BackfillLimit) v.EventKey, v.EventCode, v.SubjectPublicId, v.PropertyKey, v.SeverityCode
            FROM comm.Event v
            WHERE v.EventCode IN @PostedEvents
              AND (EXISTS(SELECT 1 FROM app.Exception e WHERE e.PublicId = v.SubjectPublicId AND e.StatusCode IN(N'OPEN', N'IN_PROGRESS'))
                OR EXISTS(SELECT 1 FROM mycroft.Finding f WHERE f.PublicId = v.SubjectPublicId AND f.ResolvedAtUtc IS NULL))
            ORDER BY v.EventKey DESC
            """, new { BackfillLimit, PostedEvents }, t, cancellationToken: ct))).ToList();
        const string count = "SELECT COUNT(*) FROM comm.SlackOutbox";
        var before = await c.ExecuteScalarAsync<int>(new CommandDefinition(count, transaction: t, cancellationToken: ct));
        foreach (var e in events)
        {
            var message = new CommMessage(e.EventCode, [], "", "", nowUtc) { SubjectId = e.SubjectPublicId, Severity = e.SeverityCode };
            await SlackPlanner.PlanAsync(c, t, options, CommCatalog.Find(e.EventCode)!, message, e.EventKey, e.PropertyKey, ct);
        }
        var added = await c.ExecuteScalarAsync<int>(new CommandDefinition(count, transaction: t, cancellationToken: ct)) - before;
        await t.CommitAsync(ct);
        return added;
    }
}
