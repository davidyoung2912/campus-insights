using CampusInsights.Api.Contracts;
using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record AutomationRow(long AutomationKey, Guid Id, string Title, string TriggerKindCode, string TriggerCode, string ActionTitle, string ChecklistText, string NotifyRoleCode,
    string StateCode, long CreatedByUserKey, string CreatedByName, string? SwitchedByName, DateTime? SwitchedAtUtc, string? WatchJson, string? WatchAddress);
public sealed record AutomationDraftRow(long DraftKey, Guid Id, string AutomationTitle, string ActionTitle, string ChecklistText, Guid PropertyId, string PropertyName, string SourceText, DateTime CreatedAtUtc, string? WatchJson, string? WatchAddress);
public sealed record AutomationFireRow(string AutomationTitle, string PropertyName, DateTime CreatedAtUtc, string State, string? WatchJson);
/// <summary>One thing that happened and would fire an automation.</summary>
public sealed record TriggerHit(string SourceCode, long PropertyKey, string PropertyName, string SourceText, DateTime AtUtc);

public interface IAutomationStore
{
    Task<IReadOnlyList<AutomationRow>> ListAsync(Guid? id, CancellationToken ct);
    Task<Guid> CreateAsync(string title, string kind, string code, string actionTitle, string checklist, string role, long userKey, DateTime nowUtc, CancellationToken ct,
        string? watchJson = null, string? watchAddress = null);
    Task<IReadOnlyDictionary<Guid, long>> PropertyKeysAsync(IReadOnlyList<Guid> propertyIds, CancellationToken ct);
    Task<bool> SwitchAsync(long automationKey, string state, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>What the trigger raised since a time, newest first; only the given person's properties when one is given.</summary>
    Task<IReadOnlyList<TriggerHit>> HitsAsync(string kind, string code, DateTime sinceUtc, long? userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Saves the draft once and tells the role; false when it was already drafted. Only people holding every one of <paramref name="permissions"/> are told.</summary>
    Task<bool> DraftAsync(AutomationRow automation, TriggerHit hit, DateTime nowUtc, IReadOnlyList<string> permissions, CancellationToken ct);
    Task<IReadOnlyList<AutomationFireRow>> HistoryAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<AutomationDraftRow>> DraftsAsync(long userKey, DateTime nowUtc, Guid? id, CancellationToken ct);
    Task<bool> CloseDraftAsync(long draftKey, string state, long userKey, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperAutomationStore(IDbConnectionFactory db, ICommHub hub) : IAutomationStore
{
    private const string Select = """
        SELECT a.AutomationKey, a.PublicId AS Id, a.Title, a.TriggerKindCode, a.TriggerCode, a.ActionTitle, a.ChecklistText, a.NotifyRoleCode, a.StateCode, a.CreatedByUserKey,
               c.DisplayName AS CreatedByName, s.DisplayName AS SwitchedByName, a.SwitchedAtUtc, a.WatchJson, a.WatchAddress
        FROM ops.Automation a JOIN app.AppUser c ON c.AppUserKey = a.CreatedByUserKey LEFT JOIN app.AppUser s ON s.AppUserKey = a.SwitchedByUserKey
        """;

    public async Task<IReadOnlyList<AutomationRow>> ListAsync(Guid? id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AutomationRow>(new CommandDefinition($"{Select} WHERE @id IS NULL OR a.PublicId = @id ORDER BY a.AutomationKey DESC", new { id }, cancellationToken: ct))).AsList();
    }

    public async Task<Guid> CreateAsync(string title, string kind, string code, string actionTitle, string checklist, string role, long userKey, DateTime nowUtc, CancellationToken ct,
        string? watchJson = null, string? watchAddress = null)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            INSERT INTO ops.Automation(Title, TriggerKindCode, TriggerCode, ActionTitle, ChecklistText, NotifyRoleCode, CreatedByUserKey, CreatedAtUtc, WatchJson, WatchAddress)
            OUTPUT inserted.PublicId VALUES(@title, @kind, @code, @actionTitle, @checklist, @role, @userKey, @nowUtc, @watchJson, @watchAddress)
            """, new { title, kind, code, actionTitle, checklist, role, userKey, nowUtc, watchJson, watchAddress }, cancellationToken: ct));
    }

    public async Task<IReadOnlyDictionary<Guid, long>> PropertyKeysAsync(IReadOnlyList<Guid> propertyIds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(Guid Id, long Key)>(new CommandDefinition(
            "SELECT PublicId, PropertyKey FROM dw.DimProperty WHERE PublicId IN @propertyIds", new { propertyIds }, cancellationToken: ct)))
            .ToDictionary(x => x.Id, x => x.Key);
    }

    public async Task<bool> SwitchAsync(long automationKey, string state, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE ops.Automation SET StateCode = @state, SwitchedByUserKey = @userKey, SwitchedAtUtc = @nowUtc
            WHERE AutomationKey = @automationKey AND (@state <> N'ON' OR CreatedByUserKey <> @userKey)
            """, new { automationKey, state, userKey, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<TriggerHit>> HitsAsync(string kind, string code, DateTime sinceUtc, long? userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        const string mine = "AND (@userKey IS NULL OR p.PropertyKey IN(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @nowUtc)))";
        var sql = kind == AutomationRules.Exception
            ? $"""
              SELECT CONCAT(N'EXC-', e.ExceptionKey) AS SourceCode, p.PropertyKey, p.PropertyName, e.Title AS SourceText, e.DetectedAtUtc AS AtUtc
              FROM app.Exception e JOIN ops.ExceptionRule r ON r.ExceptionRuleKey = e.ExceptionRuleKey JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
              WHERE r.RuleKindCode = @code AND e.DetectedAtUtc >= @sinceUtc {mine}
              ORDER BY e.DetectedAtUtc DESC
              """
            // An alert is kept once per recipient, so what happened is the subject and period.
            : $"""
              SELECT CONCAT(N'KNO-', a.SubjectCode, N'-', a.PeriodCode) AS SourceCode, p.PropertyKey, p.PropertyName, MIN(a.WhatText) AS SourceText, MIN(a.RaisedAtUtc) AS AtUtc
              FROM app.KnockOnAlert a JOIN ops.KnockOnRule r ON r.KnockOnRuleKey = a.KnockOnRuleKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
              WHERE r.RuleCode = @code {mine}
              GROUP BY a.SubjectCode, a.PeriodCode, p.PropertyKey, p.PropertyName HAVING MIN(a.RaisedAtUtc) >= @sinceUtc
              ORDER BY MIN(a.RaisedAtUtc) DESC
              """;
        return (await c.QueryAsync<TriggerHit>(new CommandDefinition(sql, new { code, sinceUtc, userKey, nowUtc }, cancellationToken: ct))).AsList();
    }

    public async Task<bool> DraftAsync(AutomationRow automation, TriggerHit hit, DateTime nowUtc, IReadOnlyList<string> permissions, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var id = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            INSERT INTO app.AutomationDraft(AutomationKey, SourceCode, PropertyKey, SourceText, CreatedAtUtc)
            OUTPUT inserted.PublicId
            SELECT @AutomationKey, @SourceCode, @PropertyKey, LEFT(@SourceText, 200), @nowUtc
            WHERE NOT EXISTS(SELECT 1 FROM app.AutomationDraft WITH (UPDLOCK, HOLDLOCK) WHERE AutomationKey = @AutomationKey AND SourceCode = @SourceCode)
            """, new { automation.AutomationKey, hit.SourceCode, hit.PropertyKey, hit.SourceText, nowUtc }, t, cancellationToken: ct));
        if (id is null) return false;
        var people = (await c.QueryAsync<long>(new CommandDefinition("""
            SELECT DISTINCT u.AppUserKey FROM app.AppUser u
            JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @nowUtc AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @nowUtc)
            JOIN app.Role r ON r.RoleKey = ur.RoleKey AND r.RoleCode = @NotifyRoleCode
            WHERE u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE'
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @nowUtc) al WHERE al.PropertyKey = @PropertyKey)
              AND (SELECT COUNT(DISTINCT pe.PermissionCode)
                   FROM app.UserRole held JOIN app.RolePermission rp ON rp.RoleKey = held.RoleKey JOIN app.Permission pe ON pe.PermissionKey = rp.PermissionKey
                   JOIN app.AccessDomainPermission dp ON dp.PermissionKey = pe.PermissionKey AND dp.AccessDomainCode = u.AccessDomainCode
                   WHERE held.AppUserKey = u.AppUserKey AND held.EffectiveStartUtc <= @nowUtc AND (held.EffectiveEndUtc IS NULL OR held.EffectiveEndUtc > @nowUtc)
                     AND pe.PermissionCode IN @permissions) = @needed
            """, new { automation.NotifyRoleCode, hit.PropertyKey, nowUtc, permissions, needed = permissions.Count }, t, cancellationToken: ct))).AsList();
        if (people.Count > 0)
            await hub.PublishAsync(c, (DbTransaction)t, new CommMessage("AUTOMATION_DRAFT", people, "An automation drafted something for you", $"{automation.ActionTitle}. {hit.PropertyName}.", nowUtc)
            {
                SubjectId = id, PropertyKey = hit.PropertyKey, Route = "/work/automations", DedupText = $"automation-{id:N}",
            }, ct);
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<AutomationFireRow>> HistoryAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AutomationFireRow>(new CommandDefinition("""
            SELECT TOP (60) a.Title AS AutomationTitle, p.PropertyName, d.CreatedAtUtc, d.StateCode AS State, a.WatchJson
            FROM app.AutomationDraft d JOIN ops.Automation a ON a.AutomationKey = d.AutomationKey JOIN dw.DimProperty p ON p.PropertyKey = d.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = d.PropertyKey
            WHERE d.CreatedAtUtc <= @nowUtc ORDER BY d.CreatedAtUtc DESC
            """, new { userKey, nowUtc }, cancellationToken: ct))).AsList();
    }

    public async Task<IReadOnlyList<AutomationDraftRow>> DraftsAsync(long userKey, DateTime nowUtc, Guid? id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AutomationDraftRow>(new CommandDefinition("""
            SELECT TOP (50) d.AutomationDraftKey AS DraftKey, d.PublicId AS Id, a.Title AS AutomationTitle, a.ActionTitle, a.ChecklistText, p.PublicId AS PropertyId, p.PropertyName,
                   d.SourceText, d.CreatedAtUtc, a.WatchJson, a.WatchAddress
            FROM app.AutomationDraft d JOIN ops.Automation a ON a.AutomationKey = d.AutomationKey JOIN dw.DimProperty p ON p.PropertyKey = d.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = d.PropertyKey
            WHERE d.StateCode = N'OPEN' AND (@id IS NULL OR d.PublicId = @id) ORDER BY d.CreatedAtUtc DESC
            """, new { userKey, nowUtc, id }, cancellationToken: ct))).AsList();
    }

    public async Task<bool> CloseDraftAsync(long draftKey, string state, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.AutomationDraft SET StateCode = @state, ClosedByUserKey = @userKey, ClosedAtUtc = @nowUtc WHERE AutomationDraftKey = @draftKey AND StateCode = N'OPEN'",
            new { draftKey, state, userKey, nowUtc }, cancellationToken: ct)) > 0;
    }
}
