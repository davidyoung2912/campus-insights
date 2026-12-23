using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IAutomationService
{
    Task<AutomationList> ListAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<AutomationList> CreateAsync(UserRecord user, IReadOnlySet<string> permissions, AutomationRequest request, CancellationToken ct);
    Task<AutomationDryRunData> DryRunAsync(UserRecord user, AutomationRequest request, CancellationToken ct);
    Task<AutomationList> SwitchAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, bool on, CancellationToken ct);
    Task<AutomationUsedData> UseAsync(UserRecord user, Guid draftId, CancellationToken ct);
    Task<AutomationList> DismissAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct);
    /// <summary>Drafts for what has happened since each automation was switched on. Returns how many were drafted.</summary>
    Task<int> RunAsync(CancellationToken ct);
}

public sealed class AutomationService(IAutomationStore store, IActionService actions, ICollaborationService collaboration, IAuditLog audit, IClock clock) : IAutomationService
{
    public async Task<AutomationList> ListAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var manage = permissions.Contains(PermissionCodes.AutomationManage);
        var triggers = AutomationRules.Triggers();
        var items = (await store.ListAsync(null, ct)).Select(a => new AutomationData(a.Id, a.Title,
            triggers.FirstOrDefault(t => t.Kind == a.TriggerKindCode && t.Code == a.TriggerCode).Label ?? a.TriggerCode,
            a.ActionTitle, AutomationRules.Steps(a.ChecklistText), AutomationRules.Roles.FirstOrDefault(r => r.Code == a.NotifyRoleCode).Label ?? a.NotifyRoleCode,
            a.StateCode, a.CreatedByName, a.SwitchedByName,
            manage && AutomationRules.CannotSwitchOn(user.Id, a.CreatedByUserKey, a.StateCode) is null, manage && a.StateCode == AutomationRules.On)).ToList();
        var drafts = (await store.DraftsAsync(user.Id, clock.UtcNow, null, ct)).Select(d => new AutomationDraftData(d.Id, d.AutomationTitle, d.ActionTitle,
            AutomationRules.Steps(d.ChecklistText), d.PropertyName, d.SourceText, d.CreatedAtUtc)).ToList();
        return new AutomationList(items, drafts, triggers.Select(t => new AutomationChoiceData(t.Kind, t.Code, t.Label)).ToList(),
            AutomationRules.Roles.Select(r => new AutomationRoleData(r.Code, r.Label)).ToList(), manage)
        {
            History = await store.HistoryAsync(user.Id, clock.UtcNow, ct),
        };
    }

    private static IReadOnlyList<string> Checked(AutomationRequest q)
    {
        var steps = (q.Checklist ?? []).Select(s => s?.Trim() ?? "").Where(s => s.Length > 0).ToList();
        var problems = AutomationRules.Problems(q.Title, q.TriggerKind, q.TriggerCode, q.ActionTitle, steps, q.NotifyRole);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        return steps;
    }

    public async Task<AutomationList> CreateAsync(UserRecord user, IReadOnlySet<string> permissions, AutomationRequest q, CancellationToken ct)
    {
        var steps = Checked(q);
        var id = await store.CreateAsync(q.Title!.Trim(), q.TriggerKind!, q.TriggerCode!, q.ActionTitle!.Trim(), string.Join('\n', steps), q.NotifyRole!, user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "AUTOMATION_CREATED", "AUTOMATION", id, AuditOutcome.Success, new { trigger = q.TriggerCode }, ct);
        return await ListAsync(user, permissions, ct);
    }

    public async Task<AutomationDryRunData> DryRunAsync(UserRecord user, AutomationRequest q, CancellationToken ct)
    {
        Checked(q);
        var hits = await store.HitsAsync(q.TriggerKind!, q.TriggerCode!, clock.UtcNow.AddDays(-AutomationRules.DryRunDays), user.Id, clock.UtcNow, ct);
        return new AutomationDryRunData(AutomationRules.DryRunDays, hits.Count, hits.Select(h => h.PropertyKey).Distinct().Count(),
            hits.Take(5).Select(h => $"{h.PropertyName}: {h.SourceText}").ToList());
    }

    public async Task<AutomationList> SwitchAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, bool on, CancellationToken ct)
    {
        var a = (await store.ListAsync(id, ct)).FirstOrDefault() ?? throw ApiException.NotFound();
        if (on && AutomationRules.CannotSwitchOn(user.Id, a.CreatedByUserKey, a.StateCode) is { } why) throw ApiException.Conflict(why);
        if (!await store.SwitchAsync(a.AutomationKey, on ? AutomationRules.On : AutomationRules.Off, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("It has changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, on ? "AUTOMATION_ON" : "AUTOMATION_OFF", "AUTOMATION", id, AuditOutcome.Success, null, ct);
        return await ListAsync(user, permissions, ct);
    }

    private async Task<AutomationDraftRow> DraftAsync(UserRecord user, Guid draftId, CancellationToken ct) =>
        (await store.DraftsAsync(user.Id, clock.UtcNow, draftId, ct)).FirstOrDefault() ?? throw ApiException.NotFound();

    /// <summary>The person using a draft creates the action, under their own name and permissions.</summary>
    public async Task<AutomationUsedData> UseAsync(UserRecord user, Guid draftId, CancellationToken ct)
    {
        var d = await DraftAsync(user, draftId, ct);
        if (!await store.CloseDraftAsync(d.DraftKey, "USED", user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Someone else has dealt with it.");
        var action = await actions.CreateActionAsync(user, new ActionCreateRequest(d.ActionTitle, $"{d.SourceText} (drafted by the automation: {d.AutomationTitle})", "MEDIUM",
            clock.Today.AddDays(AutomationRules.DueDays), user.PublicId, d.PropertyId, null, null), ct);
        foreach (var step in AutomationRules.Steps(d.ChecklistText))
            await collaboration.AddChecklistAsync(user, action.ActionId, new ChecklistCreateRequest(step), ct);
        await audit.WriteAsync(user.ExternalSubject, "AUTOMATION_DRAFT_USED", "ACTION", action.ActionId, AuditOutcome.Success, null, ct);
        return new AutomationUsedData(action.ActionId);
    }

    public async Task<AutomationList> DismissAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct)
    {
        var d = await DraftAsync(user, draftId, ct);
        if (!await store.CloseDraftAsync(d.DraftKey, "DISMISSED", user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Someone else has dealt with it.");
        await audit.WriteAsync(user.ExternalSubject, "AUTOMATION_DRAFT_DISMISSED", "AUTOMATION", draftId, AuditOutcome.Success, null, ct);
        return await ListAsync(user, permissions, ct);
    }

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var drafted = 0;
        foreach (var a in (await store.ListAsync(null, ct)).Where(a => a.StateCode == AutomationRules.On && a.SwitchedAtUtc is not null))
        {
            foreach (var hit in await store.HitsAsync(a.TriggerKindCode, a.TriggerCode, a.SwitchedAtUtc!.Value, null, clock.UtcNow, ct))
            {
                if (drafted >= AutomationRules.MaxPerRun) return drafted;
                if (await store.DraftAsync(a, hit, clock.UtcNow, ct)) drafted++;
            }
        }
        return drafted;
    }
}
