using System.Text.Json;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class SlackRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Subject = Guid.Parse("1a2b3c4d-0000-0000-0000-000000000001");

    private static SlackBinding Binding(long key, string purpose, long? region = null, long? property = null, string categories = "EXCEPTION,FINDING,DATA", string? min = null, DateTime? expires = null, bool active = true)
        => new(key, purpose, region, property, categories.Split(',').ToHashSet(), min, expires, active);

    private static readonly SlackBinding[] All =
    [
        Binding(1, SlackPurposes.Triage), Binding(2, SlackPurposes.Region, region: 7), Binding(3, SlackPurposes.Property, property: 9),
        Binding(4, SlackPurposes.Critical, categories: "FINDING"), Binding(5, SlackPurposes.Data, categories: "DATA"),
    ];

    private static long[] Keys(string kind, string? severity, long? property, long? region, IReadOnlyList<SlackBinding>? bindings = null)
        => SlackRules.Choose(kind, severity, property, region, bindings ?? All, Now).Select(b => b.Key).ToArray();

    [Fact]
    public void A_card_goes_to_the_property_then_the_region_then_triage()
    {
        Assert.Equal([3L], Keys(SlackCardKinds.ExceptionRaised, "HIGH", 9, 7));
        Assert.Equal([2L], Keys(SlackCardKinds.ExceptionRaised, "HIGH", 8, 7));
        Assert.Equal([1L], Keys(SlackCardKinds.ExceptionRaised, "HIGH", 8, 6));
        Assert.Equal([3L, 4L], Keys(SlackCardKinds.Finding, "CRITICAL", 9, 7));
        Assert.Equal([5L], Keys(SlackCardKinds.DataFeed, null, null, null));
    }

    [Fact]
    public void A_channel_that_is_off_expired_or_wants_more_severity_is_passed_over()
    {
        foreach (var property in new[]
        {
            Binding(3, SlackPurposes.Property, property: 9, active: false),
            Binding(3, SlackPurposes.Property, property: 9, expires: Now.AddMinutes(-1)),
            Binding(3, SlackPurposes.Property, property: 9, min: "CRITICAL"),
            Binding(3, SlackPurposes.Property, property: 9, categories: "FINDING"),
        })
            Assert.Equal([2L], Keys(SlackCardKinds.ExceptionRaised, "HIGH", 9, 7, [All[0], All[1], property]));
    }

    [Fact]
    public void A_policy_can_switch_an_event_off_or_raise_its_bar()
    {
        Assert.True(SlackRules.Allowed(null, null));
        Assert.False(SlackRules.Allowed(new SlackPolicy(false, null), "CRITICAL"));
        Assert.False(SlackRules.Allowed(new SlackPolicy(true, "HIGH"), "MODERATE"));
        Assert.True(SlackRules.Allowed(new SlackPolicy(true, "HIGH"), "CRITICAL"));
    }

    [Fact]
    public void Several_events_make_one_card_per_record_and_channel()
    {
        Assert.Equal(SlackRules.KindOf("EXCEPTION_OWNER"), SlackRules.KindOf("EXCEPTION"));
        Assert.Null(SlackRules.KindOf("ACTION_COMMENT"));
        var one = SlackRules.DedupText(SlackCardKinds.ExceptionRaised, Subject, 3);
        Assert.Equal(one, SlackRules.DedupText(SlackCardKinds.ExceptionRaised, Subject, 3));
        Assert.NotEqual(one, SlackRules.DedupText(SlackCardKinds.ExceptionRaised, Subject, 2));
        Assert.True(one.Length <= 160);
    }

    [Fact]
    public void A_card_carries_only_the_safe_facts()
    {
        var card = SlackRules.Compose(new SlackCardFacts(SlackCardKinds.ExceptionRaised, "E-001", "Harbor <Stone> & Co", "HIGH", Subject, Now), "https://app.example/");
        using var blocks = JsonDocument.Parse(card.BlocksJson);
        Assert.Equal("header", blocks.RootElement[0].GetProperty("type").GetString());
        Assert.Contains("Harbor &lt;Stone&gt; &amp; Co", blocks.RootElement[1].GetProperty("text").GetProperty("text").GetString());
        Assert.Contains($"https://app.example/work/exceptions/{Subject:D}", card.BlocksJson);
        Assert.Contains("EX-1A2B3C4D", card.FallbackText);
        Assert.True(card.FallbackText.Length <= 300);
    }

    [Fact]
    public void Failures_wait_and_give_up()
    {
        Assert.Equal(SlackStatuses.Sent, SlackRules.Next(new SlackReply(true, "1.0"), 0, Now).StatusCode);
        var limited = SlackRules.Next(new SlackReply(false, Error: "ratelimited", RetryAfterSeconds: 7), 2, Now);
        Assert.Equal((SlackStatuses.Pending, 2, Now.AddSeconds(7)), (limited.StatusCode, limited.AttemptCount, limited.NextAttemptAtUtc!.Value));
        var outage = new SlackReply(false, Error: "service_unavailable");
        Assert.Equal(Now.AddSeconds(30), SlackRules.Next(outage, 0, Now).NextAttemptAtUtc);
        Assert.Equal(SlackStatuses.Failed, SlackRules.Next(outage, 4, Now).StatusCode);
        Assert.Equal(SlackStatuses.Unconfirmed, SlackRules.Next(new SlackReply(false, TimedOut: true), 0, Now).StatusCode);
        Assert.True(SlackRules.Next(new SlackReply(false, Error: "token_revoked"), 0, Now).Revoked);
        Assert.Equal(SlackStatuses.Failed, SlackRules.Next(new SlackReply(false, Error: "channel_not_found"), 0, Now).StatusCode);
    }
}
