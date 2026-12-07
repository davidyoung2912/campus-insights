using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class RequestMetricsTests
{
    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now;
    }

    private static RequestMetrics New() => new(new FixedClock(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc)));

    [Fact]
    public void Percentile_uses_nearest_rank()
    {
        double[] ten = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
        Assert.Equal(10, RequestMetrics.Percentile(ten, 95));
        Assert.Equal(5, RequestMetrics.Percentile(ten, 50));
        Assert.Equal(0, RequestMetrics.Percentile([], 95));
    }

    [Fact]
    public void Counts_errors_and_summarises_per_route()
    {
        var m = New();
        m.Record("GET /api/v1/a", 200, 10);
        m.Record("GET /api/v1/a", 200, 30);
        m.Record("GET /api/v1/a", 500, 20);
        m.Record("GET /api/v1/b", 404, 5);

        var snap = m.Snapshot();
        Assert.Equal(4, snap.TotalRequests);
        var a = snap.Routes[0];
        Assert.Equal("GET /api/v1/a", a.Route);
        Assert.Equal(3, a.Count);
        Assert.Equal(1, a.ServerErrors);
        Assert.Equal(20, a.MeanMs);
        Assert.Equal(30, a.MaxMs);
        Assert.Equal(0, snap.Routes[1].ServerErrors);
    }

    [Fact]
    public void Percentile_window_keeps_only_recent_requests()
    {
        var m = New();
        for (var i = 0; i < RequestMetrics.WindowSize; i++) m.Record("GET /x", 200, 1000);
        for (var i = 0; i < RequestMetrics.WindowSize; i++) m.Record("GET /x", 200, 1);
        var r = m.Snapshot().Routes.Single();
        Assert.Equal(1, r.P95Ms);
        Assert.Equal(1000, r.MaxMs);
        Assert.Equal(RequestMetrics.WindowSize * 2, r.Count);
    }
}
