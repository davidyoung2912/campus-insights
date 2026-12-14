namespace CampusInsights.Api.Mycroft;

/// <summary>Pure rules for how a worker's heartbeat is described on the administrator's screen. Starting values are untuned.</summary>
public static class MycroftHealth
{
    public const string Running = "RUNNING";
    public const string Failing = "FAILING";
    public const string Stale = "STALE";
    /// <summary>A heartbeat older than this means the stage has stopped (a stopped host, or a stage stuck in a tick).</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(60);

    /// <summary>FAILING when the last thing that happened was an error; STALE when no tick for a minute; otherwise RUNNING.</summary>
    public static string WorkerState(DateTime lastTickUtc, DateTime? lastErrorUtc, DateTime nowUtc)
    {
        if (nowUtc - lastTickUtc > StaleAfter) return Stale;
        if (lastErrorUtc is { } e && e >= lastTickUtc.AddSeconds(-1)) return Failing;
        return Running;
    }
}
