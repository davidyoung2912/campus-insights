using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public sealed class ResponsibilityServiceTests
{
    private static readonly UserRecord User = new() { Id = 1, PublicId = Guid.NewGuid(), ExternalSubject = "demo.pm.e001" };
    private static readonly Guid Item = Guid.NewGuid();

    private sealed class FixedClock : IClock { public DateTime UtcNow => new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc); }

    private static (ResponsibilityService Service, FakeResponsibilityStore Store) Make(OwnershipRow? ownership = null)
    {
        var store = new FakeResponsibilityStore { Ownership = ownership };
        return (new ResponsibilityService(store, new NoAudit(), new FixedClock()), store);
    }

    [Fact]
    public async Task Returning_or_moving_someone_elses_item_needs_a_reason()
    {
        var (svc, store) = Make(new OwnershipRow { DutyCode = "TURNS", OwnerUserId = Guid.NewGuid(), OwnerName = "A", IsMine = true });
        await Assert.ThrowsAsync<ApiException>(() => svc.NotMineAsync(User, Item, new OwnershipReturnRequest("no"), false, true, default));
        await Assert.ThrowsAsync<ApiException>(() => svc.AssignAsync(User, Item, new OwnershipAssignRequest(Guid.NewGuid(), null), false, default));
        Assert.Equal(0, store.Writes);
    }

    [Theory]
    [InlineData(true, false, true, true)]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, true, true)]
    [InlineData(true, false, false, false)]
    public async Task The_owner_or_a_manager_may_assign(bool isMine, bool manager, bool mayWrite, bool expected)
    {
        var (svc, _) = Make(new OwnershipRow { DutyCode = "TURNS", OwnerUserId = Guid.NewGuid(), OwnerName = "A", IsMine = isMine });
        Assert.Equal(expected, (await svc.OwnershipAsync(User, Item, manager, mayWrite, default)).CanAssign);
    }

    [Fact]
    public async Task A_place_the_caller_sees_only_part_of_cannot_be_changed()
    {
        var (svc, store) = Make();
        var region = Guid.NewGuid();
        store.Scopes.Add(new ScopeRow { ScopeTypeCode = "REGION", ScopeId = region, ScopeName = "East", SeesAll = false });
        await Assert.ThrowsAsync<ApiException>(() => svc.SetAsync(User, new ResponsibilitySetRequest("REGION", region, "TURNS", Guid.NewGuid(), null), default));
        Assert.Equal(0, store.Writes);
    }
}
