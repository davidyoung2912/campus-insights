using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services;

/// <summary>
/// The live settings (M8): the administrator's changes in <c>mycroft.Setting</c> laid over the server's configuration, read through one place. A change is seen within a few seconds on every
/// instance (a short cache), and at once on the instance that made it. If the table cannot be read the last known values stay in force, and with none the configuration alone applies, so a
/// database problem never switches Winston or a Mycroft stage off.
/// </summary>
public interface IRuntimeSettings
{
    Task<IReadOnlyDictionary<string, string>> OverridesAsync(CancellationToken ct);
    /// <summary>Winston's switches as they stand now.</summary>
    Task<WinstonOptions> WinstonAsync(CancellationToken ct);
    Task<bool> StagePausedAsync(string stageCode, CancellationToken ct);
    /// <summary>False when a Campus app (family, crew, leasing, connect) is switched off.</summary>
    Task<bool> AppEnabledAsync(string app, CancellationToken ct);
    /// <summary>Forget what was read, so the next read asks the database.</summary>
    void Invalidate();
}

public sealed class RuntimeSettings(IServiceScopeFactory scopes, IOptions<WinstonOptions> file, IConfiguration configuration) : IRuntimeSettings
{
    /// <summary>How long a read is kept, in milliseconds. A starting value, untuned.</summary>
    public const long CacheMs = 3000;

    private readonly SemaphoreSlim gate = new(1, 1);
    private IReadOnlyDictionary<string, string> current = new Dictionary<string, string>();
    private long readAt = -1;

    private bool Fresh() { var at = Interlocked.Read(ref readAt); return at >= 0 && Environment.TickCount64 - at < CacheMs; }

    public void Invalidate() => Interlocked.Exchange(ref readAt, -1);

    public async Task<IReadOnlyDictionary<string, string>> OverridesAsync(CancellationToken ct)
    {
        if (Fresh()) return current;
        await gate.WaitAsync(ct);
        try
        {
            if (Fresh()) return current;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var rows = await scope.ServiceProvider.GetRequiredService<IRuntimeSettingStore>().ListAsync(ct);
                current = rows.ToDictionary(r => r.SettingCode, r => r.ValueText, StringComparer.Ordinal);
            }
            catch (Exception e) when (e is not OperationCanceledException) { /* keep the last known values */ }
            Interlocked.Exchange(ref readAt, Environment.TickCount64);
            return current;
        }
        finally { gate.Release(); }
    }

    public async Task<WinstonOptions> WinstonAsync(CancellationToken ct) => RuntimeSettingRules.Winston(await OverridesAsync(ct), file.Value);

    public async Task<bool> AppEnabledAsync(string app, CancellationToken ct) => RuntimeSettingRules.AppEnabled(await OverridesAsync(ct), app, configuration["Apps:" + char.ToUpperInvariant(app[0]) + app[1..] + ":Enabled"]);

    public async Task<bool> StagePausedAsync(string stageCode, CancellationToken ct) => RuntimeSettingRules.StagePaused(await OverridesAsync(ct), stageCode, configuration["Mycroft:Pause:" + stageCode]);
}
