using System.Net;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>The temporary M0 probe hub answers the SignalR negotiate request without a token and offers more than one transport.</summary>
public class ProbeHubTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Negotiate_is_anonymous_and_lists_transports()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsync("/hubs/probe/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var names = doc.RootElement.GetProperty("availableTransports").EnumerateArray().Select(t => t.GetProperty("transport").GetString()).ToList();
        Assert.Contains("WebSockets", names);
        Assert.Contains("LongPolling", names);
    }
}
