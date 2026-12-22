using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A place commentary is written for. Keys stay inside the server.</summary>
public sealed class CommentaryPlaceRow
{
    public string Level { get; set; } = "";
    public long? PropertyKey { get; set; }
    public long? RegionKey { get; set; }
    public long? OrganizationKey { get; set; }
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Guid? RegionId { get; set; }
}

public sealed class CommentaryRow
{
    public long CommentaryKey { get; set; }
    public Guid Id { get; set; }
    public string LevelCode { get; set; } = "";
    public Guid PlaceId { get; set; }
    public long? PropertyKey { get; set; }
    public DateOnly PeriodStartDate { get; set; }
    public string SubjectCode { get; set; } = "";
    public string WhatText { get; set; } = "";
    public string? WhyText { get; set; }
    public string? DoingText { get; set; }
    public string? HelpText { get; set; }
    public string StatusCode { get; set; } = "";
    public long AuthorUserKey { get; set; }
    public string AuthorName { get; set; } = "";
    public string? ReviewerName { get; set; }
    public string? ReturnQuestion { get; set; }
    public decimal? ReviewedActual { get; set; }
    public decimal? ReviewedBudget { get; set; }
}

public sealed class CommentaryFigure
{
    public long PropertyKey { get; set; }
    public string CategoryCode { get; set; } = "";
    public decimal Actual { get; set; }
    public decimal Budget { get; set; }
}

public interface ICommentaryStore
{
    /// <summary>The properties the person can see, their regions and the organization.</summary>
    Task<IReadOnlyList<CommentaryPlaceRow>> PlacesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<CommentaryRow>> BlocksAsync(DateOnly from, DateOnly to, CancellationToken ct);
    Task<CommentaryRow?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CommentaryFigure>> FiguresAsync(DateOnly month, CancellationToken ct);
    Task<IReadOnlyDictionary<long, int>> OpenActionsAsync(CancellationToken ct);
    /// <summary>Who can see a property and has finance access or not: the names a writer is told will read.</summary>
    Task<IReadOnlyList<(long PropertyKey, string Name)>> ReadersAsync(IReadOnlyList<long> propertyKeys, bool financeOnly, DateTime now, CancellationToken ct);
    /// <summary>Creates or rewrites a draft. False when the block is past draft.</summary>
    Task<bool> SaveDraftAsync(CommentaryPlaceRow place, DateOnly period, string subject, string what, string? why, string? doing, string? help, long userKey, DateTime now, CancellationToken ct);
    /// <summary>Moves a block from one of the given states. False when it has moved on.</summary>
    Task<bool> SubmitAsync(long key, long userKey, DateTime now, CancellationToken ct);
    Task<bool> ReviewAsync(long key, long userKey, DateTime now, decimal? actual, decimal? budget, CancellationToken ct);
    Task<bool> ReturnAsync(long key, long userKey, DateTime now, string question, CancellationToken ct);
    Task<bool> LockAsync(long key, long userKey, DateTime now, CancellationToken ct);
    /// <summary>Tells the reviewers of a property that a block is waiting, or its author that it came back. No words are copied into the notice.</summary>
    Task NotifyAsync(string code, CommentaryRow block, long? actorUserKey, DateTime now, CancellationToken ct);

    Task<IReadOnlyList<CommentaryRow>> PackCandidatesAsync(Guid packId, CancellationToken ct);
    Task<IReadOnlySet<long>> PackBlocksAsync(Guid packId, CancellationToken ct);
    /// <summary>Replaces the chosen blocks of a draft pack. False when the pack is not a draft.</summary>
    Task<bool> SetPackBlocksAsync(Guid packId, IReadOnlyList<long> commentaryKeys, long userKey, DateTime now, CancellationToken ct);
}

