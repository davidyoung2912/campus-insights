using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

public interface ISlackShareListReader
{
    Task<SlackExternalData> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
}

public interface ISlackConnectService : ISlackShareListReader
{
    Task<SlackExternalData> ProposeAsync(UserRecord user, IReadOnlySet<string> have, SlackExternalRequest request, CancellationToken ct);
    Task<SlackExternalData> ApproveAsync(UserRecord user, IReadOnlySet<string> have, Guid shareId, CancellationToken ct);
    Task<SlackExternalData> RevokeAsync(UserRecord user, IReadOnlySet<string> have, Guid shareId, CancellationToken ct);
    /// <summary>What publishing to this record would also do in a shared channel, or null.</summary>
    Task<string?> PreviewAsync(string kind, Guid targetId, CancellationToken ct);
    Task PublishedAsync(Guid publicationId, string kind, Guid targetId, string text, DateOnly? replyBy, CancellationToken ct);
    Task WithdrawnAsync(Guid publicationId, CancellationToken ct);
}

/// <summary>
/// Simulated Slack Connect (collaboration SL5). A platform administrator asks, a different person with the approval permission decides, and either may end it. Only what staff
/// publish outward is posted. With Slack off, publishing works as before and nothing is queued (SLK-043).
/// </summary>
public sealed class SlackConnectService(ISlackConnectStore store, ISlackApi api, SlackOptions options, IAuditLog audit, IClock clock) : ISlackConnectService
{
    private const string Note = "Simulated: nothing is sent to Slack. A shared channel is off until a second person approves it. Only what is published outward goes to it, and Campus Crew and Campus Connect work the same without it.";

