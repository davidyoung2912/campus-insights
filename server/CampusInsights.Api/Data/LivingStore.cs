using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A resident's own record as the data layer reads it: no key leaves this layer.</summary>
public sealed class LivingSelf
{
    public string FirstName { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public bool IsDemo { get; set; }
    public DateOnly LeaseStart { get; set; }
    public DateOnly LeaseEnd { get; set; }
    public DateOnly MoveIn { get; set; }
    /// <summary>Dates are resolved by the service against today; for a demonstration resident these are today plus the stored offset, so the store needs today.</summary>
    public string? LastSeenStageCode { get; set; }
    public IReadOnlyList<(string Code, DateOnly Date)> Milestones { get; set; } = [];
}

public interface ILivingStore
{
    /// <summary>The signed-in resident's record, or null when the user is not a resident. Dates for a demonstration resident are <paramref name="today"/> plus their stored offsets.</summary>
    Task<LivingSelf?> SelfAsync(long userKey, DateOnly today, CancellationToken ct);
    Task SetLastSeenStageAsync(long userKey, string stageCode, CancellationToken ct);
    /// <summary>Moves a demonstration resident forward: every offset drops by <paramref name="shiftDays"/>, then milestones are cleared and set (offsets after the shift). A non-demonstration resident is never changed.</summary>
    Task<bool> ShiftDemoAsync(long userKey, int shiftDays, IReadOnlyList<string> clear, IReadOnlyList<(string Code, int OffsetDays)> set, CancellationToken ct);
}

public sealed class DapperLivingStore(IDbConnectionFactory db) : ILivingStore
{
    private sealed class SelfRow
    {
        public string FirstName { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public string PropertyCode { get; set; } = "";
        public string UnitCode { get; set; } = "";
        public bool IsDemo { get; set; }
        public DateOnly? LeaseStartDate { get; set; }
        public DateOnly? LeaseEndDate { get; set; }
        public DateOnly? MoveInDate { get; set; }
        public int? LeaseStartOffsetDays { get; set; }
        public int? LeaseEndOffsetDays { get; set; }
        public int? MoveInOffsetDays { get; set; }
        public string? LastSeenStageCode { get; set; }
        public long ProfileKey { get; set; }
    }

    private sealed record MilestoneRow(string MilestoneCode, DateOnly? MilestoneDate, int? OffsetDays);

    public async Task<LivingSelf?> SelfAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The only way to a resident's data: app.fnResidentSelf resolves the signed-in user to their own profile, account, property, unit and lease.
        var row = await c.QuerySingleOrDefaultAsync<SelfRow>(new CommandDefinition("""
            SELECT u.DisplayName AS FirstName, p.PropertyName, p.PropertyCode, un.UnitCode, rp.IsDemo,
                   rp.LeaseStartDate, rp.LeaseEndDate, rp.MoveInDate, rp.LeaseStartOffsetDays, rp.LeaseEndOffsetDays, rp.MoveInOffsetDays,
                   rp.LastSeenStageCode, s.ResidentProfileKey AS ProfileKey
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.AppUser u ON u.AppUserKey = rp.AppUserKey
            JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            JOIN dw.DimUnit un ON un.UnitKey = s.UnitKey
            """, new { userKey }, cancellationToken: ct));
        if (row is null) return null;
        var milestones = (await c.QueryAsync<MilestoneRow>(new CommandDefinition(
            "SELECT MilestoneCode, MilestoneDate, OffsetDays FROM app.ResidentMilestone WHERE ResidentProfileKey = @key ORDER BY MilestoneCode",
            new { key = row.ProfileKey }, cancellationToken: ct)))
            .Select(m => (m.MilestoneCode, m.MilestoneDate ?? today.AddDays(m.OffsetDays ?? 0))).ToList();
        return new LivingSelf
        {
            FirstName = row.FirstName, PropertyName = row.PropertyName, PropertyCode = row.PropertyCode, UnitCode = row.UnitCode, IsDemo = row.IsDemo,
            LeaseStart = row.LeaseStartDate ?? today.AddDays(row.LeaseStartOffsetDays ?? 0),
            LeaseEnd = row.LeaseEndDate ?? today.AddDays(row.LeaseEndOffsetDays ?? 0),
            MoveIn = row.MoveInDate ?? today.AddDays(row.MoveInOffsetDays ?? 0),
            LastSeenStageCode = row.LastSeenStageCode, Milestones = milestones,
        };
    }

    public async Task SetLastSeenStageAsync(long userKey, string stageCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE rp SET LastSeenStageCode = @stageCode FROM app.ResidentProfile rp JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = rp.ResidentProfileKey",
            new { userKey, stageCode }, cancellationToken: ct));
    }

    public async Task<bool> ShiftDemoAsync(long userKey, int shiftDays, IReadOnlyList<string> clear, IReadOnlyList<(string Code, int OffsetDays)> set, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = rp.ResidentProfileKey WHERE rp.IsDemo = 1",
            new { userKey }, tx, cancellationToken: ct));
        if (key is null) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ResidentProfile SET LeaseStartOffsetDays = LeaseStartOffsetDays - @shiftDays, LeaseEndOffsetDays = LeaseEndOffsetDays - @shiftDays, MoveInOffsetDays = MoveInOffsetDays - @shiftDays
            WHERE ResidentProfileKey = @key;
            UPDATE app.ResidentMilestone SET OffsetDays = OffsetDays - @shiftDays WHERE ResidentProfileKey = @key;
            UPDATE app.ResidentTouchpoint SET IssuedOffsetDays = IssuedOffsetDays - @shiftDays, DueOffsetDays = DueOffsetDays - @shiftDays WHERE ResidentProfileKey = @key AND IssuedOffsetDays IS NOT NULL;
            """, new { key, shiftDays }, tx, cancellationToken: ct));
        foreach (var code in clear)
            await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ResidentMilestone WHERE ResidentProfileKey = @key AND MilestoneCode = @code", new { key, code }, tx, cancellationToken: ct));
        foreach (var (code, offset) in set)
            await c.ExecuteAsync(new CommandDefinition("""
                UPDATE app.ResidentMilestone SET OffsetDays = @offset WHERE ResidentProfileKey = @key AND MilestoneCode = @code;
                IF @@ROWCOUNT = 0 INSERT INTO app.ResidentMilestone(ResidentProfileKey, MilestoneCode, OffsetDays) VALUES(@key, @code, @offset);
                """, new { key, code, offset }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
