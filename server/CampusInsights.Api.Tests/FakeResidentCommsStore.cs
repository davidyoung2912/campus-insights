using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// The staff side of Campus Living held in memory: one property in scope with the six demonstration residents (each in a different lease phase, as offsets from today, like the seed),
/// one property out of scope, a few touchpoints to withdraw and the sends and deliveries a test makes.
/// </summary>
public sealed class FakeResidentCommsStore : IResidentCommsStore
{
    public static readonly Guid Property = Guid.Parse("22222222-0000-0000-0000-000000000001");
    public static readonly Guid Foreign = Guid.Parse("22222222-0000-0000-0000-000000000002");
    public static readonly Guid OpenItem = Guid.Parse("33333333-0000-0000-0000-000000000001");
    public static readonly Guid DoneItem = Guid.Parse("33333333-0000-0000-0000-000000000002");

    public List<(DeliveryRequest Request, int Receivers)> Deliveries { get; } = [];
    public List<BroadcastRow> Broadcasts { get; } = [];
    public List<Guid> Withdrawn { get; } = [];

    public void Reset()
    {
        Deliveries.Clear();
        Broadcasts.Clear();
        Withdrawn.Clear();
    }

    private static CommsResident R(DateOnly today, long key, string account, string unit, string building, int start, int end, int moveIn, params (string Code, int Offset)[] milestones) => new()
    {
        ProfileKey = key, AccountCode = account, UnitCode = unit, BuildingCode = building, IsDemo = true,
        LeaseStart = today.AddDays(start), LeaseEnd = today.AddDays(end), MoveIn = today.AddDays(moveIn), Milestones = milestones.Select(m => (m.Code, today.AddDays(m.Offset))).ToList(),
    };

    // The six stories of db/seed/09-living.sql.
    private static IReadOnlyList<CommsResident> Residents(DateOnly t) =>
    [
        R(t, 1, "RA-E-001-00001", "U-101", "B-1", 12, 342, 12, ("SIGNED", -21)),
        R(t, 2, "RA-E-001-00002", "U-102", "B-1", -2, 328, -2, ("SIGNED", -35), ("READINESS_COMPLETE", -6), ("KEYS_ISSUED", -2)),
        R(t, 3, "RA-E-001-00003", "U-103", "B-1", -20, 310, -20, ("SIGNED", -60), ("READINESS_COMPLETE", -24), ("KEYS_ISSUED", -20), ("INSPECTION_SUBMITTED", -19)),
        R(t, 4, "RA-E-001-00004", "U-201", "B-2", -120, 210, -120, ("SIGNED", -160), ("KEYS_ISSUED", -120), ("INSPECTION_SUBMITTED", -118)),
        R(t, 5, "RA-E-001-00005", "U-202", "B-2", -240, 90, -240, ("SIGNED", -280), ("KEYS_ISSUED", -240), ("INSPECTION_SUBMITTED", -238), ("RENEWAL_OFFERED", -5)),
        R(t, 6, "RA-E-001-00006", "U-203", "B-2", -312, 18, -312, ("SIGNED", -350), ("KEYS_ISSUED", -312), ("INSPECTION_SUBMITTED", -310), ("RENEWAL_OFFERED", -90), ("RENEWAL_DECIDED", -70)),
    ];

    public Task<IReadOnlyList<CommsAggregate>> AggregatesAsync(long userKey, DateTime nowUtc, DateOnly today, Guid? propertyId, CancellationToken ct)
    {
        if (propertyId is not null && propertyId != Property) return Task.FromResult<IReadOnlyList<CommsAggregate>>([]);
        IReadOnlyList<CommsAggregate> rows =
        [
            new(Property, "Harborstone", "DAILY", 4, 2, 1, 0, 0, 0, 1, 2.0m),
            new(Property, "Harborstone", "MOVE_OUT", 4, 3, 0, 1, 2, 0, 1, 1.0m),
            new(Property, "Harborstone", "COMMUNITY", 4, 2, 0, 0, 2, 1, 1, 3.0m),
        ];
        return Task.FromResult(rows);
    }

