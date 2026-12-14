using Dapper;

namespace CampusInsights.Api.Data;

public sealed record SettingRow(string SettingCode, string ValueText, string ValueTypeCode, DateTime UpdatedAtUtc);

/// <summary>The administrator's changes to Mycroft's and Winston's settings (M8): one row per setting that differs from the configuration. Removing the row returns the setting to the configuration.</summary>
public interface IRuntimeSettingStore
{
    Task<IReadOnlyList<SettingRow>> ListAsync(CancellationToken ct);
    Task UpsertAsync(string code, string value, string typeCode, string description, Guid actorPublicId, DateTime nowUtc, CancellationToken ct);
    Task<bool> RemoveAsync(string code, CancellationToken ct);
}

public sealed class DapperRuntimeSettingStore(IDbConnectionFactory db) : IRuntimeSettingStore
{
    public async Task<IReadOnlyList<SettingRow>> ListAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SettingRow>(new CommandDefinition("SELECT SettingCode, ValueText, ValueTypeCode, UpdatedAtUtc FROM mycroft.Setting", cancellationToken: ct))).ToList();
    }

    public async Task UpsertAsync(string code, string value, string typeCode, string description, Guid actorPublicId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { code, value, typeCode, description, actorPublicId, nowUtc };
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE mycroft.Setting SET ValueText = @value, ValueTypeCode = @typeCode, DescriptionText = @description, UpdatedAtUtc = @nowUtc,
                UpdatedByUserKey = (SELECT AppUserKey FROM app.AppUser WHERE PublicId = @actorPublicId)
            WHERE SettingCode = @code
            """, args, cancellationToken: ct));
        if (rows == 0)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT mycroft.Setting(SettingCode, ValueText, ValueTypeCode, DescriptionText, UpdatedByUserKey, UpdatedAtUtc)
                VALUES(@code, @value, @typeCode, @description, (SELECT AppUserKey FROM app.AppUser WHERE PublicId = @actorPublicId), @nowUtc)
                """, args, cancellationToken: ct));
    }

    public async Task<bool> RemoveAsync(string code, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM mycroft.Setting WHERE SettingCode = @code", new { code }, cancellationToken: ct)) > 0;
    }
}
