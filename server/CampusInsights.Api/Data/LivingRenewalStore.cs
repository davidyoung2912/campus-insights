using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>One resident's offer and answer as the store reads them. No internal key leaves this layer.</summary>
public sealed record RenewalOfferRow(DateOnly OfferedOn, DateOnly LeaseEnd, decimal CurrentRent, decimal EarlyRent, decimal StandardRent, decimal TransferRent, decimal UpgradeRent,
    int EarlyDays, int OpenDays, int TermMonths, string? Answer, decimal? DecidedRent, string? Reason, DateOnly? DecidedOn);

/// <summary>Resident is false when the user is not a Campus Living resident; Offer is null when no offer has been made yet.</summary>
public sealed record RenewalRead(bool Resident, RenewalOfferRow? Offer);

public sealed record RenewalMemberRow(long Key, string FirstName, bool Shared, bool IsMe, bool Answered);

public sealed record RenewalIntentRow(string Answer, string? Reason, int Count);

public sealed record RenewalIntentions(int PropertiesInScope, IReadOnlyList<RenewalIntentRow> Rows);

public interface ILivingRenewalStore
{
    Task<RenewalRead> ReadAsync(long userKey, DateOnly today, CancellationToken ct);

    /// <summary>Records or replaces the answer and dates the renewal-decided milestone the day after the offer closes, in one transaction. False when there is no offer still open.</summary>
    Task<bool> SaveAsync(long userKey, DateOnly today, string answer, decimal? monthlyRent, string? reason, string wordingVersion, CancellationToken ct);

    /// <summary>The household in joining order, or null when the user is not a resident.</summary>
    Task<IReadOnlyList<RenewalMemberRow>?> GroupAsync(long userKey, CancellationToken ct);

