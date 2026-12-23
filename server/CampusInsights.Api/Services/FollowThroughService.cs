using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ISnapshotReader
{
    Task<SnapshotListData> SnapshotsAsync(UserRecord user, CancellationToken ct);
    Task<SnapshotDetailData> SnapshotAsync(UserRecord user, Guid snapshotId, CancellationToken ct);
}

public interface IFollowThroughService : ISnapshotReader
{
    Task<FollowThroughData> GetAsync(UserRecord user, Guid actionId, CancellationToken ct);
    Task<FollowThroughData> SetMeasureAsync(UserRecord user, Guid actionId, MeasureRequest request, CancellationToken ct);
    Task<FollowThroughData> OfferAsync(UserRecord user, Guid actionId, HandoffRequest request, CancellationToken ct);
    Task<FollowThroughData> DecideHandoffAsync(UserRecord user, Guid handoffId, HandoffDecisionRequest request, CancellationToken ct);
    Task<FollowThroughData> AskAsync(UserRecord user, Guid actionId, InfoRequestCreate request, CancellationToken ct);
    Task<FollowThroughData> AnswerAsync(UserRecord user, Guid requestId, InfoAnswerRequest request, CancellationToken ct);
    Task<FollowThroughData> SetTeamAsync(UserRecord user, Guid actionId, TeamRequest request, CancellationToken ct);
    Task<FollowThroughData> ClaimAsync(UserRecord user, Guid actionId, CancellationToken ct);
    Task<TeamQueueData> QueueAsync(UserRecord user, CancellationToken ct);
    Task<SnapshotDetailData> FreezeAsync(UserRecord user, SnapshotCreateRequest request, CancellationToken ct);
    Task<SnapshotListData> DecideSnapshotAsync(UserRecord user, Guid snapshotId, bool approve, CancellationToken ct);
}

/// <summary>Following an action through (measured results, hand-offs, questions, team queues) and frozen table snapshots.</summary>
public sealed class FollowThroughService(IFollowThroughStore store, IExportService exports, IAccessService access, IAuditLog audit, IClock clock) : IFollowThroughService
{
    private DateTime Now => clock.UtcNow;
    private DateOnly Today => clock.Today;

    private sealed record Frozen(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, IReadOnlyList<string> Notes);

    public async Task<FollowThroughData> GetAsync(UserRecord user, Guid actionId, CancellationToken ct)
    {
        var s = await store.SheetAsync(user.Id, Now, actionId, ct) ?? throw ApiException.NotFound();
        ActionMeasureData? measure = null;
        if (s.Measure is { } m && FollowThroughRules.Measures.TryGetValue(m.MeasureCode, out var def))
        {
            async Task<MeasurePoint?> At(int days) => FollowThroughRules.CheckDate(m.BaselineDate, days, Today) is { } date
                ? new MeasurePoint(date, await store.ValueAsync(s.Action.PropertyKey, m.MeasureCode, date, ct)) : null;
            measure = new ActionMeasureData(m.MeasureCode, def.Label, def.Unit, new MeasurePoint(m.BaselineDate, m.BaselineValue),
                await At(FollowThroughRules.FirstCheckDays), await At(FollowThroughRules.SecondCheckDays));
        }
        var canHandOff = s.Action.StatusCode is not ("COMPLETED" or "CANCELLED") && (s.Action.AssigneeKey == user.Id || s.Action.CreatorKey == user.Id);
        return new FollowThroughData(actionId, measure, s.Handoffs, s.Requests, s.TeamRoleCode, s.CanClaim, canHandOff);
    }

    public async Task<FollowThroughData> SetMeasureAsync(UserRecord user, Guid actionId, MeasureRequest request, CancellationToken ct)
    {
        var code = request.MeasureCode?.Trim().ToUpperInvariant();
        if (code is null || !FollowThroughRules.Measures.ContainsKey(code)) throw Field("measureCode", "Choose a measure from the list.");
        var s = await store.SheetAsync(user.Id, Now, actionId, ct) ?? throw ApiException.NotFound();
        var baseline = await store.ValueAsync(s.Action.PropertyKey, code, Today, ct);
        return await Done(user, actionId, await store.SetMeasureAsync(user.Id, Now, actionId, code, Today, baseline, ct), "ACTION_MEASURE_SET", ct);
    }