public sealed class DapperCommentaryStore(IDbConnectionFactory db, ICommHub hub) : ICommentaryStore
{
    public async Task<IReadOnlyList<CommentaryPlaceRow>> PlacesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommentaryPlaceRow>(new CommandDefinition("""
            WITH mine AS(SELECT p.PropertyKey, p.PublicId, p.PropertyName, p.RegionKey FROM dw.DimProperty p
                         WHERE EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = p.PropertyKey))
            SELECT N'PROPERTY' AS Level, m.PropertyKey, CAST(NULL AS BIGINT) AS RegionKey, CAST(NULL AS BIGINT) AS OrganizationKey, m.PublicId AS Id, m.PropertyName AS Name, g.PublicId AS RegionId
            FROM mine m JOIN dw.DimRegion g ON g.RegionKey = m.RegionKey
            UNION ALL
            SELECT N'REGION', NULL, g.RegionKey, NULL, g.PublicId, g.RegionName, g.PublicId FROM dw.DimRegion g WHERE g.RegionKey IN(SELECT RegionKey FROM mine)
              AND NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.RegionKey = g.RegionKey AND p.PropertyKey NOT IN(SELECT PropertyKey FROM mine))
            UNION ALL
            SELECT N'PORTFOLIO', NULL, NULL, o.OrganizationKey, o.PublicId, o.OrganizationName, NULL FROM dw.DimOrganization o
            WHERE o.OrganizationCode = N'CI-MGMT' AND NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.PropertyKey NOT IN(SELECT PropertyKey FROM mine))
            ORDER BY Level, Name
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    private const string BlockSelect = """
        SELECT b.CommentaryKey, b.PublicId AS Id, b.LevelCode, COALESCE(p.PublicId, g.PublicId, o.PublicId) AS PlaceId, b.PropertyKey, b.PeriodStartDate, b.SubjectCode,
          b.WhatText, b.WhyText, b.DoingText, b.HelpText, b.StatusCode, b.AuthorUserKey, a.DisplayName AS AuthorName, r.DisplayName AS ReviewerName, b.ReturnQuestion,
          b.ReviewedActual, b.ReviewedBudget
        FROM app.Commentary b
        JOIN app.AppUser a ON a.AppUserKey = b.AuthorUserKey
        LEFT JOIN app.AppUser r ON r.AppUserKey = b.ReviewedByUserKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        LEFT JOIN dw.DimRegion g ON g.RegionKey = b.RegionKey
        LEFT JOIN dw.DimOrganization o ON o.OrganizationKey = b.OrganizationKey
        """;

    public async Task<IReadOnlyList<CommentaryRow>> BlocksAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommentaryRow>(new CommandDefinition(BlockSelect + " WHERE b.PeriodStartDate BETWEEN @from AND @to", new { from, to }, cancellationToken: ct))).ToList();
    }

    public async Task<CommentaryRow?> FindAsync(Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<CommentaryRow>(new CommandDefinition(BlockSelect + " WHERE b.PublicId = @id", new { id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CommentaryFigure>> FiguresAsync(DateOnly month, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommentaryFigure>(new CommandDefinition("""
            SELECT x.PropertyKey, x.CategoryCode, SUM(x.Actual) AS Actual, SUM(x.Budget) AS Budget
            FROM(SELECT PropertyKey, CategoryCode, Amount AS Actual, CAST(0 AS DECIMAL(19,4)) AS Budget FROM sem.fnFinanceActuals(@month, @month)
                 WHERE NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')
                 UNION ALL
                 SELECT PropertyKey, CategoryCode, 0, Amount FROM sem.fnFinanceBudget(@month, @month) WHERE NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')) x
            GROUP BY x.PropertyKey, x.CategoryCode
            """, new { month }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyDictionary<long, int>> OpenActionsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long PropertyKey, int Count)>(new CommandDefinition(
            "SELECT PropertyKey, COUNT(*) FROM app.ActionItem WHERE PropertyKey IS NOT NULL AND StatusCode IN(N'OPEN', N'IN_PROGRESS', N'BLOCKED') GROUP BY PropertyKey",
            cancellationToken: ct))).ToDictionary(x => x.PropertyKey, x => x.Count);
    }

    public async Task<IReadOnlyList<(long PropertyKey, string Name)>> ReadersAsync(IReadOnlyList<long> propertyKeys, bool financeOnly, DateTime now, CancellationToken ct)
    {
        if (propertyKeys.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long PropertyKey, string Name)>(new CommandDefinition("""
            SELECT al.PropertyKey, u.DisplayName AS Name FROM app.AppUser u CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @now) al
            WHERE u.UserStatusCode = N'ACTIVE' AND al.PropertyKey IN @propertyKeys
              AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey
                  WHERE ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now) AND pm.PermissionCode = @permission)
            GROUP BY al.PropertyKey, u.DisplayName ORDER BY u.DisplayName
            """, new { propertyKeys, now, permission = financeOnly ? "FINANCE.READ" : "PORTFOLIO.READ" }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> SaveDraftAsync(CommentaryPlaceRow place, DateOnly period, string subject, string what, string? why, string? doing, string? help, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var args = new { place.Level, place.PropertyKey, place.RegionKey, place.OrganizationKey, period, subject, what, why, doing, help, userKey, now };
        const string Match = " LevelCode = @Level AND PeriodStartDate = @period AND SubjectCode = @subject AND (PropertyKey = @PropertyKey OR RegionKey = @RegionKey OR OrganizationKey = @OrganizationKey)";
        var status = await c.QuerySingleOrDefaultAsync<string?>(new CommandDefinition("SELECT StatusCode FROM app.Commentary WITH (UPDLOCK, HOLDLOCK) WHERE" + Match, args, t, cancellationToken: ct));
        if (status is not null && status != CommentaryRules.Draft) return false;
        await c.ExecuteAsync(new CommandDefinition(status is null
            ? """
              INSERT app.Commentary(LevelCode, PropertyKey, RegionKey, OrganizationKey, PeriodStartDate, SubjectCode, WhatText, WhyText, DoingText, HelpText, StatusCode, AuthorUserKey, UpdatedAtUtc)
              VALUES(@Level, @PropertyKey, @RegionKey, @OrganizationKey, @period, @subject, @what, @why, @doing, @help, N'DRAFT', @userKey, @now)
              """
            : "UPDATE app.Commentary SET WhatText = @what, WhyText = @why, DoingText = @doing, HelpText = @help, AuthorUserKey = @userKey, UpdatedAtUtc = @now WHERE" + Match, args, t, cancellationToken: ct));
        await t.CommitAsync(ct);
        return true;
    }

    private async Task<bool> MoveAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct)) == 1;
    }

    public Task<bool> SubmitAsync(long key, long userKey, DateTime now, CancellationToken ct) => MoveAsync(
        "UPDATE app.Commentary SET StatusCode = N'SUBMITTED', SubmittedAtUtc = @now, UpdatedAtUtc = @now, ReturnQuestion = NULL WHERE CommentaryKey = @key AND StatusCode = N'DRAFT' AND AuthorUserKey = @userKey",
        new { key, userKey, now }, ct);

    public Task<bool> ReviewAsync(long key, long userKey, DateTime now, decimal? actual, decimal? budget, CancellationToken ct) => MoveAsync(
        "UPDATE app.Commentary SET StatusCode = N'REVIEWED', ReviewedByUserKey = @userKey, ReviewedAtUtc = @now, ReviewedActual = @actual, ReviewedBudget = @budget, UpdatedAtUtc = @now WHERE CommentaryKey = @key AND StatusCode = N'SUBMITTED' AND AuthorUserKey <> @userKey",
        new { key, userKey, now, actual, budget }, ct);

    public Task<bool> ReturnAsync(long key, long userKey, DateTime now, string question, CancellationToken ct) => MoveAsync(
        "UPDATE app.Commentary SET StatusCode = N'DRAFT', ReturnQuestion = @question, ReviewedByUserKey = NULL, ReviewedAtUtc = NULL, ReviewedActual = NULL, ReviewedBudget = NULL, UpdatedAtUtc = @now WHERE CommentaryKey = @key AND StatusCode IN(N'SUBMITTED', N'REVIEWED') AND AuthorUserKey <> @userKey",
        new { key, userKey, now, question }, ct);

    public Task<bool> LockAsync(long key, long userKey, DateTime now, CancellationToken ct) => MoveAsync(
        "UPDATE app.Commentary SET StatusCode = N'LOCKED', LockedByUserKey = @userKey, LockedAtUtc = @now, UpdatedAtUtc = @now WHERE CommentaryKey = @key AND StatusCode = N'REVIEWED'",
        new { key, userKey, now }, ct);

    public async Task NotifyAsync(string code, CommentaryRow block, long? actorUserKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Submitted: the regional managers who can see the property. Returned: the author.
        var recipients = code == "COMMENTARY_RETURNED" ? [block.AuthorUserKey] : (await c.QueryAsync<long>(new CommandDefinition("""
            SELECT DISTINCT u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey JOIN app.Role r ON r.RoleKey = ur.RoleKey
            WHERE r.RoleCode = N'REGIONAL_MANAGER' AND u.UserStatusCode = N'ACTIVE' AND u.AppUserKey <> @author AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
            """, new { author = block.AuthorUserKey, propertyKey = block.PropertyKey, now }, cancellationToken: ct))).ToArray();
        var title = code == "COMMENTARY_RETURNED" ? "Your commentary came back with a question" : "Commentary is waiting for your review";
        await hub.PublishAsync(c, null, new CommMessage(code, recipients, title,
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{CommentaryRules.Label(block.SubjectCode)}, {block.PeriodStartDate:MMMM yyyy}."), now)
        {
            SubjectId = block.Id, PropertyKey = block.PropertyKey, ActorUserKey = actorUserKey, Route = $"/work/commentary?period={block.PeriodStartDate:yyyy-MM-dd}",
        }, ct);
    }

    public async Task<IReadOnlyList<CommentaryRow>> PackCandidatesAsync(Guid packId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var narrative = CommentaryRules.Narrative.Select(n => n.Code).ToArray();
        return (await c.QueryAsync<CommentaryRow>(new CommandDefinition(BlockSelect + """
             JOIN app.PartnerPack k ON k.PublicId = @packId
             JOIN dw.FactPartnershipAgreement g2 ON g2.PartnershipAgreementKey = k.PartnershipAgreementKey
             WHERE b.PropertyKey = g2.PropertyKey AND b.StatusCode = N'LOCKED' AND b.SubjectCode IN @narrative
               AND b.PeriodStartDate BETWEEN DATEFROMPARTS(YEAR(k.PeriodFromDate), MONTH(k.PeriodFromDate), 1) AND k.PeriodToDate
             ORDER BY b.PeriodStartDate, b.SubjectCode
            """, new { packId, narrative }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlySet<long>> PackBlocksAsync(Guid packId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<long>(new CommandDefinition(
            "SELECT b.CommentaryKey FROM app.PartnerPackBlock b JOIN app.PartnerPack k ON k.PartnerPackKey = b.PartnerPackKey WHERE k.PublicId = @packId",
            new { packId }, cancellationToken: ct))).ToHashSet();
    }

    public async Task<bool> SetPackBlocksAsync(Guid packId, IReadOnlyList<long> commentaryKeys, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var pack = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT PartnerPackKey FROM app.PartnerPack WITH (UPDLOCK) WHERE PublicId = @packId AND StatusCode = N'DRAFT'", new { packId }, t, cancellationToken: ct));
        if (pack is null) return false;
        await c.ExecuteAsync(new CommandDefinition("DELETE app.PartnerPackBlock WHERE PartnerPackKey = @pack", new { pack }, t, cancellationToken: ct));
        foreach (var key in commentaryKeys)
            await c.ExecuteAsync(new CommandDefinition("INSERT app.PartnerPackBlock(PartnerPackKey, CommentaryKey, AddedByUserKey, AddedAtUtc) VALUES(@pack, @key, @userKey, @now)",
                new { pack, key, userKey, now }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
        return true;
    }
}