    public async Task<SlackExternalData> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        Require(have);
        var propose = have.Contains(PermissionCodes.AdminAccess);
        var approve = have.Contains(PermissionCodes.CommsExternalApprove);
        var today = clock.Today;
        var shares = (await store.ListAsync(ct)).Select(s =>
        {
            var expires = DateOnly.FromDateTime(s.ExpiresOn);
            var state = SlackConnectRules.Shown(s.StatusCode, expires, today);
            return new SlackExternalView(s.Id, s.Organisation, s.OrganisationType, s.ChannelName, s.ScopeCode, state, expires, s.RequestedByName, s.DecidedByName, s.RevokedByName,
                approve && SlackConnectRules.ApprovalProblem(s.StatusCode, s.RequestedByUserKey, user.Id, expires, today, s.OrganisationActive) is null,
                state is SlackConnectRules.Proposed or SlackConnectRules.Approved);
        }).ToList();
        IReadOnlyList<SlackExternalOrganisation> organisations = propose
            ? (await store.OrganisationsAsync(today, ct)).Select(o => new SlackExternalOrganisation(o.Id, o.Name, o.Type)).ToList()
            : [];
        return new SlackExternalData(Note, shares, organisations, propose, today.AddDays(SlackConnectRules.MaxDays));
    }

    public async Task<SlackExternalData> ProposeAsync(UserRecord user, IReadOnlySet<string> have, SlackExternalRequest request, CancellationToken ct)
    {
        if (!have.Contains(PermissionCodes.AdminAccess)) throw ApiException.Forbidden();
        var errors = SlackConnectRules.ProposeProblems(request.Scope, request.ExpiresOn, clock.Today);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var organisation = (await store.OrganisationsAsync(clock.Today, ct)).FirstOrDefault(o => o.Id == request.OrganisationId) ?? throw ApiException.NotFound();
        if (!await store.ProposeAsync(organisation.Id, SlackConnectRules.ChannelName(organisation.Name), request.Scope!, request.ExpiresOn!.Value, user.Id, clock.Today, clock.UtcNow, ct))
            throw ApiException.Conflict("That organisation already has a shared channel waiting or running.");
        await AuditAsync(user, "SLACK_CONNECT_PROPOSED", organisation.Id, new { request.Scope, request.ExpiresOn }, ct);
        return await ListAsync(user, have, ct);
    }

    public async Task<SlackExternalData> ApproveAsync(UserRecord user, IReadOnlySet<string> have, Guid shareId, CancellationToken ct)
    {
        if (!have.Contains(PermissionCodes.CommsExternalApprove)) throw ApiException.Forbidden();
        if (!options.Simulated) throw ApiException.Conflict("Slack is switched off on this server.");
        var share = await FindAsync(shareId, ct);
        if (SlackConnectRules.ApprovalProblem(share.StatusCode, share.RequestedByUserKey, user.Id, DateOnly.FromDateTime(share.ExpiresOn), clock.Today, share.OrganisationActive) is { } problem)
            throw ApiException.Conflict(problem);
        var channel = await api.CreateChannelAsync(share.ChannelName, ct) ?? throw ApiException.Conflict("A channel with that name is already open.");
        if (!await store.ApproveAsync(shareId, channel, user.Id, clock.UtcNow, ct))
        {
            await api.ArchiveChannelAsync(channel, ct);
            throw ApiException.Conflict("This is not waiting for approval.");
        }
        await AuditAsync(user, "SLACK_CONNECT_APPROVED", shareId, new { share.ScopeCode }, ct);
        return await ListAsync(user, have, ct);
    }

    public async Task<SlackExternalData> RevokeAsync(UserRecord user, IReadOnlySet<string> have, Guid shareId, CancellationToken ct)
    {
        Require(have);
        var share = await FindAsync(shareId, ct);
        if (!await store.RevokeAsync(shareId, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("This had already ended.");
        if (share.ChannelRef is { } channel && options.Simulated) await api.ArchiveChannelAsync(channel, ct);
        await AuditAsync(user, "SLACK_CONNECT_REVOKED", shareId, null, ct);
        return await ListAsync(user, have, ct);
    }

    public async Task<string?> PreviewAsync(string kind, Guid targetId, CancellationToken ct) =>
        options.Simulated && await store.ForTargetAsync(kind, targetId, clock.UtcNow, ct) is { } shared
            ? SlackConnectRules.PreviewNote(shared.ChannelName, shared.Organisation, shared.ScopeCode) : null;

    public async Task PublishedAsync(Guid publicationId, string kind, Guid targetId, string text, DateOnly? replyBy, CancellationToken ct)
    {
        if (!options.Simulated || await store.ForTargetAsync(kind, targetId, clock.UtcNow, ct) is not { } shared) return;
        var card = SlackConnectRules.Card(new SlackConnectFacts(kind, publicationId, replyBy, text, clock.UtcNow), shared.ScopeCode, options.AppBaseUrl);
        await store.QueueAsync(shared.BindingKey, publicationId, card, clock.UtcNow, ct);
    }

    public async Task WithdrawnAsync(Guid publicationId, CancellationToken ct)
    {
        foreach (var sent in await store.TakeAsync(publicationId, ct))
        {
            var card = SlackConnectRules.Card(new SlackConnectFacts(sent.Kind, publicationId, null, null, clock.UtcNow), sent.ScopeCode, options.AppBaseUrl, withdrawn: true);
            await store.QueueRewriteAsync(sent.BindingKey, sent.MessageTs, publicationId, card, clock.UtcNow, ct);
        }
    }

    private async Task<SlackShareRow> FindAsync(Guid shareId, CancellationToken ct) =>
        (await store.ListAsync(ct)).FirstOrDefault(s => s.Id == shareId) ?? throw ApiException.NotFound();

    private static void Require(IReadOnlySet<string> have)
    {
        if (!have.Contains(PermissionCodes.AdminAccess) && !have.Contains(PermissionCodes.CommsExternalApprove)) throw ApiException.Forbidden();
    }

    private Task AuditAsync(UserRecord user, string type, Guid id, object? metadata, CancellationToken ct)
        => audit.WriteAsync(user.ExternalSubject, type, "SLACK", id, AuditOutcome.Success, metadata, ct);
}
