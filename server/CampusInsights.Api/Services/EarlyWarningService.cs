using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>The horizon, read only.</summary>
public interface IHorizonReader
{
    Task<Horizon> HorizonAsync(UserRecord user, IReadOnlySet<string> have, int? days, CancellationToken ct);
}

public interface IEarlyWarningService : IHorizonReader
{
    Task<int> RunKnockOnAsync(CancellationToken ct);
    Task<IReadOnlyList<KnockOnAlertData>> AlertsAsync(UserRecord user, CancellationToken ct);
    Task<IReadOnlyList<KnockOnAlertData>> RespondAsync(UserRecord user, Guid alertId, KnockOnResponseRequest request, CancellationToken ct);
    Task<IReadOnlyList<KnockOnRuleData>> RulesAsync(CancellationToken ct);
    Task<IReadOnlyList<KnockOnRuleData>> SetRuleAsync(UserRecord user, string code, KnockOnRuleRequest request, CancellationToken ct);
    Task<HeadsUpBoard> HeadsUpsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<HeadsUpBoard> RaiseHeadsUpAsync(UserRecord user, IReadOnlySet<string> have, HeadsUpRequest request, CancellationToken ct);
    Task<HeadsUpBoard> CloseHeadsUpAsync(UserRecord user, IReadOnlySet<string> have, Guid id, HeadsUpCloseRequest request, CancellationToken ct);
}

/// <summary>Early warning (collaboration C5): the horizon, knock-on alerts and heads-ups. Nothing here scores a person.</summary>
public sealed class EarlyWarningService(IEarlyWarningStore store, IClock clock, IAuditLog audit) : IEarlyWarningService
{
    public async Task<Horizon> HorizonAsync(UserRecord user, IReadOnlySet<string> have, int? days, CancellationToken ct)
    {
        var window = EarlyWarningRules.Window(days);
        var today = clock.Today;
        var places = (await store.PlacesAsync(user.Id, clock.UtcNow, ct)).ToDictionary(p => p.Key);
        var owned = await store.OwnedAsync(user.Id, clock.UtcNow, ct);
        var facts = await store.FactsAsync(user.Id, clock.UtcNow, today, today.AddDays(window), ct);

        var items = facts
            .Select(f => (Fact: f, Kind: EarlyWarningRules.Kind(f.Kind)))
            .Where(x => have.Contains(x.Kind.Permission))
            .Select(x =>
            {
                var (f, kind) = x;
                var place = f.PropertyKey is { } key ? places.GetValueOrDefault(key) : null;
                // A company-wide thing has no property to look an owner up at.
                var hasOwner = f.PropertyKey is not { } k || owned.Contains((k, kind.Duty));
                var (code, rule) = EarlyWarningRules.Readiness(f, hasOwner, today);
                var projected = f.Basis is not null && f.Date >= today;
                return new HorizonItem(kind.Code, kind.Label, f.Label, f.Date, f.Count, place?.Id, place?.Name, kind.Duty, ResponsibilityRules.Label(kind.Duty),
                    code, rule, kind.Route, projected, projected ? f.Basis : null, projected ? f.Date.DayNumber - today.DayNumber : null);
            })
            .OrderBy(i => i.Date).ThenBy(i => i.PropertyName, StringComparer.Ordinal).ThenBy(i => i.Label, StringComparer.Ordinal).ToList();

        var load = EarlyWarningRules.Load(items.Select(i => (i.DutyCode, i.Date, i.Count)), today)
            .Select(l => new HorizonLoad(l.Duty, ResponsibilityRules.Label(l.Duty), l.Week, l.Count)).ToList();
        return new Horizon(today, window, items, load);
    }

    public Task<int> RunKnockOnAsync(CancellationToken ct) => store.RaiseAsync(clock.UtcNow, clock.Today, ct);

    public Task<IReadOnlyList<KnockOnAlertData>> AlertsAsync(UserRecord user, CancellationToken ct) =>
        store.AlertsAsync(user.Id, clock.UtcNow.AddDays(-EarlyWarningRules.AlertShownDays), ct);

    public async Task<IReadOnlyList<KnockOnAlertData>> RespondAsync(UserRecord user, Guid alertId, KnockOnResponseRequest request, CancellationToken ct)
    {
        if (request.Response is not { } response || !EarlyWarningRules.Responses.Contains(response)) throw Invalid("response", "Choose an answer from the list.");
        if (!await store.RespondAsync(user.Id, alertId, response, clock.UtcNow, ct)) throw ApiException.NotFound();
        return await AlertsAsync(user, ct);
    }

    public Task<IReadOnlyList<KnockOnRuleData>> RulesAsync(CancellationToken ct) => store.RulesAsync(ct);

    public async Task<IReadOnlyList<KnockOnRuleData>> SetRuleAsync(UserRecord user, string code, KnockOnRuleRequest request, CancellationToken ct)
    {
        if (EarlyWarningRules.KnockOn(code) is null || !await store.SetRuleAsync(code, request.Enabled, clock.UtcNow, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "KNOCKON_RULE_SET", "KNOCKON_RULE", null, AuditOutcome.Success, new { code, request.Enabled }, ct);
        return await store.RulesAsync(ct);
    }

    public async Task<HeadsUpBoard> HeadsUpsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        var places = await store.PlacesAsync(user.Id, clock.UtcNow, ct);
        var items = await store.HeadsUpsAsync(user.Id, clock.UtcNow, have.Contains(PermissionCodes.ResponsibilityManage), ct);
        return new HeadsUpBoard(items, places.Select(p => new HeadsUpPlace(p.Id, p.Name)).ToList(),
            ResponsibilityRules.Duties.Select(d => new HeadsUpChoice(d.Code, d.Label)).ToList());
    }

    public async Task<HeadsUpBoard> RaiseHeadsUpAsync(UserRecord user, IReadOnlySet<string> have, HeadsUpRequest r, CancellationToken ct)
    {
        if (EarlyWarningRules.HeadsUpProblem(r.DutyCode, r.Text, r.ExpectedDate, clock.Today) is { } problem) throw Invalid(problem.Field, problem.Problem);
        var place = (await store.PlacesAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(p => p.Id == r.PropertyId) ?? throw ApiException.NotFound();
        var id = await store.RaiseHeadsUpAsync(user.Id, clock.UtcNow, place, r.DutyCode!, r.Text!.Trim(), r.ExpectedDate!.Value, ct);
        // The words are not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "HEADSUP_RAISED", "HEADSUP", id, AuditOutcome.Success, new { r.DutyCode }, ct);
        return await HeadsUpsAsync(user, have, ct);
    }

    public async Task<HeadsUpBoard> CloseHeadsUpAsync(UserRecord user, IReadOnlySet<string> have, Guid id, HeadsUpCloseRequest r, CancellationToken ct)
    {
        if (r.Outcome is not { } outcome || !EarlyWarningRules.Outcomes.Contains(outcome)) throw Invalid("outcome", "Choose how it came out.");
        switch (await store.CloseHeadsUpAsync(user.Id, clock.UtcNow, id, outcome, have.Contains(PermissionCodes.ResponsibilityManage), ct))
        {
            case null: throw ApiException.NotFound();
            case false: throw ApiException.Conflict("It is already closed, or someone else has to close it.");
        }
        await audit.WriteAsync(user.ExternalSubject, "HEADSUP_CLOSED", "HEADSUP", id, AuditOutcome.Success, new { outcome }, ct);
        return await HeadsUpsAsync(user, have, ct);
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
