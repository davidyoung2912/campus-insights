using Dapper;

namespace CampusInsights.Api.Data;

public sealed record ChecklistRow(string ItemCode, string StatusCode, string? ReferenceCode);

/// <summary>A slot as the data layer reads it: only the public id leaves this layer. <see cref="Booked"/> counts every resident booked into it.</summary>
public sealed record SlotRow(Guid Id, DateOnly Date, int StartMinute, int Capacity, int Booked, bool Mine);

public sealed record BookingRow(Guid SlotId, DateOnly Date, int StartMinute, string PassCode);

public sealed record ArrivalRead(IReadOnlyList<SlotRow> Slots, BookingRow? Booking);

public sealed record MoveInInspectionRow(string AreaCode, string ConditionCode, string? NoteText, string? PhotoCode);

public sealed record InspectionRead(IReadOnlyList<MoveInInspectionRow> Rows, bool Submitted);

public enum BookOutcome { Booked, NoSuchSlot, Full }

/// <summary>Move-in data for the signed-in resident. Every method resolves "me" from the user key through app.fnResidentSelf, so no resident id is ever accepted.</summary>
public interface IMoveInStore
{
    Task<IReadOnlyList<ChecklistRow>> ChecklistAsync(long userKey, CancellationToken ct);

    /// <summary>
    /// Sets an item's status when it is still in <paramref name="expected"/> (NOT_STARTED when it has no row). A null <paramref name="status"/> removes the row. False when the resident is
    /// not found or the item changed meanwhile.
    /// </summary>
    Task<bool> SetChecklistAsync(long userKey, string itemCode, string expected, string? status, string? reference, CancellationToken ct);

    /// <summary>Records or removes a milestone for today (a demonstration resident stores it as an offset of 0).</summary>
    Task SetMilestoneAsync(long userKey, string milestoneCode, bool present, DateOnly today, CancellationToken ct);

    /// <summary>The slots of the resident's property and the resident's booking, or null when the user is not a resident.</summary>
    Task<ArrivalRead?> ArrivalAsync(long userKey, DateOnly today, CancellationToken ct);

    /// <summary>Books the slot (replacing an earlier booking) if it has room, in one transaction.</summary>
    Task<BookOutcome> BookAsync(long userKey, Guid slotId, string passCode, CancellationToken ct);

    Task<bool> CancelBookingAsync(long userKey, CancellationToken ct);

    Task<InspectionRead?> InspectionAsync(long userKey, CancellationToken ct);

    /// <summary>Saves one area's answer. False when the resident is not found or the inspection was already submitted.</summary>
    Task<bool> SaveInspectionAsync(long userKey, string areaCode, string condition, string? note, string? photoCode, CancellationToken ct);
}

public sealed class DapperMoveInStore(IDbConnectionFactory db) : IMoveInStore
{
    private sealed class MeDb { public long Profile { get; set; } public long Property { get; set; } }
    private sealed class DemoDb { public long Profile { get; set; } public bool IsDemo { get; set; } }
    private sealed class SlotKeyDb { public long Key { get; set; } public int Capacity { get; set; } }

    private sealed class SlotDb
    {
        public Guid PublicId { get; set; }
        public DateOnly SlotDate { get; set; }
        public int StartMinute { get; set; }
        public int Capacity { get; set; }
        public int Booked { get; set; }
        public bool Mine { get; set; }
    }

