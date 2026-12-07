using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Endpoints;

public sealed record HealthData(string Status, string Service, DateTime TimestampUtc);

public static class HealthEndpoints
{
    private const string Service = "campus-insights-api";

    /// <summary>Unauthenticated probes (the contract's HealthEnvelope). They return a status word and the service name only: no versions, hosts, connection details or exception text.</summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", (HttpContext http, IClock clock) => Results.Ok(Envelope.Of(http, clock, new HealthData("OK", Service, clock.UtcNow)))).AllowAnonymous().ExcludeFromDescription();

        app.MapGet("/health/ready", async (HttpContext http, IClock clock, IDbConnectionFactory db, ILogger<IDbConnectionFactory> log, CancellationToken ct) =>
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                await using var c = await db.OpenAsync(timeout.Token);
                await using var cmd = c.CreateCommand();
                cmd.CommandText = "SELECT 1";
                await cmd.ExecuteScalarAsync(timeout.Token);
                return Results.Ok(Envelope.Of(http, clock, new HealthData("OK", Service, clock.UtcNow)));
            }
            catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                log.LogWarning(e, "Readiness check failed");
                return Results.Problem(Problems.Create(http, ErrorCodes.Server, "A required service is unavailable.", StatusCodes.Status503ServiceUnavailable));
            }
        }).AllowAnonymous().ExcludeFromDescription();

        return app;
    }
}
