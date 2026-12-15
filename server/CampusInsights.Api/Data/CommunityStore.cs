using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A household member as the store reads them. The key never leaves the API.</summary>
public sealed record MemberRow(long Key, string FirstName, bool Shared, string? Intro, string? Interests, bool IsMe);
public sealed record AgreementRead(int? Version, string? Choices, IReadOnlyList<long> ConfirmedKeys);
public sealed record ChoreDoneRow(string ChoreCode, long MemberKey);

/// <summary>
/// The household's data (Campus Living CL10). A resident reaches a household only through their own member row, which is found through <c>app.fnResidentSelf</c>, so "me" is the token and
/// nobody can name another household. A null read means the user is not a resident; an empty member list means a resident with no household recorded.
/// </summary>
public interface ICommunityStore
{
    Task<IReadOnlyList<MemberRow>?> MembersAsync(long userKey, CancellationToken ct);
    Task<bool> SaveSharingAsync(long userKey, bool shared, string? intro, string? interests, CancellationToken ct);

    Task<AgreementRead?> AgreementAsync(long userKey, CancellationToken ct);
    /// <summary>Adds the next version, confirmed by its proposer. False when the resident has no household.</summary>
    Task<bool> ProposeAsync(long userKey, string choices, CancellationToken ct);
    /// <summary>Confirms the current version for the resident, only if it is still version <paramref name="version"/>.</summary>
    Task<bool> ConfirmAsync(long userKey, int version, CancellationToken ct);
    /// <summary>Demonstration only: the other members confirm the current version.</summary>
    Task<bool> ConfirmOthersAsync(long userKey, int version, CancellationToken ct);

    Task<IReadOnlyList<ChoreDoneRow>?> ChoresDoneAsync(long userKey, DateOnly weekStart, CancellationToken ct);
    Task<bool> MarkChoreDoneAsync(long userKey, string choreCode, DateOnly weekStart, CancellationToken ct);
}

public sealed class DapperCommunityStore(IDbConnectionFactory db) : ICommunityStore
{
    private const string SelfProfile = "SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)";

    private sealed class MemberDb { public long HouseholdMemberKey { get; set; } public string FirstName { get; set; } = ""; public bool Shared { get; set; } public string? IntroText { get; set; } public string? InterestCodes { get; set; } public bool IsMe { get; set; } }
    private sealed class VersionDb { public long Key { get; set; } public int VersionNo { get; set; } public string ChoicesText { get; set; } = ""; }

    // The household of the signed-in resident, then its members in the order they joined.
    private const string MembersSql = """
        SELECT m.HouseholdMemberKey, m.FirstName, m.Shared, m.IntroText, m.InterestCodes, CAST(CASE WHEN m.ResidentProfileKey = s.ResidentProfileKey THEN 1 ELSE 0 END AS BIT) AS IsMe
        FROM app.fnResidentSelf(@userKey) s
        JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
        JOIN app.HouseholdMember m ON m.ResidentHouseholdKey = me.ResidentHouseholdKey
        ORDER BY m.HouseholdMemberKey
        """;

