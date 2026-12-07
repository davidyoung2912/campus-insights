using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>
/// Makes a retried create safe. A request that carries an <c>Idempotency-Key</c> header runs once per caller, operation and key; a repeat inside the window returns the first
/// result instead of making a second record. In memory and per process by design (a demo API, one process): a restart forgets keys, and a second API instance would not share
/// them. A failed first attempt is forgotten so the caller can retry. The window is an untuned starting value.
/// </summary>
public interface IIdempotencyGuard
{
    Task<T> RunAsync<T>(long userKey, string operation, string? key, Func<Task<T>> run) where T : class;
}

public sealed partial class IdempotencyGuard(IClock clock) : IIdempotencyGuard
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    [GeneratedRegex("^[A-Za-z0-9_-]{8,64}$")] private static partial Regex KeyPattern();

    private readonly ConcurrentDictionary<(long, string, string), (DateTime At, Lazy<Task<object>> Result)> _seen = new();

    public async Task<T> RunAsync<T>(long userKey, string operation, string? key, Func<Task<T>> run) where T : class
    {
        if (string.IsNullOrWhiteSpace(key)) return await run();
        if (!KeyPattern().IsMatch(key)) throw ApiException.Invalid("The Idempotency-Key header must be 8 to 64 letters, digits, dashes or underscores.");

        var now = clock.UtcNow;
        foreach (var old in _seen.Where(kv => now - kv.Value.At > Window).Select(kv => kv.Key).ToList()) _seen.TryRemove(old, out _);

        var id = (userKey, operation, key);
        var entry = _seen.GetOrAdd(id, _ => (now, new Lazy<Task<object>>(async () => await run())));
        try { return (T)await entry.Result.Value; }
        catch { _seen.TryRemove(id, out _); throw; }
    }
}
