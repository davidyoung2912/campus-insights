using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Winston context, W2: the activity trail keeps only places the server knows and the person may open (docs/winston-context-plan.md).</summary>
public class WinstonTrailTests
{
    private static readonly IReadOnlySet<string> Everything = new HashSet<string>(WinstonPageCatalogue.All.SelectMany(p => p.Permissions));

    private static string FirstKey => WinstonPageCatalogue.All.First(p => p.Permissions.Length == 0 || p.Permissions.All(Everything.Contains)).Key;

    [Fact]
    public void Nothing_sent_is_an_empty_trail()
    {
        Assert.Empty(WinstonTrailRules.Check(null, Everything).Trail);
        Assert.Empty(WinstonTrailRules.Check([], Everything).Trail);
    }

    [Fact]
    public void Unknown_pages_are_dropped_and_unknown_sections_cleared()
    {
        var key = FirstKey;
        var (trail, problem) = WinstonTrailRules.Check([("not-a-page", null), (key, "no-such-section"), ("  ", null), (null, null)], Everything);
        Assert.Null(problem);
        Assert.Equal([new WinstonTrailEntry(key, null)], trail);
    }

    [Fact]
    public void A_page_the_person_may_not_open_is_dropped()
    {
        var guarded = WinstonPageCatalogue.All.First(p => p.Permissions.Length > 0);
        var (trail, _) = WinstonTrailRules.Check([(guarded.Key, null)], new HashSet<string>());
        Assert.Empty(trail);
    }

    [Fact]
    public void Repeats_are_dropped_and_only_the_last_five_are_kept()
    {
        var keys = WinstonPageCatalogue.All.Where(p => p.Permissions.All(Everything.Contains)).Select(p => p.Key).Take(8).ToList();
        var sent = keys.Select(k => ((string?)k, (string?)null)).ToList();
        sent.Insert(1, sent[0]);
        var (trail, _) = WinstonTrailRules.Check(sent.Take(WinstonTrailRules.MaxSent).ToList(), Everything);
        Assert.Equal(WinstonTrailRules.MaxEntries, trail.Count);
        Assert.Equal(keys.Skip(keys.Count - 5).ToList(), trail.Select(t => t.PageCode).ToList());
    }

    [Fact]
    public void Far_too_many_entries_is_refused()
    {
        var key = FirstKey;
        var (_, problem) = WinstonTrailRules.Check(Enumerable.Range(0, WinstonTrailRules.MaxSent + 1).Select(_ => ((string?)key, (string?)null)).ToList(), Everything);
        Assert.NotNull(problem);
    }

    [Fact]
    public void The_trail_is_worded_from_the_catalogue()
    {
        var page = WinstonPageCatalogue.All.First();
        Assert.Equal(page.Title, WinstonTrailRules.Describe([new WinstonTrailEntry(page.Key, null)]));
        Assert.Null(WinstonTrailRules.Describe([]));
        Assert.Null(WinstonTrailRules.Describe(null));
    }

    [Fact]
    public void A_place_just_visited_is_offered_after_the_others()
    {
        var pages = WinstonPageCatalogue.All.Where(p => !p.Route.Contains(':') && p.Permissions.All(Everything.Contains)).Take(2).ToList();
        var a = new WinstonLink("A", WinstonDestinations.Route(pages[0].Key, null, Everything)!, "PAGE");
        var b = new WinstonLink("B", WinstonDestinations.Route(pages[1].Key, null, Everything)!, "PAGE");
        var ordered = WinstonTrailRules.Prefer([a, b], [new WinstonTrailEntry(pages[0].Key, null)], Everything, null);
        Assert.Equal(["B", "A"], ordered.Select(l => l.Label).ToList());
        Assert.Equal(["A", "B"], WinstonTrailRules.Prefer([a, b], [], Everything, null).Select(l => l.Label).ToList());
    }
}
