using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 34).</summary>
public static class GrowthParameters
{
    public const decimal NearSupplyKm = 1.5m;
    /// <summary>A campaign that has spent this much with no tour is listed first.</summary>
    public const decimal NoTourSpend = 2000m;
    public const decimal ScoreDropPoints = 5m;
    public const int RecentMonths = 3;
    public const int EarlierMonths = 6;
}

/// <summary>Market, campaigns and resident experience (D7, D8). Scores are ratios of sums, never averages of averages.</summary>
public static class GrowthReviews
{
    public static decimal? Ratio(decimal numerator, decimal denominator, int places = 2) =>
        denominator > 0 ? Math.Round(numerator / denominator, places, MidpointRounding.AwayFromZero) : null;

    public static bool ScoreFell(decimal? recent, decimal? earlier) => recent is { } r && earlier is { } e && e - r >= GrowthParameters.ScoreDropPoints;

    private static decimal? Growth(decimal? now, decimal? then) => now is { } n && then is { } t ? SupplyReviews.Change(n, t) : null;

    public static BuiltReview Market(ReviewPage page, MarketFacts f)
    {
        var latestYear = f.Enrolment.Count == 0 ? 0 : f.Enrolment.Max(e => e.FallYear);
        var latest = f.Enrolment.Where(e => e.FallYear == latestYear).ToList();
        var prior = f.Enrolment.Where(e => e.FallYear == latestYear - 1).ToList();
        var coming = f.Supply.Where(s => s.StageCode != "DELIVERED").ToList();
        var near = f.Supply.Where(s => s.DistanceKm <= GrowthParameters.NearSupplyKm && s.DeliveryYear >= page.AsOf.Year).ToList();
        var enrolled = latest.Sum(e => e.Enrolment);

        page.Figure("enrolment", $"Enrolment, autumn {latestYear}", "COUNT", latest.Count == 0 ? null : enrolled);
        page.Figure("change", "Against the year before", "PERCENT", SupplyReviews.Change(enrolled, prior.Sum(e => e.Enrolment)));
        page.Figure("pipeline", "Beds not yet delivered", "BEDS", coming.Sum(s => s.Beds));
        page.Figure("near", "New beds near campus", "BEDS", near.Sum(s => s.Beds), $"Within {GrowthParameters.NearSupplyKm} km, delivering this year or later");

        page.Chart("LINE", "Enrolment by campus", "No enrolment figures.",
            [.. f.Enrolment.GroupBy(e => e.CampusName).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => ReviewPage.Series(g.Key, g.Key, "COUNT", g.OrderBy(e => e.FallYear).Select(e => (e.FallYear.ToString(CultureInfo.InvariantCulture), (decimal?)e.Enrolment))))]);
        page.Chart("BAR", "Purpose-built beds per 100 students", "No enrolment figures.",
            ReviewPage.Series("beds", "Beds per 100 students", "SCORE", latest.Select(e => (e.CampusName, Ratio(100m * e.MarketBeds, e.Enrolment, 1))).OrderByDescending(x => x.Item2)));
        page.Chart("BAR", "New beds by delivery year", "Nothing in the pipeline.",
            ReviewPage.Series("pipeline", "Beds", "BEDS", f.Supply.GroupBy(s => s.DeliveryYear).OrderBy(g => g.Key).Select(g => (g.Key.ToString(CultureInfo.InvariantCulture), (decimal?)g.Sum(s => s.Beds)))));

        page.Chart("BAR", "Rent growth: ours against the market around us", "No surveyed rents.",
            ReviewPage.Series("ours", "Our listed rent", "PERCENT", f.Rents.Select(r => (page.Name(r.PropertyCode), Growth(r.NextRate, r.CurrentRate)))),
            ReviewPage.Series("market", "Surveyed market", "PERCENT", f.Rents.Select(r => (page.Name(r.PropertyCode), Growth(r.MarketNow, r.MarketThen)))));
        page.Shape("TIMELINE", "New supply, from survey to delivery", "Nothing is on the way.", "BEDS",
            coming.OrderBy(s => s.DeliveryYear).ThenBy(s => s.DistanceKm).Take(25).Select(s =>
            {
                // Beds are taken to open for the autumn of the delivery year.
                var opens = new DateOnly(s.DeliveryYear, 8, 1);
                return new ChartPoint($"{s.SupplyName}, {s.CampusName}", s.Beds, Low: ReviewPage.Day(s.SourceDate < opens ? s.SourceDate : opens), High: ReviewPage.Day(opens));
            }));

