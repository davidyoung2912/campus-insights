using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Winston navigation (plan: docs/winston-navigation-plan.md): the destination registry builds every route, filters by permission and never lets the model or the client make one.</summary>
public class WinstonDestinationTests
{
    private static IReadOnlySet<string> Perms(params string[] p) => new HashSet<string>(p);
    private static readonly IReadOnlySet<string> Nothing = Perms();
    private static readonly IReadOnlySet<string> Finance = Perms(PermissionCodes.FinanceRead, PermissionCodes.PortfolioRead);

    [Fact]
    public void Every_destination_names_a_known_page_and_has_a_unique_code()
    {
        foreach (var d in WinstonDestinations.All) Assert.True(WinstonPageCatalogue.TryGet(d.PageKey, out _), d.Code);
        Assert.Equal(WinstonDestinations.All.Count, WinstonDestinations.All.Select(d => d.Code).Distinct().Count());
        Assert.All(WinstonDestinations.All, d => Assert.Matches("^[a-z0-9-]+$", d.SectionId ?? ""));
    }

    [Fact]
    public void A_route_is_built_only_with_the_permissions_of_its_page()
    {
        Assert.Equal("/finance#sect-finance-receivables", WinstonDestinations.Route("finance", "receivables", Finance));
        Assert.Null(WinstonDestinations.Route("finance", "receivables", Nothing));
        Assert.Null(WinstonDestinations.Route("finance", "nope", Finance));
        Assert.Null(WinstonDestinations.Route("nope", null, Finance));
    }

    [Fact]
    public void A_page_that_needs_an_id_gets_a_route_only_from_a_public_id_or_a_registry_code()
    {
        var id = Guid.NewGuid();
        Assert.Null(WinstonDestinations.Route("property", "pace", Finance));
        Assert.Equal($"/performance/properties/{id:D}#sect-property-pace", WinstonDestinations.Route("property", "pace", Finance, id));
        Assert.Equal("/kpi/OCC-001", WinstonDestinations.Route("kpi", null, Nothing, null, "OCC-001"));
        Assert.Null(WinstonDestinations.Route("kpi", null, Nothing, null, "../admin"));
        Assert.Null(WinstonDestinations.Route("kpi", null, Nothing, null, "occ-001"));
    }

    [Fact]
    public void Every_openable_route_is_a_plain_path_with_at_most_one_section_fragment()
    {
        var all = Perms(WinstonPageCatalogue.Keys.SelectMany(k => { WinstonPageCatalogue.TryGet(k, out var p); return p!.Permissions; }).ToArray());
        Assert.All(WinstonDestinations.Openable(all), x => Assert.Matches(new Regex("^/[a-z0-9/-]*(#sect-[a-z0-9-]+)?$"), x.Route));
    }

    [Fact]
    public void Markers_the_model_writes_become_labels_and_links_and_unknown_or_unpermitted_ones_vanish()
    {
        var (text, links) = WinstonDestinations.Resolve("FACT: Check [[go:finance/receivables]] and [[go:finance/made-up]] and [[go:data-health/quality]].", Finance);
        Assert.Contains("Finance › Receivables and cash", text);
        Assert.DoesNotContain("[[", text);
        var one = Assert.Single(links);
        Assert.Equal("/finance#sect-finance-receivables", one.Route);
    }

    [Theory]
    [InlineData("[[go:/finance]]")]
    [InlineData("[[go:finance/receivables#x]]")]
    [InlineData("[[go:../admin]]")]
    [InlineData("[[go:https://example.com]]")]
    [InlineData("[[go:finance/receivables?token=1]]")]
    public void A_marker_that_tries_to_carry_a_route_gives_no_link(string text)
    {
        var (_, links) = WinstonDestinations.Resolve(text, Finance);
        Assert.Empty(links);
    }

    [Fact]
    public void Links_are_capped_and_deduplicated()
    {
        var many = string.Concat(WinstonDestinations.All.Where(d => d.PageKey == "finance").Select(d => $"[[go:{d.Code}]] ")) + "[[go:finance/overview]]";
        var (_, links) = WinstonDestinations.Resolve(many, Finance);
        Assert.True(links.Count <= WinstonDestinations.MaxLinks);
        Assert.Equal(links.Count, links.Select(l => l.Route).Distinct().Count());
    }

    [Theory]
    [InlineData("Take me to receivables", "/finance#sect-finance-receivables")]
    [InlineData("go to the watchlist", "/asset#sect-asset-watchlist")]
    [InlineData("Where do I find variance?", "/finance#sect-finance-variance")]
    public void A_navigation_request_finds_the_section_it_names(string question, string expected)
    {
        var links = WinstonDestinations.Match(question, Finance);
        Assert.Contains(links, l => l.Route == expected);
    }

    [Fact]
    public void A_question_about_a_figure_is_not_a_navigation_request()
    {
        Assert.Empty(WinstonDestinations.Match("What is receivables aging?", Finance));
        Assert.Empty(WinstonDestinations.Match("Take me to receivables", Nothing));
    }

    [Fact]
    public void Only_a_section_the_page_has_is_accepted_as_in_view()
    {
        Assert.True(WinstonDestinations.HasSection("finance", "variance"));
        Assert.False(WinstonDestinations.HasSection("finance", "datasets"));
        Assert.False(WinstonDestinations.HasSection("finance", null));
    }
}
