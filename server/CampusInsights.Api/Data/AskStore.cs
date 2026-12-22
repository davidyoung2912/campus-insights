using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

/// <summary>The signed-in resident's property and lease, resolved from the token.</summary>
public sealed class AskResidentRow
{
    public long PropertyKey { get; set; }
    public string LeaseCode { get; set; } = "";
}

public sealed class AskRow
{
    public string KindCode { get; set; } = "";
    public string? ChoiceCode { get; set; }
    public string? Note { get; set; }
    public string StatusCode { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
}

/// <summary>A record a person outside the Insights workbench files onto a review. The property is one the caller has already been checked against.</summary>
public sealed record NewAsk(string ReviewCode, string KindCode, long? PropertyKey, Guid? PropertyId, string? SubjectCode, string Title, decimal? Amount, DateOnly? TargetDate, string? Choice, string? Note,
    long UserKey, DateOnly Today, DateTime Now);

public interface IAskStore
{
    Task<AskResidentRow?> ResidentAsync(long userKey, CancellationToken ct);
    Task<IReadOnlyList<AskRow>> MineAsync(long userKey, CancellationToken ct);
    /// <summary>False when the same thing is already waiting, or the property is unknown.</summary>
    Task<bool> AddAsync(NewAsk ask, CancellationToken ct);
}

public sealed class DapperAskStore(IDbConnectionFactory db, ICommHub hub) : IAskStore
{
    public async Task<AskResidentRow?> ResidentAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<AskResidentRow>(new CommandDefinition("""
            SELECT a.PropertyKey, l.LeaseBusinessCode AS LeaseCode FROM app.ResidentProfile r
            JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = r.ResidentAccountKey JOIN dw.FactLeaseAgreement l ON l.LeaseKey = a.LeaseKey
            WHERE r.AppUserKey = @userKey
            """, new { userKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AskRow>> MineAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AskRow>(new CommandDefinition("""
            SELECT TOP(20) KindCode, ChoiceCode, Note, StatusCode, RequestedDate FROM app.ReviewRecord WHERE RequestedByUserKey = @userKey ORDER BY ReviewRecordKey DESC
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> AddAsync(NewAsk ask, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        try
        {
            // The record, the first entry of its history and any hand-off message are written together or not at all.
            await using var t = await c.BeginTransactionAsync(ct);
            var made = await c.ExecuteScalarAsync<Guid?>(new CommandDefinition("""
                SET NOCOUNT ON; SET XACT_ABORT ON;
                DECLARE @made TABLE(k BIGINT);
                BEGIN TRANSACTION;
                INSERT INTO app.ReviewRecord(ReviewCode, KindCode, PropertyKey, SubjectCode, Title, Amount, TargetDate, ChoiceCode, Note, StatusCode, RequestedByUserKey, RequestedDate, UpdatedAtUtc)
                OUTPUT inserted.ReviewRecordKey INTO @made
                SELECT @ReviewCode, @KindCode, p.PropertyKey, @SubjectCode, LEFT(@Title, 160), @Amount, @TargetDate, @Choice, @Note, N'OPEN', @UserKey, @Today, @Now
                FROM dw.DimProperty p WHERE p.PropertyKey = @PropertyKey OR p.PublicId = @PropertyId;
                INSERT INTO app.ReviewRecordEvent(ReviewRecordKey, ToStatusCode, ByUserKey, AtUtc, BusinessDate, Note) SELECT k, N'OPEN', @UserKey, @Now, @Today, @Note FROM @made;
                COMMIT;
                SELECT r.PublicId FROM app.ReviewRecord r JOIN @made m ON m.k = r.ReviewRecordKey;
                """, ask, t, cancellationToken: ct));
            if (made is { } id) await ReviewHandoffPublisher.PublishAsync(c, t, hub, ask.ReviewCode, ask.KindCode, id, ask.UserKey, ask.Now, ct);
            await t.CommitAsync(ct);
            return made is not null;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }
}
