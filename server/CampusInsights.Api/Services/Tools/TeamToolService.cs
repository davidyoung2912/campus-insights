using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface ITeamToolService
{
    /// <summary>Runs one of the roommate's tools. Null when there is no such tool.</summary>
    Task<ToolResultData?> RunHouseholdAsync(UserRecord user, string code, CancellationToken ct);

    /// <summary>Runs one of the Living team's tools. The caller has already checked the person holds the tool's permission. Null when there is no such tool.</summary>
    Task<ToolResultData?> RunTeamAsync(UserRecord user, IReadOnlySet<string> have, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct);
}

/// <summary>
/// Reads for the roommate's and the Living team's tools (docs/tool-expansion-plan.md, TA2). Every read is the person's own page service, resolved from the token, so a tool shows nothing a
/// page would not. The desk's resident lookup, which is logged, is never called. Nothing is written, sent or logged.
/// </summary>
public sealed class TeamToolService(IHouseholdService household, IDeskService desk, IAssistantService assistant, ILivingManagerService manager, IInboxService inbox,
    IAnnouncementService announcements, IClock clock) : ITeamToolService
{
    public async Task<ToolResultData?> RunHouseholdAsync(UserRecord user, string code, CancellationToken ct)
    {
        if (AppToolCatalog.Find(AppToolAudiences.Household, code) is null) return null;
        var today = clock.Today;
        var w = await household.WorkspaceAsync(user, ct);
        return code switch
        {
            "house-task-load" => ToolCalculators.HouseTaskLoad(w),
            "house-shared-calendar" => ToolCalculators.HouseSharedCalendar(today, w),
            "house-arrival-overlap" => ToolCalculators.HouseArrivalOverlap(today, w),
            "house-missing-areas" => ToolCalculators.HouseMissingAreas(w),
            "house-copy-guide" => ToolCalculators.HouseCopyGuide(w),
            "house-leaving" => ToolCalculators.HouseLeaving(w),
            _ => null,
        };
    }

    public async Task<ToolResultData?> RunTeamAsync(UserRecord user, IReadOnlySet<string> have, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var today = clock.Today;
        string? Chosen(string key) => choices.TryGetValue(key, out var v) ? v : null;

        if (code == "team-open-items") return ToolCalculators.TeamOpenItems(await inbox.TeamInboxAsync(user, DutyHandoffRules.LivingTeam, ct));
        if (code == "team-unconfirmed") return ToolCalculators.TeamUnconfirmed(await announcements.ListAsync(user, have, ct));
        // The approved answers and routing lists need no read.
        if (code == "desk-route-question") return ToolCalculators.DeskRouteQuestion(Chosen("category"));
        if (code == "assistant-concern-route") return ToolCalculators.AssistantConcernRoute(Chosen("category"));
        if (code == "assistant-announcement-check") return ToolCalculators.AssistantAnnouncementCheck(Chosen("body"));

        if (code.StartsWith("desk-", StringComparison.Ordinal))
        {
            var w = await desk.WorkspaceAsync(user, ct);
            return code switch
            {
                "desk-shift-priorities" => ToolCalculators.DeskShiftPriorities(w),
                "desk-overdue-shelf" => ToolCalculators.DeskOverdueShelf(w),
                "desk-guest-rule" => ToolCalculators.DeskGuestRule(w, inputs.TryGetValue("nights", out var n) ? (int)n : null),
                "desk-no-show" => ToolCalculators.DeskNoShow(w, (int)clock.UtcNow.TimeOfDay.TotalMinutes),
                "desk-outage-script" => ToolCalculators.DeskOutageScript(w, Chosen("what")),
                "desk-callback-windows" => ToolCalculators.DeskCallbackWindows(w),
                "desk-handoff-draft" => ToolCalculators.DeskHandoffDraft(w),
                _ => null,
            };
        }

        if (code.StartsWith("assistant-", StringComparison.Ordinal))
        {
            var w = await assistant.WorkspaceAsync(user, ct);
            return code switch
            {
                "assistant-hours" => ToolCalculators.AssistantHours(today, w),
                "assistant-next-duty" => ToolCalculators.AssistantNextDuty(w),
                "assistant-event-readiness" => ToolCalculators.AssistantEventReadiness(today, w),
                "assistant-repeat-failures" => ToolCalculators.AssistantRepeatFailures(w),
                "assistant-training" => ToolCalculators.AssistantTraining(today, w),
                "assistant-handoff-draft" => ToolCalculators.AssistantHandoffDraft(w),
                _ => null,
            };
        }

        if (code.StartsWith("manager-", StringComparison.Ordinal))
        {
            // Another manager's property is not found, as on the pages.
            var property = Chosen("property") is { } p ? Guid.TryParse(p, out var id) ? id : throw ApiException.NotFound() : (Guid?)null;
            var w = await manager.WorkspaceAsync(user, property, ct);
            return code switch
            {
                "manager-directory-due" => ToolCalculators.ManagerDirectoryDue(today, w),
                "manager-calendar-clashes" => ToolCalculators.ManagerCalendarClashes(today, w),
                "manager-touchpoint-preview" => ToolCalculators.ManagerTouchpointPreview(w),
                "manager-closure-impact" => ToolCalculators.ManagerClosureImpact(w, Chosen("amenity")),
                "manager-recovery-ageing" => ToolCalculators.ManagerRecoveryAgeing(w),
                "manager-pattern-compare" => ToolCalculators.ManagerPatternCompare(w),
                "manager-pulse-response" => ToolCalculators.ManagerPulseResponse(w),
                "manager-duty-load" => ToolCalculators.ManagerDutyLoad(today, w),
                "manager-you-said" => ToolCalculators.ManagerYouSaid(w, Chosen("action"), Chosen("said")),
                "manager-measure-working" => ToolCalculators.ManagerMeasureWorking(w, Chosen("measure")),
                _ => null,
            };
        }

        return null;
    }
}
