using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingMarketingRules;
using P = CampusInsights.Api.Domain.LeasingMarketingParameters;

namespace CampusInsights.Api.Services;

public interface ILeasingMarketingService
{
    Task<MarketingWorkspace> WorkspaceAsync(UserRecord user, CancellationToken ct);
    Task<MarketingWorkspace> AddContentAsync(UserRecord user, LeasingContentRequest request, CancellationToken ct);
    Task<MarketingWorkspace> ContentStepAsync(UserRecord user, Guid versionId, string step, CancellationToken ct);
    Task<MarketingWorkspace> AddCampaignAsync(UserRecord user, LeasingCampaignRequest request, CancellationToken ct);
    Task<MarketingWorkspace> MapSourceAsync(UserRecord user, LeasingSourceMapRequest request, CancellationToken ct);
    Task<MarketingWorkspace> AddLandingAsync(UserRecord user, Guid campaignId, LeasingLandingRequest request, CancellationToken ct);
    Task<MarketingWorkspace> LandingStepAsync(UserRecord user, Guid pageId, string step, CancellationToken ct);
    Task<MarketingWorkspace> AddExperimentAsync(UserRecord user, Guid campaignId, LeasingExperimentRequest request, CancellationToken ct);
    Task<MarketingWorkspace> ExperimentStepAsync(UserRecord user, Guid experimentId, string step, CancellationToken ct);
    Task<MarketingWorkspace> ReplyAsync(UserRecord user, Guid feedbackId, string? reply, CancellationToken ct);
    Task<MarketingWorkspace> SendAsync(UserRecord user, Guid campaignId, CancellationToken ct);
    Task<MarketingWorkspace> DraftPackAsync(UserRecord user, LeasingPackRequest request, CancellationToken ct);
    Task<MarketingWorkspace> PackStepAsync(UserRecord user, Guid packId, string step, CancellationToken ct);
    /// <summary>Anonymous: a published campaign landing page. While an experiment runs, one of two titles is served and counted.</summary>
    Task<PublicLandingPage> LandingAsync(string code, CancellationToken ct);
}

/// <summary>
/// LSG16. The marketing manager's pages over their assigned properties. The rules are in <see cref="LeasingMarketingRules"/>; lead addresses are used only to count and are never returned.
/// Audit entries carry codes and public ids only.
/// </summary>
public sealed class LeasingMarketingService(ILeasingMarketingStore store, ILeasingPublicService publicSite, IAuditLog audit, IClock clock) : ILeasingMarketingService
{
    private const string Note = "Listing words, campaigns and counts for your assigned properties. Spend, review themes and sends are simulated, nothing is sent, and no lead's name or address is shown here.";
    private static readonly string PreferenceRule =
        $"A promotional message goes only to a person who chose marketing messages, and at most {P.PromoCap} times in {P.PromoWindowDays} days. Messages about a person's own enquiry, tour or application are not promotion.";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record Sourced(MktLeadRow Lead, MktCampaignRow? Campaign);

    private static List<Sourced> Source(MarketingRows rows)
    {
        var byCode = rows.Campaigns.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var byKey = rows.Campaigns.ToDictionary(c => c.CampaignKey);
        var alias = rows.Aliases.ToDictionary(a => a.RawCode, a => a.CampaignKey, StringComparer.OrdinalIgnoreCase);
        return rows.Leads.Select(l => new Sourced(l,
            l.Code is null ? null
            : byCode.TryGetValue(l.Code, out var direct) ? direct
            : alias.TryGetValue(l.Code, out var key) ? byKey.GetValueOrDefault(key) : null)).ToList();
    }

    private Task<MarketingRows> RowsAsync(UserRecord user, CancellationToken ct) => store.LoadAsync(user.Id, clock.UtcNow, ct);

    public async Task<MarketingWorkspace> WorkspaceAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var today = clock.Today;
        var properties = rows.Properties.ToDictionary(p => p.PropertyKey);
        var sourced = Source(rows);
        var availability = (await publicSite.ListAsync(ct)).Properties.ToDictionary(p => p.Id, p => p.AvailabilityStatus);

        var versions = rows.Versions.Where(v => properties.ContainsKey(v.PropertyKey)).Select(v => new MarketingVersion(v.Id, properties[v.PropertyKey].PropertyId, properties[v.PropertyKey].Name, v.VersionNo,
            v.Headline, v.Summary, v.WalkNote, DateOnly.FromDateTime(v.VerifiedOn), v.Status, v.Owner, v.Reviewer, v.OwnerKey == user.Id)).ToList();

