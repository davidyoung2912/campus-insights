using R = CampusInsights.Api.Domain.LeasingMarketingRules;

namespace CampusInsights.Api.Tests;

public class LeasingMarketingRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    [Fact]
    public void Listing_words_make_no_promise_and_are_checked_recently()
    {
        Assert.Empty(R.CheckContent("A home near campus", "Study rooms and a shared kitchen.", null, Today.AddDays(-90), Today));
        var errors = R.CheckContent("Guaranteed room", "See http://example.test", null, Today.AddDays(-91), Today);
        Assert.Equal(["headline", "summary", "verifiedOn"], errors.Keys.Order());
    }

    [Theory]
    [InlineData("Live close to your classes", true)]
    [InlineData("Rooms from $700", false)]
    [InlineData("Move in 2027", false)]
    [InlineData("A special offer for you", false)]
    public void Titles_carry_no_price_or_promise(string title, bool allowed) => Assert.Equal(allowed, R.TitleAllowed(title));

    [Fact]
    public void A_campaign_code_is_plain_or_nothing()
    {
        Assert.Equal("SPRNG-FLYER", R.NormalizeRawCode(" sprng-flyer "));
        Assert.Null(R.NormalizeRawCode("<script>"));
        Assert.Null(R.NormalizeRawCode(null));
    }

    [Fact]
    public void Pacing_compares_spend_with_the_plan_to_the_last_loaded_month()
    {
        var start = new DateOnly(2026, 10, 1);
        var end = new DateOnly(2026, 11, 29); // 60 days
        Assert.Equal("NO_DATA", R.Pacing(600m, start, end, null, 0m));
        // To 31 October: 31 of 60 days of 600 is 310.
        Assert.Equal("ON", R.Pacing(600m, start, end, start, 310m));
        Assert.Equal("OVER", R.Pacing(600m, start, end, start, 357m));
        Assert.Equal("UNDER", R.Pacing(600m, start, end, start, 263m));
        Assert.Equal(1, R.MissingMonths(start, end, [start], Today));
    }

    [Fact]
    public void A_rate_without_a_base_is_unavailable_and_small_groups_are_marked()
    {
        Assert.Null(R.Rate(0, 0));
        Assert.Equal(33.3m, R.Rate(1, 3));
        Assert.True(R.TooFew(9));
        Assert.False(R.TooFew(10));
        Assert.Contains("Too few", R.ExperimentNote(84, 250, 200));
    }

    [Fact]
    public void Listing_issues_block_on_stale_words_and_missing_fees()
    {
        var issues = R.ListingIssues(true, Today.AddDays(-200), "Ten minutes", 3, ["DEPOSIT", "UTILITY", "PETS", "ACCESSIBILITY"], 2, 2, 1, Today);
        Assert.Equal(["STALE", "NO_FEE"], issues.Select(x => x.Code));
        Assert.All(issues, x => Assert.True(x.Blocks));
    }

    [Fact]
    public void Promotion_needs_consent_room_under_the_limit_and_a_second_person()
    {
        Assert.True(R.Eligible(true, 1));
        Assert.False(R.Eligible(true, 2));
        Assert.False(R.Eligible(false, 0));
        Assert.False(R.MayDecide(4, 4));
        Assert.True(R.MayDecide(4, 5));
    }
}
