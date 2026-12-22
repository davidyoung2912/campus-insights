using System.Text.Json;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Commands, shortcuts, modals and previews (collaboration SL4): what is read from Slack and what goes back.</summary>
public sealed class SlackInteractiveTests
{
    private static readonly Guid Id = new("1a2b3c4d-0000-0000-0000-000000000001");
    private const string Base = "https://app.example";

    [Theory]
    [InlineData("", SlackVerbs.Help, "")]
    [InlineData("  MY   work ", SlackVerbs.MyWork, "")]
    [InlineData("find property Harbor", SlackVerbs.FindProperty, "Harbor")]
    [InlineData("who handles E-001", SlackVerbs.WhoHandles, "E-001")]
    [InlineData("heads-up", SlackVerbs.HeadsUp, "")]
    [InlineData("incidents", SlackVerbs.Help, "")]
    public void A_command_is_read_or_answered_with_help(string text, string verb, string argument)
        => Assert.Equal((verb, argument), SlackInteractiveRules.Parse(text));

    [Fact]
    public void A_command_needs_every_field()
    {
        const string body = "command=%2Fcampus&text=my+work&team_id=T1&user_id=U1&channel_id=C1&trigger_id=TR1";
        Assert.Equal(SlackVerbs.MyWork, SlackInteractiveRules.Command(body)!.Verb);
        Assert.Null(SlackInteractiveRules.Command(body.Replace("&trigger_id=TR1", "")));
        Assert.Null(SlackInteractiveRules.Command(body.Replace("%2Fcampus", "%2Fother")));
    }

    [Theory]
    [InlineData("https://app.example/work/exceptions/1a2b3c4d-0000-0000-0000-000000000001", ThreadSubjects.Exception)]
    [InlineData("/findings/1a2b3c4d-0000-0000-0000-000000000001#evidence", ThreadSubjects.Finding)]
    [InlineData("https://elsewhere.example/work/exceptions/1a2b3c4d-0000-0000-0000-000000000001", null)]
    [InlineData("https://app.example/work/exceptions/not-an-id", null)]
    public void Only_this_apps_record_links_are_previewed(string url, string? type)
        => Assert.Equal(type, SlackInteractiveRules.Link(url, Base)?.SubjectType);

    [Fact]
    public void A_preview_says_only_the_kind_and_a_reference()
    {
        var link = SlackInteractiveRules.Link($"{Base}/work/cases/{Id}", Base)!;
        var unfurls = SlackInteractiveRules.Unfurls([link], Base);
        Assert.Contains("Case 1A2B3C4D. Sign in to view.", unfurls);
    }

    [Fact]
    public void A_listed_item_has_no_title()
    {
        var line = SlackInteractiveRules.ItemLine(new SlackItem("ACTION", Id, "Harborstone", new DateOnly(2026, 12, 23), $"/work/actions/{Id}"), Base);
        Assert.Equal($"• Action 1A2B3C4D · Harborstone · due 2026-12-23 <{Base}/work/actions/{Id}|Open>", line);
    }

    [Fact]
    public void Each_lane_is_capped_and_says_what_it_left_out()
    {
        var items = Enumerable.Range(0, SlackInteractiveRules.LaneCap + 2).Select(_ => new SlackItem("ACTION", Id, null, null, "/work")).ToList();
        var lines = SlackInteractiveRules.Lanes([("Needs me", items)], Base);
        Assert.Equal(SlackInteractiveRules.LaneCap + 2, lines.Count);
        Assert.Equal("and 2 more in Campus One.", lines[^1]);
    }

    [Fact]
    public void A_submitted_modal_is_read_by_block()
    {
        const string json = """{"type":"view_submission","team":{"id":"T1"},"user":{"id":"U1"},"view":{"id":"V1","callback_id":"followup","state":{"values":{"property":{"v":{"selected_option":{"value":"p"}}},"title":{"v":{"value":"Fix it"}},"date":{"v":{"selected_date":"2026-12-24"}}}}}}}""";
        var submission = SlackInteractiveRules.Submission(json)!;
        Assert.Equal(("p", "Fix it", "2026-12-24"), (submission.Values["property"], submission.Values["title"], submission.Values["date"]));
    }

    [Fact]
    public void A_long_copied_message_is_cut()
    {
        var json = JsonSerializer.Serialize(new
        {
            type = "message_action", callback_id = SlackCallbacks.ShortcutAdd, trigger_id = "TR1", team = new { id = "T1" }, user = new { id = "U1" }, channel = new { id = "C1" },
            message = new { ts = "1.0", text = new string('a', SlackInteractiveRules.MaxCopiedText + 50) },
        });
        Assert.Equal(SlackInteractiveRules.MaxCopiedText, SlackInteractiveRules.Shortcut(json)!.Text.Length);
    }

    [Fact]
    public void A_modal_fits_Slacks_title_limit()
    {
        var places = new[] { new SlackChoice("x", "Harborstone") };
        foreach (var view in new[] { SlackInteractiveRules.HeadsUpModal(places, places), SlackInteractiveRules.FollowUpModal(places), SlackInteractiveRules.IncidentModal(places), SlackInteractiveRules.AddModal(places, "hi") })
        {
            using var doc = JsonDocument.Parse(view);
            Assert.True(doc.RootElement.GetProperty("title").GetProperty("text").GetString()!.Length <= 24);
        }
    }

    [Fact]
    public void A_turn_channel_takes_that_propertys_turn_events()
    {
        var now = new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
        var work = new HashSet<string> { SlackCategories.Work };
        SlackBinding[] bindings =
        [
            new(1, SlackPurposes.Property, null, 7, work, null, null, true),
            new(2, SlackPurposes.Turn, null, 7, work, null, now.AddDays(30), true),
        ];
        Assert.Equal(2, Assert.Single(SlackRules.Choose(AppEvents.TurnAtRisk, null, 7, 1, bindings, now)).Key);
        Assert.Equal(1, Assert.Single(SlackRules.Choose(AppEvents.TurnAtRisk, null, 7, 1, bindings, now.AddDays(31))).Key);
    }
}
