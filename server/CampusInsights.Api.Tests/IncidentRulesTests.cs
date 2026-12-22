using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Collaboration C6: incident command and resident notices.</summary>
public class IncidentRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Declaring_needs_a_type_a_severity_a_title_and_a_property()
    {
        Assert.Null(IncidentRules.DeclareProblem("LEAK", "SERIOUS", "Burst pipe in building B", 1));
        Assert.NotNull(IncidentRules.DeclareProblem("RIOT", "SERIOUS", "Burst pipe", 1));
        Assert.NotNull(IncidentRules.DeclareProblem("LEAK", "SERIOUS", " ", 1));
        Assert.NotNull(IncidentRules.DeclareProblem("LEAK", "SERIOUS", "Burst pipe", 0));
    }

    [Fact]
    public void A_late_report_is_flagged_once()
    {
        Assert.True(IncidentRules.ReportLate("OPEN", Now.AddMinutes(-1), null, Now));
        Assert.False(IncidentRules.ReportLate("OPEN", Now.AddMinutes(-1), Now, Now));
        Assert.False(IncidentRules.ReportLate("OPEN", Now.AddHours(1), null, Now));
        Assert.False(IncidentRules.ReportLate("STOOD_DOWN", Now.AddHours(-1), null, Now));
    }

    [Fact]
    public void A_role_moves_only_when_accepted_and_a_status_line_needs_a_second_person()
    {
        Assert.True(IncidentRules.MayOffer(1, 1, 9));
        Assert.True(IncidentRules.MayOffer(9, 1, 9));
        Assert.False(IncidentRules.MayOffer(2, 1, 9));
        Assert.True(IncidentRules.MayAccept(2, 2));
        Assert.False(IncidentRules.MayAccept(3, 2));
        Assert.True(IncidentRules.MayApproveStatus(2, 1, "DRAFT"));
        Assert.False(IncidentRules.MayApproveStatus(1, 1, "DRAFT"));
        Assert.False(IncidentRules.MayApproveStatus(2, 1, "APPROVED"));
    }

    [Fact]
    public void Every_type_has_a_playbook_with_known_roles()
    {
        foreach (var (type, _) in IncidentRules.Types)
        {
            var steps = IncidentRules.Playbook(type);
            Assert.True(steps.Count > 3);
            Assert.All(steps, s => Assert.True(IncidentRoles.IsRole(s.RoleCode) && s.Title.Length <= IncidentRules.MaxTask));
            Assert.Equal(steps.Count, steps.Select(s => s.Code).Distinct().Count());
        }
    }

    [Fact]
    public void Incident_cards_go_only_to_that_incidents_channel()
    {
        var mine = Guid.NewGuid();
        var categories = new HashSet<string> { SlackCategories.Incident };
        var bindings = new[]
        {
            new SlackBinding(1, SlackPurposes.Incident, null, null, categories, null, null, true, null, Guid.NewGuid()),
            new SlackBinding(2, SlackPurposes.Incident, null, null, categories, null, null, true, null, mine),
        };
        var kind = SlackRules.KindOf("INCIDENT_DECLARED")!;
        Assert.Equal(2, Assert.Single(SlackRules.Choose(kind, "CRITICAL", null, null, bindings, Now, mine)).Key);
        Assert.Empty(SlackRules.Choose(kind, "CRITICAL", null, null, bindings, Now, Guid.NewGuid()));
    }

    [Fact]
    public void A_notice_keeps_every_required_part()
    {
        var parts = new Dictionary<string, string> { ["WHAT"] = "Hot water", ["WHEN"] = "Tonight 8 to 11", ["MEANWHILE"] = "Use the gym showers." };
        Assert.Null(ResidentNoticeRules.Problem("OUTAGE", "BUILDING", "B", parts, false));
        Assert.EndsWith("What to do meanwhile: Use the gym showers.", ResidentNoticeRules.Compose(ResidentNoticeRules.Find("OUTAGE")!, parts));
        parts.Remove("WHEN");
        Assert.NotNull(ResidentNoticeRules.Problem("OUTAGE", "BUILDING", "B", parts, false));
        Assert.Equal(ResidentNoticeRules.FamilyNote, ResidentNoticeRules.Problem("OUTAGE", "BUILDING", "B", parts, true));
        Assert.NotNull(ResidentNoticeRules.Problem("OUTAGE", "ACCOUNT", "A1", parts, false));
    }
}
