using Dapper;

namespace CampusInsights.Api.Data;

public sealed class MktPropertyRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string Name { get; set; } = ""; public bool Published { get; set; } public DateTime? ReviewedOn { get; set; } public string? WalkNote { get; set; } public int Amenities { get; set; } public int Plans { get; set; } public int PlansWithOffer { get; set; } public int TourWindows { get; set; } }
public sealed class MktFactRow { public long PropertyKey { get; set; } public string Topic { get; set; } = ""; }
public sealed class MktVersionRow { public Guid Id { get; set; } public long PropertyKey { get; set; } public int VersionNo { get; set; } public string Headline { get; set; } = ""; public string Summary { get; set; } = ""; public string? WalkNote { get; set; } public DateTime VerifiedOn { get; set; } public string Status { get; set; } = ""; public long OwnerKey { get; set; } public string Owner { get; set; } = ""; public string? Reviewer { get; set; } }
public sealed class MktCampaignRow { public long CampaignKey { get; set; } public Guid Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public long PropertyKey { get; set; } public string Channel { get; set; } = ""; public string? TermCode { get; set; } public DateTime StartDate { get; set; } public DateTime EndDate { get; set; } public decimal Budget { get; set; } }
public sealed class MktSpendRow { public long CampaignKey { get; set; } public DateTime Month { get; set; } public decimal Amount { get; set; } public int PlatformLeads { get; set; } }
public sealed class MktAliasRow { public string RawCode { get; set; } = ""; public long CampaignKey { get; set; } }
/// <summary>One lead as counts need it. The address is used only to match records inside the server and never leaves it.</summary>
public sealed class MktLeadRow { public long PropertyKey { get; set; } public string Email { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public int RepeatCount { get; set; } public bool Reached { get; set; } public bool Toured { get; set; } public bool Applied { get; set; } public bool OptedIn { get; set; } public string? Code { get; set; } public string? Variant { get; set; } }
public sealed class MktLandingRow { public Guid Id { get; set; } public long CampaignKey { get; set; } public int VersionNo { get; set; } public string HeroTitle { get; set; } = ""; public string Blocks { get; set; } = ""; public string Status { get; set; } = ""; public long OwnerKey { get; set; } public string Owner { get; set; } = ""; }
public sealed class MktExperimentRow { public Guid Id { get; set; } public long CampaignKey { get; set; } public string Hypothesis { get; set; } = ""; public string VariantTitle { get; set; } = ""; public DateTime StartDate { get; set; } public DateTime EndDate { get; set; } public int MinimumViews { get; set; } public string Status { get; set; } = ""; public int ViewsA { get; set; } public int ViewsB { get; set; } public long OwnerKey { get; set; } }
public sealed class MktFeedbackRow { public Guid Id { get; set; } public long PropertyKey { get; set; } public string Source { get; set; } = ""; public DateTime ReceivedOn { get; set; } public int Rating { get; set; } public string Theme { get; set; } = ""; public string Comment { get; set; } = ""; public string? Reply { get; set; } public string? RepliedBy { get; set; } }
public sealed class MktSendRow { public long CampaignKey { get; set; } public string Email { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class MktPackRow { public Guid Id { get; set; } public DateTime PeriodStart { get; set; } public DateTime PeriodEnd { get; set; } public int VersionNo { get; set; } public string PropertyKeys { get; set; } = ""; public string Content { get; set; } = ""; public string Status { get; set; } = ""; public long CreatedByKey { get; set; } public string CreatedBy { get; set; } = ""; public string? ApprovedBy { get; set; } }

public sealed record MarketingRows(IReadOnlyList<MktPropertyRow> Properties, IReadOnlyList<MktFactRow> Facts, IReadOnlyList<MktVersionRow> Versions, IReadOnlyList<MktCampaignRow> Campaigns, IReadOnlyList<MktSpendRow> Spend,
    IReadOnlyList<MktAliasRow> Aliases, IReadOnlyList<MktLeadRow> Leads, IReadOnlyList<MktLandingRow> LandingPages, IReadOnlyList<MktExperimentRow> Experiments, IReadOnlyList<MktFeedbackRow> Feedback,
    IReadOnlyList<MktSendRow> Sends, IReadOnlyList<MktPackRow> Packs);
public sealed record NewContent(long PropertyKey, string Headline, string Summary, string? WalkNote, DateOnly VerifiedOn);
public sealed record NewCampaign(long PropertyKey, string Code, string Name, string Channel, string? TermCode, DateOnly Start, DateOnly End, decimal Budget);
public sealed record NewExperiment(long CampaignKey, string Hypothesis, string VariantTitle, DateOnly Start, DateOnly End, int MinimumViews);
public sealed record LandingView(string CampaignCode, long PropertyKey, Guid PropertyId, string PropertyName, string HeroTitle, string Blocks, string Headline, string Summary, string? WalkNote, long? ExperimentKey, string? VariantTitle);

/// <summary>
/// The marketing manager's records (LSG16). Every staff read and write is limited to the person's properties through <c>app.fnAllowedProperty</c> in SQL, and a second-person step is refused in SQL
/// for the record's own author. A write answers false (or null) when the record is not there for this person or is no longer as expected.
/// </summary>
public interface ILeasingMarketingStore
{
    Task<MarketingRows> LoadAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<Guid?> AddContentAsync(long userKey, NewContent content, DateTime nowUtc, CancellationToken ct);
    /// <summary>action: submit (author, a draft), publish (another person, in review; writes the public listing) or retire (a published version; the listing comes off the public pages).</summary>
    Task<bool> ContentActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct);
    /// <summary>Null when the code is already used.</summary>
    Task<Guid?> AddCampaignAsync(long userKey, NewCampaign campaign, DateTime nowUtc, CancellationToken ct);
    Task<bool> MapSourceAsync(long userKey, string rawCode, Guid campaignId, DateTime nowUtc, CancellationToken ct);
    Task<Guid?> AddLandingAsync(long userKey, long campaignKey, string heroTitle, string blocks, DateTime nowUtc, CancellationToken ct);
    Task<bool> LandingActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct);
    Task<Guid?> AddExperimentAsync(long userKey, NewExperiment experiment, DateTime nowUtc, CancellationToken ct);
    /// <summary>action: start (another person, a draft, with no other experiment running on the campaign) or end (a running one).</summary>
    Task<bool> ExperimentActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct);
    Task<bool> ReplyAsync(long userKey, Guid feedbackId, string reply, DateTime nowUtc, CancellationToken ct);
    Task RecordSendAsync(long campaignKey, IReadOnlyList<string> emails, DateTime nowUtc, CancellationToken ct);
    Task<Guid> AddPackAsync(long userKey, DateOnly start, DateOnly end, string propertyKeys, string content, DateTime nowUtc, CancellationToken ct);
    Task<bool> PackActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct);
    /// <summary>Anonymous: the published landing page of a campaign whose listing is published, with a running experiment if there is one.</summary>
    Task<LandingView?> LandingAsync(string campaignCode, DateOnly today, CancellationToken ct);
    Task CountViewAsync(long experimentKey, bool variantB, CancellationToken ct);
}

