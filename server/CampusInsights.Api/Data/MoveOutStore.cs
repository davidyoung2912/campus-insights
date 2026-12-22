using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record MoveOutBookingRow(string KindCode, int DaysBeforeEnd, int StartMinute);
public sealed record MoveOutTakenRow(string KindCode, int DaysBeforeEnd, int StartMinute, int Count);
public sealed record DepositLineRow(Guid TouchpointId, string Label, decimal Amount, string Explanation, string EvidenceCode, string Status, string? MoveInCondition, string? MoveInNote, string? MoveInPhotoCode);
public sealed record DepositRow(decimal HeldAmount, string? ForwardLine, string? ForwardCity, string? ForwardState, string? ForwardZip, int? PulseScore, bool? AlumniUpdates);

/// <summary>Everything the move-out pages read. <see cref="Taken"/> counts other residents' bookings at the same property, by day-before-lease-end.</summary>
public sealed record MoveOutRead(DateOnly LeaseEnd, bool IsDemo, bool KeysReturned, bool Refunded, IReadOnlyList<string> Checks, IReadOnlyList<MoveOutBookingRow> Bookings,
    IReadOnlyList<MoveOutTakenRow> Taken, DepositRow? Deposit, IReadOnlyList<DepositLineRow> Lines);

public sealed record TurnMoveOutRow(string UnitCode, DateOnly LeaseEnd, int? InspectionDaysBefore, int? KeysDaysBefore, bool KeysReturned);

/// <summary>Move-out data for the signed-in resident, found through app.fnResidentSelf, and the unit-level list the property team sees.</summary>
public interface IMoveOutStore
{
    Task<MoveOutRead?> ReadAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<bool> SetCheckAsync(long userKey, string itemCode, bool done, CancellationToken ct);

    /// <summary>Books or moves the resident's time, in one transaction. False when the time already has its limit of other residents.</summary>
    Task<bool> BookAsync(long userKey, string kind, int daysBeforeEnd, int startMinute, int limit, CancellationToken ct);

    Task<bool> SetForwardingAsync(long userKey, string line, string city, string state, string zip, CancellationToken ct);
    Task<bool> SetPulseAsync(long userKey, int score, bool alumniUpdates, CancellationToken ct);

    /// <summary>Residents of a property the caller may see who have booked a time or returned keys; null when the property is not theirs.</summary>
    Task<IReadOnlyList<TurnMoveOutRow>?> ForPropertyAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, CancellationToken ct);
}

public sealed class DapperMoveOutStore(IDbConnectionFactory db) : IMoveOutStore
{
    private sealed class SelfDb
    {
        public long Profile { get; set; }
        public long PropertyKey { get; set; }
        public bool IsDemo { get; set; }
        public DateOnly LeaseEnd { get; set; }
        public bool KeysReturned { get; set; }
        public bool Refunded { get; set; }
    }

    // A milestone counts once its day is today or earlier, as LivingStageRules.Reached reads it.
    private static string Reached(string code, string profile) =>
        $"CAST(CASE WHEN EXISTS(SELECT 1 FROM app.ResidentMilestone m WHERE m.ResidentProfileKey = {profile} AND m.MilestoneCode = N'{code}' AND COALESCE(m.MilestoneDate, DATEADD(DAY, m.OffsetDays, @today)) <= @today) THEN 1 ELSE 0 END AS BIT)";

    private static readonly string SelfSql = $"""
        SELECT s.ResidentProfileKey AS Profile, s.PropertyKey, rp.IsDemo, COALESCE(rp.LeaseEndDate, DATEADD(DAY, rp.LeaseEndOffsetDays, @today)) AS LeaseEnd,
               {Reached(LivingMilestones.KeysReturned, "s.ResidentProfileKey")} AS KeysReturned, {Reached(LivingMilestones.DepositSettled, "s.ResidentProfileKey")} AS Refunded
        FROM app.fnResidentSelf(@userKey) s JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = s.ResidentProfileKey
        """;

