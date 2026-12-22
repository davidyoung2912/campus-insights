using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Endpoints;

public static class AuthEndpoints
{
    public const string LoginLimiter = "login";
    /// <summary>A looser limit for anonymous read-only pages (property list and detail, answers, tour times), so browsing never uses up sign-in attempts.</summary>
    public const string BrowseLimiter = "browse";

    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/auth").WithTags("Auth");

        g.MapPost("/login", async (LoginRequest? request, HttpContext http, IAuthService auth, IClock clock, CancellationToken ct) =>
        {
            var session = await auth.LoginAsync(request ?? new LoginRequest(null, null), DeviceLabel(http), ct);
            return Results.Ok(Envelope.Of(http, clock, RefreshCookie.Apply(http, session)));
        }).AllowAnonymous().RequireRateLimiting(LoginLimiter).WithName("login");

        g.MapPost("/refresh", async (RefreshRequest? request, HttpContext http, IAuthService auth, IClock clock, CancellationToken ct) =>
        {
            var session = await auth.RefreshAsync(RefreshCookie.Read(http, request?.RefreshToken), DeviceLabel(http), ct);
            return Results.Ok(Envelope.Of(http, clock, RefreshCookie.Apply(http, session)));
        }).AllowAnonymous().RequireRateLimiting(LoginLimiter).WithName("refreshSession");

        g.MapPost("/logout", async (LogoutRequest? request, HttpContext http, IAuthService auth, ICurrentUser current, CampusInsights.Api.Mycroft.Live.IMycroftConnections live, CampusInsights.Api.Live.ILiveConnections hubLive, CancellationToken ct) =>
        {
            await auth.LogoutAsync(current.PublicId, RefreshCookie.Read(http, request?.RefreshToken), ct);
            live.AbortUser(current.PublicId); // a signed-out person keeps no live connection (plan 5.3)
            hubLive.AbortUser(current.PublicId);
            RefreshCookie.Clear(http);
            return Results.NoContent();
        }).WithName("logout");

        return v1;
    }

    private static string? DeviceLabel(HttpContext http)
    {
        var agent = http.Request.Headers.UserAgent.ToString();
        return string.IsNullOrWhiteSpace(agent) ? null : agent;
    }
}
