using System.Collections.Concurrent;

namespace CampusInsights.Api.Domain;

/// <summary>
/// "Also here now" (LIV-05). Held in memory only: nothing is stored, there is no last seen, and a person drops off shortly after their screen stops saying it is open.
/// One server's memory, so a second server would not see it (the demonstration runs one). Callers check the record before using it.
/// </summary>
public sealed class Presence
{
    /// <summary>Starting value, untuned: the panel says it is open every 30 seconds.</summary>
    public static readonly TimeSpan Fresh = TimeSpan.FromSeconds(75);

    private readonly ConcurrentDictionary<(string Record, long UserKey), (string Name, DateTime SeenUtc)> _seen = new();

    public static string RecordOf(string subjectType, Guid subjectId, string mark) => $"{subjectType}|{subjectId:N}|{mark}";

    public void Here(string record, long userKey, string name, DateTime now)
    {
        _seen[(record, userKey)] = (name, now);
        foreach (var old in _seen.Where(x => now - x.Value.SeenUtc > Fresh).Select(x => x.Key).ToList()) _seen.TryRemove(old, out _);
    }

    public IReadOnlyList<(long UserKey, string Name)> Others(string record, long userKey, DateTime now) =>
        _seen.Where(x => x.Key.Record == record && x.Key.UserKey != userKey && now - x.Value.SeenUtc <= Fresh)
            .Select(x => (x.Key.UserKey, x.Value.Name)).OrderBy(x => x.Name, StringComparer.Ordinal).ToList();
}
