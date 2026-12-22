using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Tells the duty holder about a new review record, inside the writer's transaction. Nothing is published for a kind with no hand-off or a record with no property.</summary>
internal static class ReviewHandoffPublisher
{
    public static async Task PublishAsync(DbConnection c, DbTransaction t, ICommHub hub, string reviewCode, string kindCode, Guid recordId, long actorUserKey, DateTime now, CancellationToken ct)
    {
        if (ReviewHandoffs.Find(reviewCode, kindCode) is not { } handoff || ReviewCatalog.Find(reviewCode) is not { } review) return;

        // The first person in the duty's order who may also open the review, so the message never shows them more than they can see.
        var found = await c.QueryFirstOrDefaultAsync<(long UserKey, long PropertyKey, string PropertyName, string Title)?>(new CommandDefinition("""
            SELECT TOP(1) d.AppUserKey AS UserKey, r.PropertyKey, p.PropertyName, r.Title
            FROM app.ReviewRecord r JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
            CROSS APPLY app.fnDutyCandidates(r.PropertyKey, @Duty, @now) d
            WHERE r.PublicId = @recordId
              AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey AND pm.PermissionCode = @permission
                         WHERE ur.AppUserKey = d.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now))
            ORDER BY d.CandidateRank, d.AppUserKey
            """, new { recordId, handoff.Duty, permission = review.ReadPermission, now }, t, cancellationToken: ct));
        if (found is not { } to) return;

        await hub.PublishAsync(c, t, new CommMessage(handoff.EventCode, [to.UserKey], handoff.Headline, $"{to.PropertyName}: {to.Title}", now)
        {
            SubjectId = recordId, PropertyKey = to.PropertyKey, Route = $"/reviews/{reviewCode}", ActorUserKey = actorUserKey, DedupText = $"HANDOFF:{recordId:N}",
        }, ct);
    }
}
