using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One supporter (by user key) sharing the tasks and progress topics but not the appointment (FAM7).</summary>
public sealed class FakeFamilySupporterStore : IFamilySupporterStore
{
    public long SupporterKey { get; set; }
    public Guid TaskId { get; } = Guid.NewGuid();
    public List<string> Logged { get; } = [];

    public Task<SupporterContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(userKey == SupporterKey
        ? new SupporterContext { RelationshipKey = 7001, ResidentProfileKey = 7002, PropertyKey = 7003, PropertyName = "Harborstone", Topics = "MOVE_IN_STATUS,MOVE_IN_TASKS" }
        : null);

    public Task LogAsync(long relationshipKey, string whatCode, DateTime nowUtc, CancellationToken ct)
    {
        Logged.Add(whatCode);
        return Task.CompletedTask;
    }

    public Task<SupporterProgressRows> ProgressAsync(long residentProfileKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult(new SupporterProgressRows(new Dictionary<string, string> { ["lease-signature"] = "SUBMITTED" }, today.AddDays(10), 540));

    public Task<IReadOnlyList<FamilyNoticeRow>> NoticesAsync(long propertyKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<FamilyNoticeRow>>(
        [new FamilyNoticeRow { PublicId = Guid.NewGuid(), KindCode = "PARKING", Title = "Parking", Body = "Use the north lot.", PostedUtc = nowUtc }]);

    public Task<IReadOnlyList<SupporterTaskRow>> TasksAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<SupporterTaskRow>>(
        [new SupporterTaskRow { PublicId = TaskId, TaskCode = "PLAN_TRAVEL", DueDate = DateTime.UtcNow.Date.AddDays(3), StatusCode = "OPEN" }]);

    public Task<bool> AcknowledgeAsync(long relationshipKey, Guid taskId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(taskId == TaskId);

    public Task<bool> CompleteAsync(long relationshipKey, Guid taskId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(taskId == TaskId);

    public Task<IReadOnlyList<SupporterPreferenceRow>> PreferencesAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<SupporterPreferenceRow>>([]);

    public Task SetPreferenceAsync(long relationshipKey, string category, bool enabled, string channel, DateTime nowUtc, CancellationToken ct) => Task.CompletedTask;

    public Task<IReadOnlyList<SupporterCaseRow>> CasesAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<SupporterCaseRow>>([]);

    public Task<bool> AddCaseAsync(long relationshipKey, string reference, string topicCode, string message, int maxOpen, DateTime nowUtc, CancellationToken ct) => Task.FromResult(true);
}
