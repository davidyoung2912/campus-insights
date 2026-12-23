using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The operations, commercial, resident, partner, legal and data desk tools (TE5). Each reads through the same service as its page, as the person.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? OfficeTool(string code, UserRecord user, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "sla-recovery" => FacilitiesAsync(user.Id, scope, (r, _) => ToolCalculators.SlaRecovery(r.Metrics.SlaCompliance, inputs), ct),
        "vendor-median" => SpendAsync(user.Id, scope, r => ToolCalculators.VendorMedian(r.Vendors, choices), ct),
        "spend-concentration" => SpendAsync(user.Id, scope, r => ToolCalculators.SpendConcentration(r.Vendors, r.CurrencyCode, inputs), ct),
        "triage-order" => MaintenanceAsync(user, scope, choices, ToolCalculators.TriageOrder, ct),
        "pm-catch-up" => MaintenanceAsync(user, scope, choices, (m, c) => ToolCalculators.PmCatchUp(m, inputs, c), ct),
        "replace-cap" => MaintenanceAsync(user, scope, choices, (m, c) => ToolCalculators.ReplaceCap(m, inputs, c), ct),
        "turn-daily" => TurnBoardAsync(user, scope, choices, ToolCalculators.TurnDaily, ct),
        "turn-split" => TurnBoardAsync(user, scope, choices, ToolCalculators.TurnSplit, ct),
        "turn-calls" => TurnBoardAsync(user, scope, choices, ToolCalculators.TurnCalls, ct),
        "vendor-quality" => VendorQualityAsync(user, choices, ct),
        "review-age" => ReviewAgeAsync(user, ct),
        "step-saved" => StepSavedAsync(user, scope, inputs, choices, ct),
        "revenue-mix" => PricingAsync(user, scope, choices, (p, c) => ToolCalculators.RevenueMix(p, inputs, c), ct),
        "concession-burn" => PricingAsync(user, scope, choices, (p, c) => ToolCalculators.ConcessionBurn(p, scope.AsOf, c), ct),
        "spend-for-leases" => SpendForLeasesAsync(user.Id, scope, inputs, ct),
        "chase-calls" => CollectionsAsync(user, scope, choices, (d, c) => ToolCalculators.ChaseCalls(d, inputs, c), ct),
        "buckets-next" => CollectionsAsync(user, scope, choices, ToolCalculators.BucketsNext, ct),
        "ack-chase" => AckChaseAsync(user, scope, ct),
        "send-date" => Task.FromResult(SendDateRun(scope, choices)),
        "agreement-brief" => AgreementsAsync(user.Id, scope, l => ToolCalculators.AgreementBrief(l, scope.AsOf, choices), ct),
        "delivery-needed" => AgreementsAsync(user.Id, scope, l => ToolCalculators.DeliveryNeeded(l, scope.AsOf, choices), ct),
        "dpi-trend" => DpiTrendAsync(user.Id, scope, choices, ct),
        "owner-load" => OwnerLoadAsync(user.Id, scope, ct),
        "freshness-next" => FreshnessNextAsync(ct),
        "recovery-order" => RecoveryOrderAsync(ct),
        _ => null,
    };

    private async Task<ToolRun> SpendAsync(long userKey, ToolScope s, Func<ProcurementResult, ToolResultData> work, CancellationToken ct)
    {
        var (from, to) = expenses.ResolvePeriod(s.AsOf, null, null);
        var r = await expenses.AnalyseAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(work(r), r.Quality, r.Vendors.Count > 0);
    }

    private async Task<ToolRun> MaintenanceAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<MaintenanceData?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var data = property is null ? null : await turnBoard.MaintenanceAsync(user, property.PropertyId, ct);
        return Recorded(work(data, chooser), data is not null);
    }

    private async Task<ToolRun> TurnBoardAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<TurnBoardData?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var board = property is null ? null : await turnBoard.BoardAsync(user, property.PropertyId, ct);
        return Recorded(work(board, chooser), board is not null);
    }

    private async Task<ToolRun> PricingAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<PricingData?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var sheet = property is null ? null : await pricing.SheetAsync(user, property.PropertyId, ct);
        return Recorded(work(sheet, chooser), sheet is not null);
    }

    private async Task<ToolRun> CollectionsAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<ResidentCollectionsData?, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var data = property is null ? null : await collections.GetAsync(user, property.PropertyId, ct);
        return Recorded(work(data, chooser), data is not null);
    }

    private async Task<ToolRun> VendorQualityAsync(UserRecord user, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var r = await crewPerformance.ScopeAsync(user, ct);
        var companies = r.Companies.Where(c => c.CompanyId is not null).OrderBy(c => c.CompanyName, StringComparer.Ordinal).ToList();
        var company = Pick(companies, choices, "company", c => c.CompanyId.ToString()!);
        var chooser = Chooser("company", "Company", companies, company, c => c.CompanyId.ToString()!, c => c.CompanyName);
        return Recorded(ToolCalculators.VendorQuality(company, r.From, r.To, chooser), company is not null);
    }

    private async Task<ToolRun> ReviewAgeAsync(UserRecord user, CancellationToken ct) =>
        Recorded(ToolCalculators.ReviewAge(await crewReviews.QueueAsync(user, ct), clock.Today), true);

    private async Task<ToolRun> StepSavedAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var r = await processTimes.ProcessTimeAsync(user, s.Filter.PropertyId, ct);
        return Recorded(ToolCalculators.StepSaved(r.Processes, choices, inputs), r.Processes.Count > 0);
    }

    private async Task<ToolRun> SpendForLeasesAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var (start, end) = marketing.ResolvePeriod(s.AsOf, null, null);
        var r = await marketing.ChannelsAsync(userKey, s.AsOf, start, end, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(ToolCalculators.SpendForLeases(r.Channels, r.CurrencyCode, inputs), r.Quality, r.PropertiesWithData > 0);
    }

    private async Task<ToolRun> AckChaseAsync(UserRecord user, ToolScope s, CancellationToken ct) =>
        Recorded(ToolCalculators.AckChase(await residentComms.PageAsync(user, s.Filter.PropertyId, false, ct)), true);

    /// <summary>The templates are product text, so nothing is read.</summary>
    private ToolRun SendDateRun(ToolScope s, IReadOnlyDictionary<string, string> choices)
    {
        var needBy = choices.TryGetValue("needBy", out var written) ? DateOnly.ParseExact(written, "yyyy-MM-dd", CultureInfo.InvariantCulture) : s.AsOf.AddDays(OfficeToolParameters.NeedByDays);
        return Recorded(ToolCalculators.SendDate(ResidentCommsRules.Sendable, s.AsOf, needBy, choices), true);
    }

    private async Task<ToolRun> AgreementsAsync(long userKey, ToolScope s, Func<IReadOnlyList<AgreementResult>, ToolResultData> work, CancellationToken ct)
    {
        var (from, to) = partnerships.ResolvePeriod(s.AsOf, null, null);
        var r = await partnerships.PartnershipsAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        RequireProperty(s, r.AgreementsInScope);
        return new ToolRun(work(r.Agreements), r.Quality, r.Agreements.Count > 0);
    }

    private async Task<ToolRun> DpiTrendAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var now = await investors.InvestorAsync(userKey, s.AsOf, ct);
        var vehicles = now.Vehicles.OrderBy(v => v.Vehicle.VehicleName, StringComparer.Ordinal).ToList();
        var vehicle = Pick(vehicles, choices, "vehicle", v => v.Vehicle.VehicleId.ToString());
        var chooser = Chooser("vehicle", "Vehicle", vehicles, vehicle, v => v.Vehicle.VehicleId.ToString(), v => v.Vehicle.VehicleName);
        var points = new List<CapitalPoint>();
        if (vehicle is not null)
        {
            for (var back = 0; back < OfficeToolParameters.Quarters; back++)
            {
                var date = s.AsOf.AddMonths(-3 * back);
                var then = back == 0 ? vehicle : (await investors.InvestorAsync(userKey, date, ct)).Vehicles.FirstOrDefault(v => v.Vehicle.VehicleId == vehicle.Vehicle.VehicleId);
                if (then is not null) points.Add(new CapitalPoint(date, then.DistributionsToPaidIn.Value, then.Vehicle.Committed - then.Vehicle.Contributed));
            }
        }
        return new ToolRun(ToolCalculators.DpiTrend(vehicle?.Vehicle.VehicleName, vehicle?.Vehicle.CurrencyCode, points, chooser), now.Quality, vehicle is not null);
    }

    private async Task<ToolRun> OwnerLoadAsync(long userKey, ToolScope s, CancellationToken ct)
    {
        var r = await legal.LegalAsync(userKey, s.AsOf, ct);
        return new ToolRun(ToolCalculators.OwnerLoad(r.Vehicles, s.AsOf), r.Quality, r.Vehicles.Count > 0);
    }

    private async Task<ToolRun> FreshnessNextAsync(CancellationToken ct)
    {
        var list = await datasets.DatasetsAsync(null, ct);
        var uncertified = MetricRegistry.All.Where(m => !MetricRegistry.IsCertified(m.CertificationStatusCode)).Select(m => m.Name).Order(StringComparer.Ordinal).ToList();
        return Recorded(ToolCalculators.FreshnessNext(list, clock.UtcNow, uncertified), list.Count > 0);
    }

    private async Task<ToolRun> RecoveryOrderAsync(CancellationToken ct)
    {
        var list = await datasets.DatasetsAsync(null, ct);
        return Recorded(ToolCalculators.RecoveryOrder(list), list.Count > 0);
    }
}
