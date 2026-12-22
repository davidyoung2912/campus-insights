using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class InboxRulesTests
{
    // 22 December 2026 is a Tuesday.
    private static readonly DateOnly Today = new(2026, 12, 22);
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Action = Guid.NewGuid();

    private static InboxSource Source(string code, Guid? subject = null, string? severity = null, DateOnly? due = null, long? other = null) => new()
    {
        SourceCode = code, SubjectType = code.Contains("EXCEPTION") ? "EXCEPTION" : "ACTION", SubjectId = subject ?? Guid.NewGuid(), Title = code, Severity = severity,
        DueDate = due, SinceUtc = Now.AddDays(-1), OtherUserKey = other, WithName = "A",
    };

    private static InboxNotice Notice(string type, Guid? subject) => new() { NotificationId = Guid.NewGuid(), TypeCode = type, Title = type, SubjectId = subject, CreatedAtUtc = Now };

    private static InboxLists Build(IEnumerable<InboxSource> sources, IEnumerable<InboxNotice>? notices = null, IEnumerable<InboxSnooze>? snoozes = null, HashSet<string>? reminded = null) =>
        InboxRules.Build(sources, notices ?? [], snoozes ?? [], reminded ?? [], true, Today, Now);

    [Fact]
    public void Passed_on_work_is_acted_on_by_the_receiver_and_only_watched_by_the_sender()
    {
        var mine = Source(InboxSources.DutyForMe);
        mine.StatusCode = DutyHandoffRules.Sent;
        var sent = Source(InboxSources.DutySent);
        var result = Source(InboxSources.DutyResult);
        var lists = Build([mine, sent, result]);
        Assert.Equal(new[] { InboxRowActions.Acknowledge, InboxRowActions.Return }, Assert.Single(lists.NeedsMe).Actions);
        Assert.Empty(Assert.Single(lists.Waiting).Actions);
        Assert.Empty(Assert.Single(lists.Info).Actions);
    }

    [Theory]
    [InlineData(DutyHandoffRules.Sent, DutyHandoffRules.Accept, DutyHandoffRules.Accepted)]
    [InlineData(DutyHandoffRules.Accepted, DutyHandoffRules.Finish, DutyHandoffRules.Done)]
    [InlineData(DutyHandoffRules.Accepted, DutyHandoffRules.Return, DutyHandoffRules.Returned)]
    [InlineData(DutyHandoffRules.Sent, DutyHandoffRules.Finish, null)]
    [InlineData(DutyHandoffRules.Done, DutyHandoffRules.Return, null)]
    public void A_hand_off_moves_only_along_its_open_steps(string from, string action, string? to) => Assert.Equal(to, DutyHandoffRules.Next(from, action));

    [Fact]
    public void Every_item_lands_in_exactly_one_lane()
    {
        var lists = Build(
        [
            Source(InboxSources.MyAction, due: Today), Source(InboxSources.MyAction, due: Today.AddDays(InboxRules.ComingUpDays + 1)),
            Source(InboxSources.HelpingAction, due: Today), Source(InboxSources.GivenAction, other: 2),
        ]);
        Assert.Equal((1, 1, 2, 0), (lists.NeedsMe.Count, lists.Waiting.Count, lists.ComingUp.Count, lists.Info.Count));
    }

    [Fact]
    public void Needs_me_is_ordered_by_due_then_severity_then_people_waiting()
    {
        var a = Source(InboxSources.MyAction, severity: "LOW", due: Today);
        var b = Source(InboxSources.MyAction, severity: "HIGH", due: Today);
        var c = Source(InboxSources.MyAction, severity: "HIGH", due: Today);
        c.WaitingCount = 2;
        var d = Source(InboxSources.MyAction, severity: "CRITICAL");
        Assert.Equal(new[] { c.SubjectId, b.SubjectId, a.SubjectId, d.SubjectId }, Build([d, a, b, c]).NeedsMe.Select(r => r.SubjectId));
    }

    [Fact]
    public void A_notice_about_a_listed_item_folds_into_it_and_others_make_one_entry_per_subject()
    {
        var other = Guid.NewGuid();
        var lists = Build([Source(InboxSources.MyAction, Action, due: Today.AddDays(20))],
            [Notice("ACTION_ASSIGNED", Action), Notice("ACTION_ESCALATED", Action), Notice("ACTION_COMMENT", other), Notice("ACTION_COMMENT", other)]);
        var row = Assert.Single(lists.NeedsMe);
        Assert.StartsWith("Escalated to you", row.Reason);
        Assert.Single(row.NotificationIds);
        Assert.Empty(lists.ComingUp);
        Assert.Equal(2, Assert.Single(lists.Info).NotificationIds.Count);
    }

    [Fact]
    public void A_snooze_hides_a_row_but_never_a_critical_one()
    {
        var critical = Guid.NewGuid();
        var lists = Build([Source(InboxSources.MyAction, Action, "LOW"), Source(InboxSources.MyException, critical, "CRITICAL")],
            snoozes: [new("ACTION", Action, Now.AddDays(1)), new("EXCEPTION", critical, Now.AddDays(1))]);
        Assert.Equal(critical, Assert.Single(lists.NeedsMe).SubjectId);
        Assert.Equal([InboxRowActions.Unsnooze], Assert.Single(lists.Snoozed).Actions);
        Assert.DoesNotContain(InboxRowActions.Snooze, lists.NeedsMe[0].Actions);
    }

    [Fact]
    public void Remind_is_offered_once_a_day()
    {
        var source = Source(InboxSources.GivenAction, Action, other: 2);
        Assert.Contains(InboxRowActions.Remind, Build([source]).Waiting.Single().Actions);
        Assert.DoesNotContain(InboxRowActions.Remind, Build([source], reminded: [InboxRules.RemindKey(Action)]).Waiting.Single().Actions);
        Assert.False(InboxRules.CanSnoozeUntil(Now.AddDays(InboxRules.MaxSnoozeDays + 1), Now));
    }

    [Fact]
    public void Choices_and_cover_dates_are_checked()
    {
        Assert.Null(CommSettingsRules.PreferenceProblem("*", "EMAIL", "DAILY"));
        Assert.NotNull(CommSettingsRules.PreferenceProblem("*", "IN_APP", "OFF"));
        Assert.NotNull(CommSettingsRules.QuietProblem(60, null));
        Assert.Null(CommSettingsRules.CoverProblem(Today, Today, Today));
        Assert.NotNull(CommSettingsRules.CoverProblem(Today.AddDays(-3), Today.AddDays(-1), Today));
        Assert.NotNull(CommSettingsRules.CoverProblem(Today, Today.AddDays(CommSettingsRules.MaxCoverDays), Today));
    }

    // Fixtures: docs/kpi-fixtures.md section 75.
    [Fact]
    public void Measures_are_ratios_of_sums_and_unavailable_without_a_denominator()
    {
        var facts = new CommMeasureFacts { OpenExceptions = 8, OwnedExceptions = 6, NoticesSent = 60, ActionNoticesSent = 15, PeopleTold = 4 };
        AssignmentFact[] assignments =
        [
            new() { SeverityCode = "HIGH", AssignedAtUtc = Now.AddDays(-7), AcknowledgedAtUtc = Now.AddDays(-7).AddHours(2) },
            new() { SeverityCode = "HIGH", AssignedAtUtc = Now.AddDays(-7), AcknowledgedAtUtc = Now.AddDays(-4).AddHours(-2) },
            new() { SeverityCode = "HIGH", AssignedAtUtc = Now.AddDays(-7) },
            new() { SeverityCode = "HIGH", AssignedAtUtc = Now },
        ];
        var got = CommMeasures.Calculate(facts, assignments, 30, Now).ToDictionary(m => m.Code, m => m.Value);
        Assert.Equal(0.75m, got["OWNED_EXCEPTION_SHARE"]);
        Assert.Equal(0.3333m, got["ACK_WITHIN_TARGET_SHARE"]);
        Assert.Equal(36m, got["HOURS_TO_ACKNOWLEDGE"]);
        Assert.Equal(0.5m, got["NOTICES_PER_PERSON_DAY"]);
        Assert.Equal(0.25m, got["ACTION_NOTICE_SHARE"]);
        Assert.Null(got["QUESTIONS_ANSWERED_SHARE"]);
    }
}
