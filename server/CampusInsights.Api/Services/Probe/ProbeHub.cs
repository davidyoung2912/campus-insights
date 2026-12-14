using CampusInsights.Api.Domain;
using Microsoft.AspNetCore.SignalR;

namespace CampusInsights.Api.Services.Probe;

/// <summary>
/// TEMPORARY (Mycroft M0 spike b, removed in M5). An anonymous hub that carries the server time and nothing else, so the Data health probe can find out which SignalR
/// transports (WebSockets, server-sent events, long polling) work through the hosting. It has no data, no identifiers and no write path.
/// </summary>
public sealed class ProbeHub(IClock clock) : Hub
{
    public const string Path = "/hubs/probe";

    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync("serverTime", clock.UtcNow);
        await base.OnConnectedAsync();
    }

    /// <summary>A round trip: the client times it.</summary>
    public DateTime Ping() => clock.UtcNow;

    /// <summary>A server-initiated push half a second later, which is what a finding hint will be.</summary>
    public async Task PushLater()
    {
        await Task.Delay(500, Context.ConnectionAborted);
        await Clients.Caller.SendAsync("pushed", clock.UtcNow);
    }
}
