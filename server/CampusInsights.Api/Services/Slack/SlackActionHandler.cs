using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

/// <summary>What became of a press, and for whom.</summary>
public sealed record SlackOutcome(string ResultCode, long? UserKey);

public interface ISlackActionHandler
{
    Task<SlackOutcome> HandleAsync(SlackPress press, CancellationToken ct);
}

/// <summary>
/// Runs a press as the linked person (SLK-011, 012, 034 to 036). The button is not a credential: the card must be one we posted, the member must be linked to an
/// active staff account, and the change goes through the same service the app's own screen uses, with the permissions and scope that person has now.
/// </summary>
public sealed class SlackActionHandler(ISlackInboundStore inbound, IUserStore users, IIdentityStore identity, IResponsibilityService responsibilities,
    IMycroftFindingService findings, IAuditLog audit, IClock clock) : ISlackActionHandler
{
    /// <summary>The reason recorded when a manager takes an item from a named owner: there is no form to type one in until modals (SL4).</summary>
    public const string TakenReason = "Taken over from Slack";

    public async Task<SlackOutcome> HandleAsync(SlackPress press, CancellationToken ct)
    {
        var card = await inbound.CardAsync(press, ct);
        if (card is null) return new(SlackResults.UnknownMessage, null);
        if (!card.AllowActions) return new(SlackResults.NotAllowedHere, null);
        if (await inbound.LinkedUserAsync(press.WorkspaceRef, press.UserRef, ct) is not { } key) return new(SlackResults.NotLinked, null);
        var user = await users.FindByIdAsync(key, ct);
        if (user is null || user.UserStatusCode != "ACTIVE") return new(SlackResults.Inactive, key);
        // Residents, families, vendors and prospects are not in the workspace.
        if (AccessRules.AudienceForDomain(user.AccessDomainCode) is not null) return new(SlackResults.Forbidden, key);
        var permissions = (await identity.PermissionsAsync(key, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);

        var result = await RunAsync(press, card, user, permissions, ct);
        await audit.WriteAsync(user.ExternalSubject, "SLACK_ACTION", "SLACK", press.SubjectId,
            result is SlackResults.Acknowledged or SlackResults.Assigned or SlackResults.Already ? AuditOutcome.Success : AuditOutcome.Failure,
            new { action = press.ActionId, result, channel = card.ChannelName }, ct);
        return new(result, key);
    }

    private async Task<string> RunAsync(SlackPress press, SlackPressedCard card, UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var id = press.SubjectId;
        try
        {
            if (press.ActionId == SlackActionIds.AcknowledgeFinding)
            {
                if (!permissions.Contains(PermissionCodes.MycroftRead)) return SlackResults.Forbidden;
                if (card.Stage == SlackStates.Closed) return SlackResults.Closed;
                return (await findings.AcknowledgeAsync(user, permissions, id, Guid.NewGuid(), ct)).AlreadyAcknowledged ? SlackResults.Already : SlackResults.Acknowledged;
            }

            if (!permissions.Contains(PermissionCodes.PortfolioRead)) return SlackResults.Forbidden;
            var mayManage = permissions.Contains(PermissionCodes.ResponsibilityManage);
            var mayWrite = permissions.Contains(PermissionCodes.ActionsWrite);
            // Also the scope check: an exception this person cannot open is not found.
            var owner = await responsibilities.OwnershipAsync(user, id, mayManage, mayWrite, ct);
            if (card.Stage == SlackStates.Closed) return SlackResults.Closed;

            if (press.ActionId == SlackActionIds.AcknowledgeException)
            {
                if (!owner.IsMine) return SlackResults.NotOwner;
                if (owner.AcknowledgedAtUtc is not null) return SlackResults.Already;
                await responsibilities.AcknowledgeAsync(user, id, mayManage, mayWrite, ct);
                return SlackResults.Acknowledged;
            }

            if (!mayWrite) return SlackResults.Forbidden;
            if (owner.IsMine) return SlackResults.Already;
            if (owner.OwnerUserId is not null && !mayManage) return SlackResults.NotOwner;
            await responsibilities.AssignAsync(user, id, new OwnershipAssignRequest(user.PublicId, owner.OwnerUserId is null ? null : TakenReason), mayManage, ct);
            return SlackResults.Assigned;
        }
        catch (ApiException e)
        {
            return e.Status switch
            {
                StatusCodes.Status404NotFound => SlackResults.NotFound,
                StatusCodes.Status403Forbidden => SlackResults.Forbidden,
                StatusCodes.Status409Conflict => SlackResults.NotOwner,
                StatusCodes.Status400BadRequest => SlackResults.Forbidden,
                _ => SlackResults.Failed,
            };
        }
    }
}