    // Dates are read through a class with properties, as the other stores do.
    private sealed class TurnDb
    {
        public string UnitCode { get; set; } = "";
        public DateOnly LeaseEnd { get; set; }
        public int? InspectionDaysBefore { get; set; }
        public int? KeysDaysBefore { get; set; }
        public bool KeysReturned { get; set; }
    }

    public async Task<MoveOutRead?> ReadAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<SelfDb>(new CommandDefinition(SelfSql, new { userKey, today }, cancellationToken: ct));
        if (me is null) return null;
        var p = new { profile = me.Profile, property = me.PropertyKey };
        var checks = (await c.QueryAsync<string>(new CommandDefinition("SELECT ItemCode FROM app.ResidentMoveOutCheck WHERE ResidentProfileKey = @profile", p, cancellationToken: ct))).ToList();
        var bookings = (await c.QueryAsync<MoveOutBookingRow>(new CommandDefinition(
            "SELECT KindCode, DaysBeforeEnd, StartMinute FROM app.ResidentMoveOutBooking WHERE ResidentProfileKey = @profile", p, cancellationToken: ct))).ToList();
        var taken = (await c.QueryAsync<MoveOutTakenRow>(new CommandDefinition("""
            SELECT b.KindCode, b.DaysBeforeEnd, b.StartMinute, COUNT(*) AS [Count]
            FROM app.ResidentMoveOutBooking b
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = b.ResidentProfileKey
            JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
            WHERE a.PropertyKey = @property AND b.ResidentProfileKey <> @profile
            GROUP BY b.KindCode, b.DaysBeforeEnd, b.StartMinute
            """, p, cancellationToken: ct))).ToList();
        var deposit = await c.QuerySingleOrDefaultAsync<DepositRow?>(new CommandDefinition("""
            SELECT HeldAmount, ForwardLine, ForwardCity, ForwardState, ForwardZip, CAST(PulseScore AS INT) AS PulseScore, AlumniUpdates
            FROM app.ResidentDeposit WHERE ResidentProfileKey = @profile
            """, p, cancellationToken: ct));
        var lines = (await c.QueryAsync<DepositLineRow>(new CommandDefinition("""
            SELECT t.PublicId AS TouchpointId, l.LabelText AS Label, l.Amount, l.ExplanationText AS Explanation, l.EvidenceCode, t.StatusCode AS Status,
                   i.ConditionCode AS MoveInCondition, i.NoteText AS MoveInNote, i.PhotoCode AS MoveInPhotoCode
            FROM app.ResidentDepositLine l
            JOIN app.ResidentTouchpoint t ON t.ResidentTouchpointKey = l.ResidentTouchpointKey
            LEFT JOIN app.ResidentInspection i ON i.ResidentProfileKey = l.ResidentProfileKey AND i.AreaCode = l.AreaCode
            WHERE l.ResidentProfileKey = @profile
            ORDER BY l.ResidentDepositLineKey
            """, p, cancellationToken: ct))).ToList();
        return new MoveOutRead(me.LeaseEnd, me.IsDemo, me.KeysReturned, me.Refunded, checks, bookings, taken, deposit, lines);
    }

    private static async Task<long?> ProfileAsync(System.Data.Common.DbConnection c, long userKey, System.Data.Common.DbTransaction? tx, CancellationToken ct) =>
        await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));

    public async Task<bool> SetCheckAsync(long userKey, string itemCode, bool done, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ProfileAsync(c, userKey, null, ct) is not { } profile) return false;
        await c.ExecuteAsync(new CommandDefinition(done
            ? """
              INSERT INTO app.ResidentMoveOutCheck(ResidentProfileKey, ItemCode)
              SELECT @profile, @itemCode WHERE NOT EXISTS(SELECT 1 FROM app.ResidentMoveOutCheck WITH (UPDLOCK, HOLDLOCK) WHERE ResidentProfileKey = @profile AND ItemCode = @itemCode)
              """
            : "DELETE FROM app.ResidentMoveOutCheck WHERE ResidentProfileKey = @profile AND ItemCode = @itemCode", new { profile, itemCode }, cancellationToken: ct));
        return true;
    }

    public async Task<bool> BookAsync(long userKey, string kind, int daysBeforeEnd, int startMinute, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await ProfileAsync(c, userKey, tx, ct) is not { } profile) return false;
        var args = new { profile, kind, daysBeforeEnd, startMinute };
        var others = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.ResidentMoveOutBooking b
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = b.ResidentProfileKey
            JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
            WHERE b.ResidentProfileKey <> @profile AND b.KindCode = @kind AND b.DaysBeforeEnd = @daysBeforeEnd AND b.StartMinute = @startMinute
              AND a.PropertyKey = (SELECT x.PropertyKey FROM app.fnResidentSelf(@userKey) x)
            """, new { profile, userKey, kind, daysBeforeEnd, startMinute }, tx, cancellationToken: ct));
        if (others >= limit) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ResidentMoveOutBooking SET DaysBeforeEnd = @daysBeforeEnd, StartMinute = @startMinute, BookedAtUtc = SYSUTCDATETIME() WHERE ResidentProfileKey = @profile AND KindCode = @kind;
            IF @@ROWCOUNT = 0 INSERT INTO app.ResidentMoveOutBooking(ResidentProfileKey, KindCode, DaysBeforeEnd, StartMinute) VALUES(@profile, @kind, @daysBeforeEnd, @startMinute);
            """, args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> SetForwardingAsync(long userKey, string line, string city, string state, string zip, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE d SET ForwardLine = @line, ForwardCity = @city, ForwardState = @state, ForwardZip = @zip
            FROM app.ResidentDeposit d JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = d.ResidentProfileKey
            """, new { userKey, line, city, state, zip }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> SetPulseAsync(long userKey, int score, bool alumniUpdates, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE d SET PulseScore = @score, AlumniUpdates = @alumniUpdates
            FROM app.ResidentDeposit d JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = d.ResidentProfileKey
            """, new { userKey, score, alumniUpdates }, cancellationToken: ct)) == 1;
    }

    public async Task<IReadOnlyList<TurnMoveOutRow>?> ForPropertyAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var property = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId
            """, new { userKey, now, propertyId }, cancellationToken: ct));
        if (property is null) return null;
        return (await c.QueryAsync<TurnDb>(new CommandDefinition($"""
            SELECT u.UnitCode, COALESCE(rp.LeaseEndDate, DATEADD(DAY, rp.LeaseEndOffsetDays, @today)) AS LeaseEnd, i.DaysBeforeEnd AS InspectionDaysBefore,
                   k.DaysBeforeEnd AS KeysDaysBefore, {Reached(LivingMilestones.KeysReturned, "rp.ResidentProfileKey")} AS KeysReturned
            FROM app.ResidentProfile rp
            JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey AND a.PropertyKey = @property
            JOIN dw.DimUnit u ON u.UnitKey = a.UnitKey
            LEFT JOIN app.ResidentMoveOutBooking i ON i.ResidentProfileKey = rp.ResidentProfileKey AND i.KindCode = N'INSPECTION'
            LEFT JOIN app.ResidentMoveOutBooking k ON k.ResidentProfileKey = rp.ResidentProfileKey AND k.KindCode = N'KEYS'
            WHERE i.ResidentMoveOutBookingKey IS NOT NULL OR k.ResidentMoveOutBookingKey IS NOT NULL
            ORDER BY LeaseEnd, u.UnitCode
            """, new { property, today }, cancellationToken: ct)))
            .Select(r => new TurnMoveOutRow(r.UnitCode, r.LeaseEnd, r.InspectionDaysBefore, r.KeysDaysBefore, r.KeysReturned)).ToList();
    }
}
