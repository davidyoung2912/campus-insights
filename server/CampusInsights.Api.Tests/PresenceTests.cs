using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class PresenceTests
{
    [Fact]
    public void Shows_the_others_on_the_same_record_and_forgets_them()
    {
        var presence = new Presence();
        var now = new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
        var record = Presence.RecordOf(ThreadSubjects.Exception, Guid.Empty, "");
        presence.Here(record, 1, "Ann", now);
        presence.Here(record, 2, "Bo", now);
        presence.Here("elsewhere", 3, "Cy", now);

        Assert.Equal([(2L, "Bo")], presence.Others(record, 1, now));
        Assert.Empty(presence.Others(record, 1, now + Presence.Fresh + TimeSpan.FromSeconds(1)));
    }
}
