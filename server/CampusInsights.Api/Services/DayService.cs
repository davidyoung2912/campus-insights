using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>The day board, read only.</summary>
public interface IDayReader
{
    Task<DayBoard> BoardAsync(UserRecord user, IReadOnlySet<string> have, Guid? propertyId, CancellationToken ct);
}

public interface IDayService : IDayReader
{
    Task<DayBoard> AddEntryAsync(UserRecord user, IReadOnlySet<string> have, DayEntryRequest request, CancellationToken ct);
    Task<DayBoard> PassAsync(UserRecord user, IReadOnlySet<string> have, Guid entryId, DayPassRequest request, CancellationToken ct);
    Task<DayBoard> AcknowledgeAsync(UserRecord user, IReadOnlySet<string> have, Guid entryId, CancellationToken ct);
    Task<DayBoard> DoneAsync(UserRecord user, IReadOnlySet<string> have, Guid entryId, CancellationToken ct);
    Task<DayBoard> AddCheckAsync(UserRecord user, IReadOnlySet<string> have, DayCheckRequest request, CancellationToken ct);
    Task<DayBoard> TickAsync(UserRecord user, IReadOnlySet<string> have, Guid checkId, DayTickRequest request, CancellationToken ct);
    Task<DayBoard> RemoveCheckAsync(UserRecord user, IReadOnlySet<string> have, Guid checkId, CancellationToken ct);
}

/// <summary>
/// The site team's day (collaboration C4d, DAY-01..05). Living staff keep it in their own app; Campus Insights staff with access to the property see and use the same book.
/// </summary>
public sealed class DayService(IDayStore store, IClock clock, IAuditLog audit) : IDayService
{
    /// <summary>A Living team account writes by holding its app; Campus Insights staff need ACTIONS.WRITE.</summary>
    private static bool Writes(UserRecord user, IReadOnlySet<string> have) =>
        user.AccessDomainCode == AccessRules.LivingStaff || have.Contains(PermissionCodes.ActionsWrite);

    public async Task<DayBoard> BoardAsync(UserRecord user, IReadOnlySet<string> have, Guid? propertyId, CancellationToken ct)
    {
        var properties = await store.PropertiesAsync(user.Id, clock.UtcNow, ct);
        var property = (propertyId is null ? properties.FirstOrDefault() : properties.FirstOrDefault(p => p.Id == propertyId)) ?? throw ApiException.NotFound();
        return await store.BoardAsync(user.Id, clock.UtcNow, clock.Today, property, properties.Select(p => new DayPlace(p.Id, p.Name)).ToList(), Writes(user, have), ct);
    }

    public async Task<DayBoard> AddEntryAsync(UserRecord user, IReadOnlySet<string> have, DayEntryRequest r, CancellationToken ct)
    {
        Require(user, have);
        var due = r.DueDate ?? clock.Today;
        if (DayRules.EntryProblem(r.Type, r.DutyCode, r.UnitCode, r.Text, due, clock.Today) is { } problem) throw Invalid("text", problem);
        var property = await PropertyAsync(user, r.PropertyId, ct);
        var unit = string.IsNullOrWhiteSpace(r.UnitCode) ? null : r.UnitCode.Trim();
        var id = await store.AddEntryAsync(user.Id, clock.UtcNow, new NewDayEntry(property.Key, r.Type!, r.DutyCode!, unit, r.Text!.Trim(), due), ct);
        // The words are not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "DAY_ENTRY_ADDED", "DAY_ENTRY", id, AuditOutcome.Success, new { r.Type, r.DutyCode }, ct);
        return await BoardAsync(user, have, property.Id, ct);
    }

    public async Task<DayBoard> PassAsync(UserRecord user, IReadOnlySet<string> have, Guid entryId, DayPassRequest r, CancellationToken ct)
    {
        if (!ResponsibilityRules.IsDuty(r.DutyCode)) throw Invalid("dutyCode", "Choose who it is for.");
        var entry = await EntryAsync(user, have, entryId, ct);
        if (entry.Done) throw ApiException.Conflict("That is already done.");
        if (!await store.PassAsync(user.Id, clock.UtcNow, entryId, entry, r.DutyCode!, r.UserId, ct)) throw Invalid("userId", "Choose someone who can see this property.");
        await audit.WriteAsync(user.ExternalSubject, "DAY_ENTRY_PASSED", "DAY_ENTRY", entryId, AuditOutcome.Success, new { r.DutyCode }, ct);
        return await BoardAsync(user, have, entry.PropertyId, ct);
    }

