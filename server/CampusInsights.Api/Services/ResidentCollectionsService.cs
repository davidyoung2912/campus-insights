using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The read half, for the tool drawer.</summary>
public interface ICollectionsReader
{
    Task<ResidentCollectionsData> GetAsync(UserRecord user, Guid propertyId, CancellationToken ct);
}

public interface IResidentCollectionsService : ICollectionsReader
{
    Task<ResidentCollectionsData> SetCaseAsync(UserRecord user, Guid accountId, CollectionCaseRequest request, CancellationToken ct);
    Task<ResidentCollectionsData> RequestWriteOffAsync(UserRecord user, Guid accountId, WriteOffRequestBody request, CancellationToken ct);
    Task<ResidentCollectionsData> DecideWriteOffAsync(UserRecord user, Guid writeOffId, DecisionRequest request, CancellationToken ct);
}

public sealed class ResidentCollectionsService(IResidentCollectionsStore store, IAccessService access, IAuditLog audit, IClock clock) : IResidentCollectionsService
{
    public const string Basis = "Resident accounts are fictional codes and units, never names. These balances come from the resident charge records; the finance receivables report is a separate snapshot and the two do not match line by line.";
    public const int WorklistSize = 100;
    private static readonly IReadOnlySet<string> Stages = new HashSet<string>(StringComparer.Ordinal) { "REMINDER", "GUARANTOR", "PLAN", "ESCALATED", "CLOSED" };
    private static readonly IReadOnlySet<string> Reasons = new HashSet<string>(StringComparer.Ordinal) { "UNCOLLECTABLE", "DISPUTE_UPHELD", "SMALL_BALANCE", "BILLING_ERROR" };

    private DateTime Now => clock.UtcNow;
    private DateOnly Today => clock.Today;

    public async Task<ResidentCollectionsData> GetAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        var ledger = await store.LedgerAsync(user.Id, Now, propertyId, ct) ?? throw ApiException.NotFound();
        var approve = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.CollectionsApprove);
        var today = Today;
        var positions = ResidentCollectionsCalculator.Positions(ledger.Charges, today);
        var accounts = ledger.Accounts.ToDictionary(a => a.AccountKey);
        var behind = positions.Where(p => p.PastDue > 0 && accounts.ContainsKey(p.AccountKey)).OrderByDescending(p => p.PastDue).ThenByDescending(p => p.OldestDays).ThenBy(p => p.AccountKey).ToList();
        var rows = behind.Select(p =>
        {
            var a = accounts[p.AccountKey];
            return new CollectionAccountData(a.AccountId, a.AccountCode, a.UnitCode, a.HasGuarantor, p.PastDue, p.OldestDays, a.StageCode, a.PromiseDate, a.PromiseAmount,
                ResidentCollectionsCalculator.PromiseBroken(a.PromiseDate, p.PastDue, today), a.PendingWriteOff);
        }).ToList();
        var aging = ResidentCollectionsCalculator.Buckets.Select(b => new ResidentAgingBucket(b, positions.Where(p => p.BucketCode == b).Sum(p => p.OpenBalance), positions.Count(p => p.BucketCode == b))).ToList();
        return new ResidentCollectionsData(propertyId, ledger.PropertyName, ledger.CurrencyCode, today, positions.Sum(p => p.OpenBalance), positions.Sum(p => p.PastDue), behind.Count, ledger.Accounts.Count,
            rows.Count(r => r.PromiseBroken), aging,
            ResidentCollectionsCalculator.RollRates(ledger.Charges, today).Select(r => new RollRateData(r.From, r.To, r.Accounts)).ToList(),
            ResidentCollectionsCalculator.Curve(ledger.Charges, today).Select(c => new CollectionCurvePoint(c.DueDate, c.Billed, c.Day5, c.Day30, c.ToDate)).ToList(),
            rows.Take(WorklistSize).ToList(), rows.Count,
            ledger.WriteOffs.Select(w => new WriteOffData(w.WriteOffId, w.AccountCode, w.Amount, w.ReasonCode, w.RequestedByName, w.RequestedAtUtc, approve && w.RequesterKey != user.Id)).ToList(), Basis,
            WorklistCharts.Collections(ledger.Charges, ledger.Accounts.Select(a => (a.StageCode, a.PromiseDate, rows.Any(r => r.AccountId == a.AccountId && r.PromiseBroken))).ToList(), today));
    }

    public async Task<ResidentCollectionsData> SetCaseAsync(UserRecord user, Guid accountId, CollectionCaseRequest request, CancellationToken ct)
    {
        var stage = request.StageCode?.Trim().ToUpperInvariant();
        if (stage is null || !Stages.Contains(stage)) throw Field("stageCode", "Choose a step from the list.");
        if (request.PromiseDate is { } d && (d < Today || d > Today.AddDays(180))) throw Field("promiseDate", "A promise date is from today to six months ahead.");
        if ((request.PromiseDate is null) != (request.PromiseAmount is null)) throw Field("promiseAmount", "A promise needs both a date and an amount.");
        if (request.PromiseAmount is <= 0) throw Field("promiseAmount", "Enter an amount above zero.");
        var (result, propertyId) = await store.SetCaseAsync(user.Id, Now, accountId, stage, request.PromiseDate, request.PromiseAmount, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "COLLECTION_STEP_RECORDED", "RESIDENT_ACCOUNT", accountId, AuditOutcome.Success, new { stage }, ct);
        return await GetAsync(user, propertyId!.Value, ct);
    }

    public async Task<ResidentCollectionsData> RequestWriteOffAsync(UserRecord user, Guid accountId, WriteOffRequestBody request, CancellationToken ct)
    {
        var reason = request.ReasonCode?.Trim().ToUpperInvariant();
        if (request.Amount is not { } amount || amount <= 0) throw Field("amount", "Enter an amount above zero.");
        if (reason is null || !Reasons.Contains(reason)) throw Field("reasonCode", "Choose a reason from the list.");
        var (result, propertyId, id) = await store.RequestWriteOffAsync(user.Id, Now, Today, accountId, amount, reason, ct);
        if (result == CollectionsResult.TooMuch) throw Field("amount", "That is more than the account owes past due.");
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "WRITE_OFF_REQUESTED", "WRITE_OFF", id, AuditOutcome.Success, new { amount, reason }, ct);
        return await GetAsync(user, propertyId!.Value, ct);
    }

    public async Task<ResidentCollectionsData> DecideWriteOffAsync(UserRecord user, Guid writeOffId, DecisionRequest request, CancellationToken ct)
    {
        if (request.Approve is not { } approve) throw Field("approve", "Approve or reject.");
        var (result, propertyId) = await store.DecideWriteOffAsync(user.Id, Now, writeOffId, approve, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, approve ? "WRITE_OFF_APPROVED" : "WRITE_OFF_REJECTED", "WRITE_OFF", writeOffId, AuditOutcome.Success, null, ct);
        return await GetAsync(user, propertyId!.Value, ct);
    }

    private static void Check(CollectionsResult result)
    {
        if (result == CollectionsResult.NotFound) throw ApiException.NotFound();
        if (result == CollectionsResult.Conflict) throw ApiException.Conflict("That has already changed, or a write-off for this account is already waiting.");
        if (result == CollectionsResult.SelfDecision) throw ApiException.Forbidden("A write-off is decided by someone other than the person who asked for it.");
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
}
