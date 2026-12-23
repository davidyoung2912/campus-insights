using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Services;

/// <summary>A saved watch the person may read.</summary>
public sealed record WatchedAutomation(Guid Id, string Title, WatchDef Watch);

/// <summary>A watched figure at one property in one month. Without a value it never fires.</summary>
public sealed record WatchedValue(string PropertyKeyText, string PropertyName, DateOnly Month, decimal? Value);

/// <summary>What the tools read of automations: nothing here saves, switches or drafts.</summary>
public interface IAutomationReader
{
    Task<IReadOnlyList<WatchedAutomation>> WatchesAsync(IReadOnlySet<string> permissions, CancellationToken ct);
    /// <summary>The watched figure for each property in each of the months the dry run reads.</summary>
    Task<IReadOnlyList<WatchedValue>> WatchValuesAsync(UserRecord user, IReadOnlySet<string> permissions, WatchDef watch, CancellationToken ct);
    /// <summary>What a listed trigger found over the dry run's days.</summary>
    Task<IReadOnlyList<TriggerHit>> TriggerHitsAsync(UserRecord user, string kind, string code, CancellationToken ct);
}

public interface IAutomationService : IAutomationReader
{
    Task<AutomationList> ListAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct);
    Task<AutomationList> CreateAsync(UserRecord user, IReadOnlySet<string> permissions, AutomationRequest request, CancellationToken ct);
    Task<AutomationDryRunData> DryRunAsync(UserRecord user, IReadOnlySet<string> permissions, AutomationRequest request, CancellationToken ct);
    Task<AutomationList> SwitchAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, bool on, CancellationToken ct);
    Task<AutomationUsedData> UseAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct);
    Task<AutomationList> DismissAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct);
    /// <summary>Drafts for what has happened since each automation was switched on. Returns how many were drafted.</summary>
    Task<int> RunAsync(CancellationToken ct);
}

