using System.Text.Json.Nodes;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IWorkspaceService
{
    Task<UserContext> UserContextAsync(string? activeRoleCode, CancellationToken ct);
    Task<WorkspaceData> WorkspaceAsync(string? personaCode, CancellationToken ct);
    Task<IReadOnlyList<NavigationItem>> NavigationAsync(CancellationToken ct);
    /// <summary>The role codes the caller holds now; used to check a persona code from the client.</summary>
    Task<IReadOnlyList<string>> RoleCodesAsync(CancellationToken ct);
}

public sealed class WorkspaceService(ICurrentUser current, IIdentityStore identity, IAccessService access, IClock clock) : IWorkspaceService
{
    public async Task<IReadOnlyList<string>> RoleCodesAsync(CancellationToken ct)
    {
        var user = await current.LoadAsync(ct);
        return (await identity.RolesAsync(user.Id, clock.UtcNow, ct)).Select(r => r.RoleCode).ToList();
    }

    public async Task<UserContext> UserContextAsync(string? activeRoleCode, CancellationToken ct)
    {
        var user = await current.LoadAsync(ct);
        var now = clock.UtcNow;
        var roles = await identity.RolesAsync(user.Id, now, ct);
        var permissions = (await access.PermissionsAsync(ct)).OrderBy(p => p, StringComparer.Ordinal).ToList();
        var scopes = await identity.ScopesAsync(user.Id, now, ct);
        var preferences = await identity.PreferencesAsync(user.Id, ct);
        var active = roles.FirstOrDefault(r => string.Equals(r.RoleCode, activeRoleCode, StringComparison.OrdinalIgnoreCase)) ?? roles.FirstOrDefault(r => r.IsDefault) ?? roles.FirstOrDefault();
        return new UserContext(user.PublicId, user.DisplayName, user.EmailAddress, roles, active?.RoleCode, permissions, scopes, preferences);
    }

    public async Task<WorkspaceData> WorkspaceAsync(string? personaCode, CancellationToken ct)
    {
        var context = await UserContextAsync(personaCode, ct);
        var user = await current.LoadAsync(ct);
        var role = context.Roles.FirstOrDefault(r => r.RoleCode == context.ActiveRoleCode);
        var permissions = await access.PermissionsAsync(ct);
        var config = WorkspaceCatalog.For(context.ActiveRoleCode);
        var navigation = NavigationRules.For(config, permissions);
        JsonObject? layout = context.ActiveRoleCode is null ? null : await identity.DashboardLayoutAsync(user.Id, context.ActiveRoleCode, "DEFAULT", ct);
        var allowed = context.Scopes.Where(s => s.GrantType == "ALLOW").ToList();
        var scope = new ScopeContext(
            PortfolioId: allowed.FirstOrDefault(s => s.ScopeType == "ORGANIZATION")?.ScopeId,
            RegionIds: IdsOf(allowed, "REGION"),
            PropertyIds: IdsOf(allowed, "PROPERTY"),
            OwnershipVehicleIds: IdsOf(allowed, "OWNERSHIP_VEHICLE"));
        var home = WorkspaceCatalog.CanOpenHome(config, permissions);
        return new WorkspaceData(context, context.ActiveRoleCode ?? "", home ? config.Title : NavigationRules.WorkspaceTitle(role?.RoleName), navigation, config.HomeRoute, new Dictionary<string, bool>(), scope, layout,
            config.Version, home ? config.HomeDashboard : null, home ? config.Widgets : [], config.DefaultFilters, WorkspaceCatalog.ActionsFor(config, permissions));
    }

    public async Task<IReadOnlyList<NavigationItem>> NavigationAsync(CancellationToken ct)
    {
        var context = await UserContextAsync(null, ct);
        return NavigationRules.For(WorkspaceCatalog.For(context.ActiveRoleCode), await access.PermissionsAsync(ct));
    }

    private static Guid[]? IdsOf(IEnumerable<ScopeGrantSummary> grants, string type)
    {
        var ids = grants.Where(g => g.ScopeType == type).Select(g => g.ScopeId).ToArray();
        return ids.Length == 0 ? null : ids;
    }
}
