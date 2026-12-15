using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilyMoneyService
{
    Task<FamilyChargesData> ChargesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    /// <summary>The simulated payment page, confirmed: the authority's reference is recorded against a charge that is still due.</summary>
    Task<FamilyPayResult> PayAsync(UserRecord user, Guid? relationshipId, Guid chargeId, CancellationToken ct);
}

/// <summary>
/// FAM3. A person reads and pays only through their own family relationship, only for the charges raised for that kind of relationship, and only if the catalogue gives it the Money tab.
/// The amount is never taken from the request. The store repeats the ownership and state test in its UPDATE so a second request cannot slip through. A payment is audited with the
/// charge code only: no amount, reference, card or bank detail exists to record.
/// </summary>
public sealed class FamilyMoneyService(IFamilyMoneyStore store, IAuditLog audit, IClock clock) : IFamilyMoneyService
{
    public async Task<FamilyChargesData> ChargesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var (rows, rule) = await LoadAsync(user, relationshipId, ct);
        var today = clock.Today;
        var code = rows.Relationship.RelationshipCode;
        var charges = rows.Charges.Select(c =>
        {
            var due = DateOnly.FromDateTime(c.DueDate);
            return new FamilyChargeData(c.PublicId, c.ChargeCode, FamilyMoneyRules.ChargeTitle(c.ChargeCode), FamilyMoneyRules.ChargeExplanation(c.ChargeCode), c.Amount, due,
                FamilyMoneyRules.State(c.StatusCode, due, today), FamilyMoneyRules.DaysLeft(c.StatusCode, due, today), c.PaidAtUtc, c.ConfirmationReference, FamilyMoneyRules.CanPay(code, c.StatusCode));
        }).ToList();
        var balance = FamilyMoneyRules.BalanceDue(rows.Charges.Select(c => (c.Amount, c.StatusCode)));
        return new FamilyChargesData(code, rule.Name, rows.Relationship.PropertyName, today, FamilyMoneyRules.Currency, balance, charges,
            "These are the charges raised for your kind of relationship, read from the system that owns them; this app keeps no ledger. Paying opens a simulated payment page: no card or bank details are ever entered here and nothing is sent to a payment provider.");
    }

    public async Task<FamilyPayResult> PayAsync(UserRecord user, Guid? relationshipId, Guid chargeId, CancellationToken ct)
    {
        var (rows, _) = await LoadAsync(user, relationshipId, ct);
        var charge = rows.Charges.FirstOrDefault(c => c.PublicId == chargeId) ?? throw ApiException.NotFound();
        if (!FamilyMoneyRules.CanPay(rows.Relationship.RelationshipCode, charge.StatusCode))
            throw ApiException.Conflict("This charge cannot be paid right now. It may already be paid.");
        var reference = FamilyMoneyRules.PaymentReference(chargeId);
        if (!await store.PayAsync(user.Id, rows.Relationship.PublicId, chargeId, reference, clock.UtcNow, ct)) throw ApiException.Conflict("This charge has already changed. Reload and check its status.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CHARGE_PAID", "FamilyCharge", chargeId, AuditOutcome.Success, new { charge = charge.ChargeCode, simulated = true }, ct);
        return new FamilyPayResult(chargeId, FamilyMoneyRules.Paid, reference, charge.Amount, FamilyMoneyRules.Currency, true);
    }

    private async Task<(FamilyMoneyRows Rows, ConstituentRelationshipRule Rule)> LoadAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var rule = ConstituentCatalog.Find("family", rows.Relationship.RelationshipCode);
        if (rule is null || !rule.Tabs.Contains(FamilyMoneyRules.RequiredTab)) throw ApiException.Forbidden("Your relationship does not include these pages.");
        return (rows, rule);
    }
}