    public async Task<IReadOnlyList<MemberRow>?> MembersAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        return (await c.QueryAsync<MemberDb>(new CommandDefinition(MembersSql, new { userKey }, cancellationToken: ct)))
            .Select(m => new MemberRow(m.HouseholdMemberKey, m.FirstName, m.Shared, m.IntroText, m.InterestCodes, m.IsMe)).ToList();
    }

    public async Task<bool> SaveSharingAsync(long userKey, bool shared, string? intro, string? interests, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE m SET Shared = @shared, IntroText = @intro, InterestCodes = @interests
            FROM app.HouseholdMember m JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = m.ResidentProfileKey
            """, new { userKey, shared, intro, interests }, cancellationToken: ct)) > 0;
    }

    private static async Task<VersionDb?> CurrentAsync(System.Data.IDbConnection c, long userKey, CancellationToken ct) =>
        await c.QueryFirstOrDefaultAsync<VersionDb>(new CommandDefinition("""
            SELECT TOP (1) v.HouseholdAgreementVersionKey AS [Key], v.VersionNo, v.ChoicesText
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdAgreementVersion v ON v.ResidentHouseholdKey = me.ResidentHouseholdKey
            ORDER BY v.VersionNo DESC
            """, new { userKey }, cancellationToken: ct));

    public async Task<AgreementRead?> AgreementAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        var v = await CurrentAsync(c, userKey, ct);
        if (v is null) return new AgreementRead(null, null, []);
        var keys = (await c.QueryAsync<long>(new CommandDefinition(
            "SELECT HouseholdMemberKey FROM app.HouseholdAgreementConfirm WHERE HouseholdAgreementVersionKey = @key", new { key = v.Key }, cancellationToken: ct))).ToList();
        return new AgreementRead(v.VersionNo, v.ChoicesText, keys);
    }

    public async Task<bool> ProposeAsync(long userKey, string choices, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var me = await c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition("""
            SELECT me.HouseholdMemberKey AS MemberKey, me.ResidentHouseholdKey AS HouseholdKey
            FROM app.fnResidentSelf(@userKey) s JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey }, tx, cancellationToken: ct));
        if (me is null) return false;
        var next = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COALESCE(MAX(VersionNo), 0) + 1 FROM app.HouseholdAgreementVersion WITH (UPDLOCK, HOLDLOCK) WHERE ResidentHouseholdKey = @h", new { h = me.HouseholdKey }, tx, cancellationToken: ct));
        var key = await c.QuerySingleAsync<long>(new CommandDefinition("""
            INSERT INTO app.HouseholdAgreementVersion(ResidentHouseholdKey, VersionNo, ChoicesText, ProposedByMemberKey) OUTPUT INSERTED.HouseholdAgreementVersionKey VALUES(@h, @next, @choices, @m)
            """, new { h = me.HouseholdKey, next, choices, m = me.MemberKey }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.HouseholdAgreementConfirm(HouseholdAgreementVersionKey, HouseholdMemberKey) VALUES(@key, @m)", new { key, m = me.MemberKey }, tx, cancellationToken: ct));
        tx.Commit();
        return true;
    }

    private sealed class MeDb { public long MemberKey { get; set; } public long HouseholdKey { get; set; } }

    public async Task<bool> ConfirmAsync(long userKey, int version, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.HouseholdAgreementConfirm(HouseholdAgreementVersionKey, HouseholdMemberKey)
            SELECT v.HouseholdAgreementVersionKey, me.HouseholdMemberKey
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdAgreementVersion v ON v.ResidentHouseholdKey = me.ResidentHouseholdKey AND v.VersionNo = @version
            WHERE v.VersionNo = (SELECT MAX(VersionNo) FROM app.HouseholdAgreementVersion WHERE ResidentHouseholdKey = me.ResidentHouseholdKey)
              AND NOT EXISTS(SELECT 1 FROM app.HouseholdAgreementConfirm k WHERE k.HouseholdAgreementVersionKey = v.HouseholdAgreementVersionKey AND k.HouseholdMemberKey = me.HouseholdMemberKey)
            """, new { userKey, version }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> ConfirmOthersAsync(long userKey, int version, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.HouseholdAgreementConfirm(HouseholdAgreementVersionKey, HouseholdMemberKey)
            SELECT v.HouseholdAgreementVersionKey, o.HouseholdMemberKey
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdMember o ON o.ResidentHouseholdKey = me.ResidentHouseholdKey AND o.HouseholdMemberKey <> me.HouseholdMemberKey
            JOIN app.HouseholdAgreementVersion v ON v.ResidentHouseholdKey = me.ResidentHouseholdKey AND v.VersionNo = @version
            WHERE v.VersionNo = (SELECT MAX(VersionNo) FROM app.HouseholdAgreementVersion WHERE ResidentHouseholdKey = me.ResidentHouseholdKey)
              AND NOT EXISTS(SELECT 1 FROM app.HouseholdAgreementConfirm k WHERE k.HouseholdAgreementVersionKey = v.HouseholdAgreementVersionKey AND k.HouseholdMemberKey = o.HouseholdMemberKey)
            """, new { userKey, version }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<ChoreDoneRow>?> ChoresDoneAsync(long userKey, DateOnly weekStart, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        return (await c.QueryAsync<ChoreDoneRow>(new CommandDefinition("""
            SELECT d.ChoreCode, d.HouseholdMemberKey AS MemberKey
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdChoreDone d ON d.ResidentHouseholdKey = me.ResidentHouseholdKey AND d.WeekStart = @weekStart
            """, new { userKey, weekStart }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> MarkChoreDoneAsync(long userKey, string choreCode, DateOnly weekStart, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.HouseholdChoreDone(ResidentHouseholdKey, ChoreCode, WeekStart, HouseholdMemberKey)
            SELECT me.ResidentHouseholdKey, @choreCode, @weekStart, me.HouseholdMemberKey
            FROM app.fnResidentSelf(@userKey) s JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            WHERE NOT EXISTS(SELECT 1 FROM app.HouseholdChoreDone d WHERE d.ResidentHouseholdKey = me.ResidentHouseholdKey AND d.ChoreCode = @choreCode AND d.WeekStart = @weekStart)
            """, new { userKey, choreCode, weekStart }, cancellationToken: ct)) > 0;
    }
}
