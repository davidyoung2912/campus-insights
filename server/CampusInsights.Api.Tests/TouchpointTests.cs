using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL4: the touchpoint lifecycle, the five acknowledgement rules, the catalogue and the notification discipline. Pure rules, no database.</summary>
public class TouchpointLifecycleTests
{
    [Theory]
    [InlineData("NOTICE", "DELIVERED", "SEE", "SEEN")]
    [InlineData("REQUEST", "CREATED", "SEE", "SEEN")]
    [InlineData("ACKNOWLEDGEMENT", "SEEN", "ACKNOWLEDGE", "ACKNOWLEDGED")]
    [InlineData("ACKNOWLEDGEMENT", "DELIVERED", "DISPUTE", "DISPUTED")]
    [InlineData("REQUEST", "SEEN", "COMPLETE", "ACTIONED")]
    [InlineData("REQUEST", "DELIVERED", "DECLINE", "DECLINED")]
    [InlineData("REQUEST", "DELIVERED", "EXTEND", "DELIVERED")]
    [InlineData("PULSE", "DELIVERED", "ANSWER", "ANSWERED")]
    [InlineData("PULSE", "SEEN", "SKIP", "SKIPPED")]
    [InlineData("NOTICE", "SEEN", "DISMISS", "CLOSED")]
    [InlineData("STATUS_UPDATE", "DELIVERED", "DISMISS", "CLOSED")]
    [InlineData("REQUEST", "SEEN", "WITHDRAW", "WITHDRAWN")]
    [InlineData("ACKNOWLEDGEMENT", "DISPUTED", "WITHDRAW", "WITHDRAWN")]
    [InlineData("ACKNOWLEDGEMENT", "DELIVERED", "EXPIRE", "EXPIRED")]
    public void A_legal_action_leads_to_its_status(string kind, string from, string action, string to) =>
        Assert.Equal(to, TouchpointLifecycle.Next(kind, from, action)?.To);

    [Theory]
    [InlineData("NOTICE", "DELIVERED", "ACKNOWLEDGE")]
    [InlineData("REQUEST", "DELIVERED", "ACKNOWLEDGE")]
    [InlineData("REQUEST", "SEEN", "DISMISS")]
    [InlineData("ACKNOWLEDGEMENT", "DELIVERED", "COMPLETE")]
    [InlineData("PULSE", "DELIVERED", "DISPUTE")]
    [InlineData("NOTICE", "SEEN", "ANSWER")]
    [InlineData("ACKNOWLEDGEMENT", "DISPUTED", "ACKNOWLEDGE")]
    [InlineData("ACKNOWLEDGEMENT", "DISPUTED", "DISPUTE")]
    [InlineData("ACKNOWLEDGEMENT", "ACKNOWLEDGED", "SEE")]
    [InlineData("REQUEST", "ACTIONED", "DECLINE")]
    [InlineData("REQUEST", "SEEN", "SEE")]
    [InlineData("NOTICE", "CLOSED", "WITHDRAW")]
    [InlineData("REQUEST", "EXPIRED", "COMPLETE")]
    public void An_illegal_action_is_refused(string kind, string from, string action) => Assert.Null(TouchpointLifecycle.Next(kind, from, action));

    [Fact]
    public void Every_status_is_known_and_the_open_ones_are_exactly_those_still_waiting()
    {
        Assert.Equal(12, TouchpointStatuses.All.Count);
        Assert.Equal(["CREATED", "DELIVERED", "DISPUTED", "SEEN"], TouchpointStatuses.All.Where(TouchpointStatuses.IsOpen).Order());
    }

    // Acknowledgement rule 4: seen, acknowledged and agreed are different states. Opening never agrees to anything.
    [Fact]
    public void Opening_an_acknowledgement_only_ever_marks_it_seen()
    {
        var step = TouchpointLifecycle.Next(TouchpointKinds.Acknowledgement, TouchpointStatuses.Delivered, TouchpointActions.See);
        Assert.Equal(TouchpointStatuses.Seen, step?.To);
        Assert.DoesNotContain(TouchpointKinds.All, k => TouchpointLifecycle.Next(k, TouchpointStatuses.Delivered, TouchpointActions.See)?.To is "ACKNOWLEDGED" or "ACTIONED" or "ANSWERED");
    }

