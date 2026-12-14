namespace CampusInsights.Api.Domain;

/// <summary>Stable machine-readable error codes. Clients switch on <c>code</c>, never on the human title.</summary>
public static class ErrorCodes
{
    public const string Invalid = "validation_failed";
    public const string Unauthenticated = "unauthenticated";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string RateLimited = "rate_limited";
    public const string Maintenance = "maintenance";
    public const string Server = "server_error";
}

/// <summary>A failure with a stable code and status, rendered as RFC 9457 problem details by <see cref="Problems"/>.</summary>
public sealed class ApiException(string code, string title, int status, IReadOnlyDictionary<string, string[]>? errors = null) : Exception(title)
{
    public string Code { get; } = code;
    public string Title { get; } = title;
    public int Status { get; } = status;
    public IReadOnlyDictionary<string, string[]>? Errors { get; } = errors;

    public static ApiException Invalid(string title = "The request is not valid.", IReadOnlyDictionary<string, string[]>? errors = null)
        => new(ErrorCodes.Invalid, title, StatusCodes.Status400BadRequest, errors);
    public static ApiException Unauthenticated(string title = "Sign in is required.")
        => new(ErrorCodes.Unauthenticated, title, StatusCodes.Status401Unauthorized);
    public static ApiException Forbidden(string title = "You do not have access to this.")
        => new(ErrorCodes.Forbidden, title, StatusCodes.Status403Forbidden);
    /// <summary>Also the answer for a resource outside the caller's scope, so existence is not revealed.</summary>
    public static ApiException NotFound(string title = "Not found.")
        => new(ErrorCodes.NotFound, title, StatusCodes.Status404NotFound);
    public static ApiException Conflict(string title = "The request conflicts with the current state.")
        => new(ErrorCodes.Conflict, title, StatusCodes.Status409Conflict);
    public static ApiException RateLimited(string title = "Too many requests. Try again shortly.")
        => new(ErrorCodes.RateLimited, title, StatusCodes.Status429TooManyRequests);
}