        var listings = rows.Properties.Select(p =>
        {
            var verified = p.ReviewedOn is { } d ? DateOnly.FromDateTime(d) : (DateOnly?)null;
            var open = rows.Campaigns.Count(c => c.PropertyKey == p.PropertyKey && DateOnly.FromDateTime(c.EndDate) >= today);
            var issues = R.ListingIssues(p.Published, verified, p.WalkNote, p.Amenities, rows.Facts.Where(f => f.PropertyKey == p.PropertyKey).Select(f => f.Topic).ToHashSet(), p.Plans, p.PlansWithOffer, open, today);
            return new MarketingListing(p.PropertyId, p.Name, rows.Versions.FirstOrDefault(v => v.PropertyKey == p.PropertyKey && v.Status == "PUBLISHED")?.Owner, verified,
                issues.Select(x => new MarketingListingIssue(x.Code, x.Text, x.Blocks)).ToList());
        }).ToList();

        var campaigns = rows.Campaigns.Where(c => properties.ContainsKey(c.PropertyKey)).Select(c =>
        {
            var property = properties[c.PropertyKey];
            var start = DateOnly.FromDateTime(c.StartDate);
            var end = DateOnly.FromDateTime(c.EndDate);
            var spend = rows.Spend.Where(s => s.CampaignKey == c.CampaignKey).ToList();
            var spent = spend.Sum(s => s.Amount);
            var last = spend.Count == 0 ? (DateOnly?)null : DateOnly.FromDateTime(spend.Max(s => s.Month));
            var warnings = new List<string>();
            if (end >= today)
            {
                if (listings.First(l => l.PropertyId == property.PropertyId).Issues.Any(i => i.Blocks)) warnings.Add("The listing has a problem to fix first.");
                if (!rows.LandingPages.Any(l => l.CampaignKey == c.CampaignKey && l.Status == "PUBLISHED")) warnings.Add("No landing page is published.");
                if (property.TourWindows == 0) warnings.Add("The property offers no tour times.");
                var status = availability.GetValueOrDefault(property.PropertyId);
                if (status == LeasingAvailabilityRules.None) warnings.Add("The latest count shows no open beds.");
                else if (status == LeasingAvailabilityRules.Unknown) warnings.Add("Open beds are not known.");
            }
            return new MarketingCampaign(c.Id, c.Code, c.Name, property.PropertyId, property.Name, c.Channel, R.Channels.GetValueOrDefault(c.Channel, c.Channel), c.TermCode, start, end,
                c.Budget, spent, R.PlannedToDate(c.Budget, start, end, today), R.Pacing(c.Budget, start, end, last, spent), last,
                R.MissingMonths(start, end, spend.Select(s => DateOnly.FromDateTime(s.Month)).ToHashSet(), today), spend.Sum(s => s.PlatformLeads),
                sourced.Count(s => s.Campaign?.CampaignKey == c.CampaignKey),
                // Without a published landing page the link goes to the property page, carrying the same code.
                rows.LandingPages.Any(l => l.CampaignKey == c.CampaignKey && l.Status == "PUBLISHED") ? $"/leasing/landing/{c.Code}" : $"/leasing/property?property={property.PropertyId}&c={c.Code}", warnings);
        }).ToList();

        var unknown = sourced.Where(s => s.Lead.Code is not null && s.Campaign is null).GroupBy(s => s.Lead.Code!, StringComparer.OrdinalIgnoreCase)
            .Select(g => new MarketingUnknownCode(g.Key, g.Count(), DateOnly.FromDateTime(g.Min(x => x.Lead.CreatedAtUtc)))).OrderByDescending(x => x.Leads).ToList();

        var landing = rows.LandingPages.Select(l =>
        {
            var c = rows.Campaigns.First(x => x.CampaignKey == l.CampaignKey);
            return new MarketingLandingPage(l.Id, c.Id, c.Code, l.VersionNo, l.HeroTitle, l.Blocks.Split(',', StringSplitOptions.RemoveEmptyEntries), l.Status, l.Owner, l.OwnerKey == user.Id);
        }).ToList();