    // Rule 2: no default acceptance and no pre-ticked box. Rule 1: what is confirmed is the version that was shown.
    [Theory]
    [InlineData(null, "1")]
    [InlineData(false, "1")]
    public void An_acknowledgement_needs_explicit_confirmation(bool? confirmed, string shown) => Assert.NotNull(TouchpointLifecycle.CheckAcknowledge("1", shown, confirmed));

    [Fact]
    public void An_acknowledgement_must_name_the_version_that_was_shown()
    {
        Assert.Null(TouchpointLifecycle.CheckAcknowledge("2", "2", true));
        Assert.NotNull(TouchpointLifecycle.CheckAcknowledge("2", "1", true));
        Assert.NotNull(TouchpointLifecycle.CheckAcknowledge("2", null, true));
    }

    // Rule 3: a dispute needs a reason and keeps the item open.
    [Fact]
    public void A_dispute_needs_a_reason_and_keeps_the_item_open()
    {
        Assert.Null(TouchpointLifecycle.CleanReason(null));
        Assert.Null(TouchpointLifecycle.CleanReason("  no "));
        Assert.Null(TouchpointLifecycle.CleanReason(new string('x', TouchpointParameters.ReasonMaxLength + 1)));
        Assert.Equal("The stain was already there.", TouchpointLifecycle.CleanReason("  The stain was already there.  "));
        var step = TouchpointLifecycle.Next(TouchpointKinds.Acknowledgement, TouchpointStatuses.Seen, TouchpointActions.Dispute);
        Assert.True(TouchpointStatuses.IsOpen(step!.To));
    }

    // Rule 5: silence has a defined outcome per template, never an implied yes.
    [Fact]
    public void Silence_reminds_escalates_or_expires_and_is_never_agreement()
    {
        Assert.Equal("NONE", TouchpointLifecycle.SilenceStep(TouchpointSilence.Escalate, 0));
        Assert.Equal("NONE", TouchpointLifecycle.SilenceStep(TouchpointSilence.None, 30));
        Assert.Equal("REMIND", TouchpointLifecycle.SilenceStep(TouchpointSilence.Remind, 30));
        Assert.Equal("REMIND", TouchpointLifecycle.SilenceStep(TouchpointSilence.Escalate, TouchpointParameters.EscalateAfterDays - 1));
        Assert.Equal("ESCALATE", TouchpointLifecycle.SilenceStep(TouchpointSilence.Escalate, TouchpointParameters.EscalateAfterDays));
        Assert.Equal("REMIND", TouchpointLifecycle.SilenceStep(TouchpointSilence.Expire, TouchpointParameters.ExpireAfterDays - 1));
        Assert.Equal("EXPIRE", TouchpointLifecycle.SilenceStep(TouchpointSilence.Expire, TouchpointParameters.ExpireAfterDays));
        foreach (var s in TouchpointSilence.All)
            for (var d = -2; d < 40; d++)
                Assert.DoesNotContain("ACKNOWLEDG", TouchpointLifecycle.SilenceStep(s, d));
        // The expired step goes to EXPIRED, which is not ACKNOWLEDGED.
        Assert.Equal(TouchpointStatuses.Expired, TouchpointLifecycle.Next(TouchpointKinds.Acknowledgement, TouchpointStatuses.Delivered, TouchpointActions.Expire)!.To);
    }

    [Fact]
    public void Reminders_fall_on_the_ladder_days_before_the_due_date()
    {
        var due = new DateOnly(2026, 12, 20);
        int[] ladder = [7, 3, 1, 0];
        Assert.True(TouchpointLifecycle.ReminderDue(due, new DateOnly(2026, 12, 13), ladder));
        Assert.True(TouchpointLifecycle.ReminderDue(due, new DateOnly(2026, 12, 20), ladder));
        Assert.False(TouchpointLifecycle.ReminderDue(due, new DateOnly(2026, 12, 14), ladder));
        Assert.False(TouchpointLifecycle.ReminderDue(due, new DateOnly(2026, 12, 21), ladder));
    }

