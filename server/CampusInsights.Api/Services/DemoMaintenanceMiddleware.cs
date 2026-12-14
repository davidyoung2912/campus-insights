using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;

namespace CampusInsights.Api.Services;

/// <summary>While a full demonstration reset rebuilds the database every request but the health probes and the reset status gets a 503 with Retry-After, so nothing reads or writes a half-built database.</summary>
public sealed class DemoMaintenanceMiddleware(RequestDelegate next, DemoResetGate gate)
{
    public const string StatusPath = "/api/v1/demo/status";

    public static bool IsExempt(PathString path) =>
        path.StartsWithSegments("/health") || path.Equals(StatusPath, StringComparison.OrdinalIgnoreCase);

    public Task InvokeAsync(HttpContext http)
    {
        if (!gate.Maintenance || IsExempt(http.Request.Path)) return next(http);
        http.Response.Headers.RetryAfter = "5";
        return Problems.Write(http, ErrorCodes.Maintenance, "The demonstration data is being rebuilt. Try again in a minute.", StatusCodes.Status503ServiceUnavailable);
    }
}