        var experiments = rows.Experiments.Select(e =>
        {
            var c = rows.Campaigns.First(x => x.CampaignKey == e.CampaignKey);
            var start = DateOnly.FromDateTime(e.StartDate);
            var end = DateOnly.FromDateTime(e.EndDate);
            var during = sourced.Where(s => s.Campaign?.CampaignKey == c.CampaignKey && DateOnly.FromDateTime(s.Lead.CreatedAtUtc) is var day && day >= start && day <= end).ToList();
            return new MarketingExperiment(e.Id, c.Code, e.Hypothesis, rows.LandingPages.FirstOrDefault(l => l.CampaignKey == c.CampaignKey && l.Status == "PUBLISHED")?.HeroTitle, e.VariantTitle, start, end,
                e.MinimumViews, e.Status, e.ViewsA, e.ViewsB, during.Count(s => s.Lead.Variant == "A"), during.Count(s => s.Lead.Variant == "B"), R.ExperimentNote(e.ViewsA, e.ViewsB, e.MinimumViews), e.OwnerKey == user.Id);
        }).ToList();

        var quality = sourced.GroupBy(s => s.Campaign?.Code ?? (s.Lead.Code is null ? "No campaign code" : "Unknown code")).Select(g =>
        {
            var n = g.Count();
            var reached = g.Count(x => x.Lead.Reached);
            var toured = g.Count(x => x.Lead.Toured);
            var applied = g.Count(x => x.Lead.Applied);
            return new MarketingQualityRow(g.Key, n, reached, toured, applied, g.Sum(x => x.Lead.RepeatCount), R.Rate(reached, n), R.Rate(toured, n), R.Rate(applied, n), R.TooFew(n));
        }).OrderByDescending(x => x.Leads).ThenBy(x => x.Source, StringComparer.Ordinal).ToList();

        var feedback = rows.Feedback.Where(f => properties.ContainsKey(f.PropertyKey)).Select(f => new MarketingFeedbackItem(f.Id, properties[f.PropertyKey].Name, f.Source,
            DateOnly.FromDateTime(f.ReceivedOn), f.Rating, f.Theme, R.Themes.GetValueOrDefault(f.Theme, f.Theme), f.Comment, f.Reply, f.RepliedBy)).ToList();
        var themes = feedback.GroupBy(f => (f.Theme, f.ThemeLabel)).Select(g => new MarketingTheme(g.Key.Theme, g.Key.ThemeLabel, g.Count(), g.Count(x => x.Rating <= 2))).OrderByDescending(x => x.Count).ToList();

        var audiences = rows.Campaigns.Where(c => DateOnly.FromDateTime(c.EndDate) >= today).Select(c =>
        {
            var people = People(rows, c);
            return new MarketingAudience(c.Id, c.Code, people.Count, people.Count(x => !x.OptedIn), people.Count(x => x.OptedIn && !R.Eligible(true, x.Sent)), people.Count(x => R.Eligible(x.OptedIn, x.Sent)));
        }).ToList();
        var sends = rows.Sends.GroupBy(s => (s.CampaignKey, Day: DateOnly.FromDateTime(s.AtUtc))).Select(g => new MarketingSend(rows.Campaigns.First(c => c.CampaignKey == g.Key.CampaignKey).Code, g.Key.Day, g.Count()))
            .OrderByDescending(x => x.SentOn).ToList();

        var packs = rows.Packs.Where(p => InScope(p, properties.Keys)).Select(p => new MarketingPack(p.Id, DateOnly.FromDateTime(p.PeriodStart), DateOnly.FromDateTime(p.PeriodEnd), p.VersionNo, p.Status, p.CreatedBy, p.ApprovedBy,
            p.CreatedByKey == user.Id, JsonSerializer.Deserialize<MarketingPackContent>(p.Content, Json) ?? new MarketingPackContent([], 0m, 0, [], today))).ToList();