    [Fact]
    public void What_a_resident_may_do_follows_the_kind_and_an_extension_is_given_once()
    {
        Assert.Equal(["SEE", "ACKNOWLEDGE", "DISPUTE"], TouchpointLifecycle.Allowed("ACKNOWLEDGEMENT", "DELIVERED", 0, true));
        Assert.Equal(["ACKNOWLEDGE", "DISPUTE"], TouchpointLifecycle.Allowed("ACKNOWLEDGEMENT", "SEEN", 0, true));
        Assert.Equal(["SEE", "COMPLETE", "DECLINE", "EXTEND"], TouchpointLifecycle.Allowed("REQUEST", "DELIVERED", 0, true));
        Assert.Equal(["COMPLETE", "DECLINE"], TouchpointLifecycle.Allowed("REQUEST", "SEEN", TouchpointParameters.MaxExtensions, true));
        Assert.Equal(["COMPLETE", "DECLINE"], TouchpointLifecycle.Allowed("REQUEST", "SEEN", 0, false));
        Assert.Equal(["SEE", "ANSWER", "SKIP"], TouchpointLifecycle.Allowed("PULSE", "DELIVERED", 0, false));
        Assert.Equal(["DISMISS"], TouchpointLifecycle.Allowed("NOTICE", "SEEN", 0, false));
        Assert.Empty(TouchpointLifecycle.Allowed("ACKNOWLEDGEMENT", "DISPUTED", 0, true));
        Assert.Empty(TouchpointLifecycle.Allowed("REQUEST", "ACTIONED", 0, true));
    }

    [Fact]
    public void Needs_you_means_an_unanswered_request_acknowledgement_or_pulse()
    {
        Assert.True(TouchpointLifecycle.NeedsYou("REQUEST", "SEEN"));
        Assert.True(TouchpointLifecycle.NeedsYou("ACKNOWLEDGEMENT", "DELIVERED"));
        Assert.True(TouchpointLifecycle.NeedsYou("PULSE", "DELIVERED"));
        Assert.False(TouchpointLifecycle.NeedsYou("NOTICE", "DELIVERED"));
        Assert.False(TouchpointLifecycle.NeedsYou("STATUS_UPDATE", "DELIVERED"));
        Assert.False(TouchpointLifecycle.NeedsYou("ACKNOWLEDGEMENT", "DISPUTED"));
        Assert.False(TouchpointLifecycle.NeedsYou("REQUEST", "ACTIONED"));
    }
}

public class TouchpointCatalogTests
{
    [Fact]
    public void Every_template_is_well_formed()
    {
        Assert.Equal(TouchpointCatalog.Templates.Count, TouchpointCatalog.Templates.Select(t => t.Code).Distinct().Count());
        foreach (var t in TouchpointCatalog.Templates)
        {
            Assert.Contains(t.Kind, TouchpointKinds.All);
            Assert.Contains(t.Category, NotificationCategories.All);
            Assert.Contains(t.Silence, TouchpointSilence.All);
            Assert.NotEmpty(t.Phases);
            Assert.All(t.Phases, p => Assert.Contains(p, LivingStages.Journey));
            Assert.InRange(t.SendHour, 0, 23);
            Assert.False(string.IsNullOrWhiteSpace(t.Title));
            // A request or acknowledgement is due by a date; a notice, status update or pulse is not, and silence over them has no outcome.
            var asks = t.Kind is TouchpointKinds.Request or TouchpointKinds.Acknowledgement;
            Assert.Equal(asks, t.DueDays is not null);
            if (!asks) { Assert.Empty(t.Reminders); Assert.Equal(TouchpointSilence.None, t.Silence); }
            else { Assert.NotEqual(TouchpointSilence.None, t.Silence); Assert.All(t.Reminders, r => Assert.InRange(r, 0, t.DueDays!.Value)); Assert.Equal(t.Reminders.OrderByDescending(r => r), t.Reminders); }
        }
    }

