using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Live;
using CampusInsights.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CampusInsights.Api.Live;

/// <summary>The open `/hubs/live` connections, kept apart from Mycroft's so its delivery screen counts only its own.</summary>
public interface ILiveConnections : IMycroftConnections;

public sealed class LiveConnections : MycroftConnections, ILiveConnections;

/// <summary>
/// The one hub for every signed-in app (collaboration C1d, LIV-01 and 02). It has no methods a client can call and no groups: a hint goes to one person by their public
/// id. Any active account may connect, unless its Campus app is switched off. The connection is closed when its token ends and at sign-out. `/hubs/mycroft` stays
/// until its client moves.
/// </summary>
[Authorize]
public sealed class LiveHub(IUserStore users, IRuntimeSettings settings, ILiveConnections connections, IClock clock) : Hub
{
    public const string Path = "/hubs/live";

    public override async Task OnConnectedAsync()
    {
        var ct = Context.ConnectionAborted;
        try
        {
            var user = Guid.TryParse(Context.UserIdentifier, out var id) ? await users.FindByPublicIdAsync(id, ct) : null;
            if (user is null || user.UserStatusCode != "ACTIVE") { Context.Abort(); return; }
            if (RuntimeSettingRules.AppForDomain(user.AccessDomainCode) is { } app && !await settings.AppEnabledAsync(app, ct)) { Context.Abort(); return; }
            connections.Add(Context, TokenEnd());
            await base.OnConnectedAsync();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The browser went away while we were checking who it was. Nothing was added, so there is nothing to undo.
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    private DateTime TokenEnd() =>
        long.TryParse(Context.User?.FindFirst("exp")?.Value, out var exp) ? DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime : clock.UtcNow.AddMinutes(1);
}
