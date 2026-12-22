using System.Security.Cryptography;
using System.Text;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

public interface ISlackLinkService
{
    Task<SlackLinkData> StatusAsync(UserRecord user, CancellationToken ct);
    Task<SlackConnectData> ConnectAsync(UserRecord user, CancellationToken ct);
    Task<SlackConsentData> ConsentAsync(UserRecord user, SlackStateRequest request, CancellationToken ct);
    Task<SlackLinkData> CompleteAsync(UserRecord user, SlackCompleteRequest request, CancellationToken ct);
    Task<SlackLinkData> DisconnectAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// Linking a Slack account from a signed-in session (SLK-010). The state is good once, for ten minutes, and only for the person who asked; the link is completed by a
/// signed-in request, never by following a link, and no email address is matched.
/// </summary>
public sealed class SlackLinkService(ISlackLinkStore links, ISlackApi api, ISlackSimStore sim, SlackOptions options, IAuditLog audit, IClock clock) : ISlackLinkService
{
    public const int StateMinutes = 10;

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));

    private static string Token() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    /// <summary>Simulated mode, and a staff account: residents and constituent audiences are not in the workspace.</summary>
    private void Require(UserRecord user)
    {
        if (!options.Simulated) throw ApiException.NotFound();
        if (user.AccessDomainCode is not (AccessRules.Employee or AccessRules.PlatformAdmin)) throw ApiException.Forbidden();
    }

    public async Task<SlackLinkData> StatusAsync(UserRecord user, CancellationToken ct)
    {
        Require(user);
        var link = await links.LinkAsync(user.Id, ct);
        return new SlackLinkData(SlackAdminService.Notice, link is not null, link?.WorkspaceName, link?.LinkedAtUtc);
    }

    public async Task<SlackConnectData> ConnectAsync(UserRecord user, CancellationToken ct)
    {
        Require(user);
        var workspace = await links.WorkspaceAsync(ct) ?? throw ApiException.Conflict("The Slack app is not installed.");
        var state = Token();
        await links.CreateStateAsync(Hash(state), user.Id, clock.UtcNow.AddMinutes(StateMinutes), ct);
        return new SlackConnectData(state, workspace.WorkspaceName);
    }

    /// <summary>The pretend Slack's consent screen: it knows who is signed in to it and hands back a code.</summary>
    public async Task<SlackConsentData> ConsentAsync(UserRecord user, SlackStateRequest request, CancellationToken ct)
    {
        Require(user);
        if (request.State is not { Length: > 0 and <= 100 } state || !await links.HasStateAsync(Hash(state), user.Id, clock.UtcNow, ct)) throw Expired();
        var code = Token();
        if (!await sim.IssueCodeAsync(user.PublicId, Hash(code), clock.UtcNow.AddMinutes(StateMinutes), ct))
            throw ApiException.Conflict("You are not a member of the simulated workspace.");
        return new SlackConsentData(code);
    }

    public async Task<SlackLinkData> CompleteAsync(UserRecord user, SlackCompleteRequest request, CancellationToken ct)
    {
        Require(user);
        if (request.State is not { Length: > 0 and <= 100 } state || request.Code is not { Length: > 0 and <= 100 } code) throw Expired();
        if (!await links.UseStateAsync(Hash(state), user.Id, clock.UtcNow, ct)) throw Expired();
        var identity = await api.ExchangeCodeAsync(code, ct) ?? throw Expired();
        await links.SetLinkAsync(identity.WorkspaceRef, identity.UserRef, user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "SLACK_LINKED", "SLACK", null, AuditOutcome.Success, null, ct);
        return await StatusAsync(user, ct);
    }

    public async Task<SlackLinkData> DisconnectAsync(UserRecord user, CancellationToken ct)
    {
        Require(user);
        await links.UnlinkAsync(user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "SLACK_UNLINKED", "SLACK", null, AuditOutcome.Success, null, ct);
        return await StatusAsync(user, ct);
    }

    private static ApiException Expired() => ApiException.Conflict("That connection attempt is no longer good. Start again.");
}
