using System.Text.Json;
using System.Text.Json.Nodes;

namespace CampusInsights.Api.Contracts;

public sealed record RoleSummary(Guid RoleId, string RoleCode, string RoleName, string? PersonaCode, bool IsDefault);

/// <summary>What a grant reaches, by public id and display name. <c>ScopeType</c>: ORGANIZATION, REGION, PROPERTY, OWNERSHIP_VEHICLE, PROJECT or PARTNERSHIP.</summary>
public sealed record ScopeGrantSummary(string ScopeType, Guid ScopeId, string? DisplayName, string GrantType);

public sealed record UserContext(Guid UserId, string DisplayName, string? Email, IReadOnlyList<RoleSummary> Roles, string? ActiveRoleCode,
    IReadOnlyList<string> Permissions, IReadOnlyList<ScopeGrantSummary> Scopes, JsonObject? Preferences);

public sealed record NavigationItem(string Key, string Label, string Route, string? Icon = null, string? RequiredPermission = null, IReadOnlyList<NavigationItem>? Children = null);

public sealed record WorkspaceData(UserContext User, string ActivePersonaCode, string? WorkspaceTitle, IReadOnlyList<NavigationItem> Navigation, string DashboardRoute,
    IReadOnlyDictionary<string, bool>? FeatureFlags, ScopeContext? DefaultContext, JsonObject? Layout, int ConfigVersion = 1, string? HomeDashboard = null,
    IReadOnlyList<string>? HomeWidgets = null, IReadOnlyDictionary<string, string>? DefaultFilters = null, IReadOnlyList<string>? PermittedActions = null);

public sealed record UserPreferenceRequest(JsonObject? Preferences);

public sealed record PreferencesData(JsonObject Preferences);

public sealed record WidgetLibraryItem(string WidgetCode, string PageCode, string PageTitle, string Key, string Title, string Description, IReadOnlyList<string> Sizes);

public sealed record WidgetLibraryData(IReadOnlyList<WidgetLibraryItem> Items, int MaxWidgets, int MaxSourcePages);

public sealed record DashboardLayoutRequest(string? PersonaCode, string? LayoutCode, JsonObject? Layout);

public sealed record DashboardLayoutData(string PersonaCode, string LayoutCode, JsonObject Layout);
