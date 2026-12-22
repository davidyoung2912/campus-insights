using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A property a person can see, as a command or a modal offers it.</summary>
public sealed record SlackPropertyPlace(Guid Id, string Code, string Name);

/// <summary>What the only-you line under a link preview says: nothing but where the record is and how it stands.</summary>
public sealed record SlackSubjectLine(string? PropertyName, string Status);

/// <summary>What commands, modals, previews and turn channels need (collaboration SL4). Internal keys stay here.</summary>
public interface ISlackInteractiveStore
{
    /// <summary>Takes a callback once (SLK-032). False when it was already taken. Nothing typed is kept.</summary>
    Task<bool> ClaimAsync(string kind, string dedup, DateTime nowUtc, CancellationToken ct);
    /// <summary>Gives a claim back, when a form was refused and will be sent again.</summary>
    Task ReleaseAsync(string dedup, CancellationToken ct);
    Task<IReadOnlyList<SlackPropertyPlace>> PlacesAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<SlackSubjectLine?> SubjectLineAsync(string subjectType, Guid subjectId, CancellationToken ct);
    /// <summary>Archives channels whose time is up and nothing is waiting to be sent to (strategy 10.2).</summary>
    Task<IReadOnlyList<(long BindingKey, string ChannelRef)>> ExpiredAsync(DateTime nowUtc, CancellationToken ct);
    Task OffAsync(long bindingKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>The property's code, or null for a property that is not there.</summary>
    Task<string?> PropertyCodeAsync(Guid propertyId, CancellationToken ct);
    Task<bool> ChannelNameTakenAsync(string name, CancellationToken ct);
    Task<IReadOnlyList<SlackPropertyPlace>> AllPropertiesAsync(CancellationToken ct);
    Task AddTurnBindingAsync(string channelRef, string name, Guid propertyId, long ownerKey, DateTime expiresAtUtc, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackInteractiveStore(IDbConnectionFactory db) : ISlackInteractiveStore
{
    public async Task<bool> ClaimAsync(string kind, string dedup, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackInbox(KindCode, DedupText, PayloadJson, StatusCode, ReceivedAtUtc, ProcessedAtUtc)
            SELECT @kind, @dedup, N'{}', N'DONE', @nowUtc, @nowUtc WHERE NOT EXISTS(SELECT 1 FROM comm.SlackInbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
            """, new { kind, dedup, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task ReleaseAsync(string dedup, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("DELETE comm.SlackInbox WHERE DedupText = @dedup AND PayloadJson = N'{}'", new { dedup }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<SlackPropertyPlace>> PlacesAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SlackPropertyPlace>(new CommandDefinition("""
            SELECT p.PublicId AS Id, p.PropertyCode AS Code, p.PropertyName AS Name
            FROM app.fnAllowedProperty(@userKey, @nowUtc) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName
            """, new { userKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<SlackSubjectLine?> SubjectLineAsync(string subjectType, Guid subjectId, CancellationToken ct)
    {
        var sql = subjectType switch
        {
            ThreadSubjects.Exception => "SELECT p.PropertyName, x.StatusCode AS Status FROM app.Exception x LEFT JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey WHERE x.PublicId = @subjectId",
            ThreadSubjects.Action => "SELECT p.PropertyName, x.StatusCode AS Status FROM app.ActionItem x LEFT JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey WHERE x.PublicId = @subjectId",
            ThreadSubjects.Case => "SELECT p.PropertyName, x.StageCode AS Status FROM app.CaseFile x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey WHERE x.PublicId = @subjectId",
            ThreadSubjects.Finding => "SELECT p.PropertyName, x.StateCode AS Status FROM mycroft.Finding x LEFT JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey WHERE x.PublicId = @subjectId",
            ThreadSubjects.Incident => "SELECT CAST(NULL AS NVARCHAR(200)) AS PropertyName, x.StateCode AS Status FROM app.Incident x WHERE x.PublicId = @subjectId",
            _ => null,
        };
        if (sql is null) return null;
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SlackSubjectLine>(new CommandDefinition(sql, new { subjectId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<(long BindingKey, string ChannelRef)>> ExpiredAsync(DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long, string)>(new CommandDefinition("""
            SELECT b.SlackChannelBindingKey, b.ChannelRef FROM comm.SlackChannelBinding b
            WHERE b.StatusCode = N'ACTIVE' AND b.ExpiresAtUtc <= @nowUtc
              AND NOT EXISTS(SELECT 1 FROM comm.SlackOutbox o WHERE o.SlackChannelBindingKey = b.SlackChannelBindingKey AND o.StatusCode = N'PENDING')
            """, new { nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task OffAsync(long bindingKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE comm.SlackChannelBinding SET StatusCode = N'OFF', UpdatedAtUtc = @nowUtc WHERE SlackChannelBindingKey = @bindingKey",
            new { bindingKey, nowUtc }, cancellationToken: ct));
    }

    public async Task<string?> PropertyCodeAsync(Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<string?>(new CommandDefinition("SELECT PropertyCode FROM dw.DimProperty WHERE PublicId = @propertyId AND IsActive = 1", new { propertyId }, cancellationToken: ct));
    }

    public async Task<bool> ChannelNameTakenAsync(string name, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM comm.SlackChannelBinding WHERE ChannelName = @name AND StatusCode = N'ACTIVE'", new { name }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<SlackPropertyPlace>> AllPropertiesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SlackPropertyPlace>(new CommandDefinition(
            "SELECT PublicId AS Id, PropertyCode AS Code, PropertyName AS Name FROM dw.DimProperty WHERE IsActive = 1 ORDER BY PropertyName", cancellationToken: ct))).ToList();
    }

    public async Task AddTurnBindingAsync(string channelRef, string name, Guid propertyId, long ownerKey, DateTime expiresAtUtc, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackChannelBinding(SlackInstallationKey, ChannelRef, ChannelName, PurposeCode, PropertyKey, CategoriesText, OwnerUserKey, ExpiresAtUtc, CreatedAtUtc, UpdatedAtUtc)
            SELECT TOP(1) i.SlackInstallationKey, @channelRef, @name, N'TURN', p.PropertyKey, N'WORK', @ownerKey, @expiresAtUtc, @nowUtc, @nowUtc
            FROM comm.SlackInstallation i CROSS JOIN dw.DimProperty p WHERE p.PublicId = @propertyId ORDER BY i.SlackInstallationKey
            """, new { channelRef, name, propertyId, ownerKey, expiresAtUtc, nowUtc }, cancellationToken: ct));
    }
}
