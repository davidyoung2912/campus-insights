using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One manager with one property: an overdue recovery case, three parcel problems and one pulse with two answers, so small groups can be checked.</summary>
public sealed class FakeLivingManagerStore : ILivingManagerStore
{
    public readonly Guid PropertyId = Guid.Parse("a66c0000-0000-0000-0000-000000000001");
    public readonly Guid CaseId = Guid.Parse("a66c0000-0000-0000-0000-000000000002");
    public List<string> Writes { get; } = [];
    public bool HasAssistant { get; set; } = true;

    public Task<IReadOnlyList<LivingManagerPropertyRow>> PropertiesAsync(long userKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<LivingManagerPropertyRow>>(
        [new LivingManagerPropertyRow { UserKey = userKey, PropertyKey = 1, PropertyId = PropertyId, PropertyName = "Test property", StaffName = "Rowan" }]);

    public Task<LivingManagerRead> ReadAsync(LivingManagerPropertyRow me, DateOnly today, int eventDaysAhead, int patternDays, CancellationToken ct) => Task.FromResult(new LivingManagerRead(
        [], [], [], [],
        [new LivingManagerRecoveryRow { Id = CaseId, CategoryCode = "PLUMBING", ReasonText = "Still slow", OpenedDate = today.AddDays(-20), StatusCode = "OPEN" }],
        [], [], [new LivingManagerPulseRow { Id = Guid.Empty, QuestionText = "How is it?", Sent = 6, Answered = 2, RatingSum = 9 }], null,
        [], [], [], [], [], [], [], [], [],
        [new LivingManagerCountRow { Source = "PARCEL", Code = "DAMAGED", Count = 3 }], [], [], []));

    private Task<bool> Done(string what) { Writes.Add(what); return Task.FromResult(true); }
    public Task AddEntryAsync(LivingManagerPropertyRow me, string title, string detail, string owner, DateOnly effective, DateOnly review, CancellationToken ct) => Done("entry");
    public Task<bool> ApproveEntryAsync(LivingManagerPropertyRow me, Guid entryId, DateTime nowUtc, CancellationToken ct) => Done("approve");
    public Task AddEventAsync(LivingManagerPropertyRow me, string kind, string title, string detail, string place, DateOnly date, int start, int duration, int? capacity, CancellationToken ct) => Done("event");
    public Task<bool> CancelEventAsync(LivingManagerPropertyRow me, Guid eventId, DateTime nowUtc, CancellationToken ct) => Done("cancel");
    public Task<bool> AddClosureAsync(LivingManagerPropertyRow me, Guid amenityId, DateOnly from, DateOnly to, string reason, CancellationToken ct) => Done("closure");
    public Task<bool> EndClosureAsync(LivingManagerPropertyRow me, Guid closureId, DateTime nowUtc, CancellationToken ct) => Done("reopen");
    public Task<bool> ReplyRecoveryAsync(LivingManagerPropertyRow me, Guid caseId, string reply, bool close, DateOnly today, CancellationToken ct) => caseId == CaseId ? Done("reply") : Task.FromResult(false);
    public Task<bool> CompleteCallbackAsync(LivingManagerPropertyRow me, Guid callbackId, CancellationToken ct) => Done("callback");
    public Task<int> AddPulseAsync(LivingManagerPropertyRow me, string question, DateOnly today, DateTime nowUtc, CancellationToken ct) { Writes.Add("pulse"); return Task.FromResult(6); }
    public Task<bool> AddDutyAsync(LivingManagerPropertyRow me, string title, string purpose, string place, DateOnly due, int dueMinute, bool evidence, DateOnly today, CancellationToken ct) => HasAssistant ? Done("duty") : Task.FromResult(false);
    public Task<bool> DecideShiftAsync(LivingManagerPropertyRow me, Guid shiftId, string decision, DateTime nowUtc, CancellationToken ct) => Done("shift");
    public Task<bool> AcknowledgeHandoffAsync(LivingManagerPropertyRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct) => Done("ack");
    public Task<bool> DecideAnnouncementAsync(LivingManagerPropertyRow me, Guid announcementId, bool approve, DateOnly today, CancellationToken ct) => Done("announcement");
    public Task SetRuleAsync(LivingManagerPropertyRow me, string ruleCode, bool paused, CancellationToken ct) => Done("rule");
    public Task<bool> HandFindingAsync(LivingManagerPropertyRow me, string findingCode, string owner, DateTime nowUtc, CancellationToken ct) => Done("finding");
    public Task<bool> AddUpdateAsync(LivingManagerPropertyRow me, string youSaid, string weDid, Guid actionId, DateTime nowUtc, CancellationToken ct) => Done("update");
    public Task<bool> PublishUpdateAsync(LivingManagerPropertyRow me, Guid updateId, DateOnly today, CancellationToken ct) => Done("publish");
}
