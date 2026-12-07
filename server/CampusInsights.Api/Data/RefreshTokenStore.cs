using Dapper;

namespace CampusInsights.Api.Data;

public sealed class RefreshTokenRecord
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public Guid FamilyPublicId { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

public interface IRefreshTokenStore
{
    Task AddAsync(long userId, Guid familyId, byte[] tokenHash, DateTime now, DateTime expiresAtUtc, string? deviceLabel, CancellationToken ct);
    Task<RefreshTokenRecord?> FindByHashAsync(byte[] tokenHash, CancellationToken ct);
    /// <summary>Marks the token used. True only for the one caller that gets there first, so two concurrent refreshes cannot both succeed.</summary>
    Task<bool> TryMarkUsedAsync(long id, DateTime now, CancellationToken ct);
    Task RevokeFamilyAsync(long userId, Guid familyId, DateTime now, CancellationToken ct);
}

public sealed class DapperRefreshTokenStore(IDbConnectionFactory db) : IRefreshTokenStore
{
    public async Task AddAsync(long userId, Guid familyId, byte[] tokenHash, DateTime now, DateTime expiresAtUtc, string? deviceLabel, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.RefreshToken(AppUserKey, FamilyPublicId, TokenHash, CreatedAtUtc, ExpiresAtUtc, DeviceLabel)
            VALUES(@userId, @familyId, @tokenHash, @now, @expiresAtUtc, @deviceLabel)
            """, new { userId, familyId, tokenHash, now, expiresAtUtc, deviceLabel }, cancellationToken: ct));
    }

    public async Task<RefreshTokenRecord?> FindByHashAsync(byte[] tokenHash, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<RefreshTokenRecord>(new CommandDefinition("""
            SELECT RefreshTokenKey AS Id, AppUserKey AS UserId, FamilyPublicId, ExpiresAtUtc, UsedAtUtc, RevokedAtUtc
            FROM app.RefreshToken WHERE TokenHash = @tokenHash
            """, new { tokenHash }, cancellationToken: ct));
    }

    public async Task<bool> TryMarkUsedAsync(long id, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.RefreshToken SET UsedAtUtc = @now WHERE RefreshTokenKey = @id AND UsedAtUtc IS NULL AND RevokedAtUtc IS NULL",
            new { id, now }, cancellationToken: ct));
        return rows == 1;
    }

    public async Task RevokeFamilyAsync(long userId, Guid familyId, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.RefreshToken SET RevokedAtUtc = @now WHERE AppUserKey = @userId AND FamilyPublicId = @familyId AND RevokedAtUtc IS NULL",
            new { userId, familyId, now }, cancellationToken: ct));
    }
}
