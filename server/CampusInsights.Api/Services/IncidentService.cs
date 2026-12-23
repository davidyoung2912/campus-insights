using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Incidents, read only.</summary>
public interface IIncidentReader
{
    Task<IncidentList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<IncidentDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
}

public interface IIncidentService : IIncidentReader
{
    Task<IncidentDetail> DeclareAsync(UserRecord user, IReadOnlySet<string> have, IncidentDeclareRequest request, CancellationToken ct);
    Task<IncidentDetail> LogAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentTextRequest request, CancellationToken ct);
    Task<IncidentDetail> AddTaskAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentTaskRequest request, CancellationToken ct);
    Task<IncidentDetail> TickAsync(UserRecord user, IReadOnlySet<string> have, Guid id, Guid taskId, IncidentTickRequest request, CancellationToken ct);
    Task<IncidentDetail> ReportAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentReportRequest request, CancellationToken ct);
    Task<IncidentDetail> OfferAsync(UserRecord user, IReadOnlySet<string> have, Guid id, string role, IncidentOfferRequest request, CancellationToken ct);
    Task<IncidentDetail> AcceptAsync(UserRecord user, IReadOnlySet<string> have, Guid id, string role, CancellationToken ct);
    Task<IncidentDetail> SafeAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<IncidentDetail> StatusAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentTextRequest request, CancellationToken ct);
    Task<IncidentDetail> ApproveStatusAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<IncidentDetail> SeverityAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentSeverityRequest request, CancellationToken ct);
    Task<IncidentDetail> StandDownAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<IncidentDetail> ReviewAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentReviewRequest request, CancellationToken ct);
    Task<IncidentStatusList> LinesAsync(UserRecord user, bool resident, CancellationToken ct);
}

/// <summary>
/// Incident command (collaboration C6, INC-01..07). Everyone on staff with an affected property reads and answers; changing needs ACTIONS.WRITE; declaring needs INCIDENT.MANAGE
/// at every property named. Nothing here contacts emergency services.
/// </summary>
public sealed class IncidentService(IIncidentStore store, IClock clock, IAuditLog audit) : IIncidentService
{
    /// <summary>Untuned: days a follow-up from the review is given.</summary>
    private const int FollowUpDays = 14;

    private static bool Writes(IReadOnlySet<string> have) => have.Contains(PermissionCodes.ActionsWrite);
    private static bool Manages(IReadOnlySet<string> have) => have.Contains(PermissionCodes.IncidentManage);

