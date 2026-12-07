using System.Security.Cryptography;
using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The life of a forecast version (E16), pure. DRAFT is what the author created; a second person with <c>FORECAST.PUBLISH</c> marks it REVIEWED; a person other than the author publishes it.
/// A published version never changes (a later one for the same model, subject and scope moves it to SUPERSEDED); a draft or reviewed one can be discarded by its author.
/// </summary>
public static class ForecastLifecycle
{
    public const string Draft = "DRAFT";
    public const string Reviewed = "REVIEWED";
    public const string Published = "PUBLISHED";
    public const string Superseded = "SUPERSEDED";
    public const string Discarded = "DISCARDED";

    public const string LeasingPace = "LEASING_PACE";
    public const string Occupancy = "OCCUPANCY";

    public static readonly IReadOnlySet<string> Models = new HashSet<string>([LeasingPace, Occupancy], StringComparer.Ordinal);

    public static bool IsImmutable(string status) => status is Published or Superseded or Discarded;

    /// <summary>The problem with a review, or null. The reviewer must not be the author, and the version must be a draft.</summary>
    public static (string Code, string Message)? ReviewProblem(string status, bool actorIsAuthor) =>
        actorIsAuthor ? (ErrorCodes.Forbidden, "An author cannot review their own forecast version.")
        : status != Draft ? (ErrorCodes.Conflict, "Only a draft can be reviewed.") : null;

    /// <summary>The problem with publishing, or null. Only a reviewed version, and never by its author.</summary>
    public static (string Code, string Message)? PublishProblem(string status, bool actorIsAuthor) =>
        actorIsAuthor ? (ErrorCodes.Forbidden, "An author cannot publish their own forecast version.")
        : status != Reviewed ? (ErrorCodes.Conflict, "Only a reviewed version can be published.") : null;

    /// <summary>The problem with discarding, or null. Only the author, and only before publication.</summary>
    public static (string Code, string Message)? DiscardProblem(string status, bool actorIsAuthor) =>
        !actorIsAuthor ? (ErrorCodes.Forbidden, "Only the author can discard a forecast version.")
        : status is not (Draft or Reviewed) ? (ErrorCodes.Conflict, "A published or finished version cannot be discarded.") : null;

    /// <summary>
    /// A stable signature of the properties a version covers: SHA-256 of the sorted public ids. Two versions with the same model, subject and signature are successive
    /// versions of the same forecast, and publishing the later one supersedes the earlier.
    /// </summary>
    public static string ScopeSignature(IEnumerable<Guid> propertyIds)
    {
        var text = string.Join("|", propertyIds.Select(g => g.ToString("N")).Order(StringComparer.Ordinal));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }
}
