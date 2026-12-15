using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>
/// Campus Leasing's public pages need no sign-in, so the permission filter never sees them. While Campus Leasing is switched off (Mycroft, Configuration, Campus apps, or <c>Apps:Leasing:Enabled</c>)
/// they answer 503 with the plain message. Everything else is switched by <c>PermissionFilter</c>, for the app's own signed-in audience only.
/// </summary>
public sealed class AppSwitchMiddleware(RequestDelegate next)
{
    public const string PublicLeasingPrefix = "/api/v1/leasing/public";

    public static bool IsPublicLeasing(PathString path) => path.StartsWithSegments(PublicLeasingPrefix, StringComparison.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext http, IRuntimeSettings settings)
    {
        if (IsPublicLeasing(http.Request.Path) && !await settings.AppEnabledAsync("leasing", http.RequestAborted))
        {
            http.Response.Headers.RetryAfter = "300";
            await Problems.Write(http, ErrorCodes.Maintenance, RuntimeSettingRules.AppOffMessage, StatusCodes.Status503ServiceUnavailable);
            return;
        }
        await next(http);
    }
}