    [Fact]
    public void Every_acknowledgement_names_wording_that_exists_and_nothing_else_does()
    {
        foreach (var t in TouchpointCatalog.Templates)
        {
            if (t.Kind == TouchpointKinds.Acknowledgement) Assert.NotNull(AckCatalog.Latest(t.AckCode ?? ""));
            else Assert.Null(t.AckCode);
        }
        Assert.All(AckCatalog.All, a => Assert.Contains(TouchpointCatalog.Templates, t => t.AckCode == a.Code));
    }

    [Fact]
    public void Acknowledgement_wording_is_versioned_and_never_edited()
    {
        Assert.Equal(AckCatalog.All.Count, AckCatalog.All.Select(a => (a.Code, a.Version)).Distinct().Count());
        Assert.All(AckCatalog.All, a => { Assert.False(string.IsNullOrWhiteSpace(a.Text)); Assert.False(string.IsNullOrWhiteSpace(a.Title)); });
        Assert.NotNull(AckCatalog.Find("MOVE_OUT_CHARGE", "1"));
        Assert.Null(AckCatalog.Find("MOVE_OUT_CHARGE", "99"));
        Assert.Null(AckCatalog.Find("NOPE", "1"));
        // The wording of a dispute-able confirmation never says silence means yes.
        Assert.All(AckCatalog.All, a => Assert.DoesNotContain("deemed", a.Text, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_catalogue_covers_every_kind_and_every_lease_phase()
    {
        Assert.Equal(TouchpointKinds.All.Order(), TouchpointCatalog.Templates.Select(t => t.Kind).Distinct().Order());
        foreach (var stage in LivingStages.Journey) Assert.Contains(TouchpointCatalog.Templates, t => t.Phases.Contains(stage));
    }
}

public class NotificationRulesTests
{
    private static readonly QuietHours Quiet = NotificationRules.DefaultQuiet;

    private static IReadOnlyList<NotificationPref> With(string category, string channel, bool on) =>
        NotificationRules.Normalize(NotificationRules.Defaults().Select(p => p.Category == category && p.Channel == channel ? p with { On = on } : p));

    [Fact]
    public void Quiet_hours_cross_midnight_and_the_end_is_not_included()
    {
        Assert.True(NotificationRules.IsQuiet(Quiet, 23 * 60));
        Assert.True(NotificationRules.IsQuiet(Quiet, 22 * 60));
        Assert.True(NotificationRules.IsQuiet(Quiet, 0));
        Assert.True(NotificationRules.IsQuiet(Quiet, 6 * 60 + 59));
        Assert.False(NotificationRules.IsQuiet(Quiet, 7 * 60));
        Assert.False(NotificationRules.IsQuiet(Quiet, 12 * 60));
        Assert.False(NotificationRules.IsQuiet(Quiet, 21 * 60 + 59));
        Assert.True(NotificationRules.IsQuiet(new QuietHours(13 * 60, 15 * 60), 14 * 60));
        Assert.False(NotificationRules.IsQuiet(new QuietHours(13 * 60, 15 * 60), 15 * 60));
        Assert.False(NotificationRules.IsQuiet(new QuietHours(480, 480), 480));
        Assert.True(NotificationRules.IsValid(Quiet));
        Assert.False(NotificationRules.IsValid(new QuietHours(-1, 5)));
        Assert.False(NotificationRules.IsValid(new QuietHours(0, 1440)));
    }

    [Fact]
    public void Defaults_cover_every_category_and_channel_and_start_promotion_off()
    {
        var d = NotificationRules.Defaults();
        Assert.Equal(NotificationCategories.All.Count * NotificationChannels.All.Count, d.Count);
        Assert.All(d.Where(p => p.Category == NotificationCategories.Promotion), p => Assert.False(p.On));
        Assert.All(d.Where(p => p.Category == NotificationCategories.Urgent), p => Assert.True(p.On));
        Assert.All(d.Where(p => p.Channel == NotificationChannels.InApp && p.Category != NotificationCategories.Promotion), p => Assert.True(p.On));
    }

    [Fact]
    public void Urgent_and_in_app_cannot_be_switched_off()
    {
        var asked = NotificationRules.Defaults().Select(p => p with { On = false }).ToList();
        var result = NotificationRules.Normalize(asked);
        Assert.All(result.Where(p => NotificationRules.IsLocked(p.Category, p.Channel)), p => Assert.True(p.On));
        Assert.All(result.Where(p => p.Category == NotificationCategories.Urgent), p => Assert.True(p.On));
        Assert.False(result.Single(p => p is { Category: NotificationCategories.Promotion, Channel: NotificationChannels.InApp }).On);
        Assert.False(result.Single(p => p is { Category: NotificationCategories.Service, Channel: NotificationChannels.Push }).On);
        // A promotion can be turned on, in the app only if the person chooses.
        Assert.True(NotificationRules.Normalize([new NotificationPref("PROMOTION", "IN_APP", true)]).Single(p => p is { Category: "PROMOTION", Channel: "IN_APP" }).On);
    }

    [Fact]
    public void Urgent_ignores_quiet_hours_and_everything_else_is_held()
    {
        var prefs = NotificationRules.Defaults();
        var night = 23 * 60;
        Assert.Equal("SENT", NotificationRules.Decide("URGENT", "PUSH", prefs, Quiet, night, 0));
        Assert.Equal("SENT", NotificationRules.Decide("URGENT", "SMS", prefs, Quiet, night, 5));
        Assert.Equal("HELD_QUIET_HOURS", NotificationRules.Decide("SERVICE", "PUSH", prefs, Quiet, night, 0));
        Assert.Equal("SENT", NotificationRules.Decide("SERVICE", "PUSH", prefs, Quiet, 12 * 60, 0));
        // The inbox is the record: in-app is never held.
        Assert.Equal("SENT", NotificationRules.Decide("SERVICE", "IN_APP", prefs, Quiet, night, 0));
        Assert.Equal("MUTED", NotificationRules.Decide("SERVICE", "SMS", prefs, Quiet, 12 * 60, 0));
    }

    [Fact]
    public void Community_is_capped_each_week_and_promotion_at_one()
    {
        var prefs = With("COMMUNITY", "PUSH", true);
        Assert.Equal("SENT", NotificationRules.Decide("COMMUNITY", "PUSH", prefs, Quiet, 12 * 60, NotificationRules.CommunityWeeklyCap - 1));
        Assert.Equal("CAPPED", NotificationRules.Decide("COMMUNITY", "PUSH", prefs, Quiet, 12 * 60, NotificationRules.CommunityWeeklyCap));
        var promo = With("PROMOTION", "EMAIL", true);
        Assert.Equal("SENT", NotificationRules.Decide("PROMOTION", "EMAIL", promo, Quiet, 12 * 60, 0));
        Assert.Equal("CAPPED", NotificationRules.Decide("PROMOTION", "EMAIL", promo, Quiet, 12 * 60, 1));
        Assert.Equal("MUTED", NotificationRules.Decide("PROMOTION", "PUSH", promo, Quiet, 12 * 60, 0));
        Assert.Equal(1, NotificationRules.PromotionWeeklyCap);
    }

    [Fact]
    public void The_delivery_plan_counts_a_rolling_week_per_category_and_channel()
    {
        var prefs = With("COMMUNITY", "PUSH", true);
        var day = new DateOnly(2026, 12, 1);
        var items = Enumerable.Range(0, 5).Select(i => new PlanItem(Guid.NewGuid(), "COMMUNITY", day.AddDays(i), 12)).ToList();
        var plan = NotificationRules.Plan(items, prefs, Quiet).Where(p => p.Channel == "PUSH").OrderBy(p => p.On).ToList();
        Assert.Equal(["SENT", "SENT", "SENT", "CAPPED", "CAPPED"], plan.Select(p => p.Outcome));
        // Ten days after the first, the week has rolled and the cap lifts again.
        var later = NotificationRules.Plan(items.Append(new PlanItem(Guid.NewGuid(), "COMMUNITY", day.AddDays(10), 12)), prefs, Quiet).Where(p => p.Channel == "PUSH").OrderBy(p => p.On).Last();
        Assert.Equal("SENT", later.Outcome);
        // Every item gets one line per channel.
        Assert.Equal(items.Count * NotificationChannels.All.Count, NotificationRules.Plan(items, prefs, Quiet).Count);
    }
}