    public async Task<FollowThroughData> OfferAsync(UserRecord user, Guid actionId, HandoffRequest request, CancellationToken ct)
    {
        if (request.UserId is not { } person) throw Field("userId", "Choose a person.");
        var note = request.Note?.Trim();
        if (note?.Length > FollowThroughRules.MaxNote) throw Field("note", $"Enter up to {FollowThroughRules.MaxNote} characters.");
        return await Done(user, actionId, await store.OfferAsync(user.Id, Now, actionId, person, string.IsNullOrEmpty(note) ? null : note, ct), "ACTION_HANDOFF_OFFERED", ct);
    }

    public async Task<FollowThroughData> DecideHandoffAsync(UserRecord user, Guid handoffId, HandoffDecisionRequest request, CancellationToken ct)
    {
        if (request.Accept is not { } accept) throw Field("accept", "Accept or return it.");
        var (result, actionId) = await store.DecideHandoffAsync(user.Id, Now, handoffId, accept, ct);
        return await Done(user, actionId ?? Guid.Empty, result, "ACTION_HANDOFF_DECIDED", ct);
    }

    public async Task<FollowThroughData> AskAsync(UserRecord user, Guid actionId, InfoRequestCreate request, CancellationToken ct)
    {
        if (request.UserId is not { } person) throw Field("userId", "Choose a person.");
        var question = request.Question?.Trim();
        if (string.IsNullOrEmpty(question) || question.Length > FollowThroughRules.MaxQuestion) throw Field("question", $"Enter up to {FollowThroughRules.MaxQuestion} characters.");
        return await Done(user, actionId, await store.AskAsync(user.Id, Now, actionId, person, question, ct), "ACTION_QUESTION_ASKED", ct);
    }

    public async Task<FollowThroughData> AnswerAsync(UserRecord user, Guid requestId, InfoAnswerRequest request, CancellationToken ct)
    {
        var answer = request.Answer?.Trim();
        if (string.IsNullOrEmpty(answer) || answer.Length > FollowThroughRules.MaxAnswer) throw Field("answer", $"Enter up to {FollowThroughRules.MaxAnswer} characters.");
        var (result, actionId) = await store.AnswerAsync(user.Id, Now, requestId, answer, ct);
        return await Done(user, actionId ?? Guid.Empty, result, "ACTION_QUESTION_ANSWERED", ct);
    }

    public async Task<FollowThroughData> SetTeamAsync(UserRecord user, Guid actionId, TeamRequest request, CancellationToken ct)
    {
        var role = request.RoleCode?.Trim().ToUpperInvariant();
        if (role is null || !FollowThroughRules.TeamRoles.Contains(role)) throw Field("roleCode", "Choose a team from the list.");
        return await Done(user, actionId, await store.SetTeamAsync(user.Id, Now, actionId, role, ct), "ACTION_TEAM_SET", ct);
    }

    public async Task<FollowThroughData> ClaimAsync(UserRecord user, Guid actionId, CancellationToken ct)
        => await Done(user, actionId, await store.ClaimAsync(user.Id, Now, actionId, ct), "ACTION_CLAIMED", ct);

    public async Task<TeamQueueData> QueueAsync(UserRecord user, CancellationToken ct) => new(await store.QueueAsync(user.Id, Now, ct));

    public async Task<SnapshotListData> SnapshotsAsync(UserRecord user, CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        var approver = permissions.Contains(PermissionCodes.ReportsApprove);
        var rows = await store.SnapshotsAsync(user.Id, Now, approver, null, ct);
        return new SnapshotListData(rows.Where(r => MayRead(r, permissions)).Select(r => Summary(r, user, approver)).ToList());
    }

    public async Task<SnapshotDetailData> SnapshotAsync(UserRecord user, Guid snapshotId, CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        var approver = permissions.Contains(PermissionCodes.ReportsApprove);
        var row = (await store.SnapshotsAsync(user.Id, Now, approver, snapshotId, ct)).FirstOrDefault(r => MayRead(r, permissions)) ?? throw ApiException.NotFound();
        var frozen = JsonSerializer.Deserialize<Frozen>(row.ContentJson) ?? throw ApiException.NotFound();
        return new SnapshotDetailData(Summary(row, user, approver), frozen.Columns, frozen.Rows, frozen.Notes);
    }

