using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The leasing, resident and market review tools. Each reads its review's own records, as the person, with the same property check as the review.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? ReviewDeskTool(string code, long userKey, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "where-first" => DeskAsync(userKey, scope, async r => ToolCalculators.WhereFirst(await ReviewItemsAsync(r, permissions, ct), r.AsOf), ct),
        "review-queue" => DeskAsync(userKey, scope, async r => ToolCalculators.ReviewQueue(await ReviewItemsAsync(r, permissions, ct), r.AsOf), ct),
        "reply-cover" => DeskAsync(userKey, scope, async r => ToolCalculators.ReplyCover((await reviews.LeadsAsync(r, ct)).Hours, inputs), ct),
        "lost-reasons" => DeskAsync(userKey, scope, async r => ToolCalculators.LostReasons((await reviews.LeadsAsync(r, ct)).Losses), ct),
        "signed-per-100" => DeskAsync(userKey, scope, async r => ToolCalculators.SignedPerHundred((await reviews.LeadsAsync(r, ct)).Cohorts, await NamesAsync(r, ct)), ct),
        "offer-breakeven" => DeskAsync(userKey, scope, async r => ToolCalculators.OfferBreakeven((await reviews.RenewalsAsync(r, ct)).Leases, await NamesAsync(r, ct), inputs, choices), ct),
        "offer-ladder" => DeskAsync(userKey, scope, async r => ToolCalculators.OfferLadder((await reviews.RenewalsAsync(r, ct)).Leases, r.AsOf), ct),
        "acceptance-needed" => DeskAsync(userKey, scope, async r => ToolCalculators.AcceptanceNeeded((await reviews.RenewalsAsync(r, ct)).Leases, r.AsOf, inputs), ct),
        "stay-quote" => DeskAsync(userKey, scope, async r => ToolCalculators.StayQuote((await reviews.ShortStaysAsync(r, ct)).Stays, r.AsOf, await NamesAsync(r, ct), choices), ct),
        "stay-overlap" => DeskAsync(userKey, scope, async r => ToolCalculators.StayOverlap((await reviews.ShortStaysAsync(r, ct)).Stays, r.AsOf, await NamesAsync(r, ct)), ct),
        "slowest-check" => DeskAsync(userKey, scope, async r => ToolCalculators.SlowestCheck((await reviews.ScreeningAsync(r, ct)).Checks, r.AsOf), ct),
        "document-request" => DeskAsync(userKey, scope, async r => ToolCalculators.DocumentRequest((await reviews.ScreeningAsync(r, ct)).Checks, await NamesAsync(r, ct), choices), ct),
        "empty-week" => DeskAsync(userKey, scope, async r => ToolCalculators.EmptyWeek((await reviews.ChangesAsync(r, ct)).Leases, await NamesAsync(r, ct), choices), ct),
        "no-show-window" => DeskAsync(userKey, scope, async r => ToolCalculators.NoShowWindow((await reviews.ChangesAsync(r, ct)).Leases, r.AsOf), ct),
        "waiver-cost" => DeskAsync(userKey, scope, async r => ToolCalculators.WaiverCost((await reviews.ChangesAsync(r, ct)).Leases, await NamesAsync(r, ct), inputs, choices), ct),
        "rent-gap" => DeskAsync(userKey, scope, async r => ToolCalculators.RentGap((await reviews.MarketAsync(r, ct)).Rents, await NamesAsync(r, ct)), ct),
        "supply-deliveries" => DeskAsync(userKey, scope, async r => ToolCalculators.SupplyDeliveries((await reviews.MarketAsync(r, ct)).Supply, r.AsOf), ct),
        "supply-share" => DeskAsync(userKey, scope, async r =>
        {
            var market = await reviews.MarketAsync(r, ct);
            return ToolCalculators.SupplyShare(market.Supply, market.Enrolment, r.AsOf);
        }, ct),
        "campaign-cost" => DeskAsync(userKey, scope, async r => ToolCalculators.CampaignCost((await reviews.ExperienceAsync(r, ct)).Campaigns), ct),
        "event-leads" => DeskAsync(userKey, scope, async r => ToolCalculators.EventLeads((await reviews.ExperienceAsync(r, ct)).Events), ct),
        "moveout-rent" => DeskAsync(userKey, scope, async r => ToolCalculators.MoveOutRent((await reviews.ExperienceAsync(r, ct)).MoveOuts, (await reviews.MarketAsync(r, ct)).Rents, inputs), ct),
        "stars-needed" => DeskAsync(userKey, scope, async r => ToolCalculators.StarsNeeded((await reviews.ReputationAsync(r, ct)).Reviews, inputs), ct),
        "reply-workload" => DeskAsync(userKey, scope, async r => ToolCalculators.ReplyWorkload((await reviews.ReputationAsync(r, ct)).Reviews, r.AsOf, inputs), ct),
        "response-skeleton" => DeskAsync(userKey, scope, async r => ToolCalculators.ResponseSkeleton((await reviews.ReputationAsync(r, ct)).Reviews, await NamesAsync(r, ct), choices), ct),
        "rule-beds" => DeskAsync(userKey, scope, async r =>
        {
            var f = await reviews.CampusSignalAsync(r, ct);
            return ToolCalculators.RuleBeds(f.Rules, f.Beds, choices);
        }, ct),
        "event-cover" => DeskAsync(userKey, scope, async r => ToolCalculators.EventCover((await reviews.CampusSignalAsync(r, ct)).Events, r.AsOf, choices), ct),
        "deposit-lag" => DeskAsync(userKey, scope, async r => ToolCalculators.DepositLag((await reviews.CampusSignalAsync(r, ct)).Signals), ct),
        "fee-disclosure" => DeskAsync(userKey, scope, async r =>
        {
            var f = await reviews.FeeAsync(r, ct);
            return ToolCalculators.FeeDisclosure(f.Checks, f.Fees, await NamesAsync(r, ct), choices);
        }, ct),
        "retire-fee" => DeskAsync(userKey, scope, async r => ToolCalculators.RetireFee((await reviews.FeeAsync(r, ct)).Fees, await NamesAsync(r, ct), choices), ct),
        "arrival-cover" => DeskAsync(userKey, scope, async r => ToolCalculators.ArrivalCover((await reviews.RequestAsync(r, ct)).Requests, r.AsOf, inputs), ct),
        "clear-down" => DeskAsync(userKey, scope, async r => ToolCalculators.ClearDown((await reviews.RequestAsync(r, ct)).Requests, r.AsOf, inputs), ct),
        "topic-usual" => DeskAsync(userKey, scope, async r => ToolCalculators.TopicUsual((await reviews.RequestAsync(r, ct)).Requests, r.AsOf), ct),
        "attendee-cost" => DeskAsync(userKey, scope, async r => ToolCalculators.AttendeeCost((await reviews.ProgrammeAsync(r, ct)).Events, r.AsOf), ct),
        "gap-months" => DeskAsync(userKey, scope, async r => ToolCalculators.GapMonths((await reviews.ProgrammeAsync(r, ct)).Events, r.AsOf, await NamesAsync(r, ct)), ct),
        "turnout-renewal" => DeskAsync(userKey, scope, async r =>
        {
            var f = await reviews.ProgrammeAsync(r, ct);
            return ToolCalculators.TurnoutRenewal(f.Events, f.Renewals, r.AsOf, await NamesAsync(r, ct));
        }, ct),
        "spare-slots" => DeskAsync(userKey, scope, async r => ToolCalculators.SpareSlots((await reviews.MoveDaysAsync(r, ct)).Slots, r.AsOf, await NamesAsync(r, ct)), ct),
        "slots-needed" => DeskAsync(userKey, scope, async r => ToolCalculators.SlotsNeeded((await reviews.MoveDaysAsync(r, ct)).Slots, r.AsOf, await NamesAsync(r, ct), inputs), ct),
        "units-needed" => DeskAsync(userKey, scope, async r => ToolCalculators.UnitsNeeded(await reviews.AssignmentsAsync(r, ct), await NamesAsync(r, ct)), ct),
        "who-fits" => DeskAsync(userKey, scope, async r => ToolCalculators.WhoFits(await reviews.AssignmentsAsync(r, ct), await NamesAsync(r, ct), choices), ct),
        "statement-preview" => DeskAsync(userKey, scope, async r => ToolCalculators.StatementPreview((await reviews.DepositsAsync(r, ct)).Deposits, r.AsOf, await NamesAsync(r, ct), choices), ct),
        "deduction-mix" => DeskAsync(userKey, scope, async r => ToolCalculators.DeductionMix((await reviews.DepositsAsync(r, ct)).Deductions), ct),
        "accommodation-clock" => DeskAsync(userKey, scope, async r => ToolCalculators.AccommodationClock((await reviews.AccommodationAsync(r, ct)).Requests, r.AsOf), ct),
        "accommodation-load" => DeskAsync(userKey, scope, async r => ToolCalculators.AccommodationLoad((await reviews.AccommodationAsync(r, ct)).Requests, r.AsOf), ct),
        "repeat-rate" => DeskAsync(userKey, scope, async r => ToolCalculators.RepeatRate((await reviews.ConductAsync(r, ct)).Cases, await NamesAsync(r, ct)), ct),
        "followup-week" => DeskAsync(userKey, scope, async r => ToolCalculators.FollowUpWeek((await reviews.ConductAsync(r, ct)).Cases, r.AsOf, await NamesAsync(r, ct)), ct),
        "work-plan" => DeskAsync(userKey, scope, async r => ToolCalculators.WorkPlan(await FindingsAsync(r, permissions, ct), await NamesAsync(r, ct)), ct),
        "findings-pace" => DeskAsync(userKey, scope, async r => ToolCalculators.FindingsPace(await FindingsAsync(r, permissions, ct), inputs), ct),
        "property-findings" => DeskAsync(userKey, scope, async r =>
        {
            // Every property is read so any can be chosen; the page's one is only the starting choice.
            var all = r with { PropertyId = null };
            return ToolCalculators.PropertyFindings(await FindingsAsync(all, permissions, ct), await reviews.PropertiesAsync(all, ct), choices, r.PropertyId);
        }, ct),
        "benchmark-gap" => BenchmarkToolAsync(userKey, permissions, scope, choices, ToolCalculators.BenchmarkGap, ct),
        "rank-why" => BenchmarkToolAsync(userKey, permissions, scope, choices, ToolCalculators.RankWhy, ct),
        "peer-pick" => BenchmarkToolAsync(userKey, permissions, scope, choices, ToolCalculators.PeerPick, ct),
        _ => null,
    };

    /// <summary>Property names by code, for the properties the person may see.</summary>
    private async Task<Func<string, string>> NamesAsync(ReviewScope scope, CancellationToken ct)
    {
        var names = (await reviews.PropertiesAsync(scope, ct)).ToDictionary(p => p.PropertyCode, p => p.PropertyName, StringComparer.Ordinal);
        return code => names.GetValueOrDefault(code) ?? code;
    }

    /// <summary>The findings on the opportunity board the person may read, gathered exactly as the board gathers them.</summary>
    private async Task<IReadOnlyList<Opportunity>> FindingsAsync(ReviewScope scope, IReadOnlySet<string> permissions, CancellationToken ct) =>
        OpportunityReviews.Find(await ReviewService.OpportunitySourcesAsync(reviews, scope, permissions, ct), scope.AsOf, await NamesAsync(scope, ct));

    private delegate ToolResultData BenchmarkTool(IReadOnlyList<BenchmarkRow> rows, BenchmarkMeasure measure, IReadOnlyList<ReviewPropertyRow> properties,
        IReadOnlyDictionary<string, string> choices, Guid? pageProperty);

    /// <summary>A measure needs its own permission, as on the benchmark page, and every property in scope is compared.</summary>
    private Task<ToolRun> BenchmarkToolAsync(long userKey, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, string> choices, BenchmarkTool tool, CancellationToken ct)
    {
        var measure = !choices.TryGetValue("measure", out var code) ? BenchmarkReviews.Measures[0] : BenchmarkReviews.Measures.FirstOrDefault(m => m.Code == code) ?? throw ApiException.NotFound();
        if (!permissions.Contains(measure.Permission)) throw ApiException.Forbidden();
        return DeskAsync(userKey, scope, async r =>
        {
            var all = r with { PropertyId = null };
            return tool(await reviews.BenchmarkAsync(all, measure.Code, ct), measure, await reviews.PropertiesAsync(all, ct), choices, r.PropertyId);
        }, ct);
    }

    /// <summary>The records of every review the person may read, and of no other.</summary>
    private async Task<IReadOnlyList<ReviewItem>> ReviewItemsAsync(ReviewScope scope, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        var items = new List<ReviewItem>();
        foreach (var review in ReviewCatalog.All.Where(x => permissions.Contains(x.ReadPermission)))
            items.AddRange((await reviews.RecordsAsync(scope, review.Code, ct)).Select(row => new ReviewItem(review.Title, row)));
        return items;
    }
}