    public async Task<DayBoard> AcknowledgeAsync(UserRecord user, IReadOnlySet<string> have, Guid entryId, CancellationToken ct)
    {
        var entry = await EntryAsync(user, have, entryId, ct);
        if (entry.ByKey == user.Id || entry.ToKey is { } to && to != user.Id) throw ApiException.Forbidden("Only who it was passed to can acknowledge it.");
        if (entry.Done || !await store.AcknowledgeAsync(user.Id, clock.UtcNow, entryId, entry, ct)) throw ApiException.Conflict("It was already acknowledged or done.");
        await audit.WriteAsync(user.ExternalSubject, "DAY_ENTRY_ACKNOWLEDGED", "DAY_ENTRY", entryId, AuditOutcome.Success, null, ct);
        return await BoardAsync(user, have, entry.PropertyId, ct);
    }

    public async Task<DayBoard> DoneAsync(UserRecord user, IReadOnlySet<string> have, Guid entryId, CancellationToken ct)
    {
        var entry = await EntryAsync(user, have, entryId, ct);
        await store.DoneAsync(user.Id, clock.UtcNow, entry.Key, ct);
        await audit.WriteAsync(user.ExternalSubject, "DAY_ENTRY_DONE", "DAY_ENTRY", entryId, AuditOutcome.Success, null, ct);
        return await BoardAsync(user, have, entry.PropertyId, ct);
    }

    public async Task<DayBoard> AddCheckAsync(UserRecord user, IReadOnlySet<string> have, DayCheckRequest r, CancellationToken ct)
    {
        Require(user, have);
        var property = await PropertyAsync(user, r.PropertyId, ct);
        if (DayRules.ChecklistProblem(r.Title, r.Cadence, r.DutyCode, await store.CheckCountAsync(property.Key, ct)) is { } problem) throw Invalid("title", problem);
        await store.AddCheckAsync(user.Id, clock.Today, property.Key, r.Title!.Trim(), r.Cadence!, r.DutyCode!, ct);
        await audit.WriteAsync(user.ExternalSubject, "DAY_CHECK_ADDED", "PROPERTY", property.Id, AuditOutcome.Success, new { r.Cadence, r.DutyCode }, ct);
        return await BoardAsync(user, have, property.Id, ct);
    }

    public async Task<DayBoard> TickAsync(UserRecord user, IReadOnlySet<string> have, Guid checkId, DayTickRequest r, CancellationToken ct)
    {
        var check = await CheckAsync(user, have, checkId, ct);
        await store.TickAsync(user.Id, clock.UtcNow, check.Key, DayRules.PeriodOf(check.Cadence, clock.Today), r.Done, ct);
        return await BoardAsync(user, have, check.PropertyId, ct);
    }

    public async Task<DayBoard> RemoveCheckAsync(UserRecord user, IReadOnlySet<string> have, Guid checkId, CancellationToken ct)
    {
        var check = await CheckAsync(user, have, checkId, ct);
        await store.RemoveCheckAsync(clock.Today, check.Key, ct);
        await audit.WriteAsync(user.ExternalSubject, "DAY_CHECK_REMOVED", "PROPERTY", check.PropertyId, AuditOutcome.Success, null, ct);
        return await BoardAsync(user, have, check.PropertyId, ct);
    }

    private static void Require(UserRecord user, IReadOnlySet<string> have)
    {
        if (!Writes(user, have)) throw ApiException.Forbidden();
    }

    private async Task<DayProperty> PropertyAsync(UserRecord user, Guid id, CancellationToken ct) =>
        (await store.PropertiesAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(p => p.Id == id) ?? throw ApiException.NotFound();

    private async Task<DayEntryRef> EntryAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        Require(user, have);
        return await store.EntryAsync(user.Id, clock.UtcNow, id, ct) ?? throw ApiException.NotFound();
    }

    private async Task<DayCheckRef> CheckAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        Require(user, have);
        return await store.CheckAsync(user.Id, clock.UtcNow, id, ct) ?? throw ApiException.NotFound();
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