    public async Task<SnapshotDetailData> FreezeAsync(UserRecord user, SnapshotCreateRequest request, CancellationToken ct)
    {
        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > FollowThroughRules.MaxSnapshotTitle) throw Field("title", $"Enter up to {FollowThroughRules.MaxSnapshotTitle} characters.");
        if (request.Dashboard is not { } dashboard || !FollowThroughRules.SnapshotDashboards.Contains(dashboard)) throw Field("dashboard", "This page cannot be frozen.");
        if (!ExportCatalog.IsWidgetKey(request.Widget)) throw Field("widget", "Choose a table.");
        var (filters, problem) = FilterRules.Normalize(request.Filters ?? new Dictionary<string, JsonElement>());
        if (problem is not null) throw Field("filters", problem);
        var spec = new ExportSpec(dashboard, request.Widget!, filters!);
        var table = await exports.TableAsync(user, await access.PermissionsAsync(ct), spec, ct);
        var frozen = new Frozen(table.Headers, table.Rows.Take(FollowThroughRules.MaxSnapshotRows).Select(r => (IReadOnlyList<string>)r.Select(ExportService.Text).ToList()).ToList(), table.Notes);
        Guid? propertyId = filters!.TryGetValue("propertyId", out var p) && Guid.TryParse(p, out var g) ? g : null;
        var id = await store.CreateSnapshotAsync(user.Id, Now, title, dashboard, spec.Widget, table.AsOf, JsonSerializer.Serialize(frozen), propertyId, ct);
        await audit.WriteAsync(user.ExternalSubject, "SNAPSHOT_CREATED", "SNAPSHOT", id, AuditOutcome.Success, new { dashboard, widget = spec.Widget }, ct);
        return await SnapshotAsync(user, id, ct);
    }

    public async Task<SnapshotListData> DecideSnapshotAsync(UserRecord user, Guid snapshotId, bool approve, CancellationToken ct)
    {
        // Approving needs the same right to read it, including the page's own permission.
        await SnapshotAsync(user, snapshotId, ct);
        if (approve && !(await access.PermissionsAsync(ct)).Contains(PermissionCodes.ReportsApprove)) throw ApiException.Forbidden();
        if (!await store.DecideSnapshotAsync(user.Id, Now, snapshotId, approve, ct)) throw ApiException.Conflict("This snapshot cannot be changed.");
        await audit.WriteAsync(user.ExternalSubject, approve ? "SNAPSHOT_APPROVED" : "SNAPSHOT_DISCARDED", "SNAPSHOT", snapshotId, AuditOutcome.Success, null, ct);
        return await SnapshotsAsync(user, ct);
    }

    private static bool MayRead(SnapshotRow r, IReadOnlySet<string> permissions) => ExportCatalog.Dashboards.ContainsKey(r.Dashboard) && ExportCatalog.Required(r.Dashboard).All(permissions.Contains);

    private static SnapshotSummary Summary(SnapshotRow r, UserRecord user, bool approver) => new(r.SnapshotId, r.Title, r.Dashboard, r.AsOfDate, r.StatusCode, r.CreatedByName, r.ApprovedByName,
        approver && r.StatusCode == "DRAFT" && r.CreatorKey != user.Id, r.StatusCode == "DRAFT" && r.CreatorKey == user.Id);

    private async Task<FollowThroughData> Done(UserRecord user, Guid actionId, FollowResult result, string eventType, CancellationToken ct)
    {
        switch (result)
        {
            case FollowResult.NotFound: throw ApiException.NotFound();
            case FollowResult.Forbidden: throw ApiException.Forbidden();
            case FollowResult.Conflict: throw ApiException.Conflict("This has already changed.");
            case FollowResult.InvalidPerson: throw Field("userId", "Choose someone else who can see this property.");
            default:
                await audit.WriteAsync(user.ExternalSubject, eventType, "ACTION", actionId, AuditOutcome.Success, null, ct);
                return await GetAsync(user, actionId, ct);
        }
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid("Some values are not valid.", new Dictionary<string, string[]> { [name] = [message] });
}
