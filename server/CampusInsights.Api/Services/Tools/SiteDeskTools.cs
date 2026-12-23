using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The building, people, risk and shared service review tools (TE3). Each reads its review's own records, with the same property check as the review.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? SiteDeskTool(string code, long userKey, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "utility-bridge" => DeskAsync(userKey, scope, async r => ToolCalculators.UtilityBridge(await reviews.UtilitiesAsync(r, ct), r.AsOf, choices), ct),
        "overage-split" => DeskAsync(userKey, scope, async r => ToolCalculators.OverageSplit((await reviews.UtilitiesAsync(r, ct)).Overage, await NamesAsync(r, ct), choices), ct),
        "tariff-trial" => DeskAsync(userKey, scope, async r => ToolCalculators.TariffTrial(await reviews.UtilitiesAsync(r, ct), r.AsOf, inputs, choices), ct),
        "energy-payback" => DeskAsync(userKey, scope, async r => ToolCalculators.EnergyPayback(await reviews.EnergyAsync(r, ct), await NamesAsync(r, ct)), ct),
        "intensity-cut" => DeskAsync(userKey, scope, async r => ToolCalculators.IntensityCut((await reviews.EnergyAsync(r, ct)).Years, await NamesAsync(r, ct)), ct),
        "repeat-units" => DeskAsync(userKey, scope, async r => ToolCalculators.RepeatUnits((await reviews.ConditionAsync(r, ct)).Issues, r.AsOf, await NamesAsync(r, ct)), ct),
        "treatment-days" => DeskAsync(userKey, scope, async r => ToolCalculators.TreatmentDays((await reviews.ConditionAsync(r, ct)).Issues, inputs), ct),
        "replace-order" => DeskAsync(userKey, scope, async r => ToolCalculators.ReplaceOrder((await reviews.ConditionAsync(r, ct)).Units, await NamesAsync(r, ct)), ct),
        "service-credit" => DeskAsync(userKey, scope, async r => ToolCalculators.ServiceCredit(await reviews.NetworkAsync(r, ct), r.AsOf, await NamesAsync(r, ct)), ct),
        "uptime-recovery" => DeskAsync(userKey, scope, async r => ToolCalculators.UptimeRecovery(await reviews.NetworkAsync(r, ct), r.AsOf, await NamesAsync(r, ct)), ct),
        "network-notice" => DeskAsync(userKey, scope, async r => ToolCalculators.NetworkNotice(await reviews.NetworkAsync(r, ct), r.AsOf, await NamesAsync(r, ct), choices), ct),
        "key-charges" => DeskAsync(userKey, scope, async r => ToolCalculators.KeyCharges((await reviews.AccessAsync(r, ct)).Keys, await reviews.RecordsAsync(r, "access", ct), r.AsOf, await NamesAsync(r, ct), inputs), ct),
        "patrol-short" => DeskAsync(userKey, scope, async r => ToolCalculators.PatrolShort((await reviews.AccessAsync(r, ct)).Patrols, r.AsOf, await NamesAsync(r, ct)), ct),
        "door-ageing" => DeskAsync(userKey, scope, async r => ToolCalculators.DoorAgeing((await reviews.AccessAsync(r, ct)).Faults, r.AsOf, await NamesAsync(r, ct)), ct),
        "vacancy-coverage" => DeskAsync(userKey, scope, async r => ToolCalculators.VacancyCoverage((await reviews.PeopleAsync(r, ct)).Positions, inputs, choices), ct),
        "load-after-hire" => DeskAsync(userKey, scope, async r => ToolCalculators.LoadAfterHire(await reviews.PeopleAsync(r, ct), r.AsOf, inputs, choices), ct),
        "payroll-effect" => DeskAsync(userKey, scope, async r => ToolCalculators.PayrollEffect(await reviews.PeopleAsync(r, ct), await NamesAsync(r, ct)), ct),
        "mitigation-score" => DeskAsync(userKey, scope, async r => ToolCalculators.MitigationScore((await reviews.RiskAsync(r, ct)).Risks, await NamesAsync(r, ct), inputs, choices), ct),
        "claims-premium" => DeskAsync(userKey, scope, async r => ToolCalculators.ClaimsPremium(await reviews.RiskAsync(r, ct), r.AsOf), ct),
        "relocation-room" => DeskAsync(userKey, scope, async r =>
        {
            // Beds may be found at any property the person may see.
            var all = r with { PropertyId = null };
            var events = (await reviews.EmergenciesAsync(r, ct)).Events;
            var occupancy = await reviews.BenchmarkAsync(all, BenchmarkReviews.PhysicalOccupancy, ct);
            return ToolCalculators.RelocationRoom(events, occupancy, await reviews.PropertiesAsync(all, ct), choices);
        }, ct),
        "drill-calendar" => DeskAsync(userKey, scope, async r => ToolCalculators.DrillCalendar((await reviews.EmergenciesAsync(r, ct)).Plans, r.AsOf, await NamesAsync(r, ct)), ct),
        "training-floor" => DeskAsync(userKey, scope, async r => ToolCalculators.TrainingFloor((await reviews.LicencesAsync(r, ct)).Training, await NamesAsync(r, ct)), ct),
        "sign-off-ready" => DeskAsync(userKey, scope, async r => ToolCalculators.SignOffReady(await reviews.LicencesAsync(r, ct), r.AsOf, await NamesAsync(r, ct)), ct),
        "central-effect" => DeskAsync(userKey, scope, async r => ToolCalculators.CentralEffect((await reviews.SharedServiceAsync(r, ct)).Work, choices), ct),
        "queue-rebalance" => DeskAsync(userKey, scope, async r => ToolCalculators.QueueRebalance((await reviews.SharedServiceAsync(r, ct)).Queues, inputs), ct),
        "target-hit-rate" => DeskAsync(userKey, scope, async r => ToolCalculators.TargetHitRate((await reviews.SharedServiceAsync(r, ct)).Work, inputs, choices), ct),
        "sample-size" => DeskAsync(userKey, scope, async r => ToolCalculators.SampleSize((await reviews.ControlAsync(r, ct)).Controls, choices), ct),
        "untested-plan" => DeskAsync(userKey, scope, async r => ToolCalculators.UntestedPlan(await reviews.ControlAsync(r, ct), r.AsOf, await NamesAsync(r, ct), inputs), ct),
        _ => null,
    };
}