    /// <summary>Answer counts for the properties the caller may see.</summary>
    Task<RenewalIntentions> IntentionsAsync(long userKey, DateTime now, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperLivingRenewalStore(IDbConnectionFactory db) : ILivingRenewalStore
{
    private const string SelfProfile = "SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)";

    private sealed class OfferDb
    {
        public DateOnly OfferedOn { get; set; }
        public DateOnly LeaseEnd { get; set; }
        public decimal CurrentRent { get; set; }
        public decimal EarlyRent { get; set; }
        public decimal StandardRent { get; set; }
        public decimal TransferRent { get; set; }
        public decimal UpgradeRent { get; set; }
        public int EarlyDays { get; set; }
        public int OpenDays { get; set; }
        public int TermMonths { get; set; }
        public string? AnswerCode { get; set; }
        public decimal? MonthlyRent { get; set; }
        public string? ReasonCode { get; set; }
        public DateOnly? DecidedOn { get; set; }
    }

    // The offer counts once its RENEWAL_OFFERED milestone is today or earlier; every other date is counted from that day, so a demonstration offer moves with the resident.
    private const string OfferSql = """
        SELECT x.OfferedOn, COALESCE(rp.LeaseEndDate, DATEADD(DAY, rp.LeaseEndOffsetDays, @today)) AS LeaseEnd, o.CurrentRent, o.EarlyRent, o.StandardRent, o.TransferRent,
               o.UpgradeRent, o.EarlyDays, o.OpenDays, CAST(o.TermMonths AS INT) AS TermMonths, d.AnswerCode, d.MonthlyRent, d.ReasonCode,
               DATEADD(DAY, d.DecidedDaysAfterOffer, x.OfferedOn) AS DecidedOn
        FROM app.fnResidentSelf(@userKey) s
        JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = s.ResidentProfileKey
        JOIN app.ResidentRenewalOffer o ON o.ResidentProfileKey = s.ResidentProfileKey
        JOIN app.ResidentMilestone m ON m.ResidentProfileKey = s.ResidentProfileKey AND m.MilestoneCode = N'RENEWAL_OFFERED'
        CROSS APPLY (SELECT COALESCE(m.MilestoneDate, DATEADD(DAY, m.OffsetDays, @today)) AS OfferedOn) x
        LEFT JOIN app.ResidentRenewalDecision d ON d.ResidentProfileKey = s.ResidentProfileKey
        WHERE x.OfferedOn <= @today
        """;

    public async Task<RenewalRead> ReadAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return new RenewalRead(false, null);
        var o = await c.QuerySingleOrDefaultAsync<OfferDb>(new CommandDefinition(OfferSql, new { userKey, today }, cancellationToken: ct));
        return new RenewalRead(true, o is null ? null : new RenewalOfferRow(o.OfferedOn, o.LeaseEnd, o.CurrentRent, o.EarlyRent, o.StandardRent, o.TransferRent, o.UpgradeRent,
            o.EarlyDays, o.OpenDays, o.TermMonths, o.AnswerCode, o.MonthlyRent, o.ReasonCode, o.DecidedOn));
    }

    public async Task<bool> SaveAsync(long userKey, DateOnly today, string answer, decimal? monthlyRent, string? reason, string wordingVersion, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var changed = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            DECLARE @profile BIGINT, @isDemo BIT, @offered DATE, @closes DATE;
            SELECT @profile = rp.ResidentProfileKey, @isDemo = rp.IsDemo, @offered = x.OfferedOn, @closes = DATEADD(DAY, o.OpenDays, x.OfferedOn)
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.ResidentRenewalOffer o ON o.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.ResidentMilestone m ON m.ResidentProfileKey = s.ResidentProfileKey AND m.MilestoneCode = N'RENEWAL_OFFERED'
            CROSS APPLY (SELECT COALESCE(m.MilestoneDate, DATEADD(DAY, m.OffsetDays, @today)) AS OfferedOn) x;
            IF @profile IS NULL OR @today < @offered OR @today > @closes BEGIN SELECT 0; RETURN; END;

            UPDATE app.ResidentRenewalDecision SET AnswerCode = @answer, MonthlyRent = @monthlyRent, ReasonCode = @reason, WordingVersion = @wordingVersion,
                   DecidedDaysAfterOffer = DATEDIFF(DAY, @offered, @today), DecidedAtUtc = SYSUTCDATETIME()
            WHERE ResidentProfileKey = @profile;
            IF @@ROWCOUNT = 0
                INSERT INTO app.ResidentRenewalDecision(ResidentProfileKey, AnswerCode, MonthlyRent, ReasonCode, WordingVersion, DecidedDaysAfterOffer)
                VALUES(@profile, @answer, @monthlyRent, @reason, @wordingVersion, DATEDIFF(DAY, @offered, @today));

            -- The resident stays in the renewal phase, and can change the answer, until the offer closes.
            DECLARE @date DATE = CASE WHEN @isDemo = 1 THEN NULL ELSE DATEADD(DAY, 1, @closes) END, @offset INT = CASE WHEN @isDemo = 1 THEN DATEDIFF(DAY, @today, @closes) + 1 END;
            UPDATE app.ResidentMilestone SET MilestoneDate = @date, OffsetDays = @offset WHERE ResidentProfileKey = @profile AND MilestoneCode = N'RENEWAL_DECIDED';
            IF @@ROWCOUNT = 0
                INSERT INTO app.ResidentMilestone(ResidentProfileKey, MilestoneCode, MilestoneDate, OffsetDays) VALUES(@profile, N'RENEWAL_DECIDED', @date, @offset);
            SELECT 1;
            """, new { userKey, today, answer, monthlyRent, reason, wordingVersion }, tx, cancellationToken: ct));
        tx.Commit();
        return changed == 1;
    }

    public async Task<IReadOnlyList<RenewalMemberRow>?> GroupAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        // A member with an account has answered when they have a decision; one without is a fictional roommate whose mark is seeded. No answer is read for anyone else.
        return (await c.QueryAsync<RenewalMemberRow>(new CommandDefinition("""
            SELECT m.HouseholdMemberKey AS [Key], m.FirstName, m.Shared,
                   CAST(CASE WHEN m.ResidentProfileKey = s.ResidentProfileKey THEN 1 ELSE 0 END AS BIT) AS IsMe,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM app.ResidentRenewalDecision d WHERE d.ResidentProfileKey = m.ResidentProfileKey)
                              OR EXISTS(SELECT 1 FROM app.HouseholdRenewalMark k WHERE k.HouseholdMemberKey = m.HouseholdMemberKey) THEN 1 ELSE 0 END AS BIT) AS Answered
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdMember m ON m.ResidentHouseholdKey = me.ResidentHouseholdKey
            ORDER BY m.HouseholdMemberKey
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<RenewalIntentions> IntentionsAsync(long userKey, DateTime now, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var inScope = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) {ScopeSql.ScopedProperties} WHERE {ScopeSql.Filters}", args, cancellationToken: ct));
        var rows = (await c.QueryAsync<RenewalIntentRow>(new CommandDefinition($"""
            SELECT d.AnswerCode AS Answer, d.ReasonCode AS Reason, COUNT(*) AS [Count]
            {ScopeSql.ScopedProperties}
            JOIN dw.DimResidentAccount ra ON ra.PropertyKey = p.PropertyKey
            JOIN app.ResidentProfile rp ON rp.ResidentAccountKey = ra.ResidentAccountKey
            JOIN app.ResidentRenewalDecision d ON d.ResidentProfileKey = rp.ResidentProfileKey
            WHERE {ScopeSql.Filters}
            GROUP BY d.AnswerCode, d.ReasonCode
            """, args, cancellationToken: ct))).ToList();
        return new RenewalIntentions(inScope, rows);
    }
}
