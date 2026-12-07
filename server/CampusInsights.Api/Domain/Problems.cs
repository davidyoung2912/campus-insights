using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CampusInsights.Api.Domain;

/// <summary>Builds problem-details bodies: <c>code</c> (stable), <c>correlationId</c> (also the X-Correlation-Id response header), never a stack trace or a database detail.</summary>
public static class Problems
{
    public static ProblemDetails Create(HttpContext http, string code, string title, int status, IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var problem = new ProblemDetails
        {
            Type = $"urn:campus-insights:problem:{code}",
            Title = title,
            Status = status,
            Instance = http.Request.Path,
        };
        problem.Extensions["code"] = code;
        problem.Extensions["correlationId"] = Correlation.Of(http);
        if (errors is { Count: > 0 }) problem.Extensions["errors"] = errors;
        return problem;
    }

    /// <summary>Gives framework-made errors (bad JSON, 404 for an unmatched route, 405, 415) the same shape as ours.</summary>
    public static void Normalise(HttpContext http, ProblemDetails p)
    {
        var status = p.Status ?? 500;
        var (code, title) = status switch
        {
            401 => (ErrorCodes.Unauthenticated, "Sign in is required."),
            403 => (ErrorCodes.Forbidden, "You do not have access to this."),
            404 => (ErrorCodes.NotFound, "Not found."),
            409 => (ErrorCodes.Conflict, "The request conflicts with the current state."),
            429 => (ErrorCodes.RateLimited, "Too many requests. Try again shortly."),
            >= 400 and < 500 => (ErrorCodes.Invalid, "The request is not valid."),
            _ => (ErrorCodes.Server, "Something went wrong on our side."),
        };
        p.Type = $"urn:campus-insights:problem:{code}";
        p.Title = title;
        p.Detail = null;
        p.Extensions["code"] = code;
        p.Extensions["correlationId"] = Correlation.Of(http);
    }

    public static Task Write(HttpContext http, string code, string title, int status, IReadOnlyDictionary<string, string[]>? errors = null)
    {
        http.Response.StatusCode = status;
        return http.Response.WriteAsJsonAsync(Create(http, code, title, status, errors), (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
    }
}

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        // The client went away (navigated, refetched). SqlClient reports that as a SqlException, not an OperationCanceledException, so test the token too.
        if (http.RequestAborted.IsCancellationRequested || exception is OperationCanceledException)
        {
            http.Response.StatusCode = 499;
            return true;
        }
        switch (exception)
        {
            case ApiException api:
                await Problems.Write(http, api.Code, api.Title, api.Status, api.Errors);
                return true;
            case BadHttpRequestException or System.Text.Json.JsonException:
                await Problems.Write(http, ErrorCodes.Invalid, "The request is not valid.", StatusCodes.Status400BadRequest);
                return true;
            default:
                // The exception goes to the log with the correlation id; the caller only gets the id.
                log.LogError(exception, "Unhandled exception. Correlation {CorrelationId}", Correlation.Of(http));
                await Problems.Write(http, ErrorCodes.Server, "Something went wrong on our side.", StatusCodes.Status500InternalServerError);
                return true;
        }
    }
}
