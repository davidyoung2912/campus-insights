using System.Collections.Concurrent;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CampusInsights.Api.Mycroft.Live;

/// <summary>
/// The live connections (plan 5.3), by person. Each connection remembers when its access token ends, so a connection is closed at that moment and the client reconnects with a fresh token
/// through the cookie refresh; signing out aborts the person's connections at once. Counts are all anyone outside reads.
/// </summary>
public interface IMycroftConnections
{
    void Add(HubCallerContext context, DateTime expiresAtUtc);
    void Remove(string connectionId);
    /// <summary>Aborts every connection whose token has ended. Returns how many.</summary>
    int AbortExpired(DateTime nowUtc);
    int AbortUser(Guid userId);
    int Count { get; }
}

public sealed class MycroftConnections : IMycroftConnections
{
    private sealed record Entry(HubCallerContext Context, Guid UserId, DateTime ExpiresAtUtc);
    private readonly ConcurrentDictionary<string, Entry> items = new(StringComparer.Ordinal);

    public int Count => items.Count;

    public void Add(HubCallerContext context, DateTime expiresAtUtc) =>
        items[context.ConnectionId] = new Entry(context, Guid.TryParse(context.UserIdentifier, out var id) ? id : Guid.Empty, expiresAtUtc);

    public void Remove(string connectionId) => items.TryRemove(connectionId, out _);

    public int AbortExpired(DateTime nowUtc) => Abort(items.Values.Where(e => e.ExpiresAtUtc <= nowUtc).ToList());

    public int AbortUser(Guid userId) => Abort(items.Values.Where(e => e.UserId == userId).ToList());

    private int Abort(List<Entry> entries)
    {
        foreach (var e in entries)
        {
            items.TryRemove(e.Context.ConnectionId, out _);
            try { e.Context.Abort(); } catch (ObjectDisposedException) { /* already gone */ }
        }
        return entries.Count;
    }
}

/// <summary>The hub addresses a person by the access token's <c>sub</c> (their public id), so <c>Clients.User(publicId)</c> reaches only them.</summary>
public sealed class MycroftUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst(Claims.Subject)?.Value;
}

/// <summary>
/// The real-time hub (plan 5.3). It has no methods a client can call: the server pushes hints (<see cref="HubHints"/>) and the client reads the authorised view over REST. A connection is accepted only
/// from a signed-in member of staff who may read findings or administer data; anyone else is closed at once. The data administrator joins the <c>mycroft-admin</c> group.
/// </summary>
[Authorize]
public sealed class MycroftHub(IUserStore users, IIdentityStore identity, IMycroftConnections connections, IClock clock) : Hub
{
    public const string Path = "/hubs/mycroft";
    public const string AdminGroup = "mycroft-admin";

    public override async Task OnConnectedAsync()
    {
        var ct = Context.ConnectionAborted;
        try
        {
            await AcceptAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The browser went away while we were checking who it was (a refresh, a sign-out, a closed tab). Nothing was added, so there is nothing to undo, and it is not a failure.
        }
    }

    private async Task AcceptAsync(CancellationToken ct)
    {
        var user = Guid.TryParse(Context.UserIdentifier, out var id) ? await users.FindByPublicIdAsync(id, ct) : null;
        if (user is null || user.UserStatusCode != "ACTIVE") { Context.Abort(); return; }
        var permissions = (await identity.PermissionsAsync(user.Id, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);
        if (!LiveAccess.MayConnect(user.AccessDomainCode == AccessRules.Resident, permissions)) { Context.Abort(); return; }

        connections.Add(Context, TokenEnd());
        if (LiveAccess.IsAdministrator(permissions)) await Groups.AddToGroupAsync(Context.ConnectionId, AdminGroup, ct);
        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    /// <summary>The token's own expiry (the <c>exp</c> claim). Without one the connection gets the shortest life, so it can never outlive a token it cannot date.</summary>
    private DateTime TokenEnd() =>
        long.TryParse(Context.User?.FindFirst("exp")?.Value, out var exp) ? DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime : clock.UtcNow.AddMinutes(1);
}
