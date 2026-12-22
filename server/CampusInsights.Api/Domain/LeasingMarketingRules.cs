using System.Globalization;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>Starting values for the marketing manager's pages (LSG16). All are UNTUNED and listed in docs/kpi-fixtures.md section 74.</summary>
public static class LeasingMarketingParameters
{
    /// <summary>Listing words older than this cannot be published and count as a quality issue.</summary>
    public const int VerifiedWithinDays = 90;
    public const decimal OverPacingFactor = 1.15m;
    public const decimal UnderPacingFactor = 0.85m;
    /// <summary>Below this many leads a source's rates are shown as too few to compare.</summary>
    public const int MinimumLeadsToCompare = 10;
    public const int PromoCap = 2;
    public const int PromoWindowDays = 30;
    public const int MinimumViewsFloor = 100;
    public const int MaxExperimentDays = 90;
    public const int MaxCampaignDays = 400;
    public const decimal MaxBudget = 1_000_000m;
}

public sealed record MarketingIssue(string Code, string Text, bool Blocks);

/// <summary>
/// The marketing manager's rules, pure: no database, no clock. Words a visitor reads make no promise, a price never comes from an experiment, a second person approves, and a promotional
/// message needs marketing consent and room under the frequency limit.
/// </summary>
public static class LeasingMarketingRules
{
    public static readonly IReadOnlyDictionary<string, string> Channels = new Dictionary<string, string>
    {
        ["PAID"] = "Paid", ["ORGANIC"] = "Organic", ["REFERRAL"] = "Referral", ["UNIVERSITY"] = "University", ["EMAIL"] = "Email",
    };

    public static readonly IReadOnlyDictionary<string, string> Blocks = new Dictionary<string, string>
    {
        ["HIGHLIGHTS"] = "About the property", ["AMENITIES"] = "Amenities", ["WALK"] = "Getting to campus", ["TOUR"] = "Book a tour", ["ASK"] = "Ask a question",
    };

    public static readonly IReadOnlyDictionary<string, string> Themes = new Dictionary<string, string>
    {
        ["TOURS"] = "Tours", ["RESPONSE"] = "Response time", ["LISTING"] = "Listing information", ["PRICE"] = "Price and fees", ["APPLICATION"] = "Applying", ["PROPERTY"] = "The property",
    };