    public async Task<IReadOnlyList<ChecklistRow>> ChecklistAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ChecklistRow>(new CommandDefinition("""
            SELECT k.ItemCode, k.StatusCode, k.ReferenceCode
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.ResidentChecklist k ON k.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> SetChecklistAsync(long userKey, string itemCode, string expected, string? status, string? reference, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (profile is null) return false;
        var current = await c.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            "SELECT StatusCode FROM app.ResidentChecklist WITH (UPDLOCK, HOLDLOCK) WHERE ResidentProfileKey = @profile AND ItemCode = @itemCode",
            new { profile, itemCode }, tx, cancellationToken: ct)) ?? "NOT_STARTED";
        if (current != expected) return false;
        if (status is null)
            await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ResidentChecklist WHERE ResidentProfileKey = @profile AND ItemCode = @itemCode", new { profile, itemCode }, tx, cancellationToken: ct));
        else if (current == "NOT_STARTED")
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ResidentChecklist(ResidentProfileKey, ItemCode, StatusCode, ReferenceCode) VALUES(@profile, @itemCode, @status, @reference)",
                new { profile, itemCode, status, reference }, tx, cancellationToken: ct));
        else
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.ResidentChecklist SET StatusCode = @status, ReferenceCode = @reference, UpdatedAtUtc = SYSUTCDATETIME() WHERE ResidentProfileKey = @profile AND ItemCode = @itemCode",
                new { profile, itemCode, status, reference }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task SetMilestoneAsync(long userKey, string milestoneCode, bool present, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<DemoDb>(new CommandDefinition(
            "SELECT s.ResidentProfileKey AS Profile, rp.IsDemo FROM app.fnResidentSelf(@userKey) s JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = s.ResidentProfileKey",
            new { userKey }, tx, cancellationToken: ct));
        if (row is null) return;
        var profile = row.Profile;
        var isDemo = row.IsDemo;
        if (!present)
            await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ResidentMilestone WHERE ResidentProfileKey = @profile AND MilestoneCode = @milestoneCode", new { profile, milestoneCode }, tx, cancellationToken: ct));
        else
            await c.ExecuteAsync(new CommandDefinition("""
                IF NOT EXISTS(SELECT 1 FROM app.ResidentMilestone WHERE ResidentProfileKey = @profile AND MilestoneCode = @milestoneCode)
                    INSERT INTO app.ResidentMilestone(ResidentProfileKey, MilestoneCode, MilestoneDate, OffsetDays)
                    VALUES(@profile, @milestoneCode, CASE WHEN @isDemo = 1 THEN NULL ELSE @today END, CASE WHEN @isDemo = 1 THEN 0 ELSE NULL END)
                """, new { profile, milestoneCode, isDemo, today }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    public async Task<ArrivalRead?> ArrivalAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition(
            "SELECT ResidentProfileKey AS Profile, PropertyKey AS Property FROM app.fnResidentSelf(@userKey)", new { userKey }, cancellationToken: ct));
        if (me is null) return null;
        var profile = me.Profile;
        var property = me.Property;
        var slots = (await c.QueryAsync<SlotDb>(new CommandDefinition("""
            SELECT s.PublicId, COALESCE(s.SlotDate, DATEADD(DAY, s.OffsetDays, @today)) AS SlotDate, s.StartMinute, s.Capacity,
                   (SELECT COUNT(*) FROM app.MoveInBooking b WHERE b.MoveInSlotKey = s.MoveInSlotKey) AS Booked,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM app.MoveInBooking b WHERE b.MoveInSlotKey = s.MoveInSlotKey AND b.ResidentProfileKey = @profile) THEN 1 ELSE 0 END AS BIT) AS Mine
            FROM app.MoveInSlot s WHERE s.PropertyKey = @property
            ORDER BY SlotDate, s.StartMinute
            """, new { profile, property, today }, cancellationToken: ct)))
            .Select(r => new SlotRow(r.PublicId, r.SlotDate, r.StartMinute, r.Capacity, r.Booked, r.Mine)).ToList();
        var mine = slots.FirstOrDefault(s => s.Mine);
        var code = mine is null ? null : await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("SELECT PassCode FROM app.MoveInBooking WHERE ResidentProfileKey = @profile", new { profile }, cancellationToken: ct));
        return new ArrivalRead(slots, mine is null || code is null ? null : new BookingRow(mine.Id, mine.Date, mine.StartMinute, code));
    }

    public async Task<BookOutcome> BookAsync(long userKey, Guid slotId, string passCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition(
            "SELECT ResidentProfileKey AS Profile, PropertyKey AS Property FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (me is null) return BookOutcome.NoSuchSlot;
        var profile = me.Profile;
        var property = me.Property;
        var slot = await c.QuerySingleOrDefaultAsync<SlotKeyDb>(new CommandDefinition(
            "SELECT MoveInSlotKey AS [Key], Capacity FROM app.MoveInSlot WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @slotId AND PropertyKey = @property",
            new { slotId, property }, tx, cancellationToken: ct));
        if (slot is null) return BookOutcome.NoSuchSlot;
        // The resident's own earlier booking in this slot does not count against its room.
        var taken = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.MoveInBooking WHERE MoveInSlotKey = @key AND ResidentProfileKey <> @profile", new { key = slot.Key, profile }, tx, cancellationToken: ct));
        if (taken >= slot.Capacity) return BookOutcome.Full;
        await c.ExecuteAsync(new CommandDefinition("""
            DELETE FROM app.MoveInBooking WHERE ResidentProfileKey = @profile;
            INSERT INTO app.MoveInBooking(ResidentProfileKey, MoveInSlotKey, PassCode) VALUES(@profile, @key, @passCode);
            """, new { profile, key = slot.Key, passCode }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return BookOutcome.Booked;
    }

    public async Task<bool> CancelBookingAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "DELETE b FROM app.MoveInBooking b JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = b.ResidentProfileKey", new { userKey }, cancellationToken: ct)) > 0;
    }

    public async Task<InspectionRead?> InspectionAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)", new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        var rows = (await c.QueryAsync<MoveInInspectionRow>(new CommandDefinition(
            "SELECT AreaCode, ConditionCode, NoteText, PhotoCode FROM app.ResidentInspection WHERE ResidentProfileKey = @profile", new { profile }, cancellationToken: ct))).ToList();
        var submitted = await c.QuerySingleAsync<bool>(new CommandDefinition(
            "SELECT CAST(CASE WHEN EXISTS(SELECT 1 FROM app.ResidentMilestone WHERE ResidentProfileKey = @profile AND MilestoneCode = N'INSPECTION_SUBMITTED') THEN 1 ELSE 0 END AS BIT)", new { profile }, cancellationToken: ct));
        return new InspectionRead(rows, submitted);
    }

    public async Task<bool> SaveInspectionAsync(long userKey, string areaCode, string condition, string? note, string? photoCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (profile is null) return false;
        var locked = await c.QuerySingleAsync<bool>(new CommandDefinition(
            "SELECT CAST(CASE WHEN EXISTS(SELECT 1 FROM app.ResidentMilestone WHERE ResidentProfileKey = @profile AND MilestoneCode = N'INSPECTION_SUBMITTED') THEN 1 ELSE 0 END AS BIT)", new { profile }, tx, cancellationToken: ct));
        if (locked) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ResidentInspection SET ConditionCode = @condition, NoteText = @note, PhotoCode = @photoCode, UpdatedAtUtc = SYSUTCDATETIME() WHERE ResidentProfileKey = @profile AND AreaCode = @areaCode;
            IF @@ROWCOUNT = 0 INSERT INTO app.ResidentInspection(ResidentProfileKey, AreaCode, ConditionCode, NoteText, PhotoCode) VALUES(@profile, @areaCode, @condition, @note, @photoCode);
            """, new { profile, areaCode, condition, note, photoCode }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
