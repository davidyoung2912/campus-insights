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
    private UserRecord? _loaded;

    public Guid PublicId => Guid.TryParse(http.HttpContext?.User.FindFirst(Claims.Subject)?.Value, out var id) ? id : throw ApiException.Unauthenticated();

    public async Task<UserRecord> LoadAsync(CancellationToken ct) =>
        _loaded ??= await users.FindByPublicIdAsync(PublicId, ct) ?? throw ApiException.Unauthenticated();
}
