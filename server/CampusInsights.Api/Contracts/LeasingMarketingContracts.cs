namespace CampusInsights.Api.Contracts;

public sealed record MarketingChoice(string Code, string Label);
public sealed record MarketingProperty(Guid Id, string Name);
public sealed record MarketingVersion(Guid Id, Guid PropertyId, string PropertyName, int VersionNo, string Headline, string Summary, string? WalkNote, DateOnly VerifiedOn, string Status, string Owner, string? Reviewer, bool Mine);
public sealed record MarketingListingIssue(string Code, string Text, bool Blocks);
public sealed record MarketingListing(Guid PropertyId, string PropertyName, string? Owner, DateOnly? VerifiedOn, IReadOnlyList<MarketingListingIssue> Issues);
/// <summary>A campaign with its simulated spend and the leads that arrived with its code. PlatformLeads is what the advertising source reports and is not reconciled with leasing records.</summary>
public sealed record MarketingCampaign(Guid Id, string Code, string Name, Guid PropertyId, string PropertyName, string Channel, string ChannelLabel, string? TermCode, DateOnly StartDate, DateOnly EndDate,
    decimal Budget, decimal Spent, decimal PlannedToDate, string Pacing, DateOnly? LastMonth, int MissingMonths, int PlatformLeads, int Leads, string Link, IReadOnlyList<string> Warnings);
public sealed record MarketingUnknownCode(string Code, int Leads, DateOnly FirstSeen);
public sealed record MarketingLandingPage(Guid Id, Guid CampaignId, string CampaignCode, int VersionNo, string HeroTitle, IReadOnlyList<string> Blocks, string Status, string Owner, bool Mine);
public sealed record MarketingExperiment(Guid Id, string CampaignCode, string Hypothesis, string? CurrentTitle, string VariantTitle, DateOnly StartDate, DateOnly EndDate, int MinimumViews, string Status,
    int ViewsA, int ViewsB, int LeadsA, int LeadsB, string Note, bool Mine);
/// <summary>Counts by where a lead came from. A rate with nothing to divide by is null. No person is scored.</summary>
public sealed record MarketingQualityRow(string Source, int Leads, int Reached, int Toured, int Applied, int Repeats, decimal? ReachedPercent, decimal? TouredPercent, decimal? AppliedPercent, bool TooFew);
public sealed record MarketingFeedbackItem(Guid Id, string PropertyName, string Source, DateOnly ReceivedOn, int Rating, string Theme, string ThemeLabel, string Comment, string? Reply, string? RepliedBy);
public sealed record MarketingTheme(string Theme, string Label, int Count, int LowRatings);
/// <summary>Who a promotional message could go to, as counts only. No name or address is returned.</summary>
public sealed record MarketingAudience(Guid CampaignId, string CampaignCode, int People, int NoConsent, int AtLimit, int Eligible);
public sealed record MarketingSend(string CampaignCode, DateOnly SentOn, int Recipients);
public sealed record MarketingPackRow(string CampaignCode, string PropertyName, string Channel, decimal Spent, int Leads, int Toured, int Applied);
public sealed record MarketingPackContent(IReadOnlyList<MarketingPackRow> Rows, decimal UnmatchedSpend, int UnattributedLeads, IReadOnlyList<string> Definitions, DateOnly LastRefreshed);
public sealed record MarketingPack(Guid Id, DateOnly PeriodStart, DateOnly PeriodEnd, int VersionNo, string Status, string CreatedBy, string? ApprovedBy, bool Mine, MarketingPackContent Content);
public sealed record MarketingWorkspace(DateOnly Today, IReadOnlyList<MarketingProperty> Properties, IReadOnlyList<MarketingChoice> Channels, IReadOnlyList<MarketingChoice> Blocks, IReadOnlyList<MarketingVersion> Versions,
    IReadOnlyList<MarketingListing> Listings, IReadOnlyList<MarketingCampaign> Campaigns, IReadOnlyList<MarketingUnknownCode> UnknownCodes, IReadOnlyList<MarketingLandingPage> LandingPages,
    IReadOnlyList<MarketingExperiment> Experiments, IReadOnlyList<MarketingQualityRow> Quality, decimal? SourceCoveragePercent, IReadOnlyList<MarketingFeedbackItem> Feedback, IReadOnlyList<MarketingTheme> Themes,
    IReadOnlyList<MarketingAudience> Audiences, IReadOnlyList<MarketingSend> Sends, string PreferenceRule, IReadOnlyList<MarketingPack> Packs, string Note);

public sealed record LeasingContentRequest(Guid? PropertyId, string? Headline, string? Summary, string? WalkNote, DateOnly? VerifiedOn);
public sealed record LeasingCampaignRequest(Guid? PropertyId, string? Code, string? Name, string? Channel, string? TermCode, DateOnly? StartDate, DateOnly? EndDate, decimal? Budget);
public sealed record LeasingSourceMapRequest(string? Code, Guid? CampaignId);
public sealed record LeasingLandingRequest(string? HeroTitle, IReadOnlyList<string>? Blocks);
public sealed record LeasingExperimentRequest(string? Hypothesis, string? VariantTitle, DateOnly? StartDate, DateOnly? EndDate, int? MinimumViews);
public sealed record LeasingFeedbackReplyRequest(string? Reply);
public sealed record LeasingPackRequest(DateOnly? PeriodStart, DateOnly? PeriodEnd);

/// <summary>A published campaign landing page, built only from fixed blocks over published listing words. Variant is A or B while an experiment runs, and the lead form sends it back.</summary>
public sealed record PublicLandingPage(string CampaignCode, Guid PropertyId, string PropertyName, string HeroTitle, string? Variant, IReadOnlyList<MarketingChoice> Blocks, string Headline, string Summary, string? WalkNote,
    IReadOnlyList<LeasingAmenityData> Amenities);
