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
        _ => null,
    };

    /// <summary>Property names by code, for the properties the person may see.</summary>
    private async Task<Func<string, string>> NamesAsync(ReviewScope scope, CancellationToken ct)
    {
        var names = (await reviews.PropertiesAsync(scope, ct)).ToDictionary(p => p.PropertyCode, p => p.PropertyName, StringComparer.Ordinal);
        return code => names.GetValueOrDefault(code) ?? code;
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
