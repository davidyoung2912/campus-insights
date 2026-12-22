using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>The live layer for every signed-in app (collaboration C1d, LIV-01..03): fixed values and the change cursor.</summary>
public static class LiveFeed
{
    /// <summary>The one message `/hubs/live` pushes. It carries a kind and a public id, never text or a figure: the browser reads the authorised view over REST.</summary>
    public const string Changed = "changed";

    /// <summary>A person has a new item. Written by the communication hub.</summary>
    public const string Notice = "NOTICE";

    /// <summary>Starting values, untuned: the most changes one cursor read returns, and how often the worker looks for new ones.</summary>
    public const int PageSize = 100;
    public const int PollMs = 2000;
    public const int BatchSize = 200;
}

/// <summary>A hint: what kind of change, and which record (public id) when there is one.</summary>
public sealed record LiveHint(string Kind, Guid? SubjectId);

/// <summary>
/// The cursor a client holds on `comm.ChangeFeed`. Opaque to the client, and marked so that a Mycroft cursor (a position in a different table) is refused.
/// </summary>
public static class LiveCursor
{
    private const string Prefix = "h1:";

    public static string Encode(long position) => Convert.ToBase64String(Encoding.ASCII.GetBytes(Prefix + Math.Max(0, position))).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static bool TryDecode(string? cursor, out long position)
    {
        position = 0;
        if (string.IsNullOrWhiteSpace(cursor) || cursor.Length > 40) return false;
        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
            var text = Encoding.ASCII.GetString(Convert.FromBase64String(padded));
            return text.StartsWith(Prefix, StringComparison.Ordinal) && long.TryParse(text.AsSpan(Prefix.Length), out position) && position >= 0;
        }
        catch (FormatException) { return false; }
    }
}
