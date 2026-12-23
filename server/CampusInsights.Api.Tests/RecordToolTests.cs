using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The record tools' fixtures (docs/tool-fixtures.md).</summary>
public class RecordToolTests
{
    private static readonly DateOnly Today = new(2026, 3, 20);

    private static decimal? Value(ToolResultData data, string key) => data.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void An_item_past_its_date_is_late_by_calendar_days()
    {
        var data = ToolCalculators.RecordClock(new("Action", "Call the vendor", "OPEN", new(2026, 3, 1), new(2026, 3, 17), false, []), Today);
        Assert.Equal(19m, Value(data, "age"));
        Assert.Equal(3m, Value(data, "late"));
        Assert.Null(Value(data, "left"));
        Assert.Equal(0m, Value(data, "blockers"));
    }

    [Fact]
    public void A_finished_item_and_one_with_no_date_have_no_days_left()
    {
        var finished = ToolCalculators.RecordClock(new("Case", "Leak", "CLOSED", new(2026, 3, 1), new(2026, 3, 30), true, []), Today);
        Assert.All(finished.Facts, f => Assert.Null(f.Value));
        var undated = ToolCalculators.RecordClock(new("Exception", "Pace", "OPEN", new(2026, 3, 10), null, false, []), Today);
        Assert.Equal(10m, Value(undated, "age"));
        Assert.Null(Value(undated, "left"));
        Assert.Null(Value(undated, "late"));
    }

    [Fact]
    public void Duties_with_nobody_or_no_backup_are_counted()
    {
        var person = new DutyPerson(Guid.NewGuid(), "Sam", "PROPERTY");
        var data = ToolCalculators.WhoToAsk("Alder", [new("A", "Leasing", person, null), new("B", "Facilities", null, null)], null);
        Assert.Equal(1m, Value(data, "nobody"));
        Assert.Equal(1m, Value(data, "noBackup"));
        Assert.Equal(["Leasing: Sam, no backup", "Facilities: nobody named"], data.Working);
        Assert.Null(Value(ToolCalculators.WhoToAsk(null, [], null), "nobody"));
    }
}
