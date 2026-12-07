using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>
/// The tabs a person gets, from their permissions. Framework-free so it is unit tested. A tab the person has no permission for does not exist for them
/// (the client only renders what this returns). Phase 8: the tab set per persona comes from <see cref="WorkspaceCatalog"/>; <see cref="For(IReadOnlySet{string})"/> is the default set.
/// </summary>
public static class NavigationRules
{
    public static IReadOnlyList<NavigationItem> For(IReadOnlySet<string> permissions)
    {
        return For(WorkspaceCatalog.Default, permissions);
    }

    /// <summary>The tabs a persona's workspace configuration names that the person has permission for.</summary>
    public static IReadOnlyList<NavigationItem> For(WorkspaceConfig config, IReadOnlySet<string> permissions)
        => WorkspaceCatalog.NavigationFor(config, permissions).Select(i => new NavigationItem(i.Key, i.Label, i.Route, i.Icon, i.Permission)).ToList();

    public static string WorkspaceTitle(string? roleName) => string.IsNullOrWhiteSpace(roleName) ? "Campus Insights" : roleName;
}
