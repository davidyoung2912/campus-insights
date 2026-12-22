using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A payer's own access in force. The key stays inside the data layer and the service.</summary>
public sealed class PayerContext
{
    public long RelationshipKey { get; set; }
    public long ResidentProfileKey { get; set; }
    public string? PropertyName { get; set; }
}

public sealed class PayerMandateRow
{
    public string SourceReference { get; set; } = "";
    public string BasisCode { get; set; } = "";
    public DateTime EffectiveDate { get; set; }
    public DateTime ExpiryDate { get; set; }
}

public sealed class PayerPaymentRow
{
    public string ReferenceCode { get; set; } = "";
    public string ChargeCode { get; set; } = "";
    public string ChargeStatusCode { get; set; } = "";
    public string? StatementReference { get; set; }
    public string? ConfirmationReference { get; set; }
    public decimal Amount { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class PayerChargeRow
{
    public string ChargeCode { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public string StatusCode { get; set; } = "";
}

public sealed class PayerAutopayRow
{
    public decimal LimitAmount { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime StartedAtUtc { get; set; }
}

public sealed class PayerCaseRow
{
    public string ReferenceCode { get; set; } = "";
    public string TopicCode { get; set; } = "";
    public string MessageText { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string? AnswerText { get; set; }
    public string? TransactionReference { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
}

/// <summary>Every method but the first takes keys the first returned for the signed-in person, so no caller can name another relationship.</summary>
public interface IFamilyPayerStore
{
    /// <summary>The person's own PAYER relationship in force (the one named, or the oldest). Null when there is none.</summary>
    Task<PayerContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    Task<PayerMandateRow?> MandateAsync(long relationshipKey, CancellationToken ct);
    Task<IReadOnlyList<PayerChargeRow>> ChargesAsync(long residentProfileKey, CancellationToken ct);
    /// <summary>This relationship's payments, newest first.</summary>
    Task<IReadOnlyList<PayerPaymentRow>> PaymentsAsync(long relationshipKey, CancellationToken ct);
    Task<PayerAutopayRow?> AutopayAsync(long relationshipKey, CancellationToken ct);
    /// <summary>Ends any live mandate and records the new one.</summary>
    Task SetAutopayAsync(long relationshipKey, decimal limit, DateOnly endDate, DateTime nowUtc, CancellationToken ct);
    Task<bool> EndAutopayAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<PayerCaseRow>> CasesAsync(long relationshipKey, CancellationToken ct);
    /// <summary>False when the person already has <paramref name="maxOpen"/> questions waiting.</summary>
    Task<bool> AddCaseAsync(long relationshipKey, string reference, string topicCode, string message, string? transactionReference, int maxOpen, DateTime nowUtc, CancellationToken ct);
}

/// <summary>The end date of a relationship's payer authority, for the money pages that close once it has passed. Expects the relationship as <c>r</c>.</summary>
public static class FamilyPayerSql
{
    public const string ExpiryDate = "(SELECT CAST(m.ExpiryDate AS DATETIME2(3)) FROM app.FamilyPayerMandate m WHERE m.RelationshipKey = r.RelationshipKey)";
}

public sealed class DapperFamilyPayerStore(IDbConnectionFactory db) : IFamilyPayerStore
{
    public async Task<PayerContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<PayerContext>(new CommandDefinition("""
            SELECT TOP (1) r.RelationshipKey, r.ResidentProfileKey, p.PropertyName
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.RelationshipCode = N'PAYER' AND r.StatusCode = N'ACTIVE'
              AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
    }

    public async Task<PayerMandateRow?> MandateAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<PayerMandateRow>(new CommandDefinition("""
            SELECT SourceReference, BasisCode, CAST(EffectiveDate AS DATETIME2(3)) AS EffectiveDate, CAST(ExpiryDate AS DATETIME2(3)) AS ExpiryDate
            FROM app.FamilyPayerMandate WHERE RelationshipKey = @relationshipKey
            """, new { relationshipKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<PayerChargeRow>> ChargesAsync(long residentProfileKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PayerChargeRow>(new CommandDefinition("""
            SELECT ChargeCode, Amount, CAST(DueDate AS DATETIME2(3)) AS DueDate, StatusCode FROM app.FamilyCharge
            WHERE ResidentProfileKey = @residentProfileKey AND RelationshipCode = N'PAYER' ORDER BY DueDate, FamilyChargeKey
            """, new { residentProfileKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PayerPaymentRow>> PaymentsAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PayerPaymentRow>(new CommandDefinition("""
            SELECT TOP (100) a.ReferenceCode, f.ChargeCode, f.StatusCode AS ChargeStatusCode, f.StatementReference, a.ConfirmationReference, a.Amount, a.StatusCode, a.CreatedAtUtc, a.UpdatedAtUtc
            FROM app.FamilyPaymentAttempt a JOIN app.FamilyCharge f ON f.FamilyChargeKey = a.FamilyChargeKey
            WHERE a.RelationshipKey = @relationshipKey ORDER BY a.CreatedAtUtc DESC, a.FamilyPaymentAttemptKey DESC
            """, new { relationshipKey }, cancellationToken: ct))).ToList();
    }

    public async Task<PayerAutopayRow?> AutopayAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<PayerAutopayRow>(new CommandDefinition("""
            SELECT LimitAmount, CAST(EndDate AS DATETIME2(3)) AS EndDate, StartedAtUtc FROM app.FamilyAutopay WHERE RelationshipKey = @relationshipKey AND EndedAtUtc IS NULL
            """, new { relationshipKey }, cancellationToken: ct));
    }

    public async Task SetAutopayAsync(long relationshipKey, decimal limit, DateOnly endDate, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            UPDATE app.FamilyAutopay WITH (UPDLOCK, HOLDLOCK) SET EndedAtUtc = @nowUtc WHERE RelationshipKey = @relationshipKey AND EndedAtUtc IS NULL;
            INSERT INTO app.FamilyAutopay(RelationshipKey, LimitAmount, EndDate, StartedAtUtc) VALUES (@relationshipKey, @limit, @endDate, @nowUtc);
            COMMIT TRANSACTION;
            """, new { relationshipKey, limit, endDate = endDate.ToDateTime(TimeOnly.MinValue), nowUtc }, cancellationToken: ct));
    }

    public async Task<bool> EndAutopayAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.FamilyAutopay SET EndedAtUtc = @nowUtc WHERE RelationshipKey = @relationshipKey AND EndedAtUtc IS NULL",
            new { relationshipKey, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<PayerCaseRow>> CasesAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PayerCaseRow>(new CommandDefinition("""
            SELECT TOP (20) ReferenceCode, TopicCode, MessageText, StatusCode, AnswerText, TransactionReference, CreatedAtUtc, AnsweredAtUtc
            FROM app.FamilySupportCase WHERE RelationshipKey = @relationshipKey ORDER BY CreatedAtUtc DESC
            """, new { relationshipKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> AddCaseAsync(long relationshipKey, string reference, string topicCode, string message, string? transactionReference, int maxOpen, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.FamilySupportCase(RelationshipKey, ReferenceCode, TopicCode, MessageText, TransactionReference, CreatedAtUtc)
            SELECT @relationshipKey, @reference, @topicCode, @message, @transactionReference, @nowUtc
            WHERE (SELECT COUNT(*) FROM app.FamilySupportCase WITH (UPDLOCK, HOLDLOCK) WHERE RelationshipKey = @relationshipKey AND StatusCode = N'OPEN') < @maxOpen
            """, new { relationshipKey, reference, topicCode, message, transactionReference, maxOpen, nowUtc }, cancellationToken: ct)) > 0;
    }
}