    public async Task<IncidentList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        var canDeclare = Manages(have);
        var properties = canDeclare ? await store.PropertiesAsync(user.Id, clock.UtcNow, ct) : [];
        return new IncidentList(await store.ListAsync(user.Id, clock.UtcNow, ct), canDeclare, properties.Select(p => new IncidentPlace(p.Id, p.Name)).ToList(),
            IncidentRules.Types.Select(t => new IncidentCode(t.Code, t.Label)).ToList(), IncidentRules.Severities.Select(t => new IncidentCode(t.Code, t.Label)).ToList());
    }

    public async Task<IncidentDetail> DeclareAsync(UserRecord user, IReadOnlySet<string> have, IncidentDeclareRequest r, CancellationToken ct)
    {
        if (!Manages(have)) throw ApiException.Forbidden();
        var ids = (r.PropertyIds ?? []).Distinct().ToList();
        if (IncidentRules.DeclareProblem(r.Type, r.Severity, r.Title, ids.Count) is { } problem) throw Invalid("title", problem);
        var mine = await store.PropertiesAsync(user.Id, clock.UtcNow, ct);
        var chosen = mine.Where(p => ids.Contains(p.Id)).ToList();
        if (chosen.Count != ids.Count) throw ApiException.NotFound();
        var id = await store.DeclareAsync(user.Id, clock.UtcNow, r, chosen, ct);
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_DECLARED", "INCIDENT", id, AuditOutcome.Success, new { r.Type, r.Severity, properties = chosen.Count }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct) =>
        await store.DetailAsync(await FindAsync(user, id, ct), user.Id, clock.UtcNow, Writes(have), Manages(have), ct);

    public async Task<IncidentDetail> LogAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentTextRequest r, CancellationToken ct)
    {
        var incident = await WritableAsync(user, have, id, ct);
        if (IncidentRules.TextProblem(r.Text, IncidentRules.MaxLog) is { } problem) throw Invalid("text", problem);
        await store.LogAsync(incident.Key, user.Id, "NOTE", r.Text!.Trim(), clock.UtcNow, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> AddTaskAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentTaskRequest r, CancellationToken ct)
    {
        var incident = await WritableAsync(user, have, id, ct);
        if (!IncidentRoles.IsRole(r.Role)) throw Invalid("role", "Choose whose task it is.");
        if (IncidentRules.TextProblem(r.Title, IncidentRules.MaxTask) is { } problem) throw Invalid("title", problem);
        await store.AddTaskAsync(incident.Key, user.Id, r.Role!, r.Title!.Trim(), clock.UtcNow, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> TickAsync(UserRecord user, IReadOnlySet<string> have, Guid id, Guid taskId, IncidentTickRequest r, CancellationToken ct)
    {
        // Follow-ups from the review are ticked after the incident is closed.
        if (!Writes(have)) throw ApiException.Forbidden();
        var incident = await FindAsync(user, id, ct);
        if (!await store.TickAsync(incident.Key, user.Id, taskId, r.Done, clock.UtcNow, ct)) throw ApiException.NotFound();
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> ReportAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentReportRequest r, CancellationToken ct)
    {
        var incident = await WritableAsync(user, have, id, ct);
        var detail = await store.DetailAsync(incident, user.Id, clock.UtcNow, true, Manages(have), ct);
        if (!detail.CanReport) throw ApiException.Forbidden();
        if (IncidentRules.ReportProblem(r.Happening, r.Doing, r.Next) is { } problem) throw Invalid("happening", problem);
        await store.ReportAsync(incident, user.Id, r, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_REPORTED", "INCIDENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> OfferAsync(UserRecord user, IReadOnlySet<string> have, Guid id, string role, IncidentOfferRequest r, CancellationToken ct)
    {
        var incident = await WritableAsync(user, have, id, ct);
        var held = await store.RoleAsync(incident.Key, role, ct) ?? throw ApiException.NotFound();
        if (!IncidentRules.MayOffer(user.Id, held.Holder, incident.LeadKey) && !Manages(have)) throw ApiException.Forbidden();
        if (!await store.OfferAsync(incident, role, user.Id, r.UserId, clock.UtcNow, ct)) throw Invalid("userId", "Choose someone who can see an affected property.");
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_ROLE_OFFERED", "INCIDENT", id, AuditOutcome.Success, new { role }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> AcceptAsync(UserRecord user, IReadOnlySet<string> have, Guid id, string role, CancellationToken ct)
    {
        var incident = await OpenAsync(user, id, ct);
        var held = await store.RoleAsync(incident.Key, role, ct) ?? throw ApiException.NotFound();
        if (!IncidentRules.MayAccept(user.Id, held.OfferedTo)) throw ApiException.Conflict("That role is not being offered to you.");
        await store.AcceptAsync(incident, role, user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_ROLE_ACCEPTED", "INCIDENT", id, AuditOutcome.Success, new { role }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> SafeAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var incident = await OpenAsync(user, id, ct);
        await store.SafeAsync(incident.Key, user.Id, clock.UtcNow, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> StatusAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentTextRequest r, CancellationToken ct)
    {
        var incident = await WritableAsync(user, have, id, ct);
        var detail = await store.DetailAsync(incident, user.Id, clock.UtcNow, true, Manages(have), ct);
        if (!detail.Status.CanWrite) throw ApiException.Forbidden();
        if (IncidentRules.TextProblem(r.Text, IncidentRules.MaxStatus) is { } problem) throw Invalid("text", problem);
        await store.WriteStatusAsync(incident, user.Id, r.Text!.Trim(), clock.UtcNow, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> ApproveStatusAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var incident = await OpenAsync(user, id, ct);
        if (!Manages(have) && incident.LeadKey != user.Id) throw ApiException.Forbidden();
        if (!await store.ApproveStatusAsync(incident.Key, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Someone other than the writer approves a waiting line.");
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_STATUS_APPROVED", "INCIDENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> SeverityAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentSeverityRequest r, CancellationToken ct)
    {
        var incident = await OpenAsync(user, id, ct);
        LeadOrManager(user, have, incident);
        if (!IncidentRules.Severities.Any(s => s.Code == r.Severity)) throw Invalid("severity", "Choose how serious it is.");
        await store.SeverityAsync(incident, user.Id, r.Severity!, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_SEVERITY", "INCIDENT", id, AuditOutcome.Success, new { r.Severity }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> StandDownAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var incident = await OpenAsync(user, id, ct);
        LeadOrManager(user, have, incident);
        await store.StandDownAsync(incident, user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_STOOD_DOWN", "INCIDENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentDetail> ReviewAsync(UserRecord user, IReadOnlySet<string> have, Guid id, IncidentReviewRequest r, CancellationToken ct)
    {
        var incident = await FindAsync(user, id, ct);
        LeadOrManager(user, have, incident);
        if (incident.State != IncidentStates.StoodDown) throw ApiException.Conflict("Stand the incident down before the review.");
        if (IncidentRules.ReviewProblem(r.WentWell, r.ToChange, r.Playbook, r.FollowUps ?? []) is { } problem) throw Invalid("wentWell", problem);
        await store.ReviewAsync(incident, user.Id, r, clock.Today.AddDays(FollowUpDays), clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "INCIDENT_REVIEWED", "INCIDENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<IncidentStatusList> LinesAsync(UserRecord user, bool resident, CancellationToken ct) =>
        new(await store.StatusAsync(user.Id, clock.UtcNow, resident, ct));

    private void LeadOrManager(UserRecord user, IReadOnlySet<string> have, IncidentRef incident)
    {
        if (incident.LeadKey != user.Id && !Manages(have)) throw ApiException.Forbidden();
    }

    private async Task<IncidentRef> FindAsync(UserRecord user, Guid id, CancellationToken ct) => await store.FindAsync(user.Id, clock.UtcNow, id, ct) ?? throw ApiException.NotFound();

    private async Task<IncidentRef> OpenAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        var incident = await FindAsync(user, id, ct);
        return incident.State == IncidentStates.Open ? incident : throw ApiException.Conflict("This incident is no longer open.");
    }

    private async Task<IncidentRef> WritableAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        if (!Writes(have)) throw ApiException.Forbidden();
        return await OpenAsync(user, id, ct);
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
