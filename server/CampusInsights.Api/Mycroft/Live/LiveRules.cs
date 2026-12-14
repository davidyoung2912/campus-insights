using System.Text;

namespace CampusInsights.Api.Mycroft.Live;

/// <summary>The kinds of change a person's change feed carries (plan 5.4). A kind says what happened to a finding; the finding is named by public id only.</summary>
public static class ChangeKinds
{
    public const string Opened = "FINDING_OPENED";
    public const string Updated = "FINDING_UPDATED";
    public const string Worsened = "FINDING_WORSENED";
    public const string Recovered = "FINDING_RECOVERED";
    public const string Assigned = "FINDING_ASSIGNED";
    public const string Commented = "FINDING_COMMENTED";

    public static readonly IReadOnlyList<string> All = [Opened, Updated, Worsened, Recovered, Assigned, Commented];

    /// <summary>Whether the change also put an item in the person's bell (so the bell list should be read again).</summary>
    public static bool MakesBellItem(string kind) => kind is Opened or Assigned;
}

/// <summary>The messages the hub pushes. A hint carries a public id and a fixed code, never text or a figure: the browser asks the REST API for the authorised view (FR 16.5).</summary>
public static class HubHints
{
    public const string FindingChanged = "findingChanged";
    public const string NotificationCreated = "notificationCreated";
    public const string BriefingChanged = "briefingChanged";
    public const string AdminActivity = "adminActivity";

    public static readonly IReadOnlyList<string> All = [FindingChanged, NotificationCreated, BriefingChanged, AdminActivity];
}

/// <summary>A finding changed for this person: which finding (public id) and what kind of change (a <see cref="ChangeKinds"/> code).</summary>
public sealed record FindingHint(Guid FindingId, string Kind);

/// <summary>Something happened that the data administrator's screens show: a kind code and the finding, when there is one.</summary>
public sealed record ActivityHint(string Kind, Guid? FindingId);

/// <summary>A hint with nothing in it: "read it again".</summary>
public sealed record EmptyHint;

/// <summary>
/// The change cursor a client holds (plan 5.4). It is opaque to the client: the server's own sequence wrapped so nothing outside reads it as a record number, and a value that was not issued here
/// is refused. The sequence only grows, so "after the cursor" is well defined.
/// </summary>
public static class ChangeCursor
{
    private const string Prefix = "c1:";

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

/// <summary>Who may open a live connection. Residents never; anyone else needs Mycroft's findings or the data administrator's access.</summary>
public static class LiveAccess
{
    public static bool MayConnect(bool isResident, IReadOnlySet<string> permissions) =>
        !isResident && (permissions.Contains(CampusInsights.Api.Auth.PermissionCodes.MycroftRead) || permissions.Contains(CampusInsights.Api.Auth.PermissionCodes.AdminData));

    public static bool IsAdministrator(IReadOnlySet<string> permissions) => permissions.Contains(CampusInsights.Api.Auth.PermissionCodes.AdminData);
}
