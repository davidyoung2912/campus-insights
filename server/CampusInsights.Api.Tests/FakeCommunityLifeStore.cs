using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Community life for the demonstration resident (Priya's key): two events (one open with diets, one nearly full), a past one, filler events, two posts by neighbours, two clubs, one claimed item and one bill paid by Ines.</summary>
public sealed class FakeCommunityLifeStore : ICommunityLifeStore
{
    public long ResidentKey { get; set; }

    public sealed class Ev { public Guid Id = Guid.NewGuid(); public string Kind = "SOCIAL", Title = ""; public int Offset, Cap = -1, SeedGoing; public string? Diet; public bool Mine; public string? MyDiet; }
    public sealed class Post { public Guid Id = Guid.NewGuid(); public string Cat = "ASK", Title = "", Body = "", State = "PUBLISHED"; public bool Mine; public HashSet<string> Reporters = []; }
    public sealed class Club { public Guid Id = Guid.NewGuid(); public string Code = "", Name = ""; public int Seed; public bool Mine; }
    public sealed class Bill { public Guid Id = Guid.NewGuid(); public string Kind = "INTERNET"; public decimal Amount; public long Payer; public int Offset; }

    public List<Ev> Events { get; } = [];
    public List<Post> Posts { get; } = [];
    public List<Club> Clubs { get; } = [];
    public Dictionary<string, long> Claims { get; } = [];
    public List<Bill> Bills { get; } = [];
    public Guid OpenEvent, FullEvent, PastEvent, NeighbourPost, PendingNeighbourPost;
    public const long MyMember = 1, Ines = 2;

    public FakeCommunityLifeStore() => Reset();

    public void Reset()
    {
        Interests.Clear(); Events.Clear(); Posts.Clear(); Clubs.Clear(); Claims.Clear(); Bills.Clear();
        var open = new Ev { Title = "Welcome pizza night", Offset = 3, Cap = 20, SeedGoing = 5, Diet = "VEGAN,HALAL" };
        var full = new Ev { Title = "Cooking class", Kind = "FOOD", Offset = 5, Cap = 2, SeedGoing = 2 };
        var past = new Ev { Title = "Quiz night", Offset = -2 };
        Events.AddRange([open, full, past]);
        for (var i = 0; i < 6; i++) Events.Add(new Ev { Title = $"Filler {i}", Offset = 10 + i });
        (OpenEvent, FullEvent, PastEvent) = (open.Id, full.Id, past.Id);
        var n = new Post { Title = "Blue scarf found", Cat = "FOUND", Body = "Left in the laundry room." };
        var pend = new Post { Title = "Hidden", Body = "Not yet approved.", State = "PENDING" };
        Posts.AddRange([n, pend]);
        (NeighbourPost, PendingNeighbourPost) = (n.Id, pend.Id);
        Clubs.Add(new Club { Code = "CHESS", Name = "Chess club", Seed = 8 });
        Clubs.Add(new Club { Code = "RUN", Name = "Running club", Seed = 3 });
        Claims["KETTLE"] = Ines;
        Bills.Add(new Bill { Amount = 60.00m, Payer = Ines, Offset = -10 });
    }

    private bool Is(long k) => k == ResidentKey;
    private static DateOnly On(DateOnly today, int offset) => today.AddDays(offset);
    private int Going(Ev e) => e.SeedGoing + (e.Mine ? 1 : 0);

    public Task<IReadOnlyList<EventRow>?> EventsAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EventRow>?>(!Is(userKey) ? null : Events.Select(e =>
            new EventRow(e.Id, e.Kind, e.Title, "Details.", "Lounge", On(today, e.Offset), 1080, 90, e.Cap < 0 ? null : e.Cap, Going(e), e.Diet, e.Mine, e.MyDiet)).ToList());

    public List<string> Interests { get; } = [];
    public Task<IReadOnlyList<string>> InterestsAsync(long userKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(Is(userKey) ? Interests.ToList() : []);
    public Task<bool> SetInterestsAsync(long userKey, IReadOnlyList<string> kinds, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(false);
        Interests.Clear(); Interests.AddRange(kinds);
        return Task.FromResult(true);
    }

    public Task<RsvpOutcome> RsvpAsync(long userKey, Guid id, string? diet, int maxUpcoming, DateOnly today, CancellationToken ct)
    {
        var e = Events.FirstOrDefault(x => x.Id == id);
        if (!Is(userKey) || e is null) return Task.FromResult(RsvpOutcome.NoSuchEvent);
        if (e.Offset < 0) return Task.FromResult(RsvpOutcome.Past);
        if (e.Mine) { e.MyDiet = diet; return Task.FromResult(RsvpOutcome.Going); }
        if (e.Cap >= 0 && Going(e) >= e.Cap) return Task.FromResult(RsvpOutcome.Full);
        if (Events.Count(x => x.Mine && x.Offset >= 0) >= maxUpcoming) return Task.FromResult(RsvpOutcome.TooMany);
        e.Mine = true; e.MyDiet = diet;
        return Task.FromResult(RsvpOutcome.Going);
    }

    public Task<bool> CancelRsvpAsync(long userKey, Guid id, CancellationToken ct)
    {
        var e = Events.FirstOrDefault(x => x.Id == id && x.Mine);
        if (!Is(userKey) || e is null) return Task.FromResult(false);
        e.Mine = false; e.MyDiet = null;
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<AnnouncementRow>?> AnnouncementsAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AnnouncementRow>?>(!Is(userKey) ? null :
        [
            new(Guid.NewGuid(), "NOTICE", "Water off Tuesday", "Water is off from 9 to 11.", today.AddDays(-1), false),
            new(Guid.NewGuid(), "SAFETY", "Fire drill", "A drill is planned this term.", today.AddDays(-50), true),
            new(Guid.NewGuid(), "COMMUNITY", "Old news", "From a while ago.", today.AddDays(-45), false),
        ]);

    public Task<IReadOnlyList<BoardRow>?> BoardAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<BoardRow>?>(!Is(userKey) ? null : Posts.Where(p => p.State is "PUBLISHED" or "RESOLVED" || p.Mine)
            .Select(p => new BoardRow(p.Id, p.Cat, p.Title, p.Body, p.State, today, p.Mine, p.Reporters.Contains("me"))).ToList());

    public Task<PostOutcome> AddPostAsync(long userKey, string category, string title, string body, int maxOpen, DateOnly today, CancellationToken ct)
    {
        if (!Is(userKey) || Posts.Count(p => p.Mine && p.State is "PENDING" or "PUBLISHED" or "HELD") >= maxOpen) return Task.FromResult(PostOutcome.TooMany);
        Posts.Add(new Post { Cat = category, Title = title, Body = body, State = "PENDING", Mine = true });
        return Task.FromResult(PostOutcome.Added);
    }

    public Task<bool> ResolvePostAsync(long userKey, Guid id, CancellationToken ct)
    {
        var p = Posts.FirstOrDefault(x => x.Id == id && x.Mine && x.State == "PUBLISHED");
        if (!Is(userKey) || p is null) return Task.FromResult(false);
        p.State = "RESOLVED";
        return Task.FromResult(true);
    }

    public Task<PostReportOutcome> ReportPostAsync(long userKey, Guid id, string reason, int holdAt, CancellationToken ct)
    {
        var p = Posts.FirstOrDefault(x => x.Id == id && !x.Mine && x.State == "PUBLISHED");
        if (!Is(userKey) || p is null) return Task.FromResult(PostReportOutcome.NoSuchPost);
        if (!p.Reporters.Add("me")) return Task.FromResult(PostReportOutcome.Already);
        // Another resident's earlier report counts too.
        if (p.Reporters.Count + 1 >= holdAt) p.State = "HELD";
        return Task.FromResult(PostReportOutcome.Reported);
    }

    public Task<bool> DemoApprovePostAsync(long userKey, Guid id, CancellationToken ct)
    {
        var p = Posts.FirstOrDefault(x => x.Id == id && x.Mine && x.State == "PENDING");
        if (!Is(userKey) || p is null) return Task.FromResult(false);
        p.State = "PUBLISHED";
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<ClubRow>?> ClubsAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ClubRow>?>(!Is(userKey) ? null : Clubs.Select(k => new ClubRow(k.Id, k.Code, k.Name, "Blurb.", "Weekly", k.Seed + (k.Mine ? 1 : 0), k.Mine)).ToList());

    public Task<ClubOutcome> JoinClubAsync(long userKey, Guid id, int maxClubs, CancellationToken ct)
    {
        var k = Clubs.FirstOrDefault(x => x.Id == id);
        if (!Is(userKey) || k is null) return Task.FromResult(ClubOutcome.NoSuchClub);
        if (k.Mine) return Task.FromResult(ClubOutcome.Already);
        if (Clubs.Count(x => x.Mine) >= maxClubs) return Task.FromResult(ClubOutcome.TooMany);
        k.Mine = true;
        return Task.FromResult(ClubOutcome.Joined);
    }

    public Task<bool> LeaveClubAsync(long userKey, Guid id, CancellationToken ct)
    {
        var k = Clubs.FirstOrDefault(x => x.Id == id && x.Mine);
        if (!Is(userKey) || k is null) return Task.FromResult(false);
        k.Mine = false;
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<PackingClaimRow>?> ClaimsAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<PackingClaimRow>?>(!Is(userKey) ? null : Claims.Select(c => new PackingClaimRow(c.Key, c.Value)).ToList());

    public Task<ClaimOutcome> ClaimAsync(long userKey, string itemCode, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(ClaimOutcome.NoHousehold);
        if (Claims.ContainsKey(itemCode)) return Task.FromResult(ClaimOutcome.Taken);
        Claims[itemCode] = MyMember;
        return Task.FromResult(ClaimOutcome.Claimed);
    }

    public Task<bool> ReleaseAsync(long userKey, string itemCode, CancellationToken ct)
    {
        if (!Is(userKey) || !Claims.TryGetValue(itemCode, out var who) || who != MyMember) return Task.FromResult(false);
        Claims.Remove(itemCode);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<BillRow>?> BillsAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<BillRow>?>(!Is(userKey) ? null : Bills.Select(b => new BillRow(b.Id, b.Kind, b.Amount, b.Payer, On(today, b.Offset))).ToList());

    public Task<bool> AddBillAsync(long userKey, string kind, decimal amount, DateOnly date, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(false);
        Bills.Add(new Bill { Kind = kind, Amount = amount, Payer = MyMember, Offset = 0 });
        return Task.FromResult(true);
    }

    public Task<bool> DeleteBillAsync(long userKey, Guid id, CancellationToken ct)
    {
        var b = Bills.FirstOrDefault(x => x.Id == id && x.Payer == MyMember);
        if (!Is(userKey) || b is null) return Task.FromResult(false);
        Bills.Remove(b);
        return Task.FromResult(true);
    }
}
