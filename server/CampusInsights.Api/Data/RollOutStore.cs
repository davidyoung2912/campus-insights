using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class RollOutHeadRow
{
    public long RollOutKey { get; set; }
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? DescriptionText { get; set; }
    public string PriorityCode { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public string InitiativeCode { get; set; } = "";
    public long LeadUserKey { get; set; }
    public string LeadName { get; set; } = "";
}

public sealed class RollOutActionRow
{
    public long RollOutKey { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public Guid ActionId { get; set; }
    public string StatusCode { get; set; } = "";
    public string? OwnerName { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public bool Visible { get; set; }
}

/// <summary>One action to make, with its code already chosen.</summary>
public sealed record NewRollOutAction(Guid PropertyId, string ActionCode);

public sealed record NewRollOut(Guid Id, string Title, string? Description, string Priority, DateOnly? Due, string Code, IReadOnlyList<NewRollOutAction> Actions);

public interface IRollOutStore
{
    /// <summary>Roll-outs the person leads or has at least one property in, newest first.</summary>
    Task<IReadOnlyList<RollOutHeadRow>> ListAsync(long userKey, DateTime now, Guid? id, CancellationToken ct);
    /// <summary>Every action of the roll-outs given, marked with whether the person sees its property.</summary>
    Task<IReadOnlyList<RollOutActionRow>> ActionsAsync(long userKey, DateTime now, IReadOnlyCollection<long> rollOutKeys, CancellationToken ct);
    /// <summary>The header and every action in one transaction. Null when a property is out of the person's reach; otherwise the new actions' ids.</summary>
    Task<IReadOnlyList<Guid>?> CreateAsync(long userKey, DateTime now, NewRollOut rollOut, CancellationToken ct);
}

public sealed class DapperRollOutStore(IDbConnectionFactory db) : IRollOutStore
{
    public async Task<IReadOnlyList<RollOutHeadRow>> ListAsync(long userKey, DateTime now, Guid? id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<RollOutHeadRow>(new CommandDefinition("""
            SELECT TOP (100) r.RollOutKey, r.PublicId AS Id, r.Title, r.DescriptionText, r.PriorityCode, r.DueDate, r.InitiativeCode, r.LeadUserKey, u.DisplayName AS LeadName
            FROM app.RollOut r JOIN app.AppUser u ON u.AppUserKey = r.LeadUserKey
            WHERE (@id IS NULL OR r.PublicId = @id)
              AND (r.LeadUserKey = @userKey OR EXISTS(SELECT 1 FROM app.ActionItem i JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = i.PropertyKey WHERE i.InitiativeCode = r.InitiativeCode))
            ORDER BY r.RollOutKey DESC
            """, new { userKey, now, id }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<RollOutActionRow>> ActionsAsync(long userKey, DateTime now, IReadOnlyCollection<long> rollOutKeys, CancellationToken ct)
    {
        if (rollOutKeys.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<RollOutActionRow>(new CommandDefinition("""
            SELECT r.RollOutKey, p.PublicId AS PropertyId, p.PropertyName, i.PublicId AS ActionId, i.StatusCode, u.DisplayName AS OwnerName, i.DueDate, i.CompletedAtUtc,
              CAST(CASE WHEN EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a WHERE a.PropertyKey = i.PropertyKey) THEN 1 ELSE 0 END AS BIT) AS Visible
            FROM app.RollOut r
            JOIN app.ActionItem i ON i.InitiativeCode = r.InitiativeCode
            JOIN dw.DimProperty p ON p.PropertyKey = i.PropertyKey
            LEFT JOIN app.AppUser u ON u.AppUserKey = i.AssignedToUserKey
            WHERE r.RollOutKey IN @rollOutKeys
            ORDER BY p.PropertyName, i.ActionItemKey
            """, new { userKey, now, rollOutKeys }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<Guid>?> CreateAsync(long userKey, DateTime now, NewRollOut n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT app.RollOut(PublicId, Title, DescriptionText, PriorityCode, DueDate, InitiativeCode, LeadUserKey, CreatedByUserKey, CreatedAtUtc)
            VALUES(@Id, @Title, @Description, @Priority, @Due, @Code, @userKey, @userKey, @now)
            """, new { n.Id, n.Title, n.Description, n.Priority, n.Due, n.Code, userKey, now }, tx, cancellationToken: ct));
        var made = new List<Guid>();
        foreach (var action in n.Actions)
        {
            var id = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
                DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
                INSERT INTO app.ActionItem(ActionCode, PropertyKey, CreatedByUserKey, Title, Description, PriorityCode, StatusCode, DueDate, CreatedAtUtc, InitiativeCode)
                OUTPUT inserted.PublicId INTO @out
                SELECT @ActionCode, p.PropertyKey, @userKey, @Title, @Description, @Priority, N'OPEN', @Due, @now, @Code
                FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PublicId = @PropertyId;
                SELECT PublicId FROM @out;
                """, new { action.ActionCode, action.PropertyId, n.Title, n.Description, n.Priority, n.Due, n.Code, userKey, now }, tx, cancellationToken: ct));
            // Leaving without a commit undoes the header and the actions already made.
            if (id is null) return null;
            made.Add(id.Value);
        }
        await tx.CommitAsync(ct);
        return made;
    }
}
