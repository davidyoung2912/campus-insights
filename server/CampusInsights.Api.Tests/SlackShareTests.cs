using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class SlackShareTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Subject = Guid.Parse("11111111-2222-3333-4444-555555555555");

    private static SlackBinding Channel(string purpose, long? region = null, long? property = null, bool active = true)
        => new(1, purpose, region, property, new HashSet<string>(), null, null, active);

    [Fact]
    public void ARecordGoesToItsOwnPlaceOrATeamChannelOnly()
    {
        Assert.True(SlackShareRules.Fits(Channel(SlackPurposes.Triage), 7, 2, Now));
        Assert.True(SlackShareRules.Fits(Channel(SlackPurposes.Property, property: 7), 7, 2, Now));
        Assert.False(SlackShareRules.Fits(Channel(SlackPurposes.Property, property: 8), 7, 2, Now));
        Assert.True(SlackShareRules.Fits(Channel(SlackPurposes.Region, region: 2), 7, 2, Now));
        Assert.False(SlackShareRules.Fits(Channel(SlackPurposes.Region, region: 3), 7, 2, Now));
        Assert.False(SlackShareRules.Fits(Channel(SlackPurposes.Critical), 7, 2, Now));
        Assert.False(SlackShareRules.Fits(Channel(SlackPurposes.Announce), 7, 2, Now));
        Assert.False(SlackShareRules.Fits(Channel(SlackPurposes.Triage, active: false), 7, 2, Now));
    }

    [Fact]
    public void TheNoteIsTheOnlyFreeTextAndIsEscaped()
    {
        var card = SlackShareRules.Compose(ThreadSubjects.Action, Subject, "E-001", "Harborstone", "A Manager", "<!channel> please look", "", Now);
        var text = System.Text.RegularExpressions.Regex.Unescape(card.BlocksJson);
        Assert.Contains("&lt;!channel&gt; please look", text);
        Assert.Contains("/work/actions/11111111-2222-3333-4444-555555555555", text);
        Assert.Equal("A colleague shared an action. AC-11111111", card.FallbackText);
    }

    [Fact]
    public void OnlyListedRecordsAndShortNotesAreAllowed()
    {
        Assert.False(SlackShareRules.CanShare(ThreadSubjects.ResidentRequest));
        Assert.True(SlackShareRules.CanShare(ThreadSubjects.Case));
        Assert.Null(SlackShareRules.NoteProblem(new string('a', SlackShareRules.MaxNote)));
        Assert.NotNull(SlackShareRules.NoteProblem(new string('a', SlackShareRules.MaxNote + 1)));
    }
}