    public Task<IReadOnlyList<CommsStatusRow>> StatusCountsAsync(long userKey, DateTime nowUtc, Guid? propertyId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CommsStatusRow>>(propertyId is not null && propertyId != Property ? [] : [new("DELIVERED", 5), new("DISPUTED", 1), new("ACKNOWLEDGED", 1)]);

    public Task<IReadOnlyList<CommsOpenRow>> OldestOpenAsync(long userKey, DateTime nowUtc, DateOnly today, Guid? propertyId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CommsOpenRow>>(propertyId is not null && propertyId != Property ? [] :
        [
            new CommsOpenRow
            {
                TouchpointId = OpenItem, PropertyId = Property, PropertyName = "Harborstone", AccountCode = "RA-E-001-00006", UnitCode = "U-203", TemplateCode = "ACK_MOVE_OUT_CHARGE", KindCode = "ACKNOWLEDGEMENT",
                CategoryCode = "ACTION", StatusCode = "DISPUTED", TitleText = "Carpet cleaning charge", IssuedOn = today.AddDays(-9), DueOn = today.AddDays(1),
            },
        ]);

    public Task<IReadOnlyList<CommsResident>?> ResidentsAsync(long userKey, DateTime nowUtc, DateOnly today, Guid propertyId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CommsResident>?>(propertyId != Property ? null : Residents(today));

    public Task<IReadOnlyList<BroadcastRow>> BroadcastsAsync(long userKey, DateTime nowUtc, Guid? propertyId, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<BroadcastRow>>(Broadcasts.Where(b => propertyId is null || b.PropertyId == propertyId).ToList());

    public Task<BroadcastRow?> BroadcastAsync(long userKey, DateTime nowUtc, Guid broadcastId, CancellationToken ct) =>
        Task.FromResult(Broadcasts.FirstOrDefault(b => b.BroadcastId == broadcastId));

    public Task<Guid?> CreateBroadcastAsync(long userKey, DateTime nowUtc, Guid propertyId, string templateCode, string audienceKind, string? audienceCode, DateOnly? onDate, int audienceSize,
        string statusCode, int? sentCount, CancellationToken ct)
    {
        if (propertyId != Property) return Task.FromResult<Guid?>(null);
        var id = Guid.NewGuid();
        Broadcasts.Add(new BroadcastRow
        {
            BroadcastId = id, PropertyId = propertyId, PropertyName = "Harborstone", TemplateCode = templateCode, AudienceKind = audienceKind, AudienceCode = audienceCode, OnDate = onDate,
            AudienceSize = audienceSize, StatusCode = statusCode, RequestedByKey = userKey, RequestedByName = "Requester", RequestedAtUtc = nowUtc, SentCount = sentCount,
        });
        return Task.FromResult<Guid?>(id);
    }

    public Task<bool> DecideBroadcastAsync(long userKey, DateTime nowUtc, Guid broadcastId, string statusCode, CancellationToken ct)
    {
        var b = Broadcasts.FirstOrDefault(x => x.BroadcastId == broadcastId);
        if (b is null || b.StatusCode != "PENDING" || b.RequestedByKey == userKey) return Task.FromResult(false);
        b.StatusCode = statusCode;
        return Task.FromResult(true);
    }

    public Task SetSentCountAsync(Guid broadcastId, int sentCount, CancellationToken ct)
    {
        var b = Broadcasts.First(x => x.BroadcastId == broadcastId);
        b.SentCount = sentCount;
        return Task.CompletedTask;
    }

    public Task<int> DeliverAsync(long userKey, DateTime nowUtc, DateOnly today, DeliveryRequest request, IReadOnlyList<(long ProfileKey, string Stage)> receivers, CancellationToken ct)
    {
        Deliveries.Add((request, receivers.Count));
        return Task.FromResult(receivers.Count);
    }

    public Task<WithdrawResult> WithdrawAsync(long userKey, DateTime nowUtc, Guid touchpointId, CancellationToken ct)
    {
        if (touchpointId == OpenItem) { Withdrawn.Add(touchpointId); return Task.FromResult(WithdrawResult.Done); }
        return Task.FromResult(touchpointId == DoneItem ? WithdrawResult.NotOpen : WithdrawResult.NotFound);
    }
}
