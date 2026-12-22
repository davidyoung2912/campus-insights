using Dapper;

namespace CampusInsights.Api.Data;

public sealed record EventRow(Guid Id, string Kind, string Title, string Detail, string Place, DateOnly Date, int StartMinute, int Duration, int? Capacity, int Going, string? DietOffered, bool Mine, string? MyDiet);
public sealed record AnnouncementRow(Guid Id, string Category, string Title, string Body, DateOnly Posted, bool Pinned);
public sealed record BoardRow(Guid Id, string Category, string Title, string Body, string State, DateOnly Posted, bool Mine, bool Reported);
public sealed record ClubRow(Guid Id, string Code, string Name, string Blurb, string Meets, int Members, bool Mine);
public sealed record PackingClaimRow(string ItemCode, long MemberKey);
public sealed record BillRow(Guid Id, string Kind, decimal Amount, long PaidByKey, DateOnly Date);

public enum RsvpOutcome { Going, NoSuchEvent, Past, Full, TooMany }
public enum PostOutcome { Added, TooMany }
public enum PostReportOutcome { Reported, NoSuchPost, Already }
public enum ClubOutcome { Joined, NoSuchClub, Already, TooMany }
public enum ClaimOutcome { Claimed, Taken, NoHousehold }

/// <summary>
/// Community life (Campus Living CL10b). A resident reaches events, announcements, the board and clubs through their own property (found through <c>app.fnResidentSelf</c>) and the packing list
/// and bills through their own household member row, so nobody can name another property or household. A null read means the user is not a resident. Rows are addressed by public id.
/// </summary>
public interface ICommunityLifeStore
{
    Task<IReadOnlyList<EventRow>?> EventsAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<RsvpOutcome> RsvpAsync(long userKey, Guid id, string? diet, int maxUpcoming, DateOnly today, CancellationToken ct);
    Task<bool> CancelRsvpAsync(long userKey, Guid id, CancellationToken ct);
    Task<IReadOnlyList<string>> InterestsAsync(long userKey, CancellationToken ct);
    Task<bool> SetInterestsAsync(long userKey, IReadOnlyList<string> kinds, CancellationToken ct);

    Task<IReadOnlyList<AnnouncementRow>?> AnnouncementsAsync(long userKey, DateOnly today, CancellationToken ct);

    Task<IReadOnlyList<BoardRow>?> BoardAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<PostOutcome> AddPostAsync(long userKey, string category, string title, string body, int maxOpen, DateOnly today, CancellationToken ct);
    Task<bool> ResolvePostAsync(long userKey, Guid id, CancellationToken ct);
    Task<PostReportOutcome> ReportPostAsync(long userKey, Guid id, string reason, int holdAt, CancellationToken ct);
    /// <summary>Demonstration only: the property team approves the resident's own pending post.</summary>
    Task<bool> DemoApprovePostAsync(long userKey, Guid id, CancellationToken ct);

    Task<IReadOnlyList<ClubRow>?> ClubsAsync(long userKey, CancellationToken ct);
    Task<ClubOutcome> JoinClubAsync(long userKey, Guid id, int maxClubs, CancellationToken ct);
    Task<bool> LeaveClubAsync(long userKey, Guid id, CancellationToken ct);

    Task<IReadOnlyList<PackingClaimRow>?> ClaimsAsync(long userKey, CancellationToken ct);
    Task<ClaimOutcome> ClaimAsync(long userKey, string itemCode, CancellationToken ct);
    Task<bool> ReleaseAsync(long userKey, string itemCode, CancellationToken ct);

    Task<IReadOnlyList<BillRow>?> BillsAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<bool> AddBillAsync(long userKey, string kind, decimal amount, DateOnly date, CancellationToken ct);
    Task<bool> DeleteBillAsync(long userKey, Guid id, CancellationToken ct);
}