        return new MarketingWorkspace(today, rows.Properties.Select(p => new MarketingProperty(p.PropertyId, p.Name)).ToList(),
            R.Channels.Select(x => new MarketingChoice(x.Key, x.Value)).ToList(), R.Blocks.Select(x => new MarketingChoice(x.Key, x.Value)).ToList(),
            versions, listings, campaigns, unknown, landing, experiments, quality, R.Rate(sourced.Count(s => s.Campaign is not null), sourced.Count), feedback, themes, audiences, sends, PreferenceRule, packs, Note);
    }

    private sealed record Person(string Email, bool OptedIn, int Sent);

    /// <summary>The people with an enquiry at a campaign's property, with their marketing choice and how many promotional messages they had lately. Never leaves the server except as counts.</summary>
    private List<Person> People(MarketingRows rows, MktCampaignRow campaign)
    {
        var since = clock.UtcNow.AddDays(-P.PromoWindowDays);
        return rows.Leads.Where(l => l.PropertyKey == campaign.PropertyKey).GroupBy(l => l.Email, StringComparer.OrdinalIgnoreCase)
            .Select(g => new Person(g.Key, g.Any(x => x.OptedIn), rows.Sends.Count(s => s.AtUtc > since && string.Equals(s.Email, g.Key, StringComparison.OrdinalIgnoreCase)))).ToList();
    }

    private static bool InScope(MktPackRow pack, IEnumerable<long> mine)
    {
        var set = mine.ToHashSet();
        return pack.PropertyKeys.Split(',', StringSplitOptions.RemoveEmptyEntries).All(k => long.TryParse(k, out var key) && set.Contains(key));
    }

    public async Task<MarketingWorkspace> AddContentAsync(UserRecord user, LeasingContentRequest r, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var errors = R.CheckContent(r.Headline, r.Summary, r.WalkNote, r.VerifiedOn, clock.Today);
        var property = rows.Properties.FirstOrDefault(p => p.PropertyId == r.PropertyId);
        if (property is null) errors["propertyId"] = ["Choose one of your properties."];
        Stop(errors);
        var walk = string.IsNullOrWhiteSpace(r.WalkNote) ? null : r.WalkNote.Trim();
        var id = await store.AddContentAsync(user.Id, new NewContent(property!.PropertyKey, r.Headline!.Trim(), r.Summary!.Trim(), walk, r.VerifiedOn!.Value), clock.UtcNow, ct) ?? throw Changed();
        await Audit(user, "LEASING_CONTENT_DRAFT", id, new { property = r.PropertyId }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> ContentStepAsync(UserRecord user, Guid versionId, string step, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var v = rows.Versions.FirstOrDefault(x => x.Id == versionId) ?? throw ApiException.NotFound();
        if (step == "publish")
        {
            SecondPerson(v.OwnerKey, user);
            // The words may have aged while they waited.
            Stop(R.CheckContent(v.Headline, v.Summary, v.WalkNote, DateOnly.FromDateTime(v.VerifiedOn), clock.Today));
        }
        else if (step is not ("submit" or "retire")) throw ApiException.NotFound();
        if (!await store.ContentActionAsync(user.Id, versionId, step, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_CONTENT_" + step.ToUpperInvariant(), versionId, new { version = v.VersionNo }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> AddCampaignAsync(UserRecord user, LeasingCampaignRequest r, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var code = r.Code?.Trim().ToUpperInvariant();
        var errors = R.CheckCampaign(code, r.Name, r.Channel, r.StartDate, r.EndDate, r.Budget);
        var property = rows.Properties.FirstOrDefault(p => p.PropertyId == r.PropertyId);
        if (property is null) errors["propertyId"] = ["Choose one of your properties."];
        if (r.TermCode is not null && !LeasingLeadRules.IsTerm(r.TermCode)) errors["termCode"] = ["Choose a term from the list."];
        Stop(errors);
        var id = await store.AddCampaignAsync(user.Id, new NewCampaign(property!.PropertyKey, code!, r.Name!.Trim(), r.Channel!, r.TermCode, r.StartDate!.Value, r.EndDate!.Value, r.Budget!.Value), clock.UtcNow, ct)
            ?? throw ApiException.Conflict("That code is already used.");
        await Audit(user, "LEASING_CAMPAIGN", id, new { channel = r.Channel }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> MapSourceAsync(UserRecord user, LeasingSourceMapRequest r, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var code = R.NormalizeRawCode(r.Code);
        if (code is null || !Source(rows).Any(s => s.Campaign is null && string.Equals(s.Lead.Code, code, StringComparison.OrdinalIgnoreCase))) throw Field("code", "Choose a code from the unknown list.");
        var campaign = rows.Campaigns.FirstOrDefault(c => c.Id == r.CampaignId) ?? throw Field("campaignId", "Choose a campaign.");
        if (!await store.MapSourceAsync(user.Id, code, campaign.Id, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_SOURCE_MAP", campaign.Id, new { code }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> AddLandingAsync(UserRecord user, Guid campaignId, LeasingLandingRequest r, CancellationToken ct)
    {
        var campaign = (await RowsAsync(user, ct)).Campaigns.FirstOrDefault(c => c.Id == campaignId) ?? throw ApiException.NotFound();
        Stop(R.CheckLanding(r.HeroTitle, r.Blocks));
        var id = await store.AddLandingAsync(user.Id, campaign.CampaignKey, r.HeroTitle!.Trim(), string.Join(',', r.Blocks!), clock.UtcNow, ct) ?? throw Changed();
        await Audit(user, "LEASING_LANDING_DRAFT", id, new { campaign = campaign.Code }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> LandingStepAsync(UserRecord user, Guid pageId, string step, CancellationToken ct)
    {
        var page = (await RowsAsync(user, ct)).LandingPages.FirstOrDefault(l => l.Id == pageId) ?? throw ApiException.NotFound();
        if (step == "publish") SecondPerson(page.OwnerKey, user);
        else if (step is not ("submit" or "retire")) throw ApiException.NotFound();
        if (!await store.LandingActionAsync(user.Id, pageId, step, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_LANDING_" + step.ToUpperInvariant(), pageId, new { version = page.VersionNo }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> AddExperimentAsync(UserRecord user, Guid campaignId, LeasingExperimentRequest r, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var campaign = rows.Campaigns.FirstOrDefault(c => c.Id == campaignId) ?? throw ApiException.NotFound();
        Stop(R.CheckExperiment(r.Hypothesis, r.VariantTitle, r.StartDate, r.EndDate, r.MinimumViews, clock.Today));
        if (!rows.LandingPages.Any(l => l.CampaignKey == campaign.CampaignKey && l.Status == "PUBLISHED")) throw ApiException.Conflict("Publish a landing page for this campaign first.");
        var id = await store.AddExperimentAsync(user.Id, new NewExperiment(campaign.CampaignKey, r.Hypothesis!.Trim(), r.VariantTitle!.Trim(), r.StartDate!.Value, r.EndDate!.Value, r.MinimumViews!.Value), clock.UtcNow, ct) ?? throw Changed();
        await Audit(user, "LEASING_EXPERIMENT_DRAFT", id, new { campaign = campaign.Code }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> ExperimentStepAsync(UserRecord user, Guid experimentId, string step, CancellationToken ct)
    {
        var experiment = (await RowsAsync(user, ct)).Experiments.FirstOrDefault(e => e.Id == experimentId) ?? throw ApiException.NotFound();
        if (step == "start") SecondPerson(experiment.OwnerKey, user);
        else if (step != "end") throw ApiException.NotFound();
        if (!await store.ExperimentActionAsync(user.Id, experimentId, step, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_EXPERIMENT_" + step.ToUpperInvariant(), experimentId, new { }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> ReplyAsync(UserRecord user, Guid feedbackId, string? reply, CancellationToken ct)
    {
        var text = reply?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 500 || text.Contains('@') || R.HasPromise(text)) throw Field("reply", "Write a reply of up to 500 characters with no email address and no promise.");
        if (!await store.ReplyAsync(user.Id, feedbackId, text, clock.UtcNow, ct)) throw ApiException.NotFound();
        await Audit(user, "LEASING_FEEDBACK_REPLY", feedbackId, new { }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> SendAsync(UserRecord user, Guid campaignId, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var campaign = rows.Campaigns.FirstOrDefault(c => c.Id == campaignId) ?? throw ApiException.NotFound();
        if (DateOnly.FromDateTime(campaign.EndDate) < clock.Today) throw ApiException.Conflict("This campaign has ended.");
        if (!rows.LandingPages.Any(l => l.CampaignKey == campaign.CampaignKey && l.Status == "PUBLISHED")) throw ApiException.Conflict("Publish a landing page for this campaign first.");
        var eligible = People(rows, campaign).Where(x => R.Eligible(x.OptedIn, x.Sent)).Select(x => x.Email).ToList();
        if (eligible.Count == 0) throw ApiException.Conflict("Nobody can be sent this: no one has chosen marketing messages or has room under the limit.");
        await store.RecordSendAsync(campaign.CampaignKey, eligible, clock.UtcNow, ct);
        await Audit(user, "LEASING_PROMO_SEND_SIMULATED", campaignId, new { recipients = eligible.Count }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> DraftPackAsync(UserRecord user, LeasingPackRequest r, CancellationToken ct)
    {
        var today = clock.Today;
        if (r.PeriodStart is not { } from || r.PeriodEnd is not { } to || to < from || from > today || to.DayNumber - from.DayNumber > 366)
            throw Field("periodEnd", "Choose a period of up to a year that has started.");
        var rows = await RowsAsync(user, ct);
        if (rows.Properties.Count == 0) throw ApiException.NotFound();
        var sourced = Source(rows).Where(s => DateOnly.FromDateTime(s.Lead.CreatedAtUtc) is var day && day >= from && day <= to).ToList();
        var lines = rows.Campaigns.Where(c => DateOnly.FromDateTime(c.StartDate) <= to && DateOnly.FromDateTime(c.EndDate) >= from).Select(c =>
        {
            var spent = rows.Spend.Where(s => s.CampaignKey == c.CampaignKey && DateOnly.FromDateTime(s.Month) >= new DateOnly(from.Year, from.Month, 1) && DateOnly.FromDateTime(s.Month) <= to).Sum(s => s.Amount);
            var mine = sourced.Where(s => s.Campaign?.CampaignKey == c.CampaignKey).ToList();
            return new MarketingPackRow(c.Code, rows.Properties.First(p => p.PropertyKey == c.PropertyKey).Name, R.Channels.GetValueOrDefault(c.Channel, c.Channel), spent, mine.Count,
                mine.Count(x => x.Lead.Toured), mine.Count(x => x.Lead.Applied));
        }).ToList();
        var content = new MarketingPackContent(lines, lines.Where(x => x.Leads == 0).Sum(x => x.Spent), sourced.Count(s => s.Campaign is null),
        [
            "Spend: whole months from the simulated marketing source.",
            "Lead: an interest form made in the period that carried this campaign's code, or a code mapped to it.",
            "Toured: that person has an attended tour at the property. Applied: that person has sent an application there.",
            "Attribution is by the code on the first form only. It shows where a person came from, not why they chose.",
        ], today);
        var id = await store.AddPackAsync(user.Id, from, to, string.Join(',', rows.Properties.Select(p => p.PropertyKey).Order()), JsonSerializer.Serialize(content, Json), clock.UtcNow, ct);
        await Audit(user, "LEASING_PACK_DRAFT", id, new { from, to }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<MarketingWorkspace> PackStepAsync(UserRecord user, Guid packId, string step, CancellationToken ct)
    {
        var rows = await RowsAsync(user, ct);
        var pack = rows.Packs.FirstOrDefault(p => p.Id == packId && InScope(p, rows.Properties.Select(x => x.PropertyKey))) ?? throw ApiException.NotFound();
        if (step == "approve") SecondPerson(pack.CreatedByKey, user);
        else if (step != "submit") throw ApiException.NotFound();
        if (!await store.PackActionAsync(user.Id, packId, step, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_PACK_" + step.ToUpperInvariant(), packId, new { version = pack.VersionNo }, ct);
        return await WorkspaceAsync(user, ct);
    }

    public async Task<PublicLandingPage> LandingAsync(string code, CancellationToken ct)
    {
        var normal = R.NormalizeRawCode(code) ?? throw ApiException.NotFound();
        var view = await store.LandingAsync(normal, clock.Today, ct) ?? throw ApiException.NotFound("That page is not available.");
        var detail = await publicSite.DetailAsync(view.PropertyId, ct);
        var title = view.HeroTitle;
        string? variant = null;
        if (view.ExperimentKey is { } experiment)
        {
            var second = Random.Shared.Next(2) == 1;
            variant = second ? "B" : "A";
            if (second) title = view.VariantTitle!;
            await store.CountViewAsync(experiment, second, ct);
        }
        return new PublicLandingPage(view.CampaignCode, view.PropertyId, view.PropertyName, title, variant,
            view.Blocks.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(R.Blocks.ContainsKey).Select(b => new MarketingChoice(b, R.Blocks[b])).ToList(),
            view.Headline, view.Summary, view.WalkNote, detail.Amenities);
    }

    private static void SecondPerson(long ownerKey, UserRecord user)
    {
        if (!R.MayDecide(ownerKey, user.Id)) throw ApiException.Forbidden("Someone other than the author has to do this.");
    }

    private static void Stop(Dictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
    }

    private Task Audit(UserRecord user, string code, Guid id, object metadata, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LeasingMarketing", id, AuditOutcome.Success, metadata, ct);
    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
    private static ApiException Changed() => ApiException.Conflict("This changed while you were working. Reload and try again.");
}
