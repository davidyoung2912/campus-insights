using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A share of one channel with an outside organisation. Keys stay inside the data layer and the service.</summary>
public sealed class SlackShareRow
{
    public Guid Id { get; set; }
    public string Organisation { get; set; } = "";
    public string OrganisationType { get; set; } = "";
    public bool OrganisationActive { get; set; }
    public string ChannelName { get; set; } = "";
    public string? ChannelRef { get; set; }
    public string ScopeCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime ExpiresOn { get; set; }
    public long RequestedByUserKey { get; set; }
    public string RequestedByName { get; set; } = "";
    public string? DecidedByName { get; set; }
    public string? RevokedByName { get; set; }
}

public sealed class SlackShareOrganisation
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
}

/// <summary>The approved channel for one organisation.</summary>
public sealed class SlackSharedChannel
{
    public long BindingKey { get; set; }
    public string ChannelName { get; set; } = "";
    public string Organisation { get; set; } = "";
    public string ScopeCode { get; set; } = "";
}

/// <summary>A card already sent about a publication, to be rewritten when it is withdrawn.</summary>
public sealed class SlackSentShare
{
    public long BindingKey { get; set; }
    public string MessageTs { get; set; } = "";
    public string ScopeCode { get; set; } = "";
    public string Kind { get; set; } = "";
}

