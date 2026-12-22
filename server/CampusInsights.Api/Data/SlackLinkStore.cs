using Dapper;

namespace CampusInsights.Api.Data;

public sealed record SlackLinkRow(string WorkspaceName, DateTime LinkedAtUtc);
public sealed record SlackWorkspaceRow(string WorkspaceRef, string WorkspaceName, string ScopesText);

/// <summary>A person's link to their Slack account (SLK-010). The caller has been checked to be staff.</summary>
public interface ISlackLinkStore
{
    /// <summary>The installed workspace, or null.</summary>
    Task<SlackWorkspaceRow?> WorkspaceAsync(CancellationToken ct);
    Task<SlackLinkRow?> LinkAsync(long userKey, CancellationToken ct);
    Task CreateStateAsync(byte[] stateHash, long userKey, DateTime expiresAtUtc, CancellationToken ct);
    /// <summary>True when the state is this person's, unused and in time.</summary>
    Task<bool> HasStateAsync(byte[] stateHash, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Uses the state up; false when it was not good.</summary>
    Task<bool> UseStateAsync(byte[] stateHash, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>One member for one person: earlier links of either are ended.</summary>
    Task SetLinkAsync(string workspaceRef, string userRef, long userKey, DateTime nowUtc, CancellationToken ct);
    Task UnlinkAsync(long userKey, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackLinkStore(IDbConnectionFactory connections) : ISlackLinkStore
{
    public async Task<SlackWorkspaceRow?> WorkspaceAsync(CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SlackWorkspaceRow>(new CommandDefinition(
            "SELECT TOP(1) WorkspaceRef, WorkspaceName, ScopesText FROM comm.SlackInstallation WHERE StatusCode = N'INSTALLED' ORDER BY SlackInstallationKey", cancellationToken: ct));
    }

    public async Task<SlackLinkRow?> LinkAsync(long userKey, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SlackLinkRow>(new CommandDefinition("""
            SELECT i.WorkspaceName, l.LinkedAtUtc FROM comm.SlackUserLink l JOIN comm.SlackInstallation i ON i.SlackInstallationKey = l.SlackInstallationKey
            WHERE l.AppUserKey = @userKey AND l.StatusCode = N'ACTIVE'
            """, new { userKey }, cancellationToken: ct));
    }

    public async Task CreateStateAsync(byte[] stateHash, long userKey, DateTime expiresAtUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            DELETE comm.SlackLinkState WHERE AppUserKey = @userKey;
            INSERT comm.SlackLinkState(StateHash, AppUserKey, ExpiresAtUtc) VALUES(@stateHash, @userKey, @expiresAtUtc);
            """, new { stateHash, userKey, expiresAtUtc }, cancellationToken: ct));
    }

    public async Task<bool> HasStateAsync(byte[] stateHash, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM comm.SlackLinkState WHERE StateHash = @stateHash AND AppUserKey = @userKey AND UsedAtUtc IS NULL AND ExpiresAtUtc > @nowUtc",
            new { stateHash, userKey, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> UseStateAsync(byte[] stateHash, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE comm.SlackLinkState SET UsedAtUtc = @nowUtc WHERE StateHash = @stateHash AND AppUserKey = @userKey AND UsedAtUtc IS NULL AND ExpiresAtUtc > @nowUtc",
            new { stateHash, userKey, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task SetLinkAsync(string workspaceRef, string userRef, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            DECLARE @install BIGINT = (SELECT SlackInstallationKey FROM comm.SlackInstallation WHERE WorkspaceRef = @workspaceRef);
            UPDATE comm.SlackUserLink SET StatusCode = N'UNLINKED', UnlinkedAtUtc = @nowUtc
              WHERE SlackInstallationKey = @install AND StatusCode = N'ACTIVE' AND (AppUserKey = @userKey OR SlackUserRef = @userRef);
            INSERT comm.SlackUserLink(SlackInstallationKey, SlackUserRef, AppUserKey, LinkMethodCode, LinkedAtUtc) VALUES(@install, @userRef, @userKey, N'CONSENT', @nowUtc);
            """, new { workspaceRef, userRef, userKey, nowUtc }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
    }

    public async Task UnlinkAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE comm.SlackUserLink SET StatusCode = N'UNLINKED', UnlinkedAtUtc = @nowUtc WHERE AppUserKey = @userKey AND StatusCode = N'ACTIVE'",
            new { userKey, nowUtc }, cancellationToken: ct));
    }
}
