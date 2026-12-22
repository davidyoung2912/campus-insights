using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class AppEventTests
{
    private static readonly Guid Subject = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly DateTime Now = new(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc);
    private static readonly HashSet<string> Work = [SlackCategories.Work];

    [Fact]
    public void EveryAppEventIsInTheCatalogueAndMakesAWorkCard()
    {
        foreach (var kind in AppEvents.All)
        {
            var type = CommCatalog.Find(kind.Code);
            Assert.NotNull(type);
            Assert.NotEqual(Redaction.InAppOnly, type.RedactionCode);
            Assert.Equal(kind.Counted, type.RedactionCode == Redaction.CountOnly);
            Assert.Equal(kind.Code, SlackRules.KindOf(kind.Code));
            Assert.Equal(SlackCategories.Work, SlackRules.CategoryOf(kind.Code));
            Assert.True(kind.Code.Length <= 20);
        }
    }

    [Fact]
    public void ACountedEventIsToldOnceAWeek()
    {
        var kind = AppEvents.Find(AppEvents.LeadFollowUp)!;
        var monday = new DateOnly(2026, 12, 21);
        Assert.Equal(AppEvents.DedupText(kind, Subject, monday), AppEvents.DedupText(kind, Subject, monday.AddDays(6)));
        Assert.NotEqual(AppEvents.DedupText(kind, Subject, monday), AppEvents.DedupText(kind, Subject, monday.AddDays(7)));
    }

    [Fact]
    public void ARecordEventIsToldAgainOnlyWhenItHappensAgain()
    {
        var kind = AppEvents.Find(AppEvents.VendorBlocked)!;
        var today = new DateOnly(2026, 12, 22);
        Assert.Equal(AppEvents.DedupText(kind, Subject, today, Now), AppEvents.DedupText(kind, Subject, today.AddDays(1), Now));
        Assert.NotEqual(AppEvents.DedupText(kind, Subject, today, Now), AppEvents.DedupText(kind, Subject, today, Now.AddMinutes(1)));
    }

    [Fact]
    public void ACountCardSaysTheNumberAndThePlaceOnly()
    {
        var card = SlackRules.Compose(new SlackCardFacts(AppEvents.ResidentOverdue, "E-001", "Harborstone", null, Subject, Now, 4), "");
        Assert.Contains("*Count:* 4", System.Text.RegularExpressions.Regex.Unescape(card.BlocksJson));
        Assert.Contains("/work", card.BlocksJson);
    }

    [Fact]
    public void ATeamEventGoesToTheDutyChannelAndAPlaceEventToThePlace()
    {
        SlackBinding[] bindings =
        [
            new(1, SlackPurposes.Triage, null, null, Work, null, null, true),
            new(2, SlackPurposes.Property, null, 7, Work, null, null, true),
            new(3, SlackPurposes.Duty, null, null, Work, null, null, true, "LEASING"),
        ];
        Assert.Equal(3, Assert.Single(SlackRules.Choose(AppEvents.LeadFollowUp, null, 7, 1, bindings, Now)).Key);
        Assert.Equal(2, Assert.Single(SlackRules.Choose(AppEvents.ResidentOverdue, null, 7, 1, bindings, Now)).Key);
        Assert.Equal(1, Assert.Single(SlackRules.Choose(AppEvents.VendorDocs, null, null, null, bindings, Now)).Key);
    }
}