public interface ISlackConnectStore
{
    Task<IReadOnlyList<SlackShareRow>> ListAsync(CancellationToken ct);
    /// <summary>Active vendors and universities with no share waiting or running.</summary>
    Task<IReadOnlyList<SlackShareOrganisation>> OrganisationsAsync(DateOnly today, CancellationToken ct);
    /// <summary>False when the organisation is not there or already has a share waiting or running.</summary>
    Task<bool> ProposeAsync(Guid organisationId, string channelName, string scope, DateOnly expiresOn, long userKey, DateOnly today, DateTime nowUtc, CancellationToken ct);
    /// <summary>Makes the channel's binding and approves the share together. False when it is no longer waiting.</summary>
    Task<bool> ApproveAsync(Guid shareId, string channelRef, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Ends a share: the binding is turned off and unsent cards are removed. Returns false when it had already ended.</summary>
    Task<bool> RevokeAsync(Guid shareId, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>The channel in force for whoever reads this vendor job or partner package; null for any other target.</summary>
    Task<SlackSharedChannel?> ForTargetAsync(string kind, Guid targetId, DateTime nowUtc, CancellationToken ct);
    Task QueueAsync(long bindingKey, Guid publicationId, SlackCard card, DateTime nowUtc, CancellationToken ct);
    /// <summary>Removes unsent cards about a publication and returns those already posted.</summary>
    Task<IReadOnlyList<SlackSentShare>> TakeAsync(Guid publicationId, CancellationToken ct);
    Task QueueRewriteAsync(long bindingKey, string messageTs, Guid publicationId, SlackCard card, DateTime nowUtc, CancellationToken ct);
    Task<bool> IsSharedChannelAsync(string channelRef, CancellationToken ct);
    Task<bool> IsSharedBindingAsync(Guid bindingId, CancellationToken ct);
}

public sealed class DapperSlackConnectStore(IDbConnectionFactory connections) : ISlackConnectStore
{
    private const string Live = "s.StatusCode IN(N'PROPOSED', N'APPROVED') AND s.ExpiresOn >= @today";

    public async Task<IReadOnlyList<SlackShareRow>> ListAsync(CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<SlackShareRow>(new CommandDefinition("""
            SELECT s.PublicId AS Id, g.OrganizationName AS Organisation, g.OrganizationTypeCode AS OrganisationType, CAST(CASE WHEN g.StatusCode = N'ACTIVE' THEN 1 ELSE 0 END AS BIT) AS OrganisationActive,
              s.ChannelName, b.ChannelRef, s.ScopeCode, s.StatusCode, s.ExpiresOn, s.RequestedByUserKey, r.DisplayName AS RequestedByName, d.DisplayName AS DecidedByName, v.DisplayName AS RevokedByName
            FROM comm.SlackExternalShare s
            JOIN app.Organization g ON g.OrganizationKey = s.OrganizationKey
            JOIN app.AppUser r ON r.AppUserKey = s.RequestedByUserKey
            LEFT JOIN app.AppUser d ON d.AppUserKey = s.DecidedByUserKey
            LEFT JOIN app.AppUser v ON v.AppUserKey = s.RevokedByUserKey
            LEFT JOIN comm.SlackChannelBinding b ON b.SlackChannelBindingKey = s.SlackChannelBindingKey
            ORDER BY s.SlackExternalShareKey DESC
            """, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<SlackShareOrganisation>> OrganisationsAsync(DateOnly today, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<SlackShareOrganisation>(new CommandDefinition($"""
            SELECT g.PublicId AS Id, g.OrganizationName AS Name, g.OrganizationTypeCode AS Type FROM app.Organization g
            WHERE g.StatusCode = N'ACTIVE' AND g.OrganizationTypeCode IN(N'VENDOR', N'UNIVERSITY')
              AND NOT EXISTS(SELECT 1 FROM comm.SlackExternalShare s WHERE s.OrganizationKey = g.OrganizationKey AND {Live})
            ORDER BY g.OrganizationName
            """, new { today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> ProposeAsync(Guid organisationId, string channelName, string scope, DateOnly expiresOn, long userKey, DateOnly today, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            INSERT comm.SlackExternalShare(SlackInstallationKey, OrganizationKey, ChannelName, ScopeCode, StatusCode, ExpiresOn, RequestedByUserKey, RequestedAtUtc)
            SELECT TOP(1) i.SlackInstallationKey, g.OrganizationKey, @channelName, @scope, N'PROPOSED', @expiresOn, @userKey, @nowUtc
            FROM comm.SlackInstallation i CROSS JOIN app.Organization g
            WHERE g.PublicId = @organisationId AND g.StatusCode = N'ACTIVE' AND g.OrganizationTypeCode IN(N'VENDOR', N'UNIVERSITY')
              AND NOT EXISTS(SELECT 1 FROM comm.SlackExternalShare s WITH (UPDLOCK, HOLDLOCK) WHERE s.OrganizationKey = g.OrganizationKey AND {Live})
            ORDER BY i.SlackInstallationKey
            """, new { organisationId, channelName, scope, expiresOn = expiresOn.ToDateTime(TimeOnly.MinValue), userKey, today = today.ToDateTime(TimeOnly.MinValue), nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> ApproveAsync(Guid shareId, string channelRef, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        // The channel ends at the end of the share's last day. It takes no action.
        var made = await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackChannelBinding(SlackInstallationKey, ChannelRef, ChannelName, PurposeCode, CategoriesText, AllowActions, AllowExternal, OwnerUserKey, ExpiresAtUtc, CreatedAtUtc, UpdatedAtUtc)
            SELECT s.SlackInstallationKey, @channelRef, s.ChannelName, N'CONNECT', N'CONNECT', 0, 1, s.RequestedByUserKey, DATEADD(DAY, 1, CAST(s.ExpiresOn AS DATETIME2(3))), @nowUtc, @nowUtc
            FROM comm.SlackExternalShare s WITH (UPDLOCK) WHERE s.PublicId = @shareId AND s.StatusCode = N'PROPOSED';
            """, new { shareId, channelRef, nowUtc }, t, cancellationToken: ct));
        if (made == 0) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE s SET StatusCode = N'APPROVED', DecidedByUserKey = @userKey, DecidedAtUtc = @nowUtc,
              SlackChannelBindingKey = (SELECT b.SlackChannelBindingKey FROM comm.SlackChannelBinding b WHERE b.SlackInstallationKey = s.SlackInstallationKey AND b.ChannelRef = @channelRef)
            FROM comm.SlackExternalShare s WHERE s.PublicId = @shareId
            """, new { shareId, channelRef, userKey, nowUtc }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<bool> RevokeAsync(Guid shareId, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var ended = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE comm.SlackExternalShare SET StatusCode = N'REVOKED', RevokedByUserKey = @userKey, RevokedAtUtc = @nowUtc WHERE PublicId = @shareId AND StatusCode <> N'REVOKED'
            """, new { shareId, userKey, nowUtc }, t, cancellationToken: ct));
        if (ended == 0) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE b SET StatusCode = N'OFF', UpdatedAtUtc = @nowUtc FROM comm.SlackChannelBinding b
              JOIN comm.SlackExternalShare s ON s.SlackChannelBindingKey = b.SlackChannelBindingKey WHERE s.PublicId = @shareId;
            DELETE o FROM comm.SlackOutbox o JOIN comm.SlackExternalShare s ON s.SlackChannelBindingKey = o.SlackChannelBindingKey
              WHERE s.PublicId = @shareId AND o.StatusCode <> N'SENT';
            """, new { shareId, nowUtc }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<SlackSharedChannel?> ForTargetAsync(string kind, Guid targetId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<SlackSharedChannel>(new CommandDefinition("""
            SELECT b.SlackChannelBindingKey AS BindingKey, b.ChannelName, g.OrganizationName AS Organisation, s.ScopeCode
            FROM comm.SlackExternalShare s
            JOIN app.Organization g ON g.OrganizationKey = s.OrganizationKey AND g.StatusCode = N'ACTIVE'
            JOIN comm.SlackChannelBinding b ON b.SlackChannelBindingKey = s.SlackChannelBindingKey AND b.StatusCode = N'ACTIVE' AND b.ExpiresAtUtc > @nowUtc
            WHERE s.StatusCode = N'APPROVED' AND s.OrganizationKey = CASE @kind
              WHEN N'CREW_JOB' THEN (SELECT j.OrganizationKey FROM app.CrewJob j WHERE j.PublicId = @targetId)
              WHEN N'CONNECT_PACKAGE' THEN (SELECT a.OrganizationKey FROM app.ConnectPackage k JOIN app.ConnectAgreement a ON a.ConnectAgreementKey = k.ConnectAgreementKey WHERE k.PublicId = @targetId)
              END
            ORDER BY s.SlackExternalShareKey DESC
            """, new { kind, targetId, nowUtc }, cancellationToken: ct));
    }

    public async Task QueueAsync(long bindingKey, Guid publicationId, SlackCard card, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackOutbox(SlackInstallationKey, SlackChannelBindingKey, CardKindCode, SubjectPublicId, DedupText, FallbackText, BlocksJson, TemplateVersion, NextAttemptAtUtc, CreatedAtUtc)
            SELECT b.SlackInstallationKey, b.SlackChannelBindingKey, @kind, @publicationId, @dedup, @FallbackText, @BlocksJson, @version, @nowUtc, @nowUtc
            FROM comm.SlackChannelBinding b
            WHERE b.SlackChannelBindingKey = @bindingKey AND NOT EXISTS(SELECT 1 FROM comm.SlackOutbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
            """, new { bindingKey, publicationId, kind = SlackCardKinds.Connect, dedup = $"EXT:{publicationId:N}:{bindingKey}", card.FallbackText, card.BlocksJson, version = SlackRules.TemplateVersion, nowUtc },
            cancellationToken: ct));
    }

    public async Task<IReadOnlyList<SlackSentShare>> TakeAsync(Guid publicationId, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<SlackSentShare>(new CommandDefinition("""
            DELETE comm.SlackOutbox WHERE CardKindCode = @kind AND SubjectPublicId = @publicationId AND StatusCode <> N'SENT';
            SELECT o.SlackChannelBindingKey AS BindingKey, o.MessageTs, s.ScopeCode, p.KindCode AS Kind
            FROM comm.SlackOutbox o
            JOIN comm.SlackExternalShare s ON s.SlackChannelBindingKey = o.SlackChannelBindingKey
            JOIN app.Publication p ON p.PublicId = o.SubjectPublicId
            WHERE o.CardKindCode = @kind AND o.SubjectPublicId = @publicationId AND o.MethodCode = N'POST' AND o.MessageTs IS NOT NULL
            """, new { publicationId, kind = SlackCardKinds.Connect }, cancellationToken: ct))).ToList();
    }

    public async Task QueueRewriteAsync(long bindingKey, string messageTs, Guid publicationId, SlackCard card, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackOutbox(SlackInstallationKey, SlackChannelBindingKey, CardKindCode, SubjectPublicId, DedupText, FallbackText, BlocksJson, TemplateVersion, MethodCode, TargetTs, NextAttemptAtUtc, CreatedAtUtc)
            SELECT b.SlackInstallationKey, b.SlackChannelBindingKey, @kind, @publicationId, @dedup, @FallbackText, @BlocksJson, @version, N'UPDATE', @messageTs, @nowUtc, @nowUtc
            FROM comm.SlackChannelBinding b
            WHERE b.SlackChannelBindingKey = @bindingKey AND NOT EXISTS(SELECT 1 FROM comm.SlackOutbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
            """, new { bindingKey, publicationId, messageTs, kind = SlackCardKinds.Connect, dedup = $"EXTW:{publicationId:N}:{bindingKey}", card.FallbackText, card.BlocksJson, version = SlackRules.TemplateVersion, nowUtc },
            cancellationToken: ct));
    }

    public async Task<bool> IsSharedChannelAsync(string channelRef, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM comm.SlackChannelBinding WHERE ChannelRef = @channelRef AND AllowExternal = 1", new { channelRef }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> IsSharedBindingAsync(Guid bindingId, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM comm.SlackChannelBinding WHERE PublicId = @bindingId AND AllowExternal = 1", new { bindingId }, cancellationToken: ct)) > 0;
    }
}
