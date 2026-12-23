using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The tools for the engine pages and findings (TE6). Each reads through the same service as its page, as the person, and nothing is saved.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? EngineTool(string code, UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "auto-threshold" => ThresholdAsync(user, permissions, choices, ct),
        "auto-trigger" => TriggerCheckAsync(user, choices, ct),
        "prediction-range" => PredictionRangeAsync(user, permissions, choices, ct),
        "season-gap" => SeasonAsync(user, permissions, ToolCalculators.SeasonGap, ct),
        "season-cost" => SeasonAsync(user, permissions, ToolCalculators.SeasonCost, ct),
        "value-quarter" => ValueAsync(user, permissions, r => ToolCalculators.ValueQuarterSummary(r, choices), ct),
        "value-open" => ValueAsync(user, permissions, ToolCalculators.ValueOpen, ct),
        "finding-distance" => FindingAsync(user, permissions, choices, ToolCalculators.FindingDistance, ct),
        "finding-days" => FindingAsync(user, permissions, choices, f => ToolCalculators.FindingDays(f, clock.UtcNow), ct),
        _ => null,
    };

    private async Task<ToolRun> ThresholdAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var watches = await automations.WatchesAsync(permissions, ct);
        var picked = Pick(watches, choices, "automation", w => w.Id.ToString());
        var chooser = Chooser("automation", "Watch", watches, picked, w => w.Id.ToString(), w => w.Title);
        var values = picked is null ? [] : await automations.WatchValuesAsync(user, permissions, picked.Watch, ct);
        return Recorded(ToolCalculators.ThresholdFinder(picked, values, chooser), picked is not null);
    }

    private async Task<ToolRun> TriggerCheckAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var triggers = AutomationRules.Triggers().Select(t => new Option(t.Code, t.Label)).ToList();
        var picked = Pick(triggers, choices, "trigger", t => t.Value);
        var kind = AutomationRules.Triggers().First(t => t.Code == picked!.Value).Kind;
        var hits = await automations.TriggerHitsAsync(user, kind, picked!.Value, ct);
        return Recorded(ToolCalculators.TriggerCheck(picked.Label, hits, Chooser("trigger", "When", triggers, picked, t => t.Value, t => t.Label)), true);
    }

    private async Task<ToolRun> PredictionRangeAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = (await predictions.ListAsync(user, permissions, ct)).Predictions;
        var prediction = Pick(list, choices, "prediction", p => p.Code);
        // A subject belongs to its prediction, so one left from another falls back to the first.
        var subjects = prediction?.Subjects ?? [];
        var subject = subjects.FirstOrDefault(s => choices.TryGetValue("subject", out var named) && s.Subject == named) ?? subjects.FirstOrDefault();
        var choosers = new[]
        {
            Chooser("prediction", "Prediction", list, prediction, p => p.Code, p => p.Title),
            Chooser("subject", "About", subjects, subject, s => s.Subject, s => s.Subject),
        };
        return Recorded(ToolCalculators.PredictionRange(prediction, subject, choosers), subject is not null);
    }

    private async Task<ToolRun> SeasonAsync(UserRecord user, IReadOnlySet<string> permissions, Func<SeasonRunData?, ToolResultData> work, CancellationToken ct)
    {
        var run = (await seasons.GetAsync(user, permissions, ct)).Run;
        return Recorded(work(run), run is not null);
    }

    private async Task<ToolRun> ValueAsync(UserRecord user, IReadOnlySet<string> permissions, Func<ValueRecordData, ToolResultData> work, CancellationToken ct)
    {
        var record = await valueRecords.ValueRecordAsync(user, permissions, ct);
        return Recorded(work(record), record.TotalFindings > 0);
    }

    private async Task<ToolRun> FindingAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices,
        Func<MycroftFindingDetail?, ToolResultData> work, CancellationToken ct)
    {
        MycroftFindingDetail? detail = null;
        if (choices.TryGetValue("finding", out var chosen))
            detail = await findings.DetailAsync(user, permissions, Guid.TryParse(chosen, out var id) ? id : throw ApiException.NotFound(), ct);
        return Recorded(work(detail), detail is not null);
    }
}