public sealed class AutomationService(IAutomationStore store, IActionService actions, ICollaborationService collaboration, IAuditLog audit, IClock clock,
    IDataScopeService data, IUserStore users, IIdentityStore identity) : IAutomationService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static WatchDef? Watch(string? json) => json is null ? null : JsonSerializer.Deserialize<WatchDef>(json, Json);

    /// <summary>What a watch drafts says something about its figure, so only someone who may read the figure sees it.</summary>
    private static bool Visible(string? watchJson, IReadOnlySet<string> have) => Watch(watchJson) is not { } w || WatchRules.Allowed(w, have);

    public async Task<AutomationList> ListAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var manage = permissions.Contains(PermissionCodes.AutomationManage);
        var triggers = AutomationRules.Triggers();
        var items = (await store.ListAsync(null, ct)).Select(a => new AutomationData(a.Id, a.Title,
            Watch(a.WatchJson) is { } watch ? $"{WatchRules.Label(watch)} at a property, over a month"
                : triggers.FirstOrDefault(t => t.Kind == a.TriggerKindCode && t.Code == a.TriggerCode).Label ?? a.TriggerCode,
            a.ActionTitle, AutomationRules.Steps(a.ChecklistText), AutomationRules.Roles.FirstOrDefault(r => r.Code == a.NotifyRoleCode).Label ?? a.NotifyRoleCode,
            a.StateCode, a.CreatedByName, a.SwitchedByName,
            manage && AutomationRules.CannotSwitchOn(user.Id, a.CreatedByUserKey, a.StateCode) is null && Visible(a.WatchJson, permissions), manage && a.StateCode == AutomationRules.On,
            Visible(a.WatchJson, permissions) ? a.WatchAddress : null)).ToList();
        var drafts = (await store.DraftsAsync(user.Id, clock.UtcNow, null, ct)).Where(d => Visible(d.WatchJson, permissions)).Select(d => new AutomationDraftData(d.Id, d.AutomationTitle, d.ActionTitle,
            AutomationRules.Steps(d.ChecklistText), d.PropertyName, d.SourceText, d.CreatedAtUtc)).ToList();
        return new AutomationList(items, drafts, triggers.Select(t => new AutomationChoiceData(t.Kind, t.Code, t.Label)).ToList(),
            AutomationRules.Roles.Select(r => new AutomationRoleData(r.Code, r.Label)).ToList(), manage)
        {
            History = (await store.HistoryAsync(user.Id, clock.UtcNow, ct)).Where(h => Visible(h.WatchJson, permissions))
                .Select(h => new AutomationFireData(h.AutomationTitle, h.PropertyName, h.CreatedAtUtc, h.State)).ToList(),
        };
    }

    private static IReadOnlyList<string> Checked(AutomationRequest q)
    {
        var steps = (q.Checklist ?? []).Select(s => s?.Trim() ?? "").Where(s => s.Length > 0).ToList();
        var problems = AutomationRules.Problems(q.Title, q.TriggerKind, q.TriggerCode, q.ActionTitle, steps, q.NotifyRole);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        return steps;
    }

    /// <summary>A request with a watch takes its trigger from it, and only for a figure the person may read.</summary>
    private (AutomationRequest Request, WatchDef? Watch, string? Address) Resolve(AutomationRequest q, IReadOnlySet<string> have)
    {
        if (q.Watch is null)
            return q.TriggerKind == AutomationRules.Watch ? throw ApiException.Invalid("Start a watch from DataScope.") : (q, null, null);
        var (watch, address) = WatchRules.Read(q.Watch, clock.Today);
        if (!WatchRules.Allowed(watch, have)) throw ApiException.Forbidden();
        return (q with { TriggerKind = AutomationRules.Watch, TriggerCode = watch.Measure }, watch, address);
    }

    public async Task<AutomationList> CreateAsync(UserRecord user, IReadOnlySet<string> permissions, AutomationRequest request, CancellationToken ct)
    {
        var (q, watch, address) = Resolve(request, permissions);
        var steps = Checked(q);
        var id = await store.CreateAsync(q.Title!.Trim(), q.TriggerKind!, q.TriggerCode!, q.ActionTitle!.Trim(), string.Join('\n', steps), q.NotifyRole!, user.Id, clock.UtcNow, ct,
            watch is null ? null : JsonSerializer.Serialize(watch, Json), address);
        await audit.WriteAsync(user.ExternalSubject, "AUTOMATION_CREATED", "AUTOMATION", id, AuditOutcome.Success, new { trigger = q.TriggerCode }, ct);
        return await ListAsync(user, permissions, ct);
    }

    public async Task<AutomationDryRunData> DryRunAsync(UserRecord user, IReadOnlySet<string> permissions, AutomationRequest request, CancellationToken ct)
    {
        var (q, watch, _) = Resolve(request, permissions);
        Checked(q);
        var hits = watch is null
            ? await store.HitsAsync(q.TriggerKind!, q.TriggerCode!, clock.UtcNow.AddDays(-AutomationRules.DryRunDays), user.Id, clock.UtcNow, ct)
            : await WatchHitsAsync(watch, user, permissions, AutomationRules.DryRunDays / 30, ct);
        return new AutomationDryRunData(AutomationRules.DryRunDays, hits.Count, hits.Select(h => h.PropertyKey).Distinct().Count(),
            hits.Take(5).Select(h => $"{h.PropertyName}: {h.SourceText}").ToList());
    }

    public async Task<IReadOnlyList<WatchedAutomation>> WatchesAsync(IReadOnlySet<string> permissions, CancellationToken ct) =>
        (await store.ListAsync(null, ct)).Select(a => (a.Id, a.Title, Watch: Watch(a.WatchJson)))
            .Where(a => a.Watch is not null && WatchRules.Allowed(a.Watch, permissions)).Select(a => new WatchedAutomation(a.Id, a.Title, a.Watch!)).ToList();

    public async Task<IReadOnlyList<WatchedValue>> WatchValuesAsync(UserRecord user, IReadOnlySet<string> permissions, WatchDef watch, CancellationToken ct)
    {
        if (!WatchRules.Allowed(watch, permissions)) throw ApiException.Forbidden();
        var values = new List<WatchedValue>();
        foreach (var month in WatchRules.Months(clock.Today, AutomationRules.DryRunDays / 30))
        {
            var result = await data.ReadAsAsync(user, permissions, WatchRules.Spec(watch, month), ct);
            values.AddRange(result.Rows.Where(r => r.Depth == 1 && !r.IsOther).Select(r => new WatchedValue(r.Path[0].Key, r.Path[0].Label, month, r.Total[0].Value)));
        }
        return values;
    }

    public Task<IReadOnlyList<TriggerHit>> TriggerHitsAsync(UserRecord user, string kind, string code, CancellationToken ct) =>
        store.HitsAsync(kind, code, clock.UtcNow.AddDays(-AutomationRules.DryRunDays), user.Id, clock.UtcNow, ct);

    /// <summary>One hit for each property past the limit in each of the latest whole months. The source code holds the month, so a month is drafted once.</summary>
    private async Task<IReadOnlyList<TriggerHit>> WatchHitsAsync(WatchDef watch, UserRecord user, IReadOnlySet<string> permissions, int months, CancellationToken ct)
    {
        var found = new List<(Guid PropertyId, string PropertyName, DateOnly Month)>();
        foreach (var month in WatchRules.Months(clock.Today, months))
        {
            var result = await data.ReadAsAsync(user, permissions, WatchRules.Spec(watch, month), ct);
            foreach (var row in result.Rows.Where(r => r.Depth == 1 && !r.IsOther && WatchRules.Breached(watch, r.Total[0].Value)))
                if (Guid.TryParse(row.Path[0].Key, out var property)) found.Add((property, row.Path[0].Label, month));
        }
        if (found.Count == 0) return [];
        var keys = await store.PropertyKeysAsync(found.Select(f => f.PropertyId).Distinct().ToList(), ct);
        return found.Where(f => keys.ContainsKey(f.PropertyId)).Select(f => new TriggerHit($"WAT-{f.PropertyId:N}-{f.Month:yyyyMM}", keys[f.PropertyId], f.PropertyName,
            $"{WatchRules.Label(watch)} in {f.Month.ToString("MMMM yyyy", CultureInfo.InvariantCulture)}", f.Month.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))).ToList();
    }

    public async Task<AutomationList> SwitchAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, bool on, CancellationToken ct)
    {
        var a = (await store.ListAsync(id, ct)).FirstOrDefault() ?? throw ApiException.NotFound();
        if (on && AutomationRules.CannotSwitchOn(user.Id, a.CreatedByUserKey, a.StateCode) is { } why) throw ApiException.Conflict(why);
        if (on && !Visible(a.WatchJson, permissions)) throw ApiException.Forbidden("Switching on a watch needs access to the figure it watches.");
        if (!await store.SwitchAsync(a.AutomationKey, on ? AutomationRules.On : AutomationRules.Off, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("It has changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, on ? "AUTOMATION_ON" : "AUTOMATION_OFF", "AUTOMATION", id, AuditOutcome.Success, null, ct);
        return await ListAsync(user, permissions, ct);
    }

    private async Task<AutomationDraftRow> DraftAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct) =>
        (await store.DraftsAsync(user.Id, clock.UtcNow, draftId, ct)).FirstOrDefault(d => Visible(d.WatchJson, permissions)) ?? throw ApiException.NotFound();

    /// <summary>The person using a draft creates the action, under their own name and permissions.</summary>
    public async Task<AutomationUsedData> UseAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct)
    {
        var d = await DraftAsync(user, permissions, draftId, ct);
        if (!await store.CloseDraftAsync(d.DraftKey, "USED", user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Someone else has dealt with it.");
        var action = await actions.CreateActionAsync(user, new ActionCreateRequest(d.ActionTitle, $"{d.SourceText} (drafted by the automation: {d.AutomationTitle})", "MEDIUM",
            clock.Today.AddDays(AutomationRules.DueDays), user.PublicId, d.PropertyId, null, null, AnalysisAddress: d.WatchAddress), ct);
        foreach (var step in AutomationRules.Steps(d.ChecklistText))
            await collaboration.AddChecklistAsync(user, action.ActionId, new ChecklistCreateRequest(step), ct);
        await audit.WriteAsync(user.ExternalSubject, "AUTOMATION_DRAFT_USED", "ACTION", action.ActionId, AuditOutcome.Success, null, ct);
        return new AutomationUsedData(action.ActionId);
    }

    public async Task<AutomationList> DismissAsync(UserRecord user, IReadOnlySet<string> permissions, Guid draftId, CancellationToken ct)
    {
        var d = await DraftAsync(user, permissions, draftId, ct);
        if (!await store.CloseDraftAsync(d.DraftKey, "DISMISSED", user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Someone else has dealt with it.");
        await audit.WriteAsync(user.ExternalSubject, "AUTOMATION_DRAFT_DISMISSED", "AUTOMATION", draftId, AuditOutcome.Success, null, ct);
        return await ListAsync(user, permissions, ct);
    }

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var drafted = 0;
        foreach (var a in (await store.ListAsync(null, ct)).Where(a => a.StateCode == AutomationRules.On && a.SwitchedAtUtc is not null))
        {
            var watch = Watch(a.WatchJson);
            IReadOnlyList<string> needed = [];
            IReadOnlyList<TriggerHit> hits;
            if (watch is null) hits = await store.HitsAsync(a.TriggerKindCode, a.TriggerCode, a.SwitchedAtUtc!.Value, null, clock.UtcNow, ct);
            else
            {
                // A watch reads as the person who made it, within their access today. Without it, or without the figure, it drafts nothing.
                var owner = await users.FindByIdAsync(a.CreatedByUserKey, ct);
                if (owner is null || owner.UserStatusCode != UserStatuses.Active) continue;
                var have = (await identity.PermissionsAsync(owner.Id, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);
                if (!WatchRules.Allowed(watch, have)) continue;
                needed = WatchRules.Required(watch)!;
                // The latest whole month, not only what has ended since it was switched on: each month is drafted once.
                hits = await WatchHitsAsync(watch, owner, have, 1, ct);
            }
            foreach (var hit in hits)
            {
                if (drafted >= AutomationRules.MaxPerRun) return drafted;
                if (await store.DraftAsync(a, hit, clock.UtcNow, needed, ct)) drafted++;
            }
        }
        return drafted;
    }
}
