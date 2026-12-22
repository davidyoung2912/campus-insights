using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public enum ActionCollabResult { Ok, NotFound, InvalidPerson, Limit }

public sealed class ApprovalRow
{
    public string KindCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Detail { get; set; } = "";
    public string RequestedByName { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; }
    public string Route { get; set; } = "";
    /// <summary>Set where the item carries its own date; otherwise the service works it out from the kind.</summary>
    public DateTime? DueDate { get; set; }
}

/// <summary>Participants, checklists and activity on an action, shares and the approvals inbox. An action is reached only through <c>app.fnAllowedProperty</c>.</summary>
public interface ICollaborationStore
{
    Task<ActionCollaborationData?> GetAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct);
    Task<ActionCollabResult> SetKindAsync(long userKey, DateTime now, Guid actionId, string kind, CancellationToken ct);
    Task<ActionCollabResult> AddParticipantAsync(long userKey, DateTime now, Guid actionId, Guid personId, string role, CancellationToken ct);
    Task<ActionCollabResult> RemoveParticipantAsync(long userKey, DateTime now, Guid actionId, Guid personId, CancellationToken ct);
    Task<ActionCollabResult> AddChecklistAsync(long userKey, DateTime now, Guid actionId, string text, int max, CancellationToken ct);
    Task<ActionCollabResult> SetChecklistAsync(long userKey, DateTime now, Guid actionId, Guid itemId, bool isDone, CancellationToken ct);
    /// <summary>Notifies the people holding the roles whose scope includes the action's property. Returns how many, or null when the action is out of scope.</summary>
    Task<int?> EscalateAsync(long userKey, DateTime now, Guid actionId, IReadOnlyList<string> roleCodes, string reasonText, CancellationToken ct);
    /// <summary>Escalates, once, every unfinished action due before <paramref name="dueBefore"/>. Returns how many actions were escalated.</summary>
    Task<int> EscalateOverdueAsync(DateTime now, DateOnly dueBefore, IReadOnlyList<string> roleCodes, string reasonText, CancellationToken ct);
    Task<ActionCollabResult> MentionAsync(long userKey, DateTime now, Guid actionId, IReadOnlyList<Guid> personIds, CancellationToken ct);
    Task<IReadOnlyList<ShareRecipientData>> ShareRecipientsAsync(long userKey, DateTime now, Guid? propertyId, string? permissionCode, CancellationToken ct);
    /// <summary>The recipient's name, or null when they are not an active person in the sender's access domain.</summary>
    Task<string?> ShareAsync(long userKey, DateTime now, Guid personId, string route, string? note, CancellationToken ct);
    Task<IReadOnlyList<ApprovalRow>> ApprovalsAsync(long userKey, DateTime now, bool rates, bool writeOffs, bool reports, bool gates, CancellationToken ct);
}

public sealed class DapperCollaborationStore(IDbConnectionFactory db, ICommHub hub) : ICollaborationStore
{
    private sealed class ActionRef
    {
        public long ActionItemKey { get; set; }
        public long PropertyKey { get; set; }
        public string Title { get; set; } = "";
    }

