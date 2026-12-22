using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>A report collaboration store with nothing in it, for tests that run the export job runner without a database.</summary>
public sealed class EmptyReportCollabStore : IReportCollabStore
{
    public Task<IReadOnlyList<RecipientRow>?> RecipientsAsync(long userKey, bool isAdmin, Guid reportId, CancellationToken ct) => Task.FromResult<IReadOnlyList<RecipientRow>?>([]);
    public Task<IReadOnlyList<PersonRow>> CandidatesAsync(long userKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<PersonRow>>([]);
    public Task<IReadOnlyList<RecipientRow>> PendingRecipientsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<RecipientRow>>([]);
    public Task<(CollabResult Result, Guid? Id)> AddRecipientAsync(long userKey, DateTime now, Guid reportId, Guid recipientUserId, CancellationToken ct) => Task.FromResult((CollabResult.NotFound, (Guid?)null));
    public Task<CollabResult> ApproveRecipientAsync(long deciderKey, DateTime now, Guid recipientId, CancellationToken ct) => Task.FromResult(CollabResult.NotFound);
    public Task<CollabResult> RemoveRecipientAsync(long userKey, bool isAdmin, Guid recipientId, CancellationToken ct) => Task.FromResult(CollabResult.NotFound);
    public Task<IReadOnlyList<DeliveryRow>?> DeliveriesAsync(long userKey, Guid reportId, int take, CancellationToken ct) => Task.FromResult<IReadOnlyList<DeliveryRow>?>([]);
    public Task<int> QueueDeliveriesAsync(Guid reportId, string requestJson, string exportType, DateTime now, CancellationToken ct) => Task.FromResult(0);
    public Task<(IReadOnlyList<PackRow> Packs, IReadOnlyList<AgendaRow> Items, IReadOnlyList<HeldRow> Held)> PacksAsync(long userKey, CancellationToken ct) => Task.FromResult<(IReadOnlyList<PackRow>, IReadOnlyList<AgendaRow>, IReadOnlyList<HeldRow>)>(([], [], []));
    public Task<(CollabResult Result, Guid? Id)> CreatePackAsync(long userKey, DateTime now, PackSave p, CancellationToken ct) => Task.FromResult((CollabResult.Ok, (Guid?)Guid.NewGuid()));
    public Task<CollabResult> UpdatePackAsync(long userKey, Guid packId, PackSave p, CancellationToken ct) => Task.FromResult(CollabResult.NotFound);
    public Task<CollabResult> RecordHeldAsync(long userKey, DateTime now, Guid packId, DateOnly heldOn, string? notes, CancellationToken ct) => Task.FromResult(CollabResult.NotFound);
    public Task<CollabResult> SetCoveredAsync(long userKey, Guid packId, IReadOnlyList<int> positions, DateOnly day, CancellationToken ct) => Task.FromResult(CollabResult.NotFound);
}
