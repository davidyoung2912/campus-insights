using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One desk in memory: one resident, one waiting parcel with code PK-TEST01, a handoff from a colleague.</summary>
public sealed class FakeDeskStore : IDeskStore
{
    public readonly Guid ResidentRef = Guid.Parse("de5c0000-0000-0000-0000-000000000001");
    public readonly Guid PackageId = Guid.Parse("de5c0000-0000-0000-0000-000000000002");
    public List<string> Writes { get; } = [];
    public List<string> Log { get; } = [];

    public Task<DeskSelfRow?> SelfAsync(long userKey, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult<DeskSelfRow?>(new DeskSelfRow { UserKey = userKey, PropertyKey = 1, PropertyName = "Test property", StaffName = "Avery" });

    public Task<DeskRead> ReadAsync(DeskSelfRow me, DateOnly today, CancellationToken ct) => Task.FromResult(new DeskRead(
        [new DeskPackageRow { Id = PackageId, Resident = "Maya", Unit = "101", Carrier = "Parcel service", OffsetDays = -1 }], [],
        [new DeskQuestionRow { Id = Guid.NewGuid(), CategoryCode = "SAFETY" }], [], [], [], [],
        [new DeskHandoffRow { Id = Guid.NewGuid(), PriorityCode = "HIGH", BodyText = "Check the elevator notice.", FromUserKey = -1, FromName = "Devon" }]));

    public Task<DeskFound> FindAsync(DeskSelfRow me, string term, int max, CancellationToken ct) => Task.FromResult(new DeskFound(
        [new DeskResidentRow { ProfileKey = 7, Ref = ResidentRef, Name = "Maya", Unit = "101", LeaseStartOffsetDays = -100, LeaseEndOffsetDays = 100 }], []));

    private Task<bool> Done(string what, bool ok = true) { if (ok) Writes.Add(what); return Task.FromResult(ok); }
    public Task<bool> AddPackageAsync(DeskSelfRow me, Guid residentRef, string carrier, string labelReference, string shelf, string pickupCode, DateOnly today, CancellationToken ct) => Done("package", residentRef == ResidentRef);
    public Task<bool> ReleasePackageAsync(DeskSelfRow me, Guid packageId, string pickupCode, DateOnly today, CancellationToken ct) => Done("release", packageId == PackageId && pickupCode == "PK-TEST01");
    public Task<bool> ResolveIssueAsync(DeskSelfRow me, Guid issueId, string reply, CancellationToken ct) => Done("issue");
    public Task<DeskPassRow?> PassAsync(DeskSelfRow me, string passCode, CancellationToken ct) => Task.FromResult<DeskPassRow?>(passCode == "GP-TODAY1" ? new DeskPassRow { Key = 1, OffsetDays = 0, Nights = 1 } : null);
    public Task RecordArrivalAsync(DeskSelfRow me, long passKey, DateTime nowUtc, CancellationToken ct) => Done("guest");
    public Task<bool> AddQuestionAsync(DeskSelfRow me, string category, string? summary, Guid? residentRef, DateTime nowUtc, CancellationToken ct) => Done("question");
    public Task<bool> CloseQuestionAsync(DeskSelfRow me, Guid questionId, CancellationToken ct) => Done("close");
    public Task<bool> CommentRequestAsync(DeskSelfRow me, Guid requestId, string text, string? contact, DateOnly today, int maxNotes, CancellationToken ct) => Done("comment");
    public Task<bool> AddFlagAsync(DeskSelfRow me, string kind, Guid? noticeId, string note, DateTime nowUtc, CancellationToken ct) => Done("flag");
    public Task<bool> ArriveBookingAsync(DeskSelfRow me, Guid bookingId, DateOnly today, CancellationToken ct) => Done("arrive", false);
    public Task<bool> ReleaseBookingAsync(DeskSelfRow me, Guid bookingId, DateOnly today, DateTime nowUtc, CancellationToken ct) => Done("free", false);
    public Task<bool> AddCallbackAsync(DeskSelfRow me, Guid residentRef, string topic, string method, string urgency, string window, DateTime nowUtc, CancellationToken ct) => Done("callback");
    public Task<bool> SetCallbackOutcomeAsync(DeskSelfRow me, Guid callbackId, string outcome, DateTime nowUtc, CancellationToken ct) => Done("outcome");
    public Task AddHandoffAsync(DeskSelfRow me, string priority, string text, DateTime nowUtc, CancellationToken ct) => Done("handoff");
    public Task<bool> AcknowledgeAsync(DeskSelfRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct) => Done("ack");
    public Task LogAsync(DeskSelfRow me, string actionCode, DateTime nowUtc, CancellationToken ct) { Log.Add(actionCode); return Task.CompletedTask; }
}
