using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Roll-outs, read only.</summary>
public interface IRollOutReader
{
    Task<IReadOnlyList<RollOutSummary>> ListAsync(UserRecord user, CancellationToken ct);
    Task<RollOutDetail> GetAsync(UserRecord user, Guid rollOutId, CancellationToken ct);
}

public interface IRollOutService : IRollOutReader
{
    Task<RollOutDetail> CreateAsync(UserRecord user, RollOutCreateRequest request, CancellationToken ct);
}

/// <summary>
/// One piece of work across several properties, run by the person who starts it (collaboration C10, CAS-09). The actions are ordinary actions under one initiative code, and the
/// progress grid is read from them. No owner is assigned: each property's team takes its own.
/// </summary>
public sealed class RollOutService(IRollOutStore store, IAuditLog audit, IClock clock) : IRollOutService
{
    public async Task<IReadOnlyList<RollOutSummary>> ListAsync(UserRecord user, CancellationToken ct)
    {
        var heads = await store.ListAsync(user.Id, clock.UtcNow, null, ct);
        var actions = (await store.ActionsAsync(user.Id, clock.UtcNow, heads.Select(h => h.RollOutKey).ToList(), ct)).ToLookup(a => a.RollOutKey);
        return heads.Select(h => Summary(user, h, actions[h.RollOutKey].ToList())).ToList();
    }

    public async Task<RollOutDetail> GetAsync(UserRecord user, Guid rollOutId, CancellationToken ct)
    {
        var head = (await store.ListAsync(user.Id, clock.UtcNow, rollOutId, ct)).FirstOrDefault() ?? throw ApiException.NotFound();
        var actions = await store.ActionsAsync(user.Id, clock.UtcNow, [head.RollOutKey], ct);
        var rows = actions.Where(a => a.Visible).Select(a => new RollOutRow(a.PropertyId, a.PropertyName, a.ActionId, a.StatusCode, a.OwnerName, a.DueDate,
            a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled) && a.DueDate is { } due && due < clock.Today,
            a.CompletedAtUtc is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null)).ToList();
        return new RollOutDetail(Summary(user, head, actions), head.DescriptionText, rows);
    }

    public async Task<RollOutDetail> CreateAsync(UserRecord user, RollOutCreateRequest r, CancellationToken ct)
    {
        var properties = r.PropertyIds?.Distinct().ToList() ?? [];
        var priority = r.PriorityCode?.Trim().ToUpperInvariant();
        if (RollOutRules.Problem(r.Title, r.Description, properties.Count, r.DueDate, clock.Today) is { } problem) throw Invalid("title", problem);
        if (priority is null || !Lifecycle.Levels.Contains(priority)) throw Invalid("priorityCode", $"Use one of {string.Join(", ", Lifecycle.Levels)}.");

        var id = Guid.NewGuid();
        var code = RollOutRules.Code(clock.Today, id);
        var description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        var actions = properties.Select(p => new NewRollOutAction(p, $"ACT-M-{Guid.NewGuid():N}"[..16].ToUpperInvariant())).ToList();
        var made = await store.CreateAsync(user.Id, clock.UtcNow, new NewRollOut(id, r.Title!.Trim(), description, priority, r.DueDate, code, actions), ct)
            ?? throw Invalid("propertyIds", "Choose from your properties.");
        await audit.WriteAsync(user.ExternalSubject, "ROLLOUT_STARTED", "ROLLOUT", id, AuditOutcome.Success, new { properties = made.Count }, ct);
        foreach (var actionId in made)
            await audit.WriteAsync(user.ExternalSubject, "ACTION_CREATED", "ACTION", actionId, AuditOutcome.Success, new { priority, rollOutId = id }, ct);
        return await GetAsync(user, id, ct);
    }

    private RollOutSummary Summary(UserRecord user, RollOutHeadRow h, IReadOnlyList<RollOutActionRow> actions)
    {
        var p = RollOutRules.Count(actions.Where(a => a.Visible).Select(a => (a.StatusCode, a.DueDate)).ToList(), clock.Today);
        return new RollOutSummary(h.Id, h.Title, h.InitiativeCode, h.PriorityCode, h.DueDate, h.LeadName, h.LeadUserKey == user.Id, p.Total, p.Done, p.Blocked, p.Late, p.Open,
            actions.Count(a => !a.Visible && a.StatusCode != Lifecycle.Cancelled));
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
