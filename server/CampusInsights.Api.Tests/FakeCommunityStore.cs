using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One household for the demonstration resident (Priya's key): Priya, Ines (shared) and Tess (not shared). Another user key is "not a resident", the way the real store answers.</summary>
public sealed class FakeCommunityStore : ICommunityStore
{
    public long ResidentKey { get; set; }
    public sealed record Mem(long Key, string First, bool Shared, string? Intro, string? Interests, bool Me);
    public List<Mem> Members { get; } = [];
    public sealed record Ver(int No, string Choices, HashSet<long> Confirmed);
    public List<Ver> Versions { get; } = [];
    public List<(string Chore, DateOnly Week, long Member)> Done { get; } = [];

    public FakeCommunityStore() => Reset();

    public void Reset()
    {
        Members.Clear(); Versions.Clear(); Done.Clear();
        Members.Add(new(1, "Priya", false, null, null, true));
        Members.Add(new(2, "Ines", true, "Cooks a lot.", "COOKING,FILM", false));
        Members.Add(new(3, "Tess", false, "Hidden intro.", "MUSIC", false));
    }

    private bool Is(long k) => k == ResidentKey;

    public Task<IReadOnlyList<MemberRow>?> MembersAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MemberRow>?>(!Is(userKey) ? null : Members.Select(m => new MemberRow(m.Key, m.First, m.Shared, m.Intro, m.Interests, m.Me)).ToList());

    public Task<bool> SaveSharingAsync(long userKey, bool shared, string? intro, string? interests, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(false);
        var i = Members.FindIndex(m => m.Me);
        Members[i] = Members[i] with { Shared = shared, Intro = intro, Interests = interests };
        return Task.FromResult(true);
    }

    public Task<AgreementRead?> AgreementAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<AgreementRead?>(!Is(userKey) ? null : Versions.Count == 0 ? new AgreementRead(null, null, []) : new AgreementRead(Versions[^1].No, Versions[^1].Choices, Versions[^1].Confirmed.ToList()));

    public Task<bool> ProposeAsync(long userKey, string choices, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(false);
        Versions.Add(new(Versions.Count + 1, choices, [Members.First(m => m.Me).Key]));
        return Task.FromResult(true);
    }

    public Task<bool> ConfirmAsync(long userKey, int version, CancellationToken ct)
    {
        if (!Is(userKey) || Versions.Count == 0 || Versions[^1].No != version) return Task.FromResult(false);
        return Task.FromResult(Versions[^1].Confirmed.Add(Members.First(m => m.Me).Key));
    }

    public Task<bool> ConfirmOthersAsync(long userKey, int version, CancellationToken ct)
    {
        if (!Is(userKey) || Versions.Count == 0 || Versions[^1].No != version) return Task.FromResult(false);
        foreach (var m in Members.Where(m => !m.Me)) Versions[^1].Confirmed.Add(m.Key);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<ChoreDoneRow>?> ChoresDoneAsync(long userKey, DateOnly weekStart, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChoreDoneRow>?>(!Is(userKey) ? null : Done.Where(d => d.Week == weekStart).Select(d => new ChoreDoneRow(d.Chore, d.Member)).ToList());

    public Task<bool> MarkChoreDoneAsync(long userKey, string choreCode, DateOnly weekStart, CancellationToken ct)
    {
        if (!Is(userKey) || Done.Any(d => d.Chore == choreCode && d.Week == weekStart)) return Task.FromResult(false);
        Done.Add((choreCode, weekStart, Members.First(m => m.Me).Key));
        return Task.FromResult(true);
    }
}
