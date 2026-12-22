using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The read half, for the tool drawer.</summary>
public interface IPricingReader
{
    Task<PricingData> SheetAsync(UserRecord user, Guid propertyId, CancellationToken ct);
}

public interface IPricingService : IPricingReader
{
    Task<PricingData> ProposeAsync(UserRecord user, RateChangeRequest request, CancellationToken ct);
    Task<PricingData> DecideAsync(UserRecord user, Guid rateChangeId, DecisionRequest request, CancellationToken ct);
    Task<PricingData> WithdrawAsync(UserRecord user, Guid rateChangeId, CancellationToken ct);
    Task<PricingData> CreateConcessionAsync(UserRecord user, ConcessionRequest request, CancellationToken ct);
    Task<PricingData> EndConcessionAsync(UserRecord user, Guid concessionId, CancellationToken ct);
}

public sealed class PricingService(IPricingStore store, IAccessService access, IAuditLog audit, IClock clock) : IPricingService
{
    public const string Basis = "Rates are monthly per bed. Signed shares count lease records for the Fall term by floor plan and can differ from the occupancy snapshot. The surveyed rents are fictional.";
    private static readonly IReadOnlySet<string> Reasons = new HashSet<string>(StringComparer.Ordinal) { "ABOVE_MARKET", "BELOW_MARKET", "SLOW_LEASING", "STRONG_DEMAND", "COST_RECOVERY" };

    private DateTime Now => clock.UtcNow;
    private DateOnly Today => clock.Today;

