using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

/// <summary>The person behind a member, or why there is none (a <see cref="SlackResults"/> code).</summary>
public sealed record SlackPerson(UserRecord? User, IReadOnlySet<string> Permissions, string? Refusal, long? UserKey = null);

/// <summary>
/// The one identity check for presses, commands, shortcuts and modals (SLK-011, 012): linked, an active account, staff, and the permissions held now.
/// Nothing Slack sends is a credential.
/// </summary>
public static class SlackPeople
{
    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    public static async Task<SlackPerson> ResolveAsync(ISlackInboundStore inbound, IUserStore users, IIdentityStore identity, IClock clock, string workspaceRef, string userRef, CancellationToken ct)
    {
        if (await inbound.LinkedUserAsync(workspaceRef, userRef, ct) is not { } key) return new(null, None, SlackResults.NotLinked);
        var user = await users.FindByIdAsync(key, ct);
        if (user is null || user.UserStatusCode != "ACTIVE") return new(null, None, SlackResults.Inactive, key);
        // Residents, families, vendors and prospects are not in the workspace.
        if (AccessRules.AudienceForDomain(user.AccessDomainCode) is not null) return new(null, None, SlackResults.Forbidden, key);
        var permissions = (await identity.PermissionsAsync(key, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);
        return new(user, permissions, null, key);
    }
}

/// <summary>Permissions already read, for a service that asks for them when there is no signed-in request.</summary>
public sealed class FixedAccess(IReadOnlySet<string> permissions) : IAccessService
{
    public Task<IReadOnlySet<string>> PermissionsAsync(CancellationToken ct) => Task.FromResult(permissions);
}
