using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ShareRow
{
    public long ShareKey { get; set; }
    public Guid PublicId { get; set; }
    public string SupporterEmail { get; set; } = "";
    public long OwnerUserKey { get; set; }
    public string OwnerName { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public bool IncludeNotes { get; set; }
    public bool IncludePlanLinks { get; set; }
    public bool AllowCallbackLink { get; set; }
    public string? TourNotes { get; set; }
    public DateTime? FamilyConfirmedAtUtc { get; set; }
    public int? Attendees { get; set; }
    public string? ArrivalCode { get; set; }
    public string? AccessNeedCode { get; set; }
    public bool LeaseSigned { get; set; }
    public Guid? TourPropertyId { get; set; }
    public string? TourPropertyName { get; set; }
    public DateTime? TourDate { get; set; }
    public TimeSpan? TourStart { get; set; }
    public string? TourStatus { get; set; }
    public string? TourHost { get; set; }
    public int? TourParty { get; set; }
}

public sealed class SharePlaceRow
{
    public long ShareKey { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string? LabelText { get; set; }
    public string? NoteText { get; set; }
}

public sealed record ShareAccessRow(long ShareKey, DateTime AccessedOn);
public sealed record CallbackRow(Guid PublicId, string PropertyName, string TopicCode, string? NoteText, string PreferenceCode, bool Linked, DateTime CreatedAtUtc);
public sealed record PreferenceRow(string CategoriesText, string ChannelCode, DateTime ChangedAtUtc);
public sealed record MoveInGuideRow(string ArrivalText, string ParkingText, string LoadingText, string ServicesText, DateTime ReviewedOn);
public sealed record NewShare(long OwnerUserKey, Guid PublicId, string Email, DateTime CreatedAtUtc, DateTime ExpiresAtUtc, bool IncludeNotes, bool IncludePlanLinks, bool AllowCallbackLink, Guid? TourReference, string OwnerEmail, string? TourNotes, IReadOnlyList<Guid> PropertyIds);
public enum ShareInsert { Added, TooMany, NotFound }

/// <summary>
/// Campus Leasing family sharing (LSG12). A share is read by its owner (the person's key) or by the supporter whose account address it names; every call is keyed by one of the two, never by a request value alone.
/// </summary>
public interface ILeasingSupportStore
{
    Task<IReadOnlyList<ShareRow>> OwnedAsync(long ownerKey, CancellationToken ct);
    /// <summary>Shares addressed to this address that are neither stopped nor expired.</summary>
    Task<IReadOnlyList<ShareRow>> ReceivedAsync(string email, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<SharePlaceRow>> PlacesAsync(IReadOnlyList<long> shareKeys, CancellationToken ct);
    Task<IReadOnlyList<ShareAccessRow>> AccessAsync(IReadOnlyList<long> shareKeys, CancellationToken ct);
    /// <summary>At most one row per share and day.</summary>
    Task RecordAccessAsync(IReadOnlyList<long> shareKeys, DateTime today, CancellationToken ct);
    Task<ShareInsert> AddAsync(NewShare share, int maxActive, CancellationToken ct);
    Task<bool> SetNotesAsync(long ownerKey, Guid shareId, string? notes, CancellationToken ct);
    Task<bool> RevokeAsync(long ownerKey, Guid shareId, DateTime nowUtc, CancellationToken ct);
    Task RevokeAllAsync(long ownerKey, DateTime nowUtc, CancellationToken ct);
    Task<bool> ConfirmFamilyAsync(long ownerKey, Guid shareId, DateTime nowUtc, CancellationToken ct);
    Task<bool> SavePartyAsync(string email, Guid shareId, int attendees, string? arrival, string? accessNeed, DateTime nowUtc, CancellationToken ct);
    /// <summary>Callbacks a supporter made.</summary>
    Task<IReadOnlyList<CallbackRow>> CallbacksByRequesterAsync(long userKey, CancellationToken ct);
    /// <summary>Callbacks linked to one of the owner's shares.</summary>
    Task<IReadOnlyList<CallbackRow>> CallbacksForOwnerAsync(long ownerKey, CancellationToken ct);
    /// <summary>False when the day's limit is reached. The link is kept only for an active share to this address that permits it.</summary>
    Task<bool> AddCallbackAsync(long userKey, string email, Guid id, long propertyKey, string topic, string? note, string preference, string? phone, Guid? linkShareId, DateTime nowUtc, int dailyCap, CancellationToken ct);
    Task<IReadOnlyList<PreferenceRow>> PreferencesAsync(long userKey, CancellationToken ct);
    Task SavePreferencesAsync(long userKey, string categories, string channel, DateTime nowUtc, CancellationToken ct);
    Task<MoveInGuideRow?> MoveInGuideAsync(long propertyKey, CancellationToken ct);
}

public sealed class DapperLeasingSupportStore(IDbConnectionFactory db) : ILeasingSupportStore
{
    private const string ShareSelect = """
        SELECT s.LeasingShareKey AS ShareKey, s.PublicId, s.SupporterEmail, s.OwnerUserKey, u.DisplayName AS OwnerName, s.CreatedAtUtc, s.ExpiresAtUtc, s.RevokedAtUtc, s.IncludeNotes, s.IncludePlanLinks,
               s.AllowCallbackLink, s.TourNotes, s.FamilyConfirmedAtUtc, s.Attendees, s.ArrivalCode, s.AccessNeedCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingLivingInvitation i WHERE i.AppUserKey = s.OwnerUserKey) THEN 1 ELSE 0 END AS BIT) AS LeaseSigned,
               p.PublicId AS TourPropertyId, p.PropertyName AS TourPropertyName, t.SlotDate AS TourDate, t.SlotTime AS TourStart, t.StatusCode AS TourStatus, t.HostName AS TourHost, CAST(t.PartySize AS INT) AS TourParty
        FROM app.LeasingShare s
        JOIN app.AppUser u ON u.AppUserKey = s.OwnerUserKey
        LEFT JOIN app.LeasingTourBooking t ON t.LeasingTourBookingKey = s.LeasingTourBookingKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
        """;

    private const string CallbackSelect = """
        SELECT c.PublicId, p.PropertyName, c.TopicCode, c.NoteText, c.PreferenceCode, CAST(CASE WHEN c.LeasingShareKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Linked, c.CreatedAtUtc
        FROM app.LeasingCallback c JOIN dw.DimProperty p ON p.PropertyKey = c.PropertyKey
        """;

    private async Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
    }

    private async Task<int> ExecuteAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public Task<IReadOnlyList<ShareRow>> OwnedAsync(long ownerKey, CancellationToken ct) =>
        QueryAsync<ShareRow>(ShareSelect + " WHERE s.OwnerUserKey = @ownerKey ORDER BY s.CreatedAtUtc DESC, s.LeasingShareKey DESC", new { ownerKey }, ct);

    public Task<IReadOnlyList<ShareRow>> ReceivedAsync(string email, DateTime nowUtc, CancellationToken ct) =>
        QueryAsync<ShareRow>(ShareSelect + " WHERE s.SupporterEmail = @email AND s.RevokedAtUtc IS NULL AND s.ExpiresAtUtc > @nowUtc ORDER BY s.CreatedAtUtc DESC, s.LeasingShareKey DESC", new { email, nowUtc }, ct);

    public async Task<IReadOnlyList<SharePlaceRow>> PlacesAsync(IReadOnlyList<long> shareKeys, CancellationToken ct) =>
        shareKeys.Count == 0 ? [] : await QueryAsync<SharePlaceRow>("""
            SELECT sp.LeasingShareKey AS ShareKey, p.PublicId AS PropertyId, p.PropertyName, saved.LabelText, saved.NoteText
            FROM app.LeasingShareProperty sp
            JOIN app.LeasingShare s ON s.LeasingShareKey = sp.LeasingShareKey
            JOIN dw.DimProperty p ON p.PropertyKey = sp.PropertyKey
            LEFT JOIN app.LeasingSavedPlace saved ON saved.AppUserKey = s.OwnerUserKey AND saved.PropertyKey = sp.PropertyKey
            WHERE sp.LeasingShareKey IN @shareKeys ORDER BY sp.LeasingSharePropertyKey
            """, new { shareKeys }, ct);

    public async Task<IReadOnlyList<ShareAccessRow>> AccessAsync(IReadOnlyList<long> shareKeys, CancellationToken ct) =>
        shareKeys.Count == 0 ? [] : await QueryAsync<ShareAccessRow>(
            "SELECT LeasingShareKey AS ShareKey, CAST(AccessedOn AS DATETIME2(0)) AS AccessedOn FROM app.LeasingShareAccess WHERE LeasingShareKey IN @shareKeys ORDER BY AccessedOn DESC", new { shareKeys }, ct);

    public async Task RecordAccessAsync(IReadOnlyList<long> shareKeys, DateTime today, CancellationToken ct)
    {
        if (shareKeys.Count == 0) return;
        await ExecuteAsync("""
            INSERT INTO app.LeasingShareAccess(LeasingShareKey, AccessedOn)
            SELECT s.LeasingShareKey, @today FROM app.LeasingShare s
            WHERE s.LeasingShareKey IN @shareKeys AND NOT EXISTS (SELECT 1 FROM app.LeasingShareAccess a WITH (UPDLOCK, HOLDLOCK) WHERE a.LeasingShareKey = s.LeasingShareKey AND a.AccessedOn = @today)
            """, new { shareKeys, today }, ct);
    }

    public async Task<ShareInsert> AddAsync(NewShare n, int maxActive, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var active = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingShare WITH (UPDLOCK, HOLDLOCK) WHERE OwnerUserKey = @OwnerUserKey AND RevokedAtUtc IS NULL AND ExpiresAtUtc > @CreatedAtUtc", n, tx, cancellationToken: ct));
        if (active >= maxActive) { await tx.RollbackAsync(ct); return ShareInsert.TooMany; }
        long? tour = null;
        if (n.TourReference is { } reference)
        {
            // Only a tour booked with the owner's own address may be shared.
            tour = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                "SELECT LeasingTourBookingKey FROM app.LeasingTourBooking WHERE PublicId = @reference AND Email = @OwnerEmail", new { reference, n.OwnerEmail }, tx, cancellationToken: ct));
            if (tour is null) { await tx.RollbackAsync(ct); return ShareInsert.NotFound; }
        }
        var key = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO app.LeasingShare(PublicId, OwnerUserKey, SupporterEmail, CreatedAtUtc, ExpiresAtUtc, IncludeNotes, IncludePlanLinks, AllowCallbackLink, LeasingTourBookingKey, TourNotes)
            VALUES (@PublicId, @OwnerUserKey, @Email, @CreatedAtUtc, @ExpiresAtUtc, @IncludeNotes, @IncludePlanLinks, @AllowCallbackLink, @tour, @TourNotes);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """, new { n.PublicId, n.OwnerUserKey, n.Email, n.CreatedAtUtc, n.ExpiresAtUtc, n.IncludeNotes, n.IncludePlanLinks, n.AllowCallbackLink, tour, n.TourNotes }, tx, cancellationToken: ct));
        foreach (var propertyId in n.PropertyIds)
        {
            var added = await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO app.LeasingShareProperty(LeasingShareKey, PropertyKey)
                SELECT @key, saved.PropertyKey FROM app.LeasingSavedPlace saved JOIN dw.DimProperty p ON p.PropertyKey = saved.PropertyKey
                WHERE saved.AppUserKey = @OwnerUserKey AND p.PublicId = @propertyId
                """, new { key, n.OwnerUserKey, propertyId }, tx, cancellationToken: ct));
            if (added == 0) { await tx.RollbackAsync(ct); return ShareInsert.NotFound; }
        }
        await tx.CommitAsync(ct);
        return ShareInsert.Added;
    }

    public async Task<bool> SetNotesAsync(long ownerKey, Guid shareId, string? notes, CancellationToken ct) =>
        await ExecuteAsync("UPDATE app.LeasingShare SET TourNotes = @notes WHERE OwnerUserKey = @ownerKey AND PublicId = @shareId AND RevokedAtUtc IS NULL", new { ownerKey, shareId, notes }, ct) > 0;

    public async Task<bool> RevokeAsync(long ownerKey, Guid shareId, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync("UPDATE app.LeasingShare SET RevokedAtUtc = COALESCE(RevokedAtUtc, @nowUtc) WHERE OwnerUserKey = @ownerKey AND PublicId = @shareId", new { ownerKey, shareId, nowUtc }, ct) > 0;

    public async Task RevokeAllAsync(long ownerKey, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync("UPDATE app.LeasingShare SET RevokedAtUtc = @nowUtc WHERE OwnerUserKey = @ownerKey AND RevokedAtUtc IS NULL", new { ownerKey, nowUtc }, ct);

    public async Task<bool> ConfirmFamilyAsync(long ownerKey, Guid shareId, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync("UPDATE app.LeasingShare SET FamilyConfirmedAtUtc = COALESCE(FamilyConfirmedAtUtc, @nowUtc) WHERE OwnerUserKey = @ownerKey AND PublicId = @shareId AND RevokedAtUtc IS NULL AND ExpiresAtUtc > @nowUtc", new { ownerKey, shareId, nowUtc }, ct) > 0;

    public async Task<bool> SavePartyAsync(string email, Guid shareId, int attendees, string? arrival, string? accessNeed, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync("""
            UPDATE app.LeasingShare SET Attendees = @attendees, ArrivalCode = @arrival, AccessNeedCode = @accessNeed
            WHERE PublicId = @shareId AND SupporterEmail = @email AND RevokedAtUtc IS NULL AND ExpiresAtUtc > @nowUtc AND LeasingTourBookingKey IS NOT NULL
            """, new { email, shareId, attendees, arrival, accessNeed, nowUtc }, ct) > 0;

    public Task<IReadOnlyList<CallbackRow>> CallbacksByRequesterAsync(long userKey, CancellationToken ct) =>
        QueryAsync<CallbackRow>(CallbackSelect + " WHERE c.RequesterUserKey = @userKey ORDER BY c.CreatedAtUtc DESC", new { userKey }, ct);

    public Task<IReadOnlyList<CallbackRow>> CallbacksForOwnerAsync(long ownerKey, CancellationToken ct) =>
        QueryAsync<CallbackRow>(CallbackSelect + " JOIN app.LeasingShare s ON s.LeasingShareKey = c.LeasingShareKey WHERE s.OwnerUserKey = @ownerKey ORDER BY c.CreatedAtUtc DESC", new { ownerKey }, ct);

    public async Task<bool> AddCallbackAsync(long userKey, string email, Guid id, long propertyKey, string topic, string? note, string preference, string? phone, Guid? linkShareId, DateTime nowUtc, int dailyCap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var made = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingCallback WITH (UPDLOCK, HOLDLOCK) WHERE RequesterUserKey = @userKey AND CreatedAtUtc >= @since", new { userKey, since = nowUtc.AddHours(-24) }, tx, cancellationToken: ct));
        if (made >= dailyCap) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingCallback(PublicId, RequesterUserKey, PropertyKey, TopicCode, NoteText, PreferenceCode, PhoneText, LeasingShareKey, CreatedAtUtc)
            VALUES (@id, @userKey, @propertyKey, @topic, @note, @preference, @phone,
                (SELECT LeasingShareKey FROM app.LeasingShare WHERE PublicId = @linkShareId AND SupporterEmail = @email AND AllowCallbackLink = 1 AND RevokedAtUtc IS NULL AND ExpiresAtUtc > @nowUtc), @nowUtc)
            """, new { id, userKey, email, propertyKey, topic, note, preference, phone, linkShareId, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public Task<IReadOnlyList<PreferenceRow>> PreferencesAsync(long userKey, CancellationToken ct) =>
        QueryAsync<PreferenceRow>("SELECT TOP (10) CategoriesText, ChannelCode, ChangedAtUtc FROM app.LeasingSupporterPreference WHERE AppUserKey = @userKey ORDER BY ChangedAtUtc DESC, LeasingSupporterPreferenceKey DESC", new { userKey }, ct);

    public Task SavePreferencesAsync(long userKey, string categories, string channel, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("INSERT INTO app.LeasingSupporterPreference(AppUserKey, CategoriesText, ChannelCode, ChangedAtUtc) VALUES (@userKey, @categories, @channel, @nowUtc)", new { userKey, categories, channel, nowUtc }, ct);

    public async Task<MoveInGuideRow?> MoveInGuideAsync(long propertyKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<MoveInGuideRow>(new CommandDefinition(
            "SELECT ArrivalText, ParkingText, LoadingText, ServicesText, CAST(ReviewedOn AS DATETIME2(0)) AS ReviewedOn FROM app.LeasingMoveInGuide WHERE PropertyKey = @propertyKey", new { propertyKey }, cancellationToken: ct));
    }
}
