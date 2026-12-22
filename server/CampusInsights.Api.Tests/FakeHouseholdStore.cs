using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One household in memory: member 1 is the leaseholder, member 2 the roommate who is signed in.</summary>
public sealed class FakeHouseholdStore : IHouseholdStore
{
    public readonly Guid SharedTaskId = Guid.Parse("b1b1b1b1-0000-0000-0000-000000000001");
    public readonly Guid BookingId = Guid.Parse("b1b1b1b1-0000-0000-0000-000000000002");
    public DateTime? ExitedAtUtc { get; set; }
    public List<string> Writes { get; } = [];
    public List<HouseholdLogRow> Log { get; } = [];

    public Task<HouseholdSelfRow?> SelfAsync(long userKey, CancellationToken ct) => Task.FromResult<HouseholdSelfRow?>(new HouseholdSelfRow
    {
        MemberKey = 902, HouseholdKey = 801, PropertyKey = 1, HouseholdLabel = "Test home", PropertyName = "Test property", SourceCode = "HOUSEHOLD_OCCUPANCY",
        SinceUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), ExitedAtUtc = ExitedAtUtc,
    });

    public Task<HouseholdRead> ReadAsync(HouseholdSelfRow me, CancellationToken ct) => Task.FromResult(new HouseholdRead(
        [new HouseholdPersonRow { Key = 901, FirstName = "Hidden", Leaseholder = true }, new HouseholdPersonRow { Key = 902, FirstName = "Ines", Shared = true }],
        [new HouseholdTaskRow { Key = 1, Id = SharedTaskId, Creator = 901, Assignee = 902, Title = "Bring a kettle" }],
        [], [], [new HouseholdBookingRow { Id = BookingId, By = 901, Amenity = "Study room", OffsetDays = 3, StartMinute = 600 }], [], [], [], null, [], Log));

    private Task Done(string what) { Writes.Add(what); return Task.CompletedTask; }
    public Task AddTaskAsync(HouseholdSelfRow me, string title, long? assignee, DateOnly? due, bool isPrivate, CancellationToken ct) => Done("task");
    public Task<bool> CompleteTaskAsync(HouseholdSelfRow me, Guid taskId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(taskId == SharedTaskId);
    public Task<bool> AddNoteAsync(HouseholdSelfRow me, Guid taskId, string text, int maxNotes, CancellationToken ct) => Task.FromResult(taskId == SharedTaskId);
    public Task SaveArrivalAsync(HouseholdSelfRow me, DateOnly date, string window, bool shared, CancellationToken ct) => Done("arrival");
    public Task SaveObservationAsync(HouseholdSelfRow me, string areaCode, string condition, string? note, string? photoCode, CancellationToken ct) => Done("observation");
    public Task<bool> ReplyBookingAsync(HouseholdSelfRow me, Guid shareId, string reply, CancellationToken ct) => Task.FromResult(shareId == BookingId);
    public Task SaveCardAsync(HouseholdSelfRow me, bool shared, string? intro, CancellationToken ct) => Done("card");
    public Task SetExitedAsync(HouseholdSelfRow me, DateTime? exitedAtUtc, CancellationToken ct) { ExitedAtUtc = exitedAtUtc; return Task.CompletedTask; }
    public Task LogAsync(HouseholdSelfRow me, string actionCode, DateTime nowUtc, CancellationToken ct) { Log.Add(new HouseholdLogRow { ActionCode = actionCode, AtUtc = nowUtc }); return Task.CompletedTask; }
}
