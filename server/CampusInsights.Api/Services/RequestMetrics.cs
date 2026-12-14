using System.Collections.Concurrent;
using System.Diagnostics;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>SQL figures are per request: mean and maximum milliseconds SQL Server spent on commands, and the mean number of round trips. A route that never reads the database reports 0.</summary>
public sealed record RouteMetric(string Route, long Count, long ServerErrors, double MeanMs, double P95Ms, double MaxMs, double MeanSqlMs, double MaxSqlMs, double MeanSqlCalls);

public sealed record RequestMetricsData(DateTime SinceUtc, long TotalRequests, IReadOnlyList<RouteMetric> Routes);

/// <summary>
/// The observability baseline: how many requests each route has served since the process started, how many ended in a 5xx, and how long they took (mean, maximum, and a
/// 95th percentile over the last <see cref="WindowSize"/> requests of that route). Keys are route patterns such as <c>GET /api/v1/dashboards/property</c>, never the
/// request path, so no identifier or query value is recorded. SQL time and round trips per request come from <see cref="Data.SqlTiming"/>. In memory only: it resets when the process restarts and is not a replacement for real telemetry.
/// </summary>
public sealed class RequestMetrics(IClock clock)
{
    /// <summary>Requests kept per route for the percentile. Starting value, untuned.</summary>
    public const int WindowSize = 200;

    /// <summary>A request slower than this is logged as a warning. Starting value, untuned.</summary>
    public const int SlowRequestMs = 1000;

    private readonly DateTime _since = clock.UtcNow;
    private readonly ConcurrentDictionary<string, RouteWindow> _routes = new(StringComparer.Ordinal);

    public void Record(string route, int status, double elapsedMs, long sqlMs = 0, long sqlCalls = 0)
        => _routes.GetOrAdd(route, _ => new RouteWindow()).Add(status, elapsedMs, sqlMs, sqlCalls);

    public RequestMetricsData Snapshot()
    {
        var routes = _routes.Select(kv => kv.Value.Summarise(kv.Key)).OrderByDescending(r => r.Count).ThenBy(r => r.Route, StringComparer.Ordinal).ToList();
        return new RequestMetricsData(_since, routes.Sum(r => r.Count), routes);
    }

    /// <summary>Nearest-rank percentile of an ascending list; 0 for an empty list.</summary>
    public static double Percentile(IReadOnlyList<double> sortedAscending, double percentile)
    {
        if (sortedAscending.Count == 0) return 0;
        var rank = (int)Math.Ceiling(percentile / 100d * sortedAscending.Count);
        return sortedAscending[Math.Clamp(rank, 1, sortedAscending.Count) - 1];
    }

    private sealed class RouteWindow
    {
        private readonly object _gate = new();
        private readonly double[] _ring = new double[WindowSize];
        private int _next;
        private int _filled;
        private long _count;
        private long _errors;
        private double _total;
        private double _max;
        private long _sqlMs;
        private long _sqlMax;
        private long _sqlCalls;

        public void Add(int status, double elapsedMs, long sqlMs, long sqlCalls)
        {
            lock (_gate)
            {
                _count++;
                if (status >= 500) _errors++;
                _total += elapsedMs;
                _max = Math.Max(_max, elapsedMs);
                _sqlMs += sqlMs;
                _sqlMax = Math.Max(_sqlMax, sqlMs);
                _sqlCalls += sqlCalls;
                _ring[_next] = elapsedMs;
                _next = (_next + 1) % WindowSize;
                _filled = Math.Min(_filled + 1, WindowSize);
            }
        }

        public RouteMetric Summarise(string route)
        {
            lock (_gate)
            {
                var window = _ring.Take(_filled).Order().ToList();
                return new RouteMetric(route, _count, _errors, Math.Round(_total / Math.Max(_count, 1), 1), Math.Round(Percentile(window, 95), 1), Math.Round(_max, 1),
                    Math.Round(_sqlMs / (double)Math.Max(_count, 1), 1), _sqlMax, Math.Round(_sqlCalls / (double)Math.Max(_count, 1), 1));
            }
        }
    }
}

/// <summary>Times every API request after the correlation id exists (so the log line carries it) and records it. Health probes are left out: they would drown the real routes. So are live connections (the SignalR hub): one stays open for minutes by design, so timing it would raise a false slow-request warning and distort the route's figures.</summary>
public sealed class RequestTimingMiddleware(RequestDelegate next, RequestMetrics metrics, ILogger<RequestTimingMiddleware> log)
{
    public async Task InvokeAsync(HttpContext http)
    {
        var started = Stopwatch.GetTimestamp();
        var sql = Data.SqlTiming.Begin();
        try
        {
            await next(http);
        }
        finally
        {
            if (!http.Request.Path.StartsWithSegments("/health") && !http.Request.Path.StartsWithSegments("/hubs"))
            {
                var ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                var pattern = (http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)";
                var route = $"{http.Request.Method} {pattern}";
                metrics.Record(route, http.Response.StatusCode, ms, sql.Milliseconds, sql.Calls);
                log.Log(ms >= RequestMetrics.SlowRequestMs ? LogLevel.Warning : LogLevel.Information, "{Route} {Status} {ElapsedMs:0.0} ms (SQL {SqlMs} ms, {SqlCalls} calls)", route, http.Response.StatusCode, ms, sql.Milliseconds, sql.Calls);
            }
        }
    }
}
