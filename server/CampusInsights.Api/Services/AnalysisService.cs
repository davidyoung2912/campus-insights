using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Services;

/// <summary>Saved analyses and stories (docs/datascope-plan.md, DS8). Saving keeps the arrangement, never the figures, and sharing gives no access.</summary>
public interface IAnalysisService
{
    Task<DataScopeSavedListData> ListAsync(UserRecord user, CancellationToken ct);
    Task<DataScopeSaved> GetAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<DataScopeSaved> AddAsync(UserRecord user, DataScopeSaveRequest request, CancellationToken ct);
    Task<DataScopeSaved> UpdateAsync(UserRecord user, Guid id, DataScopeSaveRequest request, CancellationToken ct);
    Task DeleteAsync(UserRecord user, Guid id, CancellationToken ct);
    /// <summary>The earlier arrangements of one the person owns.</summary>
    Task<DataScopeVersionListData> VersionsAsync(UserRecord user, Guid id, CancellationToken ct);
}

public sealed class AnalysisService(IAnalysisStore store, IAccessService access, IUserStore users, IAuditLog audit, IClock clock) : IAnalysisService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    public async Task<DataScopeSavedListData> ListAsync(UserRecord user, CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        var rows = await store.ListAsync(user.Id, await RolesAsync(user, ct), ct);
        // Someone else's starter is listed only where the reader may open what it reads.
        return new(rows.Where(r => r.Mine || MayRead(r, have)).Select(Map).ToList(), have.Contains(PermissionCodes.DataScopePublish));
    }

    public async Task<DataScopeSaved> GetAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        var row = await store.FindAsync(user.Id, await RolesAsync(user, ct), id, ct) ?? throw ApiException.NotFound();
        if (!row.Mine && !MayRead(row, await access.PermissionsAsync(ct))) throw ApiException.Forbidden();
        return Map(row);
    }

    public async Task<DataScopeVersionListData> VersionsAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if ((await store.FindAsync(user.Id, await RolesAsync(user, ct), id, ct))?.Mine != true) throw ApiException.NotFound();
        return new((await store.VersionsAsync(user.Id, id, ct))
            .Select(v => new DataScopeVersion(v.VersionNumber, v.Address, Steps(v.StepsJson), DateTime.SpecifyKind(v.ReplacedAtUtc, DateTimeKind.Utc))).ToList());
    }

    private Task<string[]> RolesAsync(UserRecord user, CancellationToken ct) => users.RolesAsync(user.Id, clock.UtcNow, ct);

    public async Task<DataScopeSaved> AddAsync(UserRecord user, DataScopeSaveRequest request, CancellationToken ct)
    {
        var content = await CheckAsync(request, ct);
        if (await store.CountAsync(user.Id, ct) >= SavedLimits.MaxSaved) throw ApiException.Conflict($"You have {SavedLimits.MaxSaved} saved. Delete one first.");
        var id = await store.AddAsync(user.Id, content, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_SAVE", "ANALYSIS", id, AuditOutcome.Success, new { content.Kind, content.Visibility, content.TeamRoleCode }, ct);
        return await GetAsync(user, id, ct);
    }

    public async Task<DataScopeSaved> UpdateAsync(UserRecord user, Guid id, DataScopeSaveRequest request, CancellationToken ct)
    {
        var content = await CheckAsync(request, ct);
        if (!await store.UpdateAsync(user.Id, id, content, clock.UtcNow, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_SAVE", "ANALYSIS", id, AuditOutcome.Success, new { content.Kind, content.Visibility, content.TeamRoleCode }, ct);
        return await GetAsync(user, id, ct);
    }

    public async Task DeleteAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!await store.DeleteAsync(user.Id, id, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_DELETE", "ANALYSIS", id, AuditOutcome.Success, null, ct);
    }

    private static bool Allowed((DatasetDef Dataset, IReadOnlyList<MeasureDef> Measures) read, IReadOnlySet<string> have) =>
        read.Dataset.OpenTo(have) && read.Measures.All(m => m.Permission is null || have.Contains(m.Permission));

    private static bool MayRead(AnalysisRow row, IReadOnlySet<string> have) =>
        row.Kind == SavedKinds.Story
            ? Steps(row.StepsJson).All(s => SavedRules.Read(s.Address) is { } read && Allowed(read, have))
            : SavedRules.Read(row.Address) is { } one && Allowed(one, have);

    private static IReadOnlyList<DataScopeStoryStep> Steps(string? json) =>
        json is null ? [] : JsonSerializer.Deserialize<DataScopeStoryStep[]>(json, Json) ?? [];

    private static DataScopeSaved Map(AnalysisRow r) =>
        new(r.AnalysisId, r.Name, r.Kind, r.Visibility, r.Address, Steps(r.StepsJson), r.OwnerName, r.Mine, DateTime.SpecifyKind(r.UpdatedAtUtc, DateTimeKind.Utc),
            r.Description, r.IntendedUse, r.Notes, r.TeamRoleCode);

    /// <summary>A person keeps only what they may read themselves, and publishes a starter only with the publish permission.</summary>
    private async Task<AnalysisContent> CheckAsync(DataScopeSaveRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? "";
        if (name.Length is 0 or > SavedLimits.MaxName) throw Bad("name", $"Give a name of up to {SavedLimits.MaxName} characters.");
        var visibility = request.Visibility ?? SavedVisibility.Personal;
        if (!SavedVisibility.All.Contains(visibility)) throw Bad("visibility", "Choose who can open it.");
        var have = await access.PermissionsAsync(ct);
        if (visibility == SavedVisibility.Starter && !have.Contains(PermissionCodes.DataScopePublish)) throw ApiException.Forbidden("Publishing a starter needs the publish permission.");
        var role = visibility == SavedVisibility.Team ? request.TeamRoleCode?.Trim() : null;
        if (visibility == SavedVisibility.Team && (role is null || !FollowThroughRules.TeamRoles.Contains(role))) throw Bad("teamRoleCode", "Choose a team from the list.");

        string? Text(string field, string? value, int max)
        {
            var text = value?.Trim() ?? "";
            if (text.Length > max) throw Bad(field, $"Use up to {max} characters.");
            return text.Length == 0 ? null : text;
        }
        var description = Text("description", request.Description, SavedLimits.MaxDescription);
        var intendedUse = Text("intendedUse", request.IntendedUse, SavedLimits.MaxIntendedUse);
        var notes = Text("notes", request.Notes, SavedLimits.MaxNotes);

        (DatasetDef Dataset, IReadOnlyList<MeasureDef> Measures) Checked(string field, string? address)
        {
            var read = SavedRules.Read(address) ?? throw Bad(field, "That is not an analysis that can be kept.");
            return Allowed(read, have) ? read : throw ApiException.Forbidden();
        }

        if (request.Kind == SavedKinds.Story)
        {
            var steps = request.Steps ?? [];
            if (steps.Length is 0 or > SavedLimits.MaxSteps) throw Bad("steps", $"Choose 1 to {SavedLimits.MaxSteps} steps.");
            var kept = steps.Select(s =>
            {
                Checked("steps", s?.Address);
                var caption = s!.Caption?.Trim() ?? "";
                return caption.Length is > 0 and <= SavedLimits.MaxCaption ? new DataScopeStoryStep(s.Address, caption)
                    : throw Bad("steps", $"Give each step a caption of up to {SavedLimits.MaxCaption} characters.");
            }).ToArray();
            return new(name, SavedKinds.Story, visibility, null, null, JsonSerializer.Serialize(kept, Json), description, intendedUse, notes, role);
        }
        if (request.Kind is not (null or SavedKinds.Analysis)) throw Bad("kind", "Choose an analysis or a story.");
        var one = Checked("address", request.Address);
        return new(name, SavedKinds.Analysis, visibility, one.Dataset.Code, request.Address, null, description, intendedUse, notes, role);
    }
}
