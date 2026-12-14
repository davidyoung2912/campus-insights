using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Move-in data for the one demonstration resident (Priya's key) and nobody else: another user key is "not a resident", the way the real store answers.</summary>
public sealed class FakeMoveInStore : IMoveInStore
{
    public long ResidentKey { get; set; }
    public DateOnly Today { get; set; } = new(2026, 12, 14);
    public Dictionary<string, (string Status, string? Reference)> Checklist { get; } = [];
    public HashSet<string> Milestones { get; } = [];
    public Dictionary<string, (string Condition, string? Note, string? Photo)> Inspection { get; } = [];
    public List<(Guid Id, int OffsetDays, int StartMinute, int Capacity, int OthersBooked)> Slots { get; } = [];
    public (Guid Slot, string Pass)? Booking { get; set; }

    public static readonly Guid Open = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    public static readonly Guid FullSlot = Guid.Parse("00000000-0000-0000-0000-0000000000a2");
    public static readonly Guid Past = Guid.Parse("00000000-0000-0000-0000-0000000000a3");

    public FakeMoveInStore() => Reset();

    public void Reset()
    {
        Checklist.Clear(); Milestones.Clear(); Inspection.Clear(); Slots.Clear(); Booking = null;
        Slots.Add((Open, 5, 540, 3, 1));
        Slots.Add((FullSlot, 5, 660, 2, 2));
        Slots.Add((Past, -3, 540, 3, 0));
    }

    private bool Me(long k) => k == ResidentKey;

    public Task<IReadOnlyList<ChecklistRow>> ChecklistAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChecklistRow>>(!Me(userKey) ? [] : Checklist.Select(c => new ChecklistRow(c.Key, c.Value.Status, c.Value.Reference)).ToList());

    public Task<bool> SetChecklistAsync(long userKey, string itemCode, string expected, string? status, string? reference, CancellationToken ct)
    {
        if (!Me(userKey)) return Task.FromResult(false);
        var current = Checklist.TryGetValue(itemCode, out var c) ? c.Status : "NOT_STARTED";
        if (current != expected) return Task.FromResult(false);
        if (status is null) Checklist.Remove(itemCode); else Checklist[itemCode] = (status, reference);
        return Task.FromResult(true);
    }

    public Task SetMilestoneAsync(long userKey, string milestoneCode, bool present, DateOnly today, CancellationToken ct)
    {
        if (!Me(userKey)) return Task.CompletedTask;
        if (present) Milestones.Add(milestoneCode); else Milestones.Remove(milestoneCode);
        return Task.CompletedTask;
    }

    public Task<ArrivalRead?> ArrivalAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        if (!Me(userKey)) return Task.FromResult<ArrivalRead?>(null);
        var slots = Slots.Select(s => new SlotRow(s.Id, today.AddDays(s.OffsetDays), s.StartMinute, s.Capacity, s.OthersBooked + (Booking?.Slot == s.Id ? 1 : 0), Booking?.Slot == s.Id)).ToList();
        var mine = slots.FirstOrDefault(s => s.Mine);
        return Task.FromResult<ArrivalRead?>(new ArrivalRead(slots, mine is null || Booking is null ? null : new BookingRow(mine.Id, mine.Date, mine.StartMinute, Booking.Value.Pass)));
    }

    public Task<BookOutcome> BookAsync(long userKey, Guid slotId, string passCode, CancellationToken ct)
    {
        var slot = Slots.FirstOrDefault(s => s.Id == slotId);
        if (!Me(userKey) || slot.Id == Guid.Empty) return Task.FromResult(BookOutcome.NoSuchSlot);
        if (slot.OthersBooked >= slot.Capacity) return Task.FromResult(BookOutcome.Full);
        Booking = (slotId, passCode);
        return Task.FromResult(BookOutcome.Booked);
    }

    public Task<bool> CancelBookingAsync(long userKey, CancellationToken ct)
    {
        var had = Me(userKey) && Booking is not null;
        if (had) Booking = null;
        return Task.FromResult(had);
    }

    public Task<InspectionRead?> InspectionAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<InspectionRead?>(!Me(userKey) ? null : new InspectionRead(Inspection.Select(i => new MoveInInspectionRow(i.Key, i.Value.Condition, i.Value.Note, i.Value.Photo)).ToList(), Milestones.Contains("INSPECTION_SUBMITTED")));

    public Task<bool> SaveInspectionAsync(long userKey, string areaCode, string condition, string? note, string? photoCode, CancellationToken ct)
    {
        if (!Me(userKey) || Milestones.Contains("INSPECTION_SUBMITTED")) return Task.FromResult(false);
        Inspection[areaCode] = (condition, note, photoCode);
        return Task.FromResult(true);
    }
}
