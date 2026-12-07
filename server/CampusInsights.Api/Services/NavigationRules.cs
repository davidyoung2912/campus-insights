using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Services;

/// <summary>
/// The tabs a person gets, from their permissions. Framework-free so it is unit tested. A tab the person has no permission for does not exist for them
/// (the client only renders what this returns). Phase 8 replaces this with server-driven workspace configuration per persona.
/// </summary>
public static class NavigationRules
{
    public static IReadOnlyList<NavigationItem> For(IReadOnlySet<string> permissions)
    {
        var all = new[]
        {
            new NavigationItem("home", "Home", "/", "home"),
            new NavigationItem("performance", "Performance", "/performance", "chart", PermissionCodes.PortfolioRead),
            new NavigationItem("work", "Work", "/work", "tasks", PermissionCodes.ActionsWrite),
            new NavigationItem("analysis", "Analysis", "/analysis", "explore", PermissionCodes.PortfolioRead),
            new NavigationItem("me", "Me", "/me", "user"),
        };
        return all.Where(i => i.RequiredPermission is null || permissions.Contains(i.RequiredPermission)).ToList();
    }

    public static string WorkspaceTitle(string? roleName) => string.IsNullOrWhiteSpace(roleName) ? "Campus Insights" : roleName;
}
