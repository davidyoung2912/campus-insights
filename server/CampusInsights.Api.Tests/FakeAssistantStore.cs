using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One assistant in memory: one duty needing an expired course, one needing evidence, and an event today with code ABC234.</summary>
public sealed class FakeAssistantStore : IAssistantStore
{
    public readonly Guid BlockedDutyId = Guid.Parse("a55c0000-0000-0000-0000-000000000001");
    public readonly Guid DutyId = Guid.Parse("a55c0000-0000-0000-0000-000000000002");
    public readonly Guid EventId = Guid.Parse("a55c0000-0000-0000-0000-000000000003");
    public bool Appointed { get; set; } = true;
    public List<string> Writes { get; } = [];

    public Task<AssistantSelfRow?> SelfAsync(long userKey, DateOnly today, DateTime nowUtc, CancellationToken ct) => Task.FromResult(Appointed
        ? new AssistantSelfRow { UserKey = userKey, PropertyKey = 1, PropertyName = "Test property", StaffName = "Devon", StartDate = today.AddDays(-30), EndDate = today.AddDays(30) }
        : null);

    public Task<AssistantRead> ReadAsync(AssistantSelfRow me, DateOnly today, int daysAhead, CancellationToken ct) => Task.FromResult(new AssistantRead(
        [],
        [new AssistantDutyRow { Key = 1, Id = BlockedDutyId, Title = "Kit", DueDate = today, CourseCode = "FIRST_AID", StateCode = "OPEN" },
         new AssistantDutyRow { Key = 2, Id = DutyId, Title = "Signs", DueDate = today, EvidenceRequired = true, StateCode = "OPEN" }],
        [], [new AssistantEventRow { Key = 3, Id = EventId, Title = "Games", EventDate = today, StartMinute = 1140, DurationMinutes = 60, Going = 12 }],
        [], [], [], [], [],
        [new AssistantTrainingRow { CourseCode = "FIRST_AID", ExpiresDate = today.AddDays(-1), CompletedDate = today.AddDays(-700) }]));

    private Task<bool> Done(string what, bool ok = true) { if (ok) Writes.Add(what); return Task.FromResult(ok); }
    public Task<bool> AcknowledgeShiftAsync(AssistantSelfRow me, Guid shiftId, DateTime nowUtc, CancellationToken ct) => Done("shift");
    public Task<bool> RequestShiftAsync(AssistantSelfRow me, Guid shiftId, string kind, string note, DateTime nowUtc, CancellationToken ct) => Done("request");
    public Task<bool> DoneStepAsync(AssistantSelfRow me, Guid dutyId, Guid stepId, DateTime nowUtc, CancellationToken ct) => Done("step");
    public Task<bool> CompleteDutyAsync(AssistantSelfRow me, Guid dutyId, string? evidence, DateTime nowUtc, CancellationToken ct) => Done("complete");
    public Task<bool> EscalateDutyAsync(AssistantSelfRow me, Guid dutyId, string note, DateTime nowUtc, CancellationToken ct) => Done("escalate");
    public Task<bool> SetEventStepAsync(AssistantSelfRow me, Guid eventId, string stepCode, bool done, string? exception, DateTime nowUtc, CancellationToken ct) => Done("eventstep");
    public Task<bool> SetCodeAsync(AssistantSelfRow me, Guid eventId, string code, DateOnly today, DateTime expiresUtc, CancellationToken ct) => Done("code");
    public Task AddInspectionAsync(AssistantSelfRow me, string area, int listVersion, string passed, string failed, string? note, string? photo, string? filedRef, DateTime nowUtc, CancellationToken ct) => Done(filedRef is null ? "inspection" : "inspection-filed");
    public Task AddAnnouncementAsync(AssistantSelfRow me, string template, string audience, string title, string body, DateTime nowUtc, CancellationToken ct) => Done("announcement");
    public Task AddConcernAsync(AssistantSelfRow me, string category, string place, string urgency, bool danger, DateTime nowUtc, CancellationToken ct) => Done("concern");
    public Task AddHandoffAsync(AssistantSelfRow me, string priority, string text, DateTime nowUtc, CancellationToken ct) => Done("handoff");
    public Task<bool> AcknowledgeHandoffAsync(AssistantSelfRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct) => Done("ack");
    public Task<CheckInResult> CheckInAsync(long userKey, Guid eventId, string code, DateOnly today, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(eventId == EventId && code == "ABC234" ? CheckInResult.Recorded : CheckInResult.NoMatch);
}