public sealed class DapperLeasingMarketingStore(IDbConnectionFactory db) : ILeasingMarketingStore
{
    private const string Mine = " JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = ";

    public async Task<MarketingRows> LoadAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, nowUtc };
        async Task<List<T>> Read<T>(string sql) => (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
        const string OfCampaign = " JOIN app.LeasingCampaign cm ON cm.LeasingCampaignKey = x.LeasingCampaignKey" + Mine + "cm.PropertyKey";

        return new MarketingRows(
            await Read<MktPropertyRow>("""
                SELECT p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName AS Name, CAST(ISNULL(l.IsPublished, 0) AS BIT) AS Published, l.ReviewedOn, l.WalkNote,
                       (SELECT COUNT(*) FROM app.LeasingAmenity a WHERE a.PropertyKey = p.PropertyKey) AS Amenities,
                       (SELECT COUNT(*) FROM dw.DimFloorPlan f WHERE f.PropertyKey = p.PropertyKey) AS Plans,
                       (SELECT COUNT(*) FROM dw.DimFloorPlan f JOIN app.LeasingPlanOffer o ON o.FloorPlanKey = f.FloorPlanKey WHERE f.PropertyKey = p.PropertyKey) AS PlansWithOffer,
                       (SELECT COUNT(*) FROM app.LeasingTourWindow w WHERE w.PropertyKey = p.PropertyKey) AS TourWindows
                FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
                LEFT JOIN app.LeasingListing l ON l.PropertyKey = p.PropertyKey
                WHERE p.IsActive = 1 ORDER BY p.PropertyName
                """),
            await Read<MktFactRow>("SELECT x.PropertyKey, x.TopicCode AS Topic FROM app.LeasingPropertyFact x" + Mine + "x.PropertyKey"),
            await Read<MktVersionRow>("SELECT x.PublicId AS Id, x.PropertyKey, x.VersionNo, x.Headline, x.Summary, x.WalkNote, x.VerifiedOn, x.StatusCode AS Status, x.OwnerUserKey AS OwnerKey, o.DisplayName AS Owner, r.DisplayName AS Reviewer "
                + "FROM app.LeasingContentVersion x" + Mine + "x.PropertyKey JOIN app.AppUser o ON o.AppUserKey = x.OwnerUserKey LEFT JOIN app.AppUser r ON r.AppUserKey = x.ReviewerUserKey ORDER BY x.PropertyKey, x.VersionNo DESC"),
            await Read<MktCampaignRow>("SELECT x.LeasingCampaignKey AS CampaignKey, x.PublicId AS Id, x.CampaignCode AS Code, x.CampaignName AS Name, x.PropertyKey, x.ChannelCode AS Channel, x.TermCode, x.StartDate, x.EndDate, x.PlannedBudget AS Budget "
                + "FROM app.LeasingCampaign x" + Mine + "x.PropertyKey ORDER BY x.StartDate, x.CampaignCode"),
            await Read<MktSpendRow>("SELECT x.LeasingCampaignKey AS CampaignKey, x.MonthStartDate AS Month, x.SpendAmount AS Amount, x.PlatformLeads FROM app.LeasingCampaignSpend x" + OfCampaign),
            await Read<MktAliasRow>("SELECT x.RawCode, x.LeasingCampaignKey AS CampaignKey FROM app.LeasingCampaignAlias x" + OfCampaign),
            await Read<MktLeadRow>("""
                SELECT l.PropertyKey, l.Email, l.CreatedAtUtc, l.RepeatCount,
                       CAST(CASE WHEN l.ContactedAtUtc IS NOT NULL OR l.StatusCode = N'CONTACTED' THEN 1 ELSE 0 END AS BIT) AS Reached,
                       CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingTourBooking t WHERE t.PropertyKey = l.PropertyKey AND t.Email = l.Email AND t.StatusCode = N'ATTENDED') THEN 1 ELSE 0 END AS BIT) AS Toured,
                       CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingApplication a JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey WHERE a.PropertyKey = l.PropertyKey AND u.EmailAddress = l.Email AND a.SubmittedAtUtc IS NOT NULL) THEN 1 ELSE 0 END AS BIT) AS Applied,
                       CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingProspectProfile pr JOIN app.AppUser u ON u.AppUserKey = pr.AppUserKey WHERE u.EmailAddress = l.Email AND pr.MarketingOptIn = 1) THEN 1 ELSE 0 END AS BIT) AS OptedIn,
                       at.CampaignCodeText AS Code, at.VariantCode AS Variant
                FROM app.LeasingLead l JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = l.PropertyKey
                LEFT JOIN app.LeasingLeadAttribution at ON at.LeasingLeadKey = l.LeasingLeadKey
                WHERE l.CreatedAtUtc <= @nowUtc
                """),
            await Read<MktLandingRow>("SELECT x.PublicId AS Id, x.LeasingCampaignKey AS CampaignKey, x.VersionNo, x.HeroTitle, x.BlockCodes AS Blocks, x.StatusCode AS Status, x.OwnerUserKey AS OwnerKey, o.DisplayName AS Owner "
                + "FROM app.LeasingLandingPage x" + OfCampaign + " JOIN app.AppUser o ON o.AppUserKey = x.OwnerUserKey ORDER BY x.LeasingCampaignKey, x.VersionNo DESC"),
            await Read<MktExperimentRow>("SELECT x.PublicId AS Id, x.LeasingCampaignKey AS CampaignKey, x.Hypothesis, x.VariantTitle, x.StartDate, x.EndDate, x.MinimumViews, x.StatusCode AS Status, x.ViewsA, x.ViewsB, x.OwnerUserKey AS OwnerKey "
                + "FROM app.LeasingExperiment x" + OfCampaign + " ORDER BY x.LeasingExperimentKey DESC"),
            await Read<MktFeedbackRow>("SELECT x.PublicId AS Id, x.PropertyKey, x.SourceCode AS Source, x.ReceivedOn, x.Rating, x.ThemeCode AS Theme, x.CommentText AS Comment, x.ReplyText AS Reply, u.DisplayName AS RepliedBy "
                + "FROM app.LeasingFeedback x" + Mine + "x.PropertyKey LEFT JOIN app.AppUser u ON u.AppUserKey = x.ReplyByUserKey ORDER BY x.ReceivedOn DESC"),
            await Read<MktSendRow>("SELECT x.LeasingCampaignKey AS CampaignKey, x.Email, x.AtUtc FROM app.LeasingPromoSend x" + OfCampaign),
            await Read<MktPackRow>("SELECT x.PublicId AS Id, x.PeriodStart, x.PeriodEnd, x.VersionNo, x.PropertyKeys, x.ContentJson AS Content, x.StatusCode AS Status, x.CreatedByUserKey AS CreatedByKey, o.DisplayName AS CreatedBy, a.DisplayName AS ApprovedBy "
                + "FROM app.LeasingMarketingPack x JOIN app.AppUser o ON o.AppUserKey = x.CreatedByUserKey LEFT JOIN app.AppUser a ON a.AppUserKey = x.ApprovedByUserKey ORDER BY x.CreatedAtUtc DESC"));
    }

    public async Task<Guid?> AddContentAsync(long userKey, NewContent n, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            INSERT INTO app.LeasingContentVersion(PropertyKey, VersionNo, Headline, Summary, WalkNote, VerifiedOn, OwnerUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId
            SELECT al.PropertyKey, ISNULL((SELECT MAX(v.VersionNo) FROM app.LeasingContentVersion v WITH (UPDLOCK, HOLDLOCK) WHERE v.PropertyKey = al.PropertyKey), 0) + 1,
                   @Headline, @Summary, @WalkNote, @verified, @userKey, @nowUtc
            FROM app.fnAllowedProperty(@userKey, @nowUtc) al WHERE al.PropertyKey = @PropertyKey
            """, new { userKey, nowUtc, n.PropertyKey, n.Headline, n.Summary, n.WalkNote, verified = n.VerifiedOn.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
    }

    public async Task<bool> ContentActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var args = new { userKey, nowUtc, id };
        const string Own = " FROM app.LeasingContentVersion x" + Mine + "x.PropertyKey WHERE x.PublicId = @id AND ";
        Task<int> Run(string sql) => c.ExecuteAsync(new CommandDefinition(sql, args, tx, cancellationToken: ct));
        var done = action switch
        {
            "submit" => await Run("UPDATE x SET StatusCode = N'IN_REVIEW'" + Own + "x.StatusCode = N'DRAFT' AND x.OwnerUserKey = @userKey"),
            "publish" => await Run("UPDATE x SET StatusCode = N'PUBLISHED', ReviewerUserKey = @userKey, DecidedAtUtc = @nowUtc" + Own + "x.StatusCode = N'IN_REVIEW' AND x.OwnerUserKey <> @userKey"),
            "retire" => await Run("UPDATE x SET StatusCode = N'RETIRED', DecidedAtUtc = @nowUtc" + Own + "x.StatusCode = N'PUBLISHED'"),
            _ => 0,
        };
        if (done == 0) { await tx.RollbackAsync(ct); return false; }
        if (action == "publish")
        {
            // The version just published replaces the earlier one, which is kept, and becomes the public words.
            await Run("""
                UPDATE old SET StatusCode = N'SUPERSEDED' FROM app.LeasingContentVersion old JOIN app.LeasingContentVersion x ON x.PropertyKey = old.PropertyKey AND x.PublicId = @id
                WHERE old.StatusCode = N'PUBLISHED' AND old.PublicId <> @id;
                UPDATE l SET Headline = x.Headline, Summary = x.Summary, WalkNote = x.WalkNote, ReviewedOn = x.VerifiedOn, IsPublished = 1
                FROM app.LeasingListing l JOIN app.LeasingContentVersion x ON x.PropertyKey = l.PropertyKey WHERE x.PublicId = @id;
                INSERT INTO app.LeasingListing(PropertyKey, Headline, Summary, WalkNote, ReviewedOn, IsPublished)
                SELECT x.PropertyKey, x.Headline, x.Summary, x.WalkNote, x.VerifiedOn, 1 FROM app.LeasingContentVersion x
                WHERE x.PublicId = @id AND NOT EXISTS (SELECT 1 FROM app.LeasingListing l WHERE l.PropertyKey = x.PropertyKey)
                """);
        }
        if (action == "retire")
            await Run("UPDATE l SET IsPublished = 0 FROM app.LeasingListing l JOIN app.LeasingContentVersion x ON x.PropertyKey = l.PropertyKey WHERE x.PublicId = @id");
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<Guid?> AddCampaignAsync(long userKey, NewCampaign n, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            INSERT INTO app.LeasingCampaign(CampaignCode, CampaignName, PropertyKey, ChannelCode, TermCode, StartDate, EndDate, PlannedBudget, CreatedByUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId
            SELECT @Code, @Name, al.PropertyKey, @Channel, @TermCode, @start, @end, @Budget, @userKey, @nowUtc
            FROM app.fnAllowedProperty(@userKey, @nowUtc) al
            WHERE al.PropertyKey = @PropertyKey AND NOT EXISTS (SELECT 1 FROM app.LeasingCampaign x WITH (UPDLOCK, HOLDLOCK) WHERE x.CampaignCode = @Code)
            """, new { userKey, nowUtc, n.PropertyKey, n.Code, n.Name, n.Channel, n.TermCode, start = n.Start.ToDateTime(TimeOnly.MinValue), end = n.End.ToDateTime(TimeOnly.MinValue), n.Budget }, cancellationToken: ct));
    }

    public async Task<bool> MapSourceAsync(long userKey, string rawCode, Guid campaignId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingCampaignAlias(RawCode, LeasingCampaignKey, ByUserKey, AtUtc)
            SELECT @rawCode, x.LeasingCampaignKey, @userKey, @nowUtc FROM app.LeasingCampaign x JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = x.PropertyKey
            WHERE x.PublicId = @campaignId AND NOT EXISTS (SELECT 1 FROM app.LeasingCampaignAlias a WITH (UPDLOCK, HOLDLOCK) WHERE a.RawCode = @rawCode)
            """, new { userKey, nowUtc, rawCode, campaignId }, cancellationToken: ct)) > 0;
    }

    public async Task<Guid?> AddLandingAsync(long userKey, long campaignKey, string heroTitle, string blocks, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            INSERT INTO app.LeasingLandingPage(LeasingCampaignKey, VersionNo, HeroTitle, BlockCodes, OwnerUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId
            SELECT x.LeasingCampaignKey, ISNULL((SELECT MAX(v.VersionNo) FROM app.LeasingLandingPage v WITH (UPDLOCK, HOLDLOCK) WHERE v.LeasingCampaignKey = x.LeasingCampaignKey), 0) + 1,
                   @heroTitle, @blocks, @userKey, @nowUtc
            FROM app.LeasingCampaign x JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = x.PropertyKey WHERE x.LeasingCampaignKey = @campaignKey
            """, new { userKey, nowUtc, campaignKey, heroTitle, blocks }, cancellationToken: ct));
    }

    public async Task<bool> LandingActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var args = new { userKey, nowUtc, id };
        const string Own = " FROM app.LeasingLandingPage x JOIN app.LeasingCampaign cm ON cm.LeasingCampaignKey = x.LeasingCampaignKey" + Mine + "cm.PropertyKey WHERE x.PublicId = @id AND ";
        Task<int> Run(string sql) => c.ExecuteAsync(new CommandDefinition(sql, args, tx, cancellationToken: ct));
        var done = action switch
        {
            "submit" => await Run("UPDATE x SET StatusCode = N'IN_REVIEW'" + Own + "x.StatusCode = N'DRAFT' AND x.OwnerUserKey = @userKey"),
            "publish" => await Run("UPDATE x SET StatusCode = N'PUBLISHED', ReviewerUserKey = @userKey, DecidedAtUtc = @nowUtc" + Own + "x.StatusCode IN(N'IN_REVIEW', N'SUPERSEDED') AND x.OwnerUserKey <> @userKey"),
            "retire" => await Run("UPDATE x SET StatusCode = N'RETIRED', DecidedAtUtc = @nowUtc" + Own + "x.StatusCode = N'PUBLISHED'"),
            _ => 0,
        };
        if (done == 0) { await tx.RollbackAsync(ct); return false; }
        if (action == "publish")
            await Run("UPDATE old SET StatusCode = N'SUPERSEDED' FROM app.LeasingLandingPage old JOIN app.LeasingLandingPage x ON x.LeasingCampaignKey = old.LeasingCampaignKey AND x.PublicId = @id WHERE old.StatusCode = N'PUBLISHED' AND old.PublicId <> @id");
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<Guid?> AddExperimentAsync(long userKey, NewExperiment n, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            INSERT INTO app.LeasingExperiment(LeasingCampaignKey, Hypothesis, VariantTitle, StartDate, EndDate, MinimumViews, OwnerUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId
            SELECT x.LeasingCampaignKey, @Hypothesis, @VariantTitle, @start, @end, @MinimumViews, @userKey, @nowUtc
            FROM app.LeasingCampaign x JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = x.PropertyKey WHERE x.LeasingCampaignKey = @CampaignKey
            """, new { userKey, nowUtc, n.CampaignKey, n.Hypothesis, n.VariantTitle, start = n.Start.ToDateTime(TimeOnly.MinValue), end = n.End.ToDateTime(TimeOnly.MinValue), n.MinimumViews }, cancellationToken: ct));
    }

    public async Task<bool> ExperimentActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        const string Own = " FROM app.LeasingExperiment x JOIN app.LeasingCampaign cm ON cm.LeasingCampaignKey = x.LeasingCampaignKey" + Mine + "cm.PropertyKey WHERE x.PublicId = @id AND ";
        var sql = action switch
        {
            "start" => "UPDATE x SET StatusCode = N'RUNNING', ReviewerUserKey = @userKey" + Own + "x.StatusCode = N'DRAFT' AND x.OwnerUserKey <> @userKey AND NOT EXISTS (SELECT 1 FROM app.LeasingExperiment o WHERE o.LeasingCampaignKey = x.LeasingCampaignKey AND o.StatusCode = N'RUNNING')",
            "end" => "UPDATE x SET StatusCode = N'ENDED'" + Own + "x.StatusCode = N'RUNNING'",
            _ => null,
        };
        return sql is not null && await c.ExecuteAsync(new CommandDefinition(sql, new { userKey, nowUtc, id }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> ReplyAsync(long userKey, Guid feedbackId, string reply, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE x SET ReplyText = @reply, ReplyByUserKey = @userKey, ReplyAtUtc = @nowUtc FROM app.LeasingFeedback x" + Mine + "x.PropertyKey WHERE x.PublicId = @feedbackId",
            new { userKey, nowUtc, feedbackId, reply }, cancellationToken: ct)) > 0;
    }

    public async Task RecordSendAsync(long campaignKey, IReadOnlyList<string> emails, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        foreach (var email in emails)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.LeasingPromoSend(LeasingCampaignKey, Email, AtUtc) VALUES (@campaignKey, @email, @nowUtc)", new { campaignKey, email, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    public async Task<Guid> AddPackAsync(long userKey, DateOnly start, DateOnly end, string propertyKeys, string content, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            INSERT INTO app.LeasingMarketingPack(PeriodStart, PeriodEnd, VersionNo, PropertyKeys, ContentJson, CreatedByUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId
            VALUES (@start, @end, ISNULL((SELECT MAX(p.VersionNo) FROM app.LeasingMarketingPack p WITH (UPDLOCK, HOLDLOCK) WHERE p.PeriodStart = @start AND p.PeriodEnd = @end), 0) + 1, @propertyKeys, @content, @userKey, @nowUtc)
            """, new { userKey, nowUtc, start = start.ToDateTime(TimeOnly.MinValue), end = end.ToDateTime(TimeOnly.MinValue), propertyKeys, content }, cancellationToken: ct));
    }

    public async Task<bool> PackActionAsync(long userKey, Guid id, string action, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var sql = action switch
        {
            "submit" => "UPDATE app.LeasingMarketingPack SET StatusCode = N'SUBMITTED' WHERE PublicId = @id AND StatusCode = N'DRAFT' AND CreatedByUserKey = @userKey",
            "approve" => "UPDATE app.LeasingMarketingPack SET StatusCode = N'APPROVED', ApprovedByUserKey = @userKey, ApprovedAtUtc = @nowUtc WHERE PublicId = @id AND StatusCode = N'SUBMITTED' AND CreatedByUserKey <> @userKey",
            _ => null,
        };
        // The service has already checked that every property in the pack is this person's.
        return sql is not null && await c.ExecuteAsync(new CommandDefinition(sql, new { userKey, nowUtc, id }, cancellationToken: ct)) > 0;
    }

    public async Task<LandingView?> LandingAsync(string campaignCode, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<LandingView>(new CommandDefinition("""
            SELECT cm.CampaignCode, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, lp.HeroTitle, lp.BlockCodes AS Blocks, l.Headline, l.Summary, l.WalkNote,
                   e.LeasingExperimentKey AS ExperimentKey, e.VariantTitle
            FROM app.LeasingCampaign cm
            JOIN app.LeasingLandingPage lp ON lp.LeasingCampaignKey = cm.LeasingCampaignKey AND lp.StatusCode = N'PUBLISHED'
            JOIN dw.DimProperty p ON p.PropertyKey = cm.PropertyKey AND p.IsActive = 1
            JOIN app.LeasingListing l ON l.PropertyKey = cm.PropertyKey AND l.IsPublished = 1
            OUTER APPLY (SELECT TOP (1) x.LeasingExperimentKey, x.VariantTitle FROM app.LeasingExperiment x
                         WHERE x.LeasingCampaignKey = cm.LeasingCampaignKey AND x.StatusCode = N'RUNNING' AND @today BETWEEN x.StartDate AND x.EndDate) e
            WHERE cm.CampaignCode = @campaignCode AND @today <= cm.EndDate
            """, new { campaignCode, today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
    }

    public async Task CountViewAsync(long experimentKey, bool variantB, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingExperiment SET ViewsA = ViewsA + @a, ViewsB = ViewsB + @b WHERE LeasingExperimentKey = @experimentKey AND StatusCode = N'RUNNING'",
            new { experimentKey, a = variantB ? 0 : 1, b = variantB ? 1 : 0 }, cancellationToken: ct));
    }
}
