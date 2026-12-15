using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Auth;

public interface ICurrentUser
{
    /// <summary>The signed-in person's public id, from the validated token's <c>sub</c>.</summary>
    Guid PublicId { get; }
    Task<UserRecord> LoadAsync(CancellationToken ct);
}

public sealed class CurrentUser(IHttpContextAccessor http, IUserStore users) : ICurrentUser
{
    /// <summary>The <see cref="HttpContext.Items"/> key under which token validation leaves the user it just loaded.</summary>
    public const string ItemKey = "ci.user";

    private UserRecord? _loaded;

    public Guid PublicId => Guid.TryParse(http.HttpContext?.User.FindFirst(Claims.Subject)?.Value, out var id) ? id : throw ApiException.Unauthenticated();

    public async Task<UserRecord> LoadAsync(CancellationToken ct) =>
        _loaded ??= (http.HttpContext?.Items[ItemKey] is UserRecord seen && seen.PublicId == PublicId ? seen : null)
            ?? await users.FindByPublicIdAsync(PublicId, ct) ?? throw ApiException.Unauthenticated();
}