    private static Task<ActionRef?> FindAsync(DbConnection c, DbTransaction? tx, long userKey, DateTime now, Guid actionId, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<ActionRef?>(new CommandDefinition("""
            SELECT a.ActionItemKey, a.PropertyKey, a.Title FROM app.ActionItem a
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, tx, cancellationToken: ct));

    /// <summary>An active person who can see the property themselves.</summary>
    private static Task<long?> PersonAsync(DbConnection c, DbTransaction? tx, Guid personId, long propertyKey, DateTime now, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT u.AppUserKey FROM app.AppUser u
            WHERE u.PublicId = @personId AND u.UserStatusCode = N'ACTIVE'
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
            """, new { personId, propertyKey, now }, tx, cancellationToken: ct));

    private static Task ActivityAsync(DbConnection c, DbTransaction? tx, long actionKey, long userKey, string code, string? detail, DateTime now, CancellationToken ct)
        => c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ActionActivity(ActionItemKey, AppUserKey, ActivityCode, Detail, CreatedAtUtc) VALUES(@actionKey, @userKey, @code, LEFT(@detail, 300), @now)
            """, new { actionKey, userKey, code, detail, now }, tx, cancellationToken: ct));

    private Task NotifyAsync(DbConnection c, DbTransaction? tx, long toUserKey, string type, string title, string summary, Guid actionId, long? propertyKey, DateTime now, CancellationToken ct)
        => hub.PublishAsync(c, tx, new CommMessage(type, [toUserKey], title, summary, now) { SubjectId = actionId, PropertyKey = propertyKey, Route = $"/work/actions/{actionId:D}" }, ct);

    public async Task<ActionCollaborationData?> GetAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var a = await FindAsync(c, null, userKey, now, actionId, ct);
        if (a is null) return null;
        var args = new { key = a.ActionItemKey };
        var kind = await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("SELECT ActionKindCode FROM app.ActionDetail WHERE ActionItemKey = @key", args, cancellationToken: ct));
        var people = (await c.QueryAsync<ActionParticipantData>(new CommandDefinition("""
            SELECT u.PublicId AS UserId, u.DisplayName, p.ParticipantRoleCode AS RoleCode FROM app.ActionParticipant p JOIN app.AppUser u ON u.AppUserKey = p.AppUserKey
            WHERE p.ActionItemKey = @key ORDER BY p.ParticipantRoleCode, u.DisplayName
            """, args, cancellationToken: ct))).ToList();
        var checklist = (await c.QueryAsync<ChecklistItemData>(new CommandDefinition("""
            SELECT i.PublicId AS ItemId, i.ItemText AS [Text], i.IsDone, u.DisplayName AS DoneByName FROM app.ActionChecklistItem i LEFT JOIN app.AppUser u ON u.AppUserKey = i.DoneByUserKey
            WHERE i.ActionItemKey = @key ORDER BY i.ActionChecklistItemKey
            """, args, cancellationToken: ct))).ToList();
        var activity = (await c.QueryAsync<ActionActivityData>(new CommandDefinition("""
            SELECT TOP (50) x.CreatedAtUtc AS AtUtc, u.DisplayName AS ByName, x.ActivityCode, x.Detail FROM app.ActionActivity x JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey
            WHERE x.ActionItemKey = @key ORDER BY x.CreatedAtUtc DESC, x.ActionActivityKey DESC
            """, args, cancellationToken: ct))).Select(x => x with { AtUtc = DateTime.SpecifyKind(x.AtUtc, DateTimeKind.Utc) }).ToList();
        return new ActionCollaborationData(actionId, kind ?? CollaborationRules.General, people, checklist, activity);
    }

    public async Task<ActionCollabResult> SetKindAsync(long userKey, DateTime now, Guid actionId, string kind, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return ActionCollabResult.NotFound;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionDetail SET ActionKindCode = @kind, UpdatedAtUtc = @now WHERE ActionItemKey = @key;
            IF @@ROWCOUNT = 0 INSERT INTO app.ActionDetail(ActionItemKey, ActionKindCode, UpdatedAtUtc) VALUES(@key, @kind, @now);
            """, new { key = a.ActionItemKey, kind, now }, tx, cancellationToken: ct));
        await ActivityAsync(c, tx, a.ActionItemKey, userKey, "KIND_SET", kind, now, ct);
        await tx.CommitAsync(ct);
        return ActionCollabResult.Ok;
    }

    public async Task<ActionCollabResult> AddParticipantAsync(long userKey, DateTime now, Guid actionId, Guid personId, string role, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return ActionCollabResult.NotFound;
        var person = await PersonAsync(c, tx, personId, a.PropertyKey, now, ct);
        if (person is null) return ActionCollabResult.InvalidPerson;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionParticipant SET ParticipantRoleCode = @role WHERE ActionItemKey = @key AND AppUserKey = @person;
            IF @@ROWCOUNT = 0 INSERT INTO app.ActionParticipant(ActionItemKey, AppUserKey, ParticipantRoleCode, AddedAtUtc) VALUES(@key, @person, @role, @now);
            """, new { key = a.ActionItemKey, person, role, now }, tx, cancellationToken: ct));
        await ActivityAsync(c, tx, a.ActionItemKey, userKey, "PARTICIPANT_ADDED", role, now, ct);
        if (person != userKey)
            await NotifyAsync(c, tx, person.Value, "ACTION_SHARED", role == "HELPER" ? "You were added to help with an action" : "You are now watching an action", a.Title, actionId, a.PropertyKey, now, ct);
        await tx.CommitAsync(ct);
        return ActionCollabResult.Ok;
    }

    public async Task<ActionCollabResult> RemoveParticipantAsync(long userKey, DateTime now, Guid actionId, Guid personId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return ActionCollabResult.NotFound;
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            DELETE p FROM app.ActionParticipant p JOIN app.AppUser u ON u.AppUserKey = p.AppUserKey WHERE p.ActionItemKey = @key AND u.PublicId = @personId
            """, new { key = a.ActionItemKey, personId }, tx, cancellationToken: ct));
        if (rows == 0) return ActionCollabResult.NotFound;
        await ActivityAsync(c, tx, a.ActionItemKey, userKey, "PARTICIPANT_REMOVED", null, now, ct);
        await tx.CommitAsync(ct);
        return ActionCollabResult.Ok;
    }

    public async Task<ActionCollabResult> AddChecklistAsync(long userKey, DateTime now, Guid actionId, string text, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return ActionCollabResult.NotFound;
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ActionChecklistItem WHERE ActionItemKey = @key", new { key = a.ActionItemKey }, tx, cancellationToken: ct));
        if (count >= max) return ActionCollabResult.Limit;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ActionChecklistItem(ActionItemKey, ItemText) VALUES(@key, @text)", new { key = a.ActionItemKey, text }, tx, cancellationToken: ct));
        await ActivityAsync(c, tx, a.ActionItemKey, userKey, "CHECKLIST_ADDED", text, now, ct);
        await tx.CommitAsync(ct);
        return ActionCollabResult.Ok;
    }

    public async Task<ActionCollabResult> SetChecklistAsync(long userKey, DateTime now, Guid actionId, Guid itemId, bool isDone, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return ActionCollabResult.NotFound;
        var text = await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("""
            UPDATE app.ActionChecklistItem SET IsDone = @isDone, DoneByUserKey = CASE WHEN @isDone = 1 THEN @userKey END, DoneAtUtc = CASE WHEN @isDone = 1 THEN @now END
            OUTPUT inserted.ItemText WHERE PublicId = @itemId AND ActionItemKey = @key
            """, new { itemId, key = a.ActionItemKey, isDone, userKey, now }, tx, cancellationToken: ct));
        if (text is null) return ActionCollabResult.NotFound;
        await ActivityAsync(c, tx, a.ActionItemKey, userKey, isDone ? "CHECKLIST_DONE" : "CHECKLIST_REOPENED", text, now, ct);
        await tx.CommitAsync(ct);
        return ActionCollabResult.Ok;
    }

    public async Task<int?> EscalateAsync(long userKey, DateTime now, Guid actionId, IReadOnlyList<string> roleCodes, string reasonText, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return null;
        var people = (await c.QueryAsync<long>(new CommandDefinition("""
            SELECT DISTINCT u.AppUserKey FROM app.AppUser u
            JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
            JOIN app.Role r ON r.RoleKey = ur.RoleKey
            WHERE u.UserStatusCode = N'ACTIVE' AND u.AppUserKey <> @userKey AND r.RoleCode IN @roleCodes
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
            """, new { now, userKey, roleCodes, propertyKey = a.PropertyKey }, tx, cancellationToken: ct))).ToList();
        foreach (var person in people)
            await NotifyAsync(c, tx, person, "ACTION_ESCALATED", $"An action was escalated: {reasonText}", a.Title, actionId, a.PropertyKey, now, ct);
        await ActivityAsync(c, tx, a.ActionItemKey, userKey, "ESCALATED", reasonText, now, ct);
        await tx.CommitAsync(ct);
        return people.Count;
    }

    public async Task<int> EscalateOverdueAsync(DateTime now, DateOnly dueBefore, IReadOnlyList<string> roleCodes, string reasonText, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        // The history row is what stops a second escalation, so it is written first and the notices follow only the rows just written.
        using var found = await c.QueryMultipleAsync(new CommandDefinition("""
            DECLARE @done TABLE(ActionItemKey BIGINT NOT NULL);
            INSERT INTO app.ActionActivity(ActionItemKey, AppUserKey, ActivityCode, Detail, CreatedAtUtc)
            OUTPUT inserted.ActionItemKey INTO @done
            SELECT a.ActionItemKey, a.CreatedByUserKey, N'ESCALATED', @reasonText, @now FROM app.ActionItem a
            WHERE a.StatusCode NOT IN(N'COMPLETED', N'CANCELLED') AND a.DueDate < @dueBefore AND a.PropertyKey IS NOT NULL
              AND NOT EXISTS(SELECT 1 FROM app.ActionActivity x WHERE x.ActionItemKey = a.ActionItemKey AND x.ActivityCode = N'ESCALATED' AND x.Detail = @reasonText);

            SELECT COUNT(*) FROM @done;

            SELECT DISTINCT a.PublicId AS ActionId, a.Title, a.PropertyKey, u.AppUserKey AS UserKey
            FROM @done d JOIN app.ActionItem a ON a.ActionItemKey = d.ActionItemKey
            CROSS JOIN app.AppUser u
            JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
            JOIN app.Role r ON r.RoleKey = ur.RoleKey
            WHERE u.UserStatusCode = N'ACTIVE' AND r.RoleCode IN @roleCodes
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = a.PropertyKey);
            """, new { now, dueBefore, roleCodes, reasonText }, tx, cancellationToken: ct));
        var count = await found.ReadSingleAsync<int>();
        var due = (await found.ReadAsync<(Guid ActionId, string Title, long PropertyKey, long UserKey)>()).ToList();
        foreach (var action in due.GroupBy(x => (x.ActionId, x.Title, x.PropertyKey)))
            await hub.PublishAsync(c, tx, new CommMessage("ACTION_ESCALATED", action.Select(x => x.UserKey).ToList(), $"An action was escalated: {reasonText}", action.Key.Title, now)
            {
                SubjectId = action.Key.ActionId, PropertyKey = action.Key.PropertyKey, Route = $"/work/actions/{action.Key.ActionId:D}",
            }, ct);
        await tx.CommitAsync(ct);
        return count;
    }

    public async Task<ActionCollabResult> MentionAsync(long userKey, DateTime now, Guid actionId, IReadOnlyList<Guid> personIds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var a = await FindAsync(c, tx, userKey, now, actionId, ct);
        if (a is null) return ActionCollabResult.NotFound;
        foreach (var id in personIds)
        {
            var person = await PersonAsync(c, tx, id, a.PropertyKey, now, ct);
            if (person is null) return ActionCollabResult.InvalidPerson;
            if (person != userKey) await NotifyAsync(c, tx, person.Value, "ACTION_MENTION", "You were mentioned on an action", a.Title, actionId, a.PropertyKey, now, ct);
        }
        await tx.CommitAsync(ct);
        return ActionCollabResult.Ok;
    }

    public async Task<IReadOnlyList<ShareRecipientData>> ShareRecipientsAsync(long userKey, DateTime now, Guid? propertyId, string? permissionCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ShareRecipientData>(new CommandDefinition("""
            SELECT TOP (200) u.PublicId AS UserId, u.DisplayName,
              CAST(CASE WHEN (@propertyId IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al JOIN dw.DimProperty p ON p.PropertyKey = al.PropertyKey WHERE p.PublicId = @propertyId))
                         AND (@permissionCode IS NULL OR EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey
                              WHERE ur.AppUserKey = u.AppUserKey AND pm.PermissionCode = @permissionCode AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)))
                   THEN 1 ELSE 0 END AS BIT) AS CanSee
            FROM app.AppUser u JOIN app.AppUser me ON me.AppUserKey = @userKey
            WHERE u.UserStatusCode = N'ACTIVE' AND u.AppUserKey <> @userKey AND u.AccessDomainCode = me.AccessDomainCode
            ORDER BY u.DisplayName, u.AppUserKey
            """, new { userKey, now, propertyId, permissionCode }, cancellationToken: ct))).ToList();
    }

    public async Task<string?> ShareAsync(long userKey, DateTime now, Guid personId, string route, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var to = await c.QuerySingleOrDefaultAsync<(long Key, string Name, string From)?>(new CommandDefinition("""
            SELECT u.AppUserKey AS [Key], u.DisplayName AS Name, me.DisplayName AS [From] FROM app.AppUser u JOIN app.AppUser me ON me.AppUserKey = @userKey
            WHERE u.PublicId = @personId AND u.UserStatusCode = N'ACTIVE' AND u.AppUserKey <> @userKey AND u.AccessDomainCode = me.AccessDomainCode
            """, new { userKey, personId }, cancellationToken: ct));
        if (to is null) return null;
        await hub.PublishAsync(c, null, new CommMessage("SHARED_PAGE", [to.Value.Key], $"{to.Value.From} sent you a page", note ?? "You see it with your own access.", now) { Route = route, ActorUserKey = userKey }, ct);
        return to.Value.Name;
    }

    public async Task<IReadOnlyList<ApprovalRow>> ApprovalsAsync(long userKey, DateTime now, bool rates, bool writeOffs, bool reports, bool gates, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<ApprovalRow>(new CommandDefinition("""
            SELECT N'RATE_CHANGE' AS KindCode, p.PropertyName + N', ' + fp.FloorPlanName AS Title,
                   N'Rate ' + CONVERT(NVARCHAR(20), CONVERT(DECIMAL(10,0), r.CurrentRate)) + N' to ' + CONVERT(NVARCHAR(20), CONVERT(DECIMAL(10,0), r.ProposedRate)) AS Detail,
                   u.DisplayName AS RequestedByName, r.RequestedAtUtc, N'/pricing' AS Route
            FROM app.RateChange r JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = r.PropertyKey
            JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = r.FloorPlanKey JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            WHERE @rates = 1 AND r.StatusCode = N'PENDING' AND r.RequestedByUserKey <> @userKey
            UNION ALL
            SELECT N'WRITE_OFF', p.PropertyName + N', ' + a.AccountCode, N'Write off ' + CONVERT(NVARCHAR(20), CONVERT(DECIMAL(12,2), w.Amount)), u.DisplayName, w.RequestedAtUtc, N'/collections'
            FROM app.WriteOffRequest w JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = w.ResidentAccountKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey JOIN app.AppUser u ON u.AppUserKey = w.RequestedByUserKey
            WHERE @writeOffs = 1 AND w.StatusCode = N'PENDING' AND w.RequestedByUserKey <> @userKey
            UNION ALL
            SELECT N'REPORT', d.ReportName, d.AudienceCode + N' report', u.DisplayName, d.CreatedAtUtc, N'/me/reports'
            FROM app.ReportDefinition d JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey
            WHERE @reports = 1 AND d.ApprovalStatusCode = N'PENDING_APPROVAL' AND d.AppUserKey <> @userKey
            UNION ALL
            SELECT N'STAGE_GATE', j.ProjectName, g.GateCode, u.DisplayName, g.RequestedAtUtc, N'/development'
            FROM app.ProjectStageGate g JOIN dw.DimProject j ON j.ProjectKey = g.ProjectKey JOIN app.fnAllowedProject(@userKey, @now) al ON al.ProjectKey = g.ProjectKey
            JOIN app.AppUser u ON u.AppUserKey = g.RequestedByUserKey
            WHERE @gates = 1 AND g.StatusCode = N'PENDING' AND g.RequestedByUserKey <> @userKey
            UNION ALL
            SELECT N'SNAPSHOT', s.Title, s.DashboardCode + N' snapshot', u.DisplayName, s.CreatedAtUtc, N'/me/snapshots'
            FROM app.PageSnapshot s JOIN app.AppUser u ON u.AppUserKey = s.CreatedByUserKey
            WHERE @reports = 1 AND s.StatusCode = N'DRAFT' AND s.CreatedByUserKey <> @userKey
              AND NOT EXISTS(SELECT 1 FROM app.PageSnapshotProperty sp WHERE sp.PageSnapshotKey = s.PageSnapshotKey
                             AND NOT EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = sp.PropertyKey))
            """, new { userKey, now, rates, writeOffs, reports, gates }, cancellationToken: ct))).ToList();
        // Decision requests waiting on this person, or on someone they are covering (DEC-03, DEC-05). Their date is the one the requester gave.
        rows.AddRange(await c.QueryAsync<ApprovalRow>(new CommandDefinition("""
            SELECT N'DECISION_REQUEST' AS KindCode, r.Title, r.QuestionText AS Detail, u.DisplayName AS RequestedByName, r.RequestedAtUtc,
                   N'/work/decision-requests/' + LOWER(CONVERT(NVARCHAR(36), r.PublicId)) AS Route, CAST(r.NeededByDate AS DATETIME2(0)) AS DueDate
            FROM app.DecisionRequest r JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            WHERE r.StatusCode = N'OPEN' AND (r.DeciderUserKey = @userKey OR (r.RequestedByUserKey <> @userKey AND EXISTS(SELECT 1 FROM app.Absence a
                WHERE a.AppUserKey = r.DeciderUserKey AND a.CoverUserKey = @userKey AND a.CancelledAtUtc IS NULL AND a.StartDate <= CAST(@now AS DATE) AND a.EndDate >= CAST(@now AS DATE))
              AND (r.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = r.PropertyKey))))
            """, new { userKey, now }, cancellationToken: ct)));
        foreach (var r in rows) r.RequestedAtUtc = DateTime.SpecifyKind(r.RequestedAtUtc, DateTimeKind.Utc);
        return rows.OrderBy(r => r.RequestedAtUtc).ToList();
    }
}
