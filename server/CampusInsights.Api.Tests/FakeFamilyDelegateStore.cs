using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One delegate (by user key) with tasks and pickup shared but not the appointment, one emergency contact and one front desk (FAM8).</summary>
public sealed class FakeFamilyDelegateStore : IFamilyDelegateStore
{
    public long DelegateKey { get; set; }
    public long EmergencyKey { get; set; }
    public long ResidentKey { get; set; }
    public long DeskKey { get; set; }
    public Guid ShareId { get; } = Guid.NewGuid();
    public const string Code = "PU-DEMO42";

    public Task<DelegateContext?> ContextAsync(long userKey, Guid? relationshipId, IReadOnlyList<string> roles, DateOnly today, DateTime nowUtc, CancellationToken ct)
    {
        var role = userKey == DelegateKey ? "DELEGATE" : userKey == EmergencyKey ? "EMERGENCY" : null;
        return Task.FromResult(role is not null && roles.Contains(role)
            ? new DelegateContext
            {
                RelationshipKey = 8001, RelationshipId = ShareId, RelationshipCode = role, ResidentProfileKey = 8002, PropertyKey = 8003, PropertyName = "Harborstone",
                Topics = role == "DELEGATE" ? "MOVE_IN_TASKS,MOVE_IN_PICKUP" : null,
            }
            : null);
    }

    public Task<DelegateStampRow> StampsAsync(long residentProfileKey, CancellationToken ct) => Task.FromResult(new DelegateStampRow());

    public Task<IReadOnlyList<DelegatePickupRow>> PickupsAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<DelegatePickupRow>>(
        [new DelegatePickupRow { PublicId = Guid.NewGuid(), ItemCode = "ROOM_KEY", TaskCode = Code, StatusCode = "OPEN", ExpiresAtUtc = DateTime.UtcNow.AddDays(3) }]);

    public Task<DelegateDelayRow?> DelayAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<DelegateDelayRow?>(null);

    public Task ReportDelayAsync(long relationshipKey, string reasonCode, DateOnly expectedDate, int expectedMinute, DateTime nowUtc, CancellationToken ct) => Task.CompletedTask;

    public Task<bool> WithdrawDelayAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    public Task<DelegateContactRow?> ContactAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<DelegateContactRow?>(null);

    public Task StartVerificationAsync(long relationshipKey, string phone, string code, DateTime expiresUtc, CancellationToken ct) => Task.CompletedTask;

    public Task<bool> ConfirmVerificationAsync(long relationshipKey, string code, int maxAttempts, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    public Task<ResidentDelegateRows> ResidentAsync(long userKey, CancellationToken ct) => Task.FromResult(new ResidentDelegateRows([], []));

    public Task<bool> NamePickupAsync(long userKey, Guid relationshipId, string itemCode, string code, DateTime expiresUtc, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(userKey == ResidentKey && relationshipId == ShareId);

    public Task<bool> WithdrawPickupAsync(long userKey, Guid pickupId, CancellationToken ct) => Task.FromResult(false);

    public Task<IReadOnlyList<DeskDelegatePickupRow>?> DeskPickupsAsync(long userKey, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<DeskDelegatePickupRow>?>(userKey == DeskKey ? [] : null);

    public Task<Guid?> ReleasePickupAsync(long userKey, string code, DateTime nowUtc, CancellationToken ct) => Task.FromResult<Guid?>(userKey == DeskKey && code == Code ? Guid.NewGuid() : null);
}