        page.List("supply", "New supply", [("Project", "TEXT"), ("Campus", "TEXT"), ("Beds", "NUMBER"), ("Delivers", "TEXT"), ("Stage", "TEXT"), ("Km", "NUMBER"), ("Surveyed", "DATE"), ("Confidence", "TEXT")],
            f.Supply.OrderBy(s => s.DistanceKm).ThenBy(s => s.DeliveryYear).Select(s => new ReviewLine(s.PipelineCode,
                [s.SupplyName, s.CampusName, s.Beds, s.DeliveryYear.ToString(CultureInfo.InvariantCulture), ReviewCatalog.Words(s.StageCode), s.DistanceKm, s.SourceDate, ReviewCatalog.Words(s.ConfidenceCode)],
                $"{s.SupplyName}, {s.Beds} beds", page.Properties.FirstOrDefault(p => p.CampusName == s.CampusName)?.PropertyId, Actions: ["watch-supply", "assume-pace"])),
            "No new supply is recorded.");
        page.RecordList("watching", "Watching", ["SUPPLY_WATCH"], [], "Nothing is being watched.");
        page.RecordList("assumptions", "Forecast assumptions", ["SCENARIO_ASSUMPTION"], [("Pace change, points", "NUMBER", r => r.Amount)], "None recorded.",
            link: r => page.May(PermissionCodes.ForecastManage) && r.Amount is { } points ? new ReviewLink("Try as a scenario", "/analysis", points) : null);
        page.RecordList("surveys", "Rent surveys logged", ["RENT_SURVEY"], [("Rent a bed", "CURRENCY", r => r.Amount)], "None logged.");
        page.Command("log-survey");
        return page.Build("Enrolment, market beds and new supply are surveyed, dated figures for the campuses of your properties. They are not forecasts. A forecast assumption is a person's judgement, tried as a what-if; it changes no published forecast.");
    }

    public static BuiltReview Experience(ReviewPage page, ExperienceFacts f)
    {
        var month = new DateOnly(page.AsOf.Year, page.AsOf.Month, 1);
        var recentFrom = month.AddMonths(-GrowthParameters.RecentMonths);
        var earlierFrom = recentFrom.AddMonths(-GrowthParameters.EarlierMonths);
        var recent = f.Surveys.Where(s => s.MonthStartDate >= recentFrom && s.MonthStartDate < month).ToList();
        var spend = f.Campaigns.Sum(c => c.Spend);
        var leases = f.Campaigns.Sum(c => c.Leases);

        page.Figure("score", "Resident score, last 3 months", "SCORE", Ratio(recent.Sum(s => s.ScoreSum), recent.Sum(s => s.ResponseCount), 1), "Out of 100");
        page.Figure("spend", "Campaign spend", "CURRENCY", spend);
        page.Figure("cost", "Spend per campaign lease", "CURRENCY", Ratio(spend, leases, 0));
        page.Figure("moveouts", "Move-outs, 12 months", "COUNT", f.MoveOuts.Sum(m => m.MoveOuts));

        page.Chart("FUNNEL", "From impression to lease", "No campaigns.",
            ReviewPage.Series("funnel", "Count", "COUNT",
                [("Impressions", f.Campaigns.Sum(c => c.Impressions)), ("Clicks", f.Campaigns.Sum(c => c.Clicks)), ("Leads", f.Campaigns.Sum(c => c.Leads)),
                 ("Tours", f.Campaigns.Sum(c => c.Tours)), ("Applications", f.Campaigns.Sum(c => c.Applications)), ("Leases", leases)]));
        page.Chart("LINE", "Campaign spend per lease, by month", "No campaign results yet.",
            ReviewPage.Series("cost", "Spend per lease", "CURRENCY", f.Months.OrderBy(m => m.MonthStartDate)
                .Select(m => (m.MonthStartDate.ToString("MMM yy", CultureInfo.InvariantCulture), Ratio(m.Spend, m.Leases, 0)))));
        var renewals = f.Renewals.ToDictionary(r => r.PropertyCode);
        page.Chart("SCATTER", "Resident score against renewals, by property", "Needs surveys and matured renewal cohorts.", "Resident score, last 3 months", "Share of eligible beds renewed",
            new ChartSeries("renewal", "Properties", "PERCENT", recent.GroupBy(s => s.PropertyCode).Select(g =>
            {
                var score = Ratio(g.Sum(s => s.ScoreSum), g.Sum(s => s.ResponseCount), 1);
                var share = renewals.TryGetValue(g.Key, out var r) ? Ratio(r.RenewedBeds, r.EligibleBeds, 4) : null;
                return score is { } x && share is { } y ? new ChartPoint((double)x, (double)y, page.Name(g.Key)) : null;
            }).OfType<ChartPoint>().ToList()));
        page.Chart("LINE", "Resident score by month", "No survey responses.",
            ReviewPage.Series("score", "Score", "SCORE", f.Surveys.Where(s => s.MonthStartDate < month).GroupBy(s => s.MonthStartDate).OrderBy(g => g.Key)
                .Select(g => (g.Key.ToString("MMM yy", CultureInfo.InvariantCulture), Ratio(g.Sum(s => s.ScoreSum), g.Sum(s => s.ResponseCount), 1)))));
        page.Chart("PARETO", "Why residents leave", "No move-outs recorded.",
            ReviewPage.Series("reasons", "Move-outs", "COUNT", f.MoveOuts.OrderByDescending(m => m.MoveOuts).Select(m => (ReviewCatalog.Words(m.ReasonCode), (decimal?)m.MoveOuts))));

        page.List("campaigns", "Campaigns", [("Property", "TEXT"), ("Channel", "TEXT"), ("Budget", "CURRENCY"), ("Spent", "CURRENCY"), ("Tours", "NUMBER"), ("Leases", "NUMBER"), ("Per lease", "CURRENCY")],
            f.Campaigns.OrderByDescending(c => c.Tours == 0 && c.Spend >= GrowthParameters.NoTourSpend).ThenByDescending(c => Ratio(c.Spend, c.Leases, 0) ?? 0).Select(c => new ReviewLine(c.CampaignCode,
                [page.Name(c.PropertyCode), ReviewCatalog.Words(c.ChannelCode), c.Budget, c.Spend, c.Tours, c.Leases, Ratio(c.Spend, c.Leases, 0)],
                $"{ReviewCatalog.Words(c.ChannelCode)} campaign at {page.Name(c.PropertyCode)}", page.Property(c.PropertyCode)?.PropertyId, Actions: ["request-budget-move", "pause-campaign"])),
            "No campaigns.");

        var fallen = f.Surveys.GroupBy(s => s.PropertyCode).Select(g =>
        {
            var now = g.Where(s => s.MonthStartDate >= recentFrom && s.MonthStartDate < month).ToList();
            var then = g.Where(s => s.MonthStartDate >= earlierFrom && s.MonthStartDate < recentFrom).ToList();
            return (Code: g.Key, Now: Ratio(now.Sum(s => s.ScoreSum), now.Sum(s => s.ResponseCount), 1), Then: Ratio(then.Sum(s => s.ScoreSum), then.Sum(s => s.ResponseCount), 1),
                Service: Ratio(now.Sum(s => s.ServiceRatingSum), now.Sum(s => s.ServiceRatingCount), 1));
        }).Where(x => ScoreFell(x.Now, x.Then)).OrderByDescending(x => x.Then - x.Now).ToList();
        page.List("scores", "Scores that fell", [("Property", "TEXT"), ("Last 3 months", "NUMBER"), ("6 months before", "NUMBER"), ("Service rating of 5", "NUMBER")],
            fallen.Select(x => new ReviewLine($"REC-{x.Code}", [page.Name(x.Code), x.Now, x.Then, x.Service], $"Resident score at {page.Name(x.Code)}", page.Property(x.Code)?.PropertyId, Actions: ["start-recovery"])),
            "No property's score has fallen by 5 points or more.");

        page.List("events", "Events in the last year", [("Event", "TEXT"), ("Property", "TEXT"), ("Date", "DATE"), ("Attended", "NUMBER"), ("Leads", "NUMBER")],
            f.Events.OrderByDescending(e => e.EventDate).Select(e => new ReviewLine(e.EventCode,
                [ReviewCatalog.Words(e.EventTypeCode), page.Name(e.PropertyCode), e.EventDate, e.Attendees, e.Leads], e.EventCode)),
            "No events recorded.");
        page.RecordList("plans", "Campaign plans", ["CAMPAIGN_PLAN"],
            [("Channel", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? "")), ("Budget", "CURRENCY", r => r.Amount), ("Starts", "DATE", r => r.TargetDate)], "No campaigns planned.");
        page.Command("plan-campaign");
        page.RecordList("moves", "Budget changes", ["BUDGET_MOVE"], [("New budget", "CURRENCY", r => r.Amount)], "None asked for.");
        page.RecordList("paused", "Paused campaigns", ["CAMPAIGN_PAUSE"], [], "None paused.");
        page.RecordList("recovery", "Recovery plans", ["RECOVERY_PLAN"], [("Check on", "DATE", r => r.TargetDate)], "No plans.");
        return page.Build("Campaign figures are as the channel reports them and are not matched to individual leases. Survey results are counts and sums only, with no comments or names.");
    }
}
