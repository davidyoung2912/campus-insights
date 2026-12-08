using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

public static partial class IdentityEndpoints
{
    private const int MaxPreferenceBytes = 16 * 1024;
    private const int MaxLayoutBytes = 32 * 1024;

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_.-]{0,59}$")] private static partial Regex PreferenceKey();
    [GeneratedRegex("^[A-Z][A-Z0-9_]{0,59}$")] private static partial Regex LayoutCodePattern();

    public static RouteGroupBuilder MapIdentityEndpoints(this RouteGroupBuilder v1)
    {
        // Identity endpoints need a signed-in user, not a business permission: every persona, including a data administrator, can see who they are.
        v1.MapGet("/me", async (HttpContext http, IWorkspaceService ws, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await ws.UserContextAsync(null, ct))))
            .RequirePermission().WithName("getCurrentUser").WithTags("Identity & Workspace");

        v1.MapGet("/workspace", async (string? personaCode, HttpContext http, IWorkspaceService ws, IClock clock, CancellationToken ct) =>
        {
            await RequireHeldRole(ws, personaCode, ct);
            return Results.Ok(Envelope.Of(http, clock, await ws.WorkspaceAsync(personaCode, ct)));
        }).RequirePermission().WithName("getWorkspace").WithTags("Identity & Workspace");

        v1.MapGet("/navigation", async (HttpContext http, IWorkspaceService ws, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await ws.NavigationAsync(ct))))
            .RequirePermission().WithName("getNavigation").WithTags("Identity & Workspace");

        v1.MapGet("/me/preferences", async (HttpContext http, ICurrentUser current, IIdentityStore identity, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, new PreferencesData(await identity.PreferencesAsync(user.Id, ct))));
        }).RequirePermission().WithName("getUserPreferences").WithTags("Identity & Workspace");

        v1.MapPut("/me/preferences", async (UserPreferenceRequest? request, HttpContext http, ICurrentUser current, IIdentityStore identity, IClock clock, CancellationToken ct) =>
        {
            var prefs = request?.Preferences ?? throw ApiException.Invalid("Preferences are required.");
            ValidatePreferences(prefs);
            var user = await current.LoadAsync(ct);
            await identity.SavePreferencesAsync(user.Id, prefs, ct);
            return Results.Ok(Envelope.Of(http, clock, new PreferencesData(await identity.PreferencesAsync(user.Id, ct))));
        }).RequirePermission().WithName("updateUserPreferences").WithTags("Identity & Workspace");

        // The widgets the caller may put on Home. Product text only; each widget's figures still come from its dashboard endpoint, which checks again.
        v1.MapGet("/me/widgets", async (HttpContext http, IAccessService access, IClock clock, CancellationToken ct) =>
        {
            var items = WidgetCatalog.For(await access.PermissionsAsync(ct))
                .Select(w => new WidgetLibraryItem(w.Code, w.Page, WidgetCatalog.PageTitle(w.Page), w.Key, w.Title, w.Description, w.Sizes)).ToList();
            return Results.Ok(Envelope.Of(http, clock, new WidgetLibraryData(items, WidgetCatalog.MaxWidgets, WidgetCatalog.MaxSourcePages)));
        }).RequirePermission().WithName("getMyWidgetLibrary").WithTags("Identity & Workspace");

        v1.MapGet("/me/dashboard-layouts/{personaCode}", async (string personaCode, string? layoutCode, HttpContext http, ICurrentUser current, IWorkspaceService ws, IIdentityStore identity, IClock clock, CancellationToken ct) =>
        {
            await RequireHeldRole(ws, personaCode, ct);
            var code = ValidLayoutCode(layoutCode);
            var user = await current.LoadAsync(ct);
            var layout = await identity.DashboardLayoutAsync(user.Id, personaCode.ToUpperInvariant(), code, ct);
            return Results.Ok(Envelope.Of(http, clock, new DashboardLayoutData(personaCode.ToUpperInvariant(), code, layout ?? new JsonObject())));
        }).RequirePermission().WithName("getDashboardLayout").WithTags("Identity & Workspace");

        v1.MapPut("/me/dashboard-layouts/{personaCode}", async (string personaCode, DashboardLayoutRequest? request, HttpContext http, ICurrentUser current, IWorkspaceService ws, IIdentityStore identity, IClock clock, CancellationToken ct) =>
        {
            await RequireHeldRole(ws, personaCode, ct);
            if (request?.Layout is null || !string.Equals(request.PersonaCode, personaCode, StringComparison.OrdinalIgnoreCase))
                throw ApiException.Invalid("The layout and a matching persona code are required.");
            var code = ValidLayoutCode(request.LayoutCode);
            if (request.Layout.ToJsonString().Length > MaxLayoutBytes) throw ApiException.Invalid("The layout is too large.");
            var user = await current.LoadAsync(ct);
            await identity.SaveDashboardLayoutAsync(user.Id, personaCode.ToUpperInvariant(), code, request.Layout, ct);
            return Results.Ok(Envelope.Of(http, clock, new DashboardLayoutData(personaCode.ToUpperInvariant(), code, request.Layout)));
        }).RequirePermission().WithName("saveDashboardLayout").WithTags("Identity & Workspace");

        return v1;
    }

    /// <summary>A persona code from the client must be a role the caller holds; otherwise it is "not found" (no hint about which roles exist).</summary>
    private static async Task RequireHeldRole(IWorkspaceService ws, string? personaCode, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(personaCode)) return;
        var roles = await ws.RoleCodesAsync(ct);
        if (!roles.Contains(personaCode, StringComparer.OrdinalIgnoreCase)) throw ApiException.NotFound();
    }

    private static string ValidLayoutCode(string? code)
    {
        var c = string.IsNullOrWhiteSpace(code) ? "DEFAULT" : code.Trim().ToUpperInvariant();
        if (!LayoutCodePattern().IsMatch(c)) throw ApiException.Invalid("The layout code is not valid.");
        return c;
    }

    public static void ValidatePreferences(JsonObject prefs)
    {
        if (prefs.Count > 50) throw ApiException.Invalid("Too many preferences.");
        foreach (var key in prefs.Select(p => p.Key))
            if (!PreferenceKey().IsMatch(key)) throw ApiException.Invalid("A preference name is not valid.");
        if (prefs.ToJsonString().Length > MaxPreferenceBytes) throw ApiException.Invalid("The preferences are too large.");
    }
}