public sealed class DapperCommunityLifeStore(IDbConnectionFactory db) : ICommunityLifeStore
{
    private sealed class MeDb { public long Profile { get; set; } public long Property { get; set; } }
    private sealed class EvKeyDb { public long EventKey { get; set; } public DateOnly OnDate { get; set; } public int? Capacity { get; set; } public int SeedGoing { get; set; } }
    private sealed class MemberKeysDb { public long Member { get; set; } public long Household { get; set; } }
    private sealed class EventDb
    {
        public Guid PublicId { get; set; } public string KindCode { get; set; } = ""; public string Title { get; set; } = ""; public string DetailText { get; set; } = ""; public string PlaceText { get; set; } = "";
        public DateOnly OnDate { get; set; } public int StartMinute { get; set; } public int DurationMinutes { get; set; } public int? Capacity { get; set; } public int Going { get; set; } public string? DietOffered { get; set; }
        public bool Mine { get; set; } public string? MyDiet { get; set; }
    }
    private sealed class AnnDb { public Guid PublicId { get; set; } public string CategoryCode { get; set; } = ""; public string Title { get; set; } = ""; public string BodyText { get; set; } = ""; public DateOnly PostedOn { get; set; } public bool Pinned { get; set; } }
    private sealed class PostDb { public Guid PublicId { get; set; } public string CategoryCode { get; set; } = ""; public string Title { get; set; } = ""; public string BodyText { get; set; } = ""; public string StateCode { get; set; } = ""; public DateOnly PostedOn { get; set; } public bool Mine { get; set; } public bool Reported { get; set; } }
    private sealed class ClubDb { public Guid PublicId { get; set; } public string ClubCode { get; set; } = ""; public string Name { get; set; } = ""; public string Blurb { get; set; } = ""; public string MeetsText { get; set; } = ""; public int Members { get; set; } public bool Mine { get; set; } }
    private sealed class BillDb { public Guid PublicId { get; set; } public string KindCode { get; set; } = ""; public decimal Amount { get; set; } public long PaidByMemberKey { get; set; } public DateOnly BillOn { get; set; } }

