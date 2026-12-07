using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class LifecycleTests
{
    [Theory]
    [InlineData("OPEN", "IN_PROGRESS", true)]
    [InlineData("OPEN", "RESOLVED", true)]
    [InlineData("OPEN", "DISMISSED", true)]
    [InlineData("IN_PROGRESS", "RESOLVED", true)]
    [InlineData("RESOLVED", "OPEN", true)]
    [InlineData("DISMISSED", "OPEN", true)]
    [InlineData("RESOLVED", "DISMISSED", false)]
    [InlineData("RESOLVED", "IN_PROGRESS", false)]
    [InlineData("OPEN", "OPEN", false)]
    [InlineData("NOPE", "OPEN", false)]
    public void Exception_moves(string from, string to, bool allowed) => Assert.Equal(allowed, Lifecycle.CanMoveException(from, to));

    [Theory]
    [InlineData("OPEN", "COMPLETED", true)]
    [InlineData("OPEN", "BLOCKED", true)]
    [InlineData("BLOCKED", "COMPLETED", false)]
    [InlineData("BLOCKED", "IN_PROGRESS", true)]
    [InlineData("COMPLETED", "OPEN", true)]
    [InlineData("COMPLETED", "CANCELLED", false)]
    [InlineData("CANCELLED", "IN_PROGRESS", false)]
    public void Action_moves(string from, string to, bool allowed) => Assert.Equal(allowed, Lifecycle.CanMoveAction(from, to));

    [Fact]
    public void Reopen_is_a_move_out_of_a_closed_status_back_to_open()
    {
        Assert.True(Lifecycle.IsReopen("RESOLVED", "OPEN"));
        Assert.True(Lifecycle.IsReopen("COMPLETED", "OPEN"));
        Assert.False(Lifecycle.IsReopen("IN_PROGRESS", "OPEN"));
    }

    [Fact]
    public void Overdue_needs_open_work_and_a_past_due_date()
    {
        var today = new DateOnly(2026, 12, 6);
        Assert.True(Lifecycle.IsOverdue("OPEN", new DateOnly(2026, 12, 5), today));
        Assert.False(Lifecycle.IsOverdue("OPEN", today, today));
        Assert.False(Lifecycle.IsOverdue("OPEN", null, today));
        Assert.False(Lifecycle.IsOverdue("COMPLETED", new DateOnly(2026, 1, 1), today));
        Assert.False(Lifecycle.IsOverdue("CANCELLED", new DateOnly(2026, 1, 1), today));
    }
}
