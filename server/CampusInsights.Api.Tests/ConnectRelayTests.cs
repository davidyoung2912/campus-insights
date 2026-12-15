using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using Xunit;

namespace CampusInsights.Api.Tests;

public class ConnectRelayTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("https://housing.valley.example.edu/contact", true)]
    [InlineData("https://dining.valley.example.edu/plans?term=fall", true)]
    [InlineData("http://housing.valley.example.edu", false)]
    [InlineData("https://user:pw@housing.valley.example.edu", false)]
    [InlineData("https://housing.valley.example.edu:8443/x", false)]
    [InlineData("https://10.0.0.1/x", false)]
    [InlineData("https://localhost/x", false)]
    [InlineData("https://[::1]/x", false)]
    [InlineData("https://housing valley.example.edu", false)]
    [InlineData("housing.valley.example.edu", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("", false)]
    public void An_address_is_a_plain_https_address_of_a_named_site(string url, bool ok) => Assert.Equal(ok, ConnectRelayRules.UrlProblem(url) is null);

    [Fact]
    public void An_address_has_a_length_limit_and_a_host_name_is_shown_without_www()
    {
        Assert.NotNull(ConnectRelayRules.UrlProblem("https://a.example.edu/" + new string('x', 300)));
        Assert.Equal("housing.example.edu", ConnectRelayRules.HostOf("https://WWW.Housing.Example.edu/x"));
        Assert.Equal("", ConnectRelayRules.HostOf("not a link"));
    }

    [Fact]
    public void Titles_and_the_notice_wording_are_plain_and_free_of_links()
    {
        Assert.NotNull(ConnectRelayRules.TitleProblem(" "));
        Assert.NotNull(ConnectRelayRules.TitleProblem(new string('x', 81)));
        Assert.NotNull(ConnectRelayRules.TitleProblem("<b>Dining</b>"));
        Assert.Null(ConnectRelayRules.TitleProblem("Dining and meal plans"));
        Assert.NotNull(ConnectRelayRules.NoteProblem(""));
        Assert.NotNull(ConnectRelayRules.NoteProblem("See https://example.edu"));
        Assert.NotNull(ConnectRelayRules.NoteProblem("Mail alerts@example.edu"));
        Assert.NotNull(ConnectRelayRules.NoteProblem(new string('x', 201)));
        Assert.Null(ConnectRelayRules.NoteProblem("Hot water is off in the east wing."));
    }

    [Fact]
    public void A_link_needs_a_second_person_and_only_while_waiting()
    {
        Assert.Null(ConnectRelayRules.ApprovalProblem(ConnectRelayRules.Draft, 1, 2));
        Assert.NotNull(ConnectRelayRules.ApprovalProblem(ConnectRelayRules.Draft, 1, 1));
        Assert.NotNull(ConnectRelayRules.ApprovalProblem(ConnectRelayRules.Approved, 1, 2));
        Assert.NotNull(ConnectRelayRules.ApprovalProblem(ConnectRelayRules.Withdrawn, 1, 2));
        Assert.True(ConnectRelayRules.LinkShown(ConnectRelayRules.Approved));
        Assert.False(ConnectRelayRules.LinkShown(ConnectRelayRules.Draft));
        Assert.False(ConnectRelayRules.LinkShown(ConnectRelayRules.Withdrawn));
    }

    [Fact]
    public void An_issue_time_is_the_sources_and_not_in_the_future_or_too_old()
    {
        Assert.Null(ConnectRelayRules.IssuedProblem(Now.AddHours(-3), Now));
        Assert.Null(ConnectRelayRules.IssuedProblem(Now.AddMinutes(3), Now));
        Assert.NotNull(ConnectRelayRules.IssuedProblem(Now.AddMinutes(30), Now));
        Assert.NotNull(ConnectRelayRules.IssuedProblem(Now.AddHours(-ConnectRelayRules.MaxLifetimeHours - 1), Now));
        Assert.Null(ConnectRelayRules.EndsProblem(Now, null));
        Assert.Null(ConnectRelayRules.EndsProblem(Now, Now.AddHours(48)));
        Assert.NotNull(ConnectRelayRules.EndsProblem(Now, Now));
        Assert.NotNull(ConnectRelayRules.EndsProblem(Now, Now.AddHours(ConnectRelayRules.MaxLifetimeHours + 1)));
    }

    [Fact]
    public void A_notice_is_shown_while_active_and_before_its_end_and_with_no_end_it_lasts_the_longest_life()
    {
        var issued = Now.AddHours(-3);
        Assert.True(ConnectRelayRules.NoticeShown(ConnectRelayRules.NoticeActive, issued, Now.AddHours(1), Now));
        Assert.False(ConnectRelayRules.NoticeShown(ConnectRelayRules.NoticeActive, issued, Now.AddMinutes(-1), Now));
        Assert.False(ConnectRelayRules.NoticeShown(ConnectRelayRules.NoticeCleared, issued, Now.AddHours(1), Now));
        Assert.False(ConnectRelayRules.NoticeShown(ConnectRelayRules.NoticeActive, Now.AddHours(1), null, Now));
        Assert.True(ConnectRelayRules.NoticeShown(ConnectRelayRules.NoticeActive, Now.AddHours(-71), null, Now));
        Assert.False(ConnectRelayRules.NoticeShown(ConnectRelayRules.NoticeActive, Now.AddHours(-73), null, Now));
    }

    [Fact]
    public void Freshness_is_current_within_the_window_after_the_relay_and_earlier_after()
    {
        Assert.Equal(ConnectRelayRules.Current, ConnectRelayRules.Freshness(Now.AddHours(-ConnectRelayRules.CurrentHours), Now));
        Assert.Equal(ConnectRelayRules.Earlier, ConnectRelayRules.Freshness(Now.AddHours(-ConnectRelayRules.CurrentHours).AddMinutes(-1), Now));
        Assert.Contains("source", ConnectRelayRules.FreshnessLabel(ConnectRelayRules.Earlier), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Fixed_categories_and_sources_only()
    {
        Assert.All(ConnectRelayRules.NoticeCategories, c => Assert.Null(ConnectRelayRules.CategoryProblem(c)));
        Assert.All(ConnectRelayRules.Sources, s => Assert.Null(ConnectRelayRules.SourceProblem(s)));
        Assert.NotNull(ConnectRelayRules.CategoryProblem("FIRE_DRILL"));
        Assert.NotNull(ConnectRelayRules.SourceProblem(null));
        Assert.NotNull(ConnectRelayRules.KindProblem("VIDEO"));
        Assert.False(ConnectRelayRules.FamilyLinksShown("EMERGENCY"));
        Assert.True(ConnectRelayRules.FamilyLinksShown("GUARANTOR"));
    }

    // What a resident or family member is shown, from the agreement's state and entitlements.
    private static ConnectAgreementRow Agreement(string status = "ACTIVE", int reviewInDays = 150, params (string, string)[] ents)
    {
        var a = new ConnectAgreementRow
        {
            PublicId = Guid.NewGuid(), OrganizationName = "Valley", AgreementCode = "P3-X", UniversityName = "Valley University", PropertyName = "East Gate", StatusCode = status,
            AggregationLevel = "PROPERTY", NextReviewDate = new DateTime(2026, 12, 14).AddDays(reviewInDays),
        };
        foreach (var e in ents) a.Entitlements.Add(e);
        return a;
    }

    private static ConnectRelayBundle Bundle(string linkStatus = ConnectRelayRules.Approved, string noticeStatus = ConnectRelayRules.NoticeActive)
    {
        var b = new ConnectRelayBundle();
        b.Links.Add(new ConnectLinkRow { Id = Guid.NewGuid(), Kind = "RESOURCE", Title = "Dining", Url = "https://dining.example.edu/plans", Status = linkStatus, CreatedByKey = 1, CreatedAtUtc = Now });
        b.Notices.Add(new ConnectNoticeRow { Id = Guid.NewGuid(), Category = "WEATHER", Note = "Storm warning.", Source = "UNIVERSITY_ALERT", Status = noticeStatus, IssuedAtUtc = Now.AddHours(-3), RelayedAtUtc = Now.AddHours(-2), EndsAtUtc = Now.AddHours(10) });
        return b;
    }

    private static ConnectRelayShownData Shown(ConnectAgreementRow a, ConnectRelayBundle b, bool links = true) =>
        ConnectRelayService.Shown(new ConnectOwnPlace("East Gate", null, [new ConnectPropertyRelayRows(a, b)]), Now, Today, links);

    [Fact]
    public void An_agreement_in_force_that_permits_both_shows_an_approved_link_and_an_active_notice()
    {
        var d = Shown(Agreement(ents: [("RESOURCE_LINKS", "VIEW"), ("EMERGENCY_RELAY", "VIEW")]), Bundle());
        var link = Assert.Single(d.Links);
        Assert.Equal("dining.example.edu", link.Host);
        var n = Assert.Single(d.Notices);
        Assert.Equal("The university's alert system", n.Source);
        Assert.Equal(ConnectRelayRules.Current, n.Freshness);
        Assert.Equal(Now.AddHours(-3), n.IssuedAtUtc);
    }

    [Fact]
    public void A_link_waiting_for_approval_or_withdrawn_is_never_shown()
    {
        foreach (var s in new[] { ConnectRelayRules.Draft, ConnectRelayRules.Withdrawn })
            Assert.Empty(Shown(Agreement(ents: [("RESOURCE_LINKS", "VIEW")]), Bundle(linkStatus: s)).Links);
    }

    [Fact]
    public void A_cleared_or_ended_notice_is_not_shown()
    {
        Assert.Empty(Shown(Agreement(ents: [("EMERGENCY_RELAY", "VIEW")]), Bundle(noticeStatus: ConnectRelayRules.NoticeCleared)).Notices);
        var b = Bundle();
        b.Notices[0].EndsAtUtc = Now.AddMinutes(-1);
        Assert.Empty(Shown(Agreement(ents: [("EMERGENCY_RELAY", "VIEW")]), b).Notices);
    }

    [Fact]
    public void Nothing_is_shown_from_an_agreement_that_does_not_permit_it()
    {
        var onlyLinks = Shown(Agreement(ents: [("RESOURCE_LINKS", "VIEW")]), Bundle());
        Assert.Single(onlyLinks.Links);
        Assert.Empty(onlyLinks.Notices);
        var onlyNotices = Shown(Agreement(ents: [("EMERGENCY_RELAY", "VIEW")]), Bundle());
        Assert.Empty(onlyNotices.Links);
        Assert.Single(onlyNotices.Notices);
        var none = Shown(Agreement(ents: [("SCORECARD", "VIEW")]), Bundle());
        Assert.Empty(none.Links);
        Assert.Empty(none.Notices);
    }

    [Theory]
    [InlineData("SUSPENDED", 150)]
    [InlineData("ACTIVE", -1)]
    public void Nothing_is_shown_while_access_is_suspended_or_the_review_is_overdue(string status, int reviewInDays)
    {
        var d = Shown(Agreement(status, reviewInDays, ("RESOURCE_LINKS", "VIEW"), ("EMERGENCY_RELAY", "VIEW")), Bundle());
        Assert.Empty(d.Links);
        Assert.Empty(d.Notices);
    }

    [Fact]
    public void An_emergency_contact_sees_notices_but_no_links()
    {
        var d = Shown(Agreement(ents: [("RESOURCE_LINKS", "VIEW"), ("EMERGENCY_RELAY", "VIEW")]), Bundle(), links: false);
        Assert.Empty(d.Links);
        Assert.Single(d.Notices);
    }

    [Fact]
    public void A_relay_from_hours_ago_says_earlier_and_notices_are_newest_first()
    {
        var b = Bundle();
        b.Notices[0].RelayedAtUtc = Now.AddHours(-20);
        b.Notices.Add(new ConnectNoticeRow { Id = Guid.NewGuid(), Category = "OUTAGE", Note = "Hot water off.", Source = "PROPERTY_OPS", Status = "ACTIVE", IssuedAtUtc = Now.AddHours(-1), RelayedAtUtc = Now.AddMinutes(-30), EndsAtUtc = null });
        var d = Shown(Agreement(ents: [("EMERGENCY_RELAY", "VIEW")]), b);
        Assert.Equal(["OUTAGE", "WEATHER"], d.Notices.Select(n => n.Category));
        Assert.Equal([ConnectRelayRules.Current, ConnectRelayRules.Earlier], d.Notices.Select(n => n.Freshness));
    }

    [Fact]
    public void The_shown_contracts_carry_no_person_organization_or_key()
    {
        var names = new[] { typeof(ConnectLinkShownData), typeof(ConnectNoticeShownData), typeof(ConnectRelayShownData) }
            .SelectMany(t => t.GetProperties().Select(p => p.Name)).ToList();
        Assert.DoesNotContain(names, n => n.Contains("Organization") || n.Contains("Created") || n.Contains("Approved") || n.Contains("Relayed") && n.Contains("By") || n.EndsWith("Key"));
    }
}
