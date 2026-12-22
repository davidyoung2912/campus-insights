using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Daily-routine data for the one demonstration resident (Priya's key) and nobody else: another user key is "not a resident", the way the real store answers.</summary>
public sealed class FakeDailyStore : IDailyStore
{
    public long ResidentKey { get; set; }
    public DateOnly Today { get; private set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public static readonly Guid Parcel = Guid.Parse("00000000-0000-0000-0000-0000000000b1");
    public static readonly Guid OldParcel = Guid.Parse("00000000-0000-0000-0000-0000000000b2");
    public static readonly Guid Gym = Guid.Parse("00000000-0000-0000-0000-0000000000c1");
    public static readonly Guid StudyRoom = Guid.Parse("00000000-0000-0000-0000-0000000000c2");

    public List<ChargeRow> Charges { get; } = [];
    public sealed record Req(Guid Id, string Category, string Description, string Status, DateOnly Created, int? Rating, bool FollowUp, RequestDetail? Detail = null);
    public List<NoteRow> Notes { get; } = [];
    public List<CaseRow> Cases { get; } = [];
    public Dictionary<Guid, string> Issues { get; } = [];
    public List<WaitRow> Waits { get; } = [];
    public sealed record Pkg(Guid Id, string Carrier, DateOnly Received, DateOnly? PickedUp, string Code);
    public sealed record Gst(Guid Id, string Name, DateOnly Visit, int Nights, string Code, bool Cancelled);
    public sealed record Bkg(Guid Id, Guid Amenity, DateOnly Date, int Start, bool Mine, bool Cancelled);
    public List<Req> Requests { get; } = [];
    public List<Pkg> Packages { get; } = [];
    public List<Gst> Guests { get; } = [];
    public List<Bkg> Bookings { get; } = [];
    public List<DefectRow> Defects { get; } = [];

    public FakeDailyStore() => Reset();

    public void Reset()
    {
        Today = DateOnly.FromDateTime(DateTime.UtcNow);
        Charges.Clear(); Requests.Clear(); Packages.Clear(); Guests.Clear(); Bookings.Clear(); Defects.Clear(); Notes.Clear(); Cases.Clear(); Issues.Clear(); Waits.Clear();
        Charges.Add(new("RENT", Today.AddDays(-10), 1000m, 0m, 0m));       // overdue, 1000 open
        Charges.Add(new("UTILITY", Today.AddDays(-40), 80m, 80m, 0m));      // paid
        Charges.Add(new("RENT", Today.AddDays(17), 1000m, 0m, 0m));         // upcoming
        Charges.Add(new("FEE", Today, 25m, 5m, 0m));                        // due today, 20 open
        Packages.Add(new(Parcel, "Parcel service", Today.AddDays(-1), null, "PK-AAAAAA"));
        Packages.Add(new(OldParcel, "Large box", Today.AddDays(-9), null, "PK-BBBBBB"));
        Defects.Add(new("bathroom", "The shelf above the sink is loose.", "SAMPLE-BROKEN"));
    }

    private bool Me(long k) => k == ResidentKey;
    private static Guid Next() => Guid.NewGuid();

    public Task<IReadOnlyList<ChargeRow>?> ChargesAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChargeRow>?>(Me(userKey) ? Charges.ToList() : null);

    public Task<RequestsRead?> RequestsAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<RequestsRead?>(!Me(userKey) ? null : new RequestsRead(
            Requests.Select(r => new RequestRow(r.Id, r.Category, r.Description, r.Status, r.Created, true, false, null, r.Rating, r.FollowUp,
                r.Detail?.Urgency ?? "ROUTINE", r.Detail?.Location, r.Detail?.Contact ?? "APP", r.Created)).ToList(), Defects.ToList(), Notes.ToList(), Cases.ToList()));

    public Task<bool> AddRequestAsync(long userKey, string category, string description, bool enter, bool pets, string? photo, DateOnly today, RequestDetail detail, CancellationToken ct)
    {
        if (!Me(userKey)) return Task.FromResult(false);
        Requests.Add(new(Next(), category, description, "RECEIVED", today, null, false, detail));
        return Task.FromResult(true);
    }

    public Task<bool> SetRequestStatusAsync(long userKey, Guid id, string expected, string status, CancellationToken ct)
    {
        var i = Requests.FindIndex(r => r.Id == id && r.Status == expected);
        if (!Me(userKey) || i < 0) return Task.FromResult(false);
        var r = Requests[i];
        Requests[i] = r with { Status = status };
        return Task.FromResult(true);
    }

    public Task<bool> RateRequestAsync(long userKey, Guid id, int rating, string? note, bool followUp, CancellationToken ct)
    {
        var i = Requests.FindIndex(r => r.Id == id && r.Status == "DONE" && r.Rating is null);
        if (!Me(userKey) || i < 0) return Task.FromResult(false);
        var r = Requests[i];
        Requests[i] = r with { Rating = rating, FollowUp = followUp };
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<PackageRow>?> PackagesAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<PackageRow>?>(!Me(userKey) ? null : Packages.Select(p => new PackageRow(p.Id, p.Carrier, p.Received, p.PickedUp, p.Code, "B-01", Issues.GetValueOrDefault(p.Id), Issues.ContainsKey(p.Id) ? "OPEN" : null)).ToList());

    public Task<bool> CollectPackageAsync(long userKey, Guid id, DateOnly today, CancellationToken ct)
    {
        var i = Packages.FindIndex(p => p.Id == id && p.PickedUp is null);
        if (!Me(userKey) || i < 0) return Task.FromResult(false);
        Packages[i] = Packages[i] with { PickedUp = today };
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<GuestRow>?> GuestsAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<GuestRow>?>(!Me(userKey) ? null : Guests.Select(g => new GuestRow(g.Id, g.Name, g.Visit, g.Nights, g.Code, g.Cancelled)).ToList());

    public Task<GuestOutcome> AddGuestAsync(long userKey, string name, DateOnly visit, int nights, string code, int maxActive, DateOnly today, CancellationToken ct)
    {
        var active = Guests.Count(g => !g.Cancelled && g.Visit.AddDays(g.Nights - 1) >= today);
        if (!Me(userKey) || active >= maxActive) return Task.FromResult(GuestOutcome.TooMany);
        Guests.Add(new(Next(), name, visit, nights, code, false));
        return Task.FromResult(GuestOutcome.Added);
    }

    public Task<bool> CancelGuestAsync(long userKey, Guid id, CancellationToken ct)
    {
        var i = Guests.FindIndex(g => g.Id == id && !g.Cancelled);
        if (!Me(userKey) || i < 0) return Task.FromResult(false);
        Guests[i] = Guests[i] with { Cancelled = true };
        return Task.FromResult(true);
    }

    private static readonly AmenityRow[] AllAmenities =
    [
        new(Gym, "gym", "Fitness room", 6, 60, 360, 1380),
        new(StudyRoom, "study-room", "Study room", 1, 60, 480, 1320),
    ];

    public Task<AmenityRead?> AmenitiesAsync(long userKey, DateOnly from, DateOnly to, DateOnly today, CancellationToken ct)
    {
        if (!Me(userKey)) return Task.FromResult<AmenityRead?>(null);
        var live = Bookings.Where(b => !b.Cancelled).ToList();
        var taken = live.GroupBy(b => (b.Amenity, b.Date, b.Start)).Select(g => new AmenityTakenRow(g.Key.Amenity, g.Key.Date, g.Key.Start, g.Count(), g.Any(x => x.Mine))).ToList();
        var mine = Bookings.Where(b => b.Mine).Select(b => new MyBookingRow(b.Id, b.Amenity, b.Date, b.Start, false, b.Cancelled)).ToList();
        return Task.FromResult<AmenityRead?>(new AmenityRead(AllAmenities, taken, mine, Waits.ToList()));
    }

    public Task<AmenityOutcome> BookAmenityAsync(long userKey, Guid amenityId, DateOnly date, int start, int maxUpcoming, DateOnly today, CancellationToken ct)
    {
        var a = AllAmenities.FirstOrDefault(x => x.Id == amenityId);
        if (!Me(userKey) || a is null || !Domain.AmenityRules.SlotStarts(a.Open, a.Close, a.SlotMinutes).Contains(start)) return Task.FromResult(AmenityOutcome.NoSuchAmenity);
        var live = Bookings.Where(b => !b.Cancelled).ToList();
        if (live.Any(b => b.Mine && b.Amenity == amenityId && b.Date == date)) return Task.FromResult(AmenityOutcome.AlreadyBooked);
        if (live.Count(b => b.Mine && b.Date >= today) >= maxUpcoming) return Task.FromResult(AmenityOutcome.TooMany);
        if (live.Count(b => b.Amenity == amenityId && b.Date == date && b.Start == start) >= a.Capacity) return Task.FromResult(AmenityOutcome.Full);
        Bookings.Add(new(Next(), amenityId, date, start, true, false));
        return Task.FromResult(AmenityOutcome.Booked);
    }

    public Task<bool> CancelBookingAsync(long userKey, Guid id, CancellationToken ct)
    {
        var i = Bookings.FindIndex(b => b.Id == id && b.Mine && !b.Cancelled);
        if (!Me(userKey) || i < 0) return Task.FromResult(false);
        Bookings[i] = Bookings[i] with { Cancelled = true };
        return Task.FromResult(true);
    }

    public Task<NoteOutcome> AddNoteAsync(long userKey, Guid id, string kind, string text, int maxNotes, DateOnly today, CancellationToken ct)
    {
        if (!Me(userKey) || Requests.All(r => r.Id != id)) return Task.FromResult(NoteOutcome.NotFound);
        if (Notes.Count(n => n.RequestId == id && !n.FromTeam) >= maxNotes) return Task.FromResult(NoteOutcome.TooMany);
        Notes.Add(new(id, false, kind, text, today));
        return Task.FromResult(NoteOutcome.Added);
    }

    public Task<bool> OpenRecoveryAsync(long userKey, Guid id, string reason, DateOnly today, CancellationToken ct)
    {
        if (!Me(userKey) || !Requests.Any(r => r.Id == id && r.Status == "DONE") || Cases.Any(k => k.RequestId == id)) return Task.FromResult(false);
        Cases.Add(new(id, "OPEN", reason, null, today));
        return Task.FromResult(true);
    }

    public Task<bool> ReportPackageAsync(long userKey, Guid id, string code, string? note, DateOnly today, CancellationToken ct) =>
        Task.FromResult(Me(userKey) && Packages.Any(p => p.Id == id) && Issues.TryAdd(id, code));

    public Task<WaitOutcome> JoinWaitlistAsync(long userKey, Guid amenityId, DateOnly date, int start, int max, DateOnly today, CancellationToken ct)
    {
        var a = AllAmenities.FirstOrDefault(x => x.Id == amenityId);
        if (!Me(userKey) || a is null) return Task.FromResult(WaitOutcome.NoSuchAmenity);
        var live = Bookings.Where(b => !b.Cancelled && b.Amenity == amenityId && b.Date == date).ToList();
        if (live.Any(b => b.Mine)) return Task.FromResult(WaitOutcome.AlreadyBooked);
        if (Waits.Any(w => w.AmenityId == amenityId && w.Date == date && w.Start == start)) return Task.FromResult(WaitOutcome.AlreadyWaiting);
        if (live.Count(b => b.Start == start) < a.Capacity) return Task.FromResult(WaitOutcome.NotFull);
        if (Waits.Count >= max) return Task.FromResult(WaitOutcome.TooMany);
        Waits.Add(new(Next(), amenityId, date, start));
        return Task.FromResult(WaitOutcome.Joined);
    }

    public Task<bool> LeaveWaitlistAsync(long userKey, Guid id, CancellationToken ct) => Task.FromResult(Me(userKey) && Waits.RemoveAll(w => w.Id == id) > 0);
}