    private static Task<MeDb?> MeAsync(System.Data.IDbConnection c, long userKey, System.Data.IDbTransaction? tx, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition("SELECT ResidentProfileKey AS Profile, PropertyKey AS Property FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));

    // ---- Events -------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<EventRow>?> EventsAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await MeAsync(c, userKey, null, ct);
        if (me is null) return null;
        return (await c.QueryAsync<EventDb>(new CommandDefinition("""
            SELECT e.PublicId, e.KindCode, e.Title, e.DetailText, e.PlaceText, d.OnDate, e.StartMinute, e.DurationMinutes, e.Capacity, e.DietOffered,
                   e.SeedGoing + (SELECT COUNT(*) FROM app.CommunityRsvp g WHERE g.CommunityEventKey = e.CommunityEventKey) AS Going,
                   CAST(CASE WHEN r.CommunityRsvpKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Mine, r.DietCodes AS MyDiet
            FROM app.CommunityEvent e
            CROSS APPLY(SELECT COALESCE(e.EventDate, DATEADD(DAY, e.OffsetDays, @today)) AS OnDate) d
            LEFT JOIN app.CommunityRsvp r ON r.CommunityEventKey = e.CommunityEventKey AND r.ResidentProfileKey = @profile
            WHERE e.PropertyKey = @property AND e.CancelledAtUtc IS NULL AND d.OnDate BETWEEN DATEADD(DAY, -@back, @today) AND DATEADD(DAY, @ahead, @today)
            ORDER BY d.OnDate, e.StartMinute, e.CommunityEventKey
            """, new { profile = me.Profile, me.Property, today, back = Domain.CommunityLifeParameters.EventLookbackDays, ahead = Domain.CommunityLifeParameters.EventWindowDays }, cancellationToken: ct)))
            .Select(e => new EventRow(e.PublicId, e.KindCode, e.Title, e.DetailText, e.PlaceText, e.OnDate, e.StartMinute, e.DurationMinutes, e.Capacity, e.Going, e.DietOffered, e.Mine, e.MyDiet)).ToList();
    }

    public async Task<RsvpOutcome> RsvpAsync(long userKey, Guid id, string? diet, int maxUpcoming, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var me = await MeAsync(c, userKey, tx, ct);
        if (me is null) return RsvpOutcome.NoSuchEvent;
        var ev = await c.QuerySingleOrDefaultAsync<EvKeyDb>(new CommandDefinition("""
            SELECT e.CommunityEventKey AS EventKey, COALESCE(e.EventDate, DATEADD(DAY, e.OffsetDays, @today)) AS OnDate, e.Capacity, e.SeedGoing
            FROM app.CommunityEvent e WITH (UPDLOCK, HOLDLOCK)
            WHERE e.PublicId = @id AND e.PropertyKey = @property AND e.CancelledAtUtc IS NULL
            """, new { id, me.Property, today }, tx, cancellationToken: ct));
        if (ev is null) return RsvpOutcome.NoSuchEvent;
        if (ev.OnDate < today) return RsvpOutcome.Past;
        var existing = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT CommunityRsvpKey FROM app.CommunityRsvp WHERE CommunityEventKey = @key AND ResidentProfileKey = @profile", new { key = ev.EventKey, profile = me.Profile }, tx, cancellationToken: ct));
        if (existing is not null)
        {
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.CommunityRsvp SET DietCodes = @diet WHERE CommunityRsvpKey = @existing", new { diet, existing }, tx, cancellationToken: ct));
            tx.Commit();
            return RsvpOutcome.Going;
        }
        var going = await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.CommunityRsvp WHERE CommunityEventKey = @key", new { key = ev.EventKey }, tx, cancellationToken: ct));
        if (ev.Capacity is { } cap && ev.SeedGoing + going >= cap) return RsvpOutcome.Full;
        var upcoming = await c.QuerySingleAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.CommunityRsvp r JOIN app.CommunityEvent e ON e.CommunityEventKey = r.CommunityEventKey
            WHERE r.ResidentProfileKey = @profile AND e.CancelledAtUtc IS NULL AND COALESCE(e.EventDate, DATEADD(DAY, e.OffsetDays, @today)) >= @today
            """, new { profile = me.Profile, today }, tx, cancellationToken: ct));
        if (upcoming >= maxUpcoming) return RsvpOutcome.TooMany;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.CommunityRsvp(CommunityEventKey, ResidentProfileKey, DietCodes) VALUES(@key, @profile, @diet)", new { key = ev.EventKey, profile = me.Profile, diet }, tx, cancellationToken: ct));
        tx.Commit();
        return RsvpOutcome.Going;
    }

    public async Task<bool> CancelRsvpAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            DELETE r FROM app.CommunityRsvp r
            JOIN app.CommunityEvent e ON e.CommunityEventKey = r.CommunityEventKey
            JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = r.ResidentProfileKey AND s.PropertyKey = e.PropertyKey
            WHERE e.PublicId = @id
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    // ---- Announcements ------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<AnnouncementRow>?> AnnouncementsAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await MeAsync(c, userKey, null, ct);
        if (me is null) return null;
        return (await c.QueryAsync<AnnDb>(new CommandDefinition("""
            SELECT PublicId, CategoryCode, Title, BodyText, COALESCE(PostedDate, DATEADD(DAY, OffsetDays, @today)) AS PostedOn, Pinned
            FROM app.PropertyAnnouncement WHERE PropertyKey = @property
            ORDER BY Pinned DESC, COALESCE(PostedDate, DATEADD(DAY, OffsetDays, @today)) DESC, PropertyAnnouncementKey DESC
            """, new { me.Property, today }, cancellationToken: ct))).Select(a => new AnnouncementRow(a.PublicId, a.CategoryCode, a.Title, a.BodyText, a.PostedOn, a.Pinned)).ToList();
    }

    // ---- Board --------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<BoardRow>?> BoardAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await MeAsync(c, userKey, null, ct);
        if (me is null) return null;
        return (await c.QueryAsync<PostDb>(new CommandDefinition("""
            SELECT p.PublicId, p.CategoryCode, p.Title, p.BodyText, p.StateCode, COALESCE(p.PostedDate, DATEADD(DAY, p.OffsetDays, @today)) AS PostedOn,
                   CAST(CASE WHEN p.AuthorProfileKey = @profile THEN 1 ELSE 0 END AS BIT) AS Mine,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM app.BoardReport r WHERE r.BoardPostKey = p.BoardPostKey AND r.ResidentProfileKey = @profile) THEN 1 ELSE 0 END AS BIT) AS Reported
            FROM app.BoardPost p
            WHERE p.PropertyKey = @property AND (p.StateCode IN (N'PUBLISHED', N'RESOLVED') OR p.AuthorProfileKey = @profile)
            ORDER BY COALESCE(p.PostedDate, DATEADD(DAY, p.OffsetDays, @today)) DESC, p.BoardPostKey DESC
            """, new { profile = me.Profile, me.Property, today }, cancellationToken: ct)))
            .Select(p => new BoardRow(p.PublicId, p.CategoryCode, p.Title, p.BodyText, p.StateCode, p.PostedOn, p.Mine, p.Reported)).ToList();
    }

    public async Task<PostOutcome> AddPostAsync(long userKey, string category, string title, string body, int maxOpen, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var me = await MeAsync(c, userKey, tx, ct);
        if (me is null) return PostOutcome.TooMany;
        var open = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.BoardPost WITH (UPDLOCK, HOLDLOCK) WHERE AuthorProfileKey = @profile AND StateCode IN (N'PENDING', N'PUBLISHED', N'HELD')", new { profile = me.Profile }, tx, cancellationToken: ct));
        if (open >= maxOpen) return PostOutcome.TooMany;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.BoardPost(PropertyKey, AuthorProfileKey, CategoryCode, Title, BodyText, StateCode, PostedDate) VALUES(@property, @profile, @category, @title, @body, N'PENDING', @today)
            """, new { me.Property, profile = me.Profile, category, title, body, today }, tx, cancellationToken: ct));
        tx.Commit();
        return PostOutcome.Added;
    }

    public async Task<bool> ResolvePostAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE p SET StateCode = N'RESOLVED', ResolvedAtUtc = SYSUTCDATETIME()
            FROM app.BoardPost p JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = p.AuthorProfileKey
            WHERE p.PublicId = @id AND p.StateCode = N'PUBLISHED'
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    public async Task<PostReportOutcome> ReportPostAsync(long userKey, Guid id, string reason, int holdAt, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var me = await MeAsync(c, userKey, tx, ct);
        if (me is null) return PostReportOutcome.NoSuchPost;
        var post = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT BoardPostKey FROM app.BoardPost WITH (UPDLOCK, HOLDLOCK)
            WHERE PublicId = @id AND PropertyKey = @property AND StateCode = N'PUBLISHED' AND (AuthorProfileKey IS NULL OR AuthorProfileKey <> @profile)
            """, new { id, me.Property, profile = me.Profile }, tx, cancellationToken: ct));
        if (post is null) return PostReportOutcome.NoSuchPost;
        var again = await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.BoardReport WHERE BoardPostKey = @post AND ResidentProfileKey = @profile", new { post, profile = me.Profile }, tx, cancellationToken: ct));
        if (again > 0) return PostReportOutcome.Already;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.BoardReport(BoardPostKey, ResidentProfileKey, ReasonCode) VALUES(@post, @profile, @reason)", new { post, profile = me.Profile, reason }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.BoardPost SET StateCode = N'HELD' WHERE BoardPostKey = @post AND (SELECT COUNT(*) FROM app.BoardReport WHERE BoardPostKey = @post) >= @holdAt
            """, new { post, holdAt }, tx, cancellationToken: ct));
        tx.Commit();
        return PostReportOutcome.Reported;
    }

    public async Task<bool> DemoApprovePostAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE p SET StateCode = N'PUBLISHED'
            FROM app.BoardPost p JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = p.AuthorProfileKey
            WHERE p.PublicId = @id AND p.StateCode = N'PENDING'
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    // ---- Clubs --------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ClubRow>?> ClubsAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await MeAsync(c, userKey, null, ct);
        if (me is null) return null;
        return (await c.QueryAsync<ClubDb>(new CommandDefinition("""
            SELECT k.PublicId, k.ClubCode, k.Name, k.Blurb, k.MeetsText,
                   k.SeedMembers + (SELECT COUNT(*) FROM app.ClubMember m WHERE m.ClubKey = k.ClubKey) AS Members,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM app.ClubMember m WHERE m.ClubKey = k.ClubKey AND m.ResidentProfileKey = @profile) THEN 1 ELSE 0 END AS BIT) AS Mine
            FROM app.Club k WHERE k.PropertyKey = @property ORDER BY k.Name
            """, new { profile = me.Profile, me.Property }, cancellationToken: ct)))
            .Select(k => new ClubRow(k.PublicId, k.ClubCode, k.Name, k.Blurb, k.MeetsText, k.Members, k.Mine)).ToList();
    }

    public async Task<ClubOutcome> JoinClubAsync(long userKey, Guid id, int maxClubs, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var me = await MeAsync(c, userKey, tx, ct);
        if (me is null) return ClubOutcome.NoSuchClub;
        var club = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ClubKey FROM app.Club WHERE PublicId = @id AND PropertyKey = @property", new { id, me.Property }, tx, cancellationToken: ct));
        if (club is null) return ClubOutcome.NoSuchClub;
        var joined = await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ClubMember WITH (UPDLOCK, HOLDLOCK) WHERE ResidentProfileKey = @profile", new { profile = me.Profile }, tx, cancellationToken: ct));
        var already = await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ClubMember WHERE ClubKey = @club AND ResidentProfileKey = @profile", new { club, profile = me.Profile }, tx, cancellationToken: ct));
        if (already > 0) return ClubOutcome.Already;
        if (joined >= maxClubs) return ClubOutcome.TooMany;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ClubMember(ClubKey, ResidentProfileKey) VALUES(@club, @profile)", new { club, profile = me.Profile }, tx, cancellationToken: ct));
        tx.Commit();
        return ClubOutcome.Joined;
    }

    public async Task<bool> LeaveClubAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            DELETE m FROM app.ClubMember m JOIN app.Club k ON k.ClubKey = m.ClubKey
            JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = m.ResidentProfileKey AND s.PropertyKey = k.PropertyKey
            WHERE k.PublicId = @id
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    // ---- Packing ------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<PackingClaimRow>?> ClaimsAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await MeAsync(c, userKey, null, ct);
        if (me is null) return null;
        return (await c.QueryAsync<PackingClaimRow>(new CommandDefinition("""
            SELECT k.ItemCode, k.HouseholdMemberKey AS MemberKey
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdPackingClaim k ON k.ResidentHouseholdKey = me.ResidentHouseholdKey
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<ClaimOutcome> ClaimAsync(long userKey, string itemCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var me = await c.QuerySingleOrDefaultAsync<MemberKeysDb>(new CommandDefinition("""
            SELECT me.HouseholdMemberKey AS Member, me.ResidentHouseholdKey AS Household FROM app.fnResidentSelf(@userKey) s JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey }, tx, cancellationToken: ct));
        if (me is null) return ClaimOutcome.NoHousehold;
        var taken = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.HouseholdPackingClaim WITH (UPDLOCK, HOLDLOCK) WHERE ResidentHouseholdKey = @h AND ItemCode = @itemCode", new { h = me.Household, itemCode }, tx, cancellationToken: ct));
        if (taken > 0) return ClaimOutcome.Taken;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.HouseholdPackingClaim(ResidentHouseholdKey, ItemCode, HouseholdMemberKey) VALUES(@h, @itemCode, @m)", new { h = me.Household, itemCode, m = me.Member }, tx, cancellationToken: ct));
        tx.Commit();
        return ClaimOutcome.Claimed;
    }

    public async Task<bool> ReleaseAsync(long userKey, string itemCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            DELETE k FROM app.HouseholdPackingClaim k
            JOIN app.HouseholdMember me ON me.HouseholdMemberKey = k.HouseholdMemberKey
            JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = me.ResidentProfileKey
            WHERE k.ItemCode = @itemCode
            """, new { userKey, itemCode }, cancellationToken: ct)) > 0;
    }

    // ---- Bills --------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<BillRow>?> BillsAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await MeAsync(c, userKey, null, ct);
        if (me is null) return null;
        return (await c.QueryAsync<BillDb>(new CommandDefinition("""
            SELECT b.PublicId, b.KindCode, b.Amount, b.PaidByMemberKey, COALESCE(b.BillDate, DATEADD(DAY, b.OffsetDays, @today)) AS BillOn
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            JOIN app.HouseholdBill b ON b.ResidentHouseholdKey = me.ResidentHouseholdKey
            ORDER BY COALESCE(b.BillDate, DATEADD(DAY, b.OffsetDays, @today)), b.HouseholdBillKey
            """, new { userKey, today }, cancellationToken: ct))).Select(b => new BillRow(b.PublicId, b.KindCode, b.Amount, b.PaidByMemberKey, b.BillOn)).ToList();
    }

    public async Task<bool> AddBillAsync(long userKey, string kind, decimal amount, DateOnly date, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.HouseholdBill(ResidentHouseholdKey, KindCode, Amount, PaidByMemberKey, BillDate)
            SELECT me.ResidentHouseholdKey, @kind, @amount, me.HouseholdMemberKey, @date
            FROM app.fnResidentSelf(@userKey) s JOIN app.HouseholdMember me ON me.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey, kind, amount, date }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> DeleteBillAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            DELETE b FROM app.HouseholdBill b
            JOIN app.HouseholdMember me ON me.HouseholdMemberKey = b.PaidByMemberKey
            JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = me.ResidentProfileKey
            WHERE b.PublicId = @id
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<string>> InterestsAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT i.KindCode FROM app.ResidentEventInterest i JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = i.ResidentProfileKey ORDER BY i.KindCode
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> SetInterestsAsync(long userKey, IReadOnlyList<string> kinds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (profile is null) return false;
        await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ResidentEventInterest WHERE ResidentProfileKey = @profile", new { profile }, tx, cancellationToken: ct));
        foreach (var kind in kinds)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ResidentEventInterest(ResidentProfileKey, KindCode) VALUES(@profile, @kind)", new { profile, kind }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
