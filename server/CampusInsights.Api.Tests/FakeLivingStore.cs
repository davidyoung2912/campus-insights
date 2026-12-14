using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>One demonstration resident (Priya, in her daily routine) held as offsets from today, the way the seed stores her.</summary>
public sealed class FakeLivingStore : ILivingStore
{
    public long ResidentKey { get; set; }
    private int _start, _end, _moveIn;
    private Dictionary<string, int> _milestones = [];
    private string? _lastSeen;

    public FakeLivingStore() => Reset();

    public void Reset()
    {
        _start = -20; _end = 310; _moveIn = -20;
        _milestones = new() { ["SIGNED"] = -60, ["KEYS_ISSUED"] = -20, ["INSPECTION_SUBMITTED"] = -19 };
        _lastSeen = LivingStages.Daily;
    }

    public Task<LivingSelf?> SelfAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<LivingSelf?>(userKey != ResidentKey ? null : new LivingSelf
        {
            FirstName = "Priya", PropertyName = "Harborstone", PropertyCode = "E-001", UnitCode = "U-101", IsDemo = true,
            LeaseStart = today.AddDays(_start), LeaseEnd = today.AddDays(_end), MoveIn = today.AddDays(_moveIn), LastSeenStageCode = _lastSeen,
            Milestones = _milestones.Select(m => (m.Key, today.AddDays(m.Value))).ToList(),
        });

    public Task SetLastSeenStageAsync(long userKey, string stageCode, CancellationToken ct) { _lastSeen = stageCode; return Task.CompletedTask; }

    public Task<bool> ShiftDemoAsync(long userKey, int shiftDays, IReadOnlyList<string> clear, IReadOnlyList<(string Code, int OffsetDays)> set, CancellationToken ct)
    {
        if (userKey != ResidentKey) return Task.FromResult(false);
        _start -= shiftDays; _end -= shiftDays; _moveIn -= shiftDays;
        _milestones = _milestones.ToDictionary(m => m.Key, m => m.Value - shiftDays);
        foreach (var c in clear) _milestones.Remove(c);
        foreach (var (code, off) in set) _milestones[code] = off;
        return Task.FromResult(true);
    }
}