    private static readonly Regex CodePattern = new("^[A-Z0-9][A-Z0-9_-]{2,39}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex RawCodePattern = new("^[A-Za-z0-9_-]{1,40}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>The campaign code a visitor arrived with, upper-cased; null when it is absent or not a plain code, and then nothing is kept.</summary>
    public static string? NormalizeRawCode(string? raw) => raw is not null && RawCodePattern.IsMatch(raw.Trim()) ? raw.Trim().ToUpperInvariant() : null;

    public static bool HasPromise(string? text) => text is not null && LeasingAnswerRules.PromiseWords.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));

    private static bool Plain(string? text, int max) =>
        !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= max && !text.Any(char.IsControl) && !text.Contains("http", StringComparison.OrdinalIgnoreCase) && !text.Contains('<');

    public static Dictionary<string, string[]> CheckContent(string? headline, string? summary, string? walkNote, DateOnly? verifiedOn, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (!Plain(headline, 120) || HasPromise(headline)) errors["headline"] = ["Write a headline of up to 120 plain characters with no link and no promise."];
        if (!Plain(summary, 600) || HasPromise(summary)) errors["summary"] = ["Write a description of up to 600 plain characters with no link and no promise."];
        if (!string.IsNullOrWhiteSpace(walkNote) && (!Plain(walkNote, 200) || HasPromise(walkNote))) errors["walkNote"] = ["Keep the walking note to 200 plain characters with no link and no promise."];
        if (verifiedOn is not { } v || v > today || !Current(v, today))
            errors["verifiedOn"] = [$"Give the day you checked these words, within the last {LeasingMarketingParameters.VerifiedWithinDays} days."];
        return errors;
    }

    public static bool Current(DateOnly verifiedOn, DateOnly today) => today.DayNumber - verifiedOn.DayNumber <= LeasingMarketingParameters.VerifiedWithinDays;

    /// <summary>A landing page title or experiment title: short, with no figure, money sign or promise, so no price or term is ever tested.</summary>
    public static bool TitleAllowed(string? title) => Plain(title, 100) && !title!.Any(c => char.IsDigit(c) || c is '$' or '%') && !HasPromise(title);

    public static Dictionary<string, string[]> CheckLanding(string? heroTitle, IReadOnlyList<string>? blocks)
    {
        var errors = new Dictionary<string, string[]>();
        if (!TitleAllowed(heroTitle)) errors["heroTitle"] = ["Write a title of up to 100 characters with no figures, prices or promises."];
        if (blocks is null || blocks.Count == 0 || blocks.Any(b => !Blocks.ContainsKey(b)) || blocks.Distinct().Count() != blocks.Count) errors["blocks"] = ["Choose at least one block, each once."];
        return errors;
    }

    public static Dictionary<string, string[]> CheckCampaign(string? code, string? name, string? channel, DateOnly? start, DateOnly? end, decimal? budget)
    {
        var errors = new Dictionary<string, string[]>();
        if (code is null || !CodePattern.IsMatch(code)) errors["code"] = ["Use 3 to 40 capital letters, numbers, dashes or underscores."];
        if (!Plain(name, 100)) errors["name"] = ["Name the campaign in up to 100 characters."];
        if (channel is null || !Channels.ContainsKey(channel)) errors["channel"] = ["Choose a channel."];
        if (start is null) errors["startDate"] = ["Choose a start date."];
        if (end is null || (start is { } s && (end < s || end.Value.DayNumber - s.DayNumber > LeasingMarketingParameters.MaxCampaignDays)))
            errors["endDate"] = [$"Choose an end on or after the start, within {LeasingMarketingParameters.MaxCampaignDays} days."];
        if (budget is not (>= 0m and <= LeasingMarketingParameters.MaxBudget)) errors["budget"] = ["Enter a planned budget of zero or more."];
        return errors;
    }

    public static Dictionary<string, string[]> CheckExperiment(string? hypothesis, string? variantTitle, DateOnly? start, DateOnly? end, int? minimumViews, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (!Plain(hypothesis, 200)) errors["hypothesis"] = ["Say what you expect, in up to 200 characters."];
        if (!TitleAllowed(variantTitle)) errors["variantTitle"] = ["Write a title of up to 100 characters with no figures, prices or promises."];
        if (start is null || start < today) errors["startDate"] = ["Start today or later."];
        if (end is null || (start is { } s && (end <= s || end.Value.DayNumber - s.DayNumber > LeasingMarketingParameters.MaxExperimentDays)))
            errors["endDate"] = [$"End after the start, within {LeasingMarketingParameters.MaxExperimentDays} days."];
        if (minimumViews is null || minimumViews < LeasingMarketingParameters.MinimumViewsFloor || minimumViews > 100_000)
            errors["minimumViews"] = [$"Ask for at least {LeasingMarketingParameters.MinimumViewsFloor} views of each title."];
        return errors;
    }

    /// <summary>What an experiment can say: counts only, and "too few" until both titles reach the number chosen in advance.</summary>
    public static string ExperimentNote(int viewsA, int viewsB, int minimum) =>
        viewsA < minimum || viewsB < minimum
            ? string.Create(CultureInfo.InvariantCulture, $"Too few views to compare: each title needs {minimum}.")
            : "Both titles reached the views chosen in advance. A difference in leads can still be chance.";

    public static IReadOnlyList<MarketingIssue> ListingIssues(bool published, DateOnly? verifiedOn, string? walkNote, int amenities, IReadOnlyCollection<string> factTopics, int plans, int plansWithOffer, int openCampaigns, DateOnly today)
    {
        var issues = new List<MarketingIssue>();
        if (!published) issues.Add(new("NOT_PUBLISHED", openCampaigns > 0 ? "The listing is not published but a campaign points at it." : "The listing is not published.", openCampaigns > 0));
        if (verifiedOn is not { } v || !Current(v, today)) issues.Add(new("STALE", $"The words were not checked in the last {LeasingMarketingParameters.VerifiedWithinDays} days.", true));
        if (string.IsNullOrWhiteSpace(walkNote)) issues.Add(new("NO_WALK_NOTE", "There is no note on getting to campus.", false));
        if (amenities == 0) issues.Add(new("NO_AMENITIES", "No amenity is listed.", false));
        foreach (var (topic, word) in new[] { ("FEE", "fee"), ("DEPOSIT", "deposit"), ("UTILITY", "utilities"), ("PETS", "pet"), ("ACCESSIBILITY", "accessibility") })
            if (!factTopics.Contains(topic)) issues.Add(new("NO_" + topic, $"There is no published {word} information.", topic is "FEE" or "DEPOSIT"));
        if (plansWithOffer < plans) issues.Add(new("PLAN_WITHOUT_TERMS", $"{plans - plansWithOffer} floor plans have no room type and lease length.", false));
        return issues;
    }

    /// <summary>The part of the budget planned by today, spread evenly over the campaign's days.</summary>
    public static decimal PlannedToDate(decimal budget, DateOnly start, DateOnly end, DateOnly today)
    {
        if (today < start) return 0m;
        var days = end.DayNumber - start.DayNumber + 1;
        var elapsed = Math.Min(days, today.DayNumber - start.DayNumber + 1);
        return Math.Round(budget * elapsed / days, 2);
    }

    /// <summary>Spend is loaded by whole months, so it is compared with the plan to the end of the last loaded month; with no month loaded there is no pace.</summary>
    public static string Pacing(decimal budget, DateOnly start, DateOnly end, DateOnly? lastLoadedMonth, decimal spent)
    {
        if (lastLoadedMonth is not { } month) return "NO_DATA";
        var planned = PlannedToDate(budget, start, end, month.AddMonths(1).AddDays(-1));
        if (planned <= 0m) return spent > 0m ? "OVER" : "ON";
        return spent > planned * LeasingMarketingParameters.OverPacingFactor ? "OVER" : spent < planned * LeasingMarketingParameters.UnderPacingFactor ? "UNDER" : "ON";
    }

    /// <summary>Finished months of the campaign that have no spend row.</summary>
    public static int MissingMonths(DateOnly start, DateOnly end, IReadOnlyCollection<DateOnly> loaded, DateOnly today)
    {
        var missing = 0;
        for (var month = new DateOnly(start.Year, start.Month, 1); month <= end && month.AddMonths(1) <= today; month = month.AddMonths(1))
            if (!loaded.Contains(month)) missing++;
        return missing;
    }

    /// <summary>A rate as a percentage of counts, or null when there is nothing to divide by (never zero).</summary>
    public static decimal? Rate(int part, int whole) => whole > 0 ? Math.Round(100m * part / whole, 1) : null;

    public static bool TooFew(int leads) => leads < LeasingMarketingParameters.MinimumLeadsToCompare;

    public static bool Eligible(bool marketingConsent, int sentInWindow) => marketingConsent && sentInWindow < LeasingMarketingParameters.PromoCap;

    /// <summary>Nobody decides on their own work.</summary>
    public static bool MayDecide(long ownerUserKey, long userKey) => ownerUserKey != userKey;
}