    public async Task<PricingData> SheetAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        var s = await store.SheetAsync(user.Id, Now, Today, propertyId, ct) ?? throw ApiException.NotFound();
        var permissions = await access.PermissionsAsync(ct);
        var approve = permissions.Contains(PermissionCodes.PricingApprove);
        var signed = PricingPosition.Percent(s.FloorPlans.Sum(f => f.NextYearBeds), s.FloorPlans.Sum(f => f.TotalBeds));
        var plans = s.FloorPlans.Select(f =>
        {
            var premium = PricingPosition.Premium(f.NextRate, f.CompAverage);
            var planSigned = PricingPosition.Percent(f.NextYearBeds, f.TotalBeds);
            var projection = SellOutProjection.Project(f.TotalBeds, f.NextYearBeds, Today, s.NextTermStart,
                s.LastCycle.Where(d => d.FloorPlanKey == f.FloorPlanKey).Select(d => new SigningDay(d.DaysBeforeStart, d.Beds)).ToList());
            return new FloorPlanPricing(f.FloorPlanCode, f.FloorPlanName, f.Bedrooms, f.TotalBeds, f.CurrentRate, f.NextRate, f.CompLow,
                f.CompAverage is { } a ? Math.Round(a, 2) : null, f.CompHigh, premium, PricingPosition.Percent(f.LastYearBeds, f.TotalBeds), planSigned,
                PricingPosition.Position(premium, planSigned, signed), projection.Date, projection.FillPercent);
        }).ToList();
        var changes = s.RateChanges.Select(r => new RateChangeData(r.RateChangeId, r.FloorPlanCode, r.FloorPlanName, r.CurrentRate, r.ProposedRate, r.ReasonCode, r.StatusCode,
            r.RequestedByName, r.RequestedAtUtc, r.DecidedByName, approve && r.StatusCode == "PENDING" && r.RequesterKey != user.Id, r.StatusCode == "PENDING" && r.RequesterKey == user.Id)).ToList();
        var concessions = s.Concessions.Select(x => new ConcessionData(x.ConcessionId, x.FloorPlanName, x.ProgramName, x.AmountPerBed, x.BedCap, x.BedsUsed, x.StartDate, x.EndDate, x.StatusCode, x.BedsUsed > x.BedCap)).ToList();
        return new PricingData(propertyId, s.PropertyName, s.CurrencyCode, s.CurrentYearName, s.NextYearName, signed, plans, changes, concessions, permissions.Contains(PermissionCodes.PricingPropose), Basis,
            WorklistCharts.Pricing(plans, Today, s.NextTermStart, s.Rent, s.RateHistory, s.Spread));
    }

    public async Task<PricingData> ProposeAsync(UserRecord user, RateChangeRequest request, CancellationToken ct)
    {
        var reason = request.ReasonCode?.Trim().ToUpperInvariant();
        if (request.PropertyId is not { } propertyId) throw Field("propertyId", "Choose a property.");
        if (string.IsNullOrWhiteSpace(request.FloorPlanCode)) throw Field("floorPlanCode", "Choose a floor plan.");
        if (request.ProposedRate is not { } rate || rate <= 0) throw Field("proposedRate", "Enter a rate above zero.");
        if (reason is null || !Reasons.Contains(reason)) throw Field("reasonCode", "Choose a reason from the list.");
        var (result, id) = await store.ProposeAsync(user.Id, Now, Today, propertyId, request.FloorPlanCode.Trim(), rate, reason, PricingPosition.WithinChangeLimit, ct);
        if (result == PricingResult.OutOfLimit) throw Field("proposedRate", $"A change may move the rate by at most {PricingParameters.MaxChangePercent:0} percent.");
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "RATE_CHANGE_PROPOSED", "RATE_CHANGE", id, AuditOutcome.Success, new { rate, reason }, ct);
        return await SheetAsync(user, propertyId, ct);
    }

    public async Task<PricingData> DecideAsync(UserRecord user, Guid rateChangeId, DecisionRequest request, CancellationToken ct)
    {
        if (request.Approve is not { } approve) throw Field("approve", "Approve or reject.");
        var (result, propertyId) = await store.DecideAsync(user.Id, Now, rateChangeId, approve, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, approve ? "RATE_CHANGE_APPROVED" : "RATE_CHANGE_REJECTED", "RATE_CHANGE", rateChangeId, AuditOutcome.Success, null, ct);
        return await SheetAsync(user, propertyId!.Value, ct);
    }

    public async Task<PricingData> WithdrawAsync(UserRecord user, Guid rateChangeId, CancellationToken ct)
    {
        var (result, propertyId) = await store.WithdrawAsync(user.Id, Now, rateChangeId, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "RATE_CHANGE_WITHDRAWN", "RATE_CHANGE", rateChangeId, AuditOutcome.Success, null, ct);
        return await SheetAsync(user, propertyId!.Value, ct);
    }

    public async Task<PricingData> CreateConcessionAsync(UserRecord user, ConcessionRequest request, CancellationToken ct)
    {
        var name = request.ProgramName?.Trim();
        if (request.PropertyId is not { } propertyId) throw Field("propertyId", "Choose a property.");
        if (string.IsNullOrEmpty(name) || name.Length > 120) throw Field("programName", "Enter a name of up to 120 characters.");
        if (request.AmountPerBed is not (> 0 and <= 5000)) throw Field("amountPerBed", "Enter an amount from 1 to 5000.");
        if (request.BedCap is not (> 0 and <= 5000)) throw Field("bedCap", "Enter a bed cap from 1 to 5000.");
        var id = await store.CreateConcessionAsync(user.Id, Now, Today, propertyId, name, request.AmountPerBed.Value, request.BedCap.Value, ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "CONCESSION_STARTED", "CONCESSION", id, AuditOutcome.Success, null, ct);
        return await SheetAsync(user, propertyId, ct);
    }

    public async Task<PricingData> EndConcessionAsync(UserRecord user, Guid concessionId, CancellationToken ct)
    {
        var (result, propertyId) = await store.EndConcessionAsync(user.Id, Now, Today, concessionId, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "CONCESSION_ENDED", "CONCESSION", concessionId, AuditOutcome.Success, null, ct);
        return await SheetAsync(user, propertyId!.Value, ct);
    }

    private static void Check(PricingResult result)
    {
        if (result == PricingResult.NotFound) throw ApiException.NotFound();
        if (result == PricingResult.Conflict) throw ApiException.Conflict("That has already changed, or a change for this floor plan is already waiting.");
        if (result == PricingResult.SelfDecision) throw ApiException.Forbidden("A rate change is decided by someone other than the person who proposed it.");
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
}
