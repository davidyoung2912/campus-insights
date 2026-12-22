using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Slack;
using Dapper;

namespace CampusInsights.Api.Data;

public interface ISlackIncidentStore
{
    /// <summary>Opens a channel for each open incident without one and archives the channels of reviewed incidents (C6e).</summary>
    Task SyncAsync(ISlackApi api, SlackOptions options, DateTime now, CancellationToken ct);
}

public sealed class DapperSlackIncidentStore(IDbConnectionFactory db) : ISlackIncidentStore
{
    private sealed class Waiting
    {
        public long IncidentKey { get; set; }
        public Guid Id { get; set; }
        public string Type { get; set; } = "";
        public string Severity { get; set; } = "";
        public long LeadKey { get; set; }
        public long? PropertyKey { get; set; }
        public long InstallationKey { get; set; }
    }

    public async Task SyncAsync(ISlackApi api, SlackOptions options, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var waiting = (await c.QueryAsync<Waiting>(new CommandDefinition("""
            SELECT i.IncidentKey, i.PublicId AS Id, i.TypeCode AS Type, i.SeverityCode AS Severity,
              ISNULL((SELECT r.AppUserKey FROM app.IncidentRole r WHERE r.IncidentKey = i.IncidentKey AND r.RoleCode = N'LEAD'), i.DeclaredByUserKey) AS LeadKey,
              (SELECT MIN(p.PropertyKey) FROM app.IncidentProperty p WHERE p.IncidentKey = i.IncidentKey) AS PropertyKey, s.SlackInstallationKey AS InstallationKey
            FROM app.Incident i CROSS APPLY(SELECT TOP (1) SlackInstallationKey FROM comm.SlackInstallation ORDER BY SlackInstallationKey) s
            WHERE i.StateCode = N'OPEN' AND NOT EXISTS(SELECT 1 FROM comm.SlackChannelBinding b WHERE b.IncidentKey = i.IncidentKey)
            """, cancellationToken: ct))).ToList();
        foreach (var i in waiting)
        {
            var name = $"#incident-{i.Type.ToLowerInvariant()}-{i.Id.ToString("N")[..8]}";
            if (await api.CreateChannelAsync(name, ct) is not { } channel) continue;
            await using var tx = await c.BeginTransactionAsync(ct);
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT comm.SlackChannelBinding(SlackInstallationKey, ChannelRef, ChannelName, PurposeCode, CategoriesText, OwnerUserKey, IncidentKey, CreatedAtUtc, UpdatedAtUtc)
                VALUES(@InstallationKey, @channel, @name, N'INCIDENT', N'INCIDENT', @LeadKey, @IncidentKey, @now, @now)
                """, new { i.InstallationKey, channel, name, i.LeadKey, i.IncidentKey, now }, tx, cancellationToken: ct));
            // The declaration was published before the channel existed, so its card is planned now.
            var eventKey = await c.ExecuteScalarAsync<long?>(new CommandDefinition(
                "SELECT TOP (1) EventKey FROM comm.Event WHERE EventCode = N'INCIDENT_DECLARED' AND SubjectPublicId = @Id ORDER BY EventKey", new { i.Id }, tx, cancellationToken: ct));
            if (eventKey is { } key)
            {
                var message = new CommMessage("INCIDENT_DECLARED", [i.LeadKey], "An incident was declared", IncidentRules.Reference(i.Id), now)
                {
                    SubjectId = i.Id, PropertyKey = i.PropertyKey, Severity = i.Severity,
                };
                await SlackPlanner.PlanAsync(c, tx, options, CommCatalog.Find("INCIDENT_DECLARED")!, message, key, i.PropertyKey, ct);
            }
            await tx.CommitAsync(ct);
        }

        var done = (await c.QueryAsync<(long Key, string Ref)>(new CommandDefinition("""
            SELECT b.SlackChannelBindingKey, b.ChannelRef FROM comm.SlackChannelBinding b JOIN app.Incident i ON i.IncidentKey = b.IncidentKey
            WHERE i.StateCode = N'CLOSED' AND b.StatusCode = N'ACTIVE'
              AND NOT EXISTS(SELECT 1 FROM comm.SlackOutbox o WHERE o.SlackChannelBindingKey = b.SlackChannelBindingKey AND o.StatusCode = N'PENDING')
            """, cancellationToken: ct))).ToList();
        foreach (var (key, channelRef) in done)
        {
            await api.ArchiveChannelAsync(channelRef, ct);
            await c.ExecuteAsync(new CommandDefinition("UPDATE comm.SlackChannelBinding SET StatusCode = N'OFF', UpdatedAtUtc = @now WHERE SlackChannelBindingKey = @key",
                new { key, now }, cancellationToken: ct));
        }
    }
}
