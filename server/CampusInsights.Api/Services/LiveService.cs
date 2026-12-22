using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ILiveService
{
    Task<LiveChangeFeed> ChangesAsync(UserRecord user, string? after, CancellationToken ct);
}

/// <summary>The caller's own changes since their cursor. A missed hint costs nothing: this is the guarantee (LIV-03).</summary>
public sealed class LiveService(ICommChangeStore changes) : ILiveService
{
    public async Task<LiveChangeFeed> ChangesAsync(UserRecord user, string? after, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(after)) return new LiveChangeFeed([], LiveCursor.Encode(await changes.HeadAsync(ct)), false);
        if (!LiveCursor.TryDecode(after, out var position))
            throw ApiException.Invalid("That cursor is not valid.", new Dictionary<string, string[]> { ["after"] = ["Use the cursor the last answer gave."] });
        var rows = await changes.ForUserAsync(user.Id, position, LiveFeed.PageSize + 1, ct);
        var page = rows.Take(LiveFeed.PageSize).ToList();
        var next = page.Count > 0 ? page[^1].Key : position;
        // A demonstration reset rebuilds the feed from key 1, so a cursor from before it points past the end. Bring it back, or it would hide what comes next.
        if (page.Count == 0) next = Math.Min(position, await changes.HeadAsync(ct));
        return new LiveChangeFeed(page.Select(r => new LiveChange(r.Kind, r.SubjectId, DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc))).ToList(),
            LiveCursor.Encode(next), rows.Count > LiveFeed.PageSize);
    }
}
