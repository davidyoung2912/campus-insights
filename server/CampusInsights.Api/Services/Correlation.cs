namespace CampusInsights.Api;

/// <summary>One correlation id per request: taken from a valid inbound X-Correlation-Id GUID, else generated. Echoed in the response header, every problem body, the audit row and log scope.</summary>
public static class Correlation
{
    public const string Header = "X-Correlation-Id";
    private const string ItemKey = "ci.correlationId";

    public static Guid Of(HttpContext http)
        => http.Items.TryGetValue(ItemKey, out var v) && v is Guid g ? g : Guid.Empty;

    public static Guid Begin(HttpContext http)
    {
        var id = Guid.TryParse(http.Request.Headers[Header].ToString(), out var inbound) ? inbound : Guid.NewGuid();
        http.Items[ItemKey] = id;
        http.Response.Headers[Header] = id.ToString();
        return id;
    }
}

public sealed class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> log)
{
    public async Task InvokeAsync(HttpContext http)
    {
        var id = Correlation.Begin(http);
        using (log.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
            await next(http);
    }
}

public static class SecurityHeaders
{
    /// <summary>nosniff, no referrer, and no caching of API responses (they carry scoped business data).</summary>
    public static IApplicationBuilder UseApiSecurityHeaders(this IApplicationBuilder app) => app.Use(async (http, next) =>
    {
        http.Response.OnStarting(() =>
        {
            var h = http.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "no-referrer";
            // The API's own documentation (Swagger UI) may be framed by the web app on the same origin (About, Architecture, API); nothing else may be framed.
            h["X-Frame-Options"] = http.Request.Path.StartsWithSegments("/swagger") ? "SAMEORIGIN" : "DENY";
            if (http.Request.Path.StartsWithSegments("/api")) h["Cache-Control"] = "no-store";
            return Task.CompletedTask;
        });
        await next();
    });
}
