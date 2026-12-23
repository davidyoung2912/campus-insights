using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using K = CampusInsights.Api.Domain.LeasingTeamToolSpecs;

namespace CampusInsights.Api.Services;

public interface ILeasingTeamToolService
{
    /// <summary>Runs one of the Campus Leasing team's tools. The caller has already checked the person holds the tool's permission. Null when there is no such tool.</summary>
    Task<ToolResultData?> RunAsync(UserRecord user, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct);
}

/// <summary>
/// Reads for the Campus Leasing team's tools (docs/tool-expansion-plan.md, TA5). Every read is the person's own page service, or for the manager's figures the page's own store call under the
/// same user key, so a tool shows nothing a page would not. Nothing is written, sent or logged.
/// </summary>
public sealed class LeasingTeamToolService(ILeasingDeskService desk, ILeasingTourDayService tourDay, ILeasingManagerService manager, ILeasingMarketingService marketing,
    ILeasingPublicService publicPages, ILeasingManagerStore managerStore, ILeasingFunnelStore funnelStore, IClock clock) : ILeasingTeamToolService
{
    public async Task<ToolResultData?> RunAsync(UserRecord user, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        if (AppToolCatalog.Find(AppToolAudiences.LeasingTeam, code) is null) return null;
        string? Chosen(string key) => choices.TryGetValue(key, out var v) ? v : null;
        decimal? Number(string key) => inputs.TryGetValue(key, out var v) ? v : null;
        int? Whole(string key) => (int?)Number(key);

        if (code.StartsWith("leasing-desk-", StringComparison.Ordinal)) return await DeskAsync(user, code, Chosen, ct);

        if (code.StartsWith("leasing-day-", StringComparison.Ordinal))
        {
            // A day outside the page's window is refused by the page's own service.
            var date = Chosen(K.DayKey) is { } d ? DateOnly.TryParseExact(d, "yyyy-MM-dd", out var parsed) ? parsed : throw ApiException.NotFound() : (DateOnly?)null;
            var day = await tourDay.DayAsync(user, date, ct);
            return code switch
            {
                "leasing-day-run-sheet" => ToolCalculators.LtRunSheet(day),
                "leasing-day-load" => ToolCalculators.LtLoad(day),
                "leasing-day-route-timer" => ToolCalculators.LtRouteTimer(day, Chosen(K.PropertyKey), Whole("stop"), Whole("walk")),
                "leasing-day-talking-points" => ToolCalculators.LtTalkingPoints(day, Chosen(K.PropertyKey)),
                "leasing-day-blockers" => ToolCalculators.LtBlockers(day),
                "leasing-day-credentials" => ToolCalculators.LtCredentials(day),
                "leasing-day-rebook" => ToolCalculators.LtRebook(day),
                _ => null,
            };
        }

        if (code.StartsWith("leasing-lead-", StringComparison.Ordinal))
        {
            var r = await manager.RecoveryAsync(user, ct);
            var today = clock.Today;
            var now = clock.UtcNow;
            async Task<ManagerOperationsRows> Operations() =>
                await managerStore.OperationsAsync(user.Id, now, now.AddDays(-LeasingManagerParameters.ResponseDays), today.AddDays(-LeasingManagerParameters.ResponseDays), today.AddDays(LeasingManagerParameters.CapacityDaysAhead), ct);
            return code switch
            {
                "leasing-lead-back-solver" => ToolCalculators.LtBackSolver(r, Chosen(K.PropertyKey), Whole("leases")),
                "leasing-lead-response-bands" => ToolCalculators.LtResponseBands(r.Properties, await funnelStore.FactsAsync(user.Id, now, now.AddDays(-LeasingFunnelParameters.WindowDays), today, ct), Chosen(K.PropertyKey)),
                "leasing-lead-tour-capacity" => ToolCalculators.LtTourCapacity(r, await Operations(), today, Chosen(K.PropertyKey), Whole("applications")),
                "leasing-lead-guardrail" => ToolCalculators.LtGuardrail(r.Properties, await Operations(), Chosen(K.PropertyKey), Number("amount"), Whole("cap")),
                "leasing-lead-target-gap" => ToolCalculators.LtTargetGap(r, Chosen(K.PropertyKey), Chosen("measure"), Number("target"), Whole("weeks")),
                "leasing-lead-overdue" => ToolCalculators.LtOverdue(r, today),
                "leasing-lead-peers" => ToolCalculators.LtPeers(r, Chosen(K.PropertyKey)),
                _ => null,
            };
        }

        if (code == "leasing-mkt-copy-check") return ToolCalculators.LtCopyCheck(Chosen("body"));
        if (code.StartsWith("leasing-mkt-", StringComparison.Ordinal))
        {
            var w = await marketing.WorkspaceAsync(user, ct);
            return code switch
            {
                "leasing-mkt-pacing" => ToolCalculators.LtPacing(w),
                "leasing-mkt-cost-per" => ToolCalculators.LtCostPer(w),
                "leasing-mkt-budget-move" => ToolCalculators.LtBudgetMove(w, Chosen(K.CampaignKey), Chosen(K.ToCampaignKey), Number("move")),
                "leasing-mkt-sample" => ToolCalculators.LtSample(w),
                "leasing-mkt-link" => ToolCalculators.LtLink(w, Chosen(K.CampaignKey)),
                "leasing-mkt-clashes" => ToolCalculators.LtClashes(w),
                "leasing-mkt-listing-fixes" => ToolCalculators.LtListingFixes(w),
                "leasing-mkt-reach" => ToolCalculators.LtReach(w),
                _ => null,
            };
        }

        return null;
    }

    private async Task<ToolResultData?> DeskAsync(UserRecord user, string code, Func<string, string?> chosen, CancellationToken ct)
    {
        if (code == "leasing-desk-week") return ToolCalculators.LtWeek(await desk.ActivityAsync(user, ct), await desk.QualityAsync(user, ct), clock.UtcNow);
        if (code == "leasing-desk-alternatives")
        {
            var all = (await publicPages.ListAsync(ct)).Properties;
            var picked = all.FirstOrDefault(p => p.Id.ToString("N") == chosen(K.PropertyKey))?.Id ?? (all.Count > 0 ? all[0].Id : null);
            return ToolCalculators.LtAlternatives(all, picked);
        }

        var inbox = await desk.InboxAsync(user, ct);
        var wanted = chosen(K.LeadKey);
        // Only a lead of the person's own inbox is ever opened.
        var lead = ToolCalculators.LtLeadId(inbox, wanted);
        return code switch
        {
            "leasing-desk-response-clock" => ToolCalculators.LtResponseClock(inbox, clock.UtcNow),
            "leasing-desk-call-brief" => ToolCalculators.LtCallBrief(inbox, lead is { } a ? await desk.CardAsync(user, a, ct) : null, wanted),
            "leasing-desk-consent" => ToolCalculators.LtConsent(inbox, lead is { } b ? await desk.CardAsync(user, b, ct) : null, wanted),
            "leasing-desk-price-answer" => ToolCalculators.LtPriceAnswer(inbox, lead is { } c ? await desk.ShareCardAsync(user, c, chosen("plan"), ct) : null, wanted),
            "leasing-desk-next-dates" => ToolCalculators.LtNextDates(inbox, clock.Today),
            "leasing-desk-duplicates" => ToolCalculators.LtDuplicates(inbox),
            _ => null,
        };
    }
}
