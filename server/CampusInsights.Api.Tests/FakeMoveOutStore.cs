using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Move-out for the demonstration resident: a lease ending in 18 days, a 600 deposit and two deductions. Another user key is "not a resident".</summary>
public sealed class FakeMoveOutStore : IMoveOutStore
{
    public long ResidentKey { get; set; }
    public HashSet<string> Checks { get; } = [];
    public List<MoveOutBookingRow> Bookings { get; } = [];
    public (string? Line, string? City, string? State, string? Zip) Address { get; set; }
    public bool KeysReturned { get; set; }
    public bool Refunded { get; set; }

    public void Reset()
    {
        Checks.Clear();
        Bookings.Clear();
        Address = default;
        KeysReturned = Refunded = false;
    }

    private bool Is(long k) => k == ResidentKey;

    public Task<MoveOutRead?> ReadAsync(long userKey, DateOnly today, CancellationToken ct) => Task.FromResult(!Is(userKey) ? null : new MoveOutRead(today.AddDays(18), true, KeysReturned, Refunded,
        [.. Checks], [.. Bookings], [new("KEYS", 0, 540, 3)],
        new DepositRow(600m, Address.Line, Address.City, Address.State, Address.Zip, null, null),
        [
            new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Kitchen clean", 85m, "Why.", "EV-KITCHEN-01", "SEEN", "OK", null, null),
            new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Carpet cleaning", 60m, "Why.", "EV-CARPET-01", "DISPUTED", null, null, null),
        ]));

    public Task<bool> SetCheckAsync(long userKey, string itemCode, bool done, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(false);
        if (done) Checks.Add(itemCode); else Checks.Remove(itemCode);
        return Task.FromResult(true);
    }

    public Task<bool> BookAsync(long userKey, string kind, int daysBeforeEnd, int startMinute, int limit, CancellationToken ct)
    {
        // The last day at 9:00 is already full of other residents' key returns.
        if (!Is(userKey) || (kind == "KEYS" && daysBeforeEnd == 0 && startMinute == 540)) return Task.FromResult(false);
        Bookings.RemoveAll(b => b.KindCode == kind);
        Bookings.Add(new MoveOutBookingRow(kind, daysBeforeEnd, startMinute));
        return Task.FromResult(true);
    }

    public Task<bool> SetForwardingAsync(long userKey, string line, string city, string state, string zip, CancellationToken ct)
    {
        Address = (line, city, state, zip);
        return Task.FromResult(Is(userKey));
    }

    public Task<bool> SetPulseAsync(long userKey, int score, bool alumniUpdates, CancellationToken ct) => Task.FromResult(Is(userKey));

    public Task<IReadOnlyList<TurnMoveOutRow>?> ForPropertyAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<TurnMoveOutRow>?>([new("U-101", today.AddDays(18), 2, null, false)]);
}
