using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Places, read only.</summary>
public interface IPlaceReader
{
    Task<PlaceList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<PlacePage> PageAsync(UserRecord user, IReadOnlySet<string> have, string? kind, Guid? id, string? dutyCode, CancellationToken ct);
}

public interface IPlaceService : IPlaceReader
{
    Task<PlaceThreadHeader> ThreadAsync(UserRecord user, IReadOnlySet<string> have, Guid threadId, CancellationToken ct);
    Task<PlaceThreadHeader> StartThreadAsync(UserRecord user, IReadOnlySet<string> have, PlaceThreadRequest request, CancellationToken ct);
    Task<PlacePage> ArchiveAsync(UserRecord user, IReadOnlySet<string> have, PlaceArchiveRequest request, CancellationToken ct);
}

/// <summary>Place pages (collaboration C4b, ROM-01..05). A project's page follows the project's own rule, finance included.</summary>
public sealed class PlaceService(IPlaceStore store, IClock clock, IAuditLog audit) : IPlaceService
{
    public async Task<PlaceList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct) =>
        new(await store.ListAsync(user.Id, clock.UtcNow, have.Contains(PermissionCodes.FinanceRead), ct),
            RoomRules.ThreadTypes.Select(t => new PlaceThreadType(t.Code, t.Label)).ToList());

    public async Task<PlacePage> PageAsync(UserRecord user, IReadOnlySet<string> have, string? kind, Guid? id, string? dutyCode, CancellationToken ct)
    {
        var place = await FindAsync(user, have, kind, id, dutyCode, ct);
        return await store.PageAsync(user.Id, clock.UtcNow, clock.Today, place, !place.Archived,
            RoomRules.CanArchive(place.Kind) && !place.Archived && have.Contains(PermissionCodes.ActionsWrite), ct);
    }

    public async Task<PlaceThreadHeader> ThreadAsync(UserRecord user, IReadOnlySet<string> have, Guid threadId, CancellationToken ct)
    {
        var found = await store.ThreadAsync(user.Id, clock.UtcNow, threadId, ct);
        if (found is not { } hit || hit.Place.Kind == RoomRules.Project && !have.Contains(PermissionCodes.FinanceRead)) throw ApiException.NotFound();
        var (thread, place) = hit;
        return new PlaceThreadHeader(thread.Id, thread.Type, thread.Title, !place.Archived,
            new PlaceSummary(place.Kind, place.Id, place.DutyCode, place.Name, 0, null, place.Archived));
    }

    public async Task<PlaceThreadHeader> StartThreadAsync(UserRecord user, IReadOnlySet<string> have, PlaceThreadRequest r, CancellationToken ct)
    {
        if (RoomRules.ThreadProblem(r.Type, r.Title) is { } problem) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["title"] = [problem] });
        var place = await FindAsync(user, have, r.Kind, r.PlaceId, r.DutyCode, ct);
        if (place.Archived) throw ApiException.Conflict("This page is archived and read only.");
        var id = await store.StartThreadAsync(user.Id, clock.UtcNow, place, r.Type!, r.Title!.Trim(), ct);
        await audit.WriteAsync(user.ExternalSubject, "PLACE_THREAD_STARTED", "ROOM_THREAD", id, AuditOutcome.Success, new { place.Kind }, ct);
        return await ThreadAsync(user, have, id, ct);
    }

    public async Task<PlacePage> ArchiveAsync(UserRecord user, IReadOnlySet<string> have, PlaceArchiveRequest r, CancellationToken ct)
    {
        var place = await FindAsync(user, have, RoomRules.Project, r.PlaceId, null, ct);
        await store.ArchiveAsync(user.Id, clock.UtcNow, place, ct);
        await audit.WriteAsync(user.ExternalSubject, "PLACE_ARCHIVED", "PROJECT", r.PlaceId, AuditOutcome.Success, null, ct);
        return await PageAsync(user, have, RoomRules.Project, r.PlaceId, null, ct);
    }

    private async Task<PlaceRef> FindAsync(UserRecord user, IReadOnlySet<string> have, string? kind, Guid? id, string? dutyCode, CancellationToken ct)
    {
        if (kind is null || !RoomRules.Kinds.Contains(kind)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["kind"] = ["Choose a kind of place."] });
        if (kind == RoomRules.Project && !have.Contains(PermissionCodes.FinanceRead)) throw ApiException.NotFound();
        return await store.FindAsync(user.Id, clock.UtcNow, kind, id, dutyCode, ct) ?? throw ApiException.NotFound();
    }
}
