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

/// <summary>Where a crew job is, for a record filed from it. The caller has already checked the job is the person's to see.</summary>
public sealed class AskJobRow
{
    public long PropertyKey { get; set; }
    public string? UnitCode { get; set; }
}

/// <summary>An opening that is running late at one of the person's properties.</summary>
public sealed class AskOpeningRow
{
    public string PropertyName { get; set; } = "";
    public DateOnly PlannedOpenDate { get; set; }
    public int UnitsLate { get; set; }
    public int SignedBeds { get; set; }
}

public sealed class AskFeeRow
{
    public string FeeTypeCode { get; set; } = "";
    public decimal MonthlyAmount { get; set; }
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
    Task<AskJobRow?> JobAsync(Guid jobId, CancellationToken ct);
    /// <summary>Units forecast ready after the opening date and not ready yet, with the beds already signed in them.</summary>
    Task<IReadOnlyList<AskOpeningRow>> LateOpeningsAsync(long userKey, DateTime nowUtc, DateOnly today, CancellationToken ct);
    /// <summary>Approved fees every lease at the property pays.</summary>
    Task<IReadOnlyList<AskFeeRow>> MandatoryFeesAsync(Guid propertyId, DateOnly today, CancellationToken ct);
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

    public async Task<AskJobRow?> JobAsync(Guid jobId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<AskJobRow>(new CommandDefinition("""
            SELECT w.PropertyKey, u.UnitCode FROM app.CrewJob j JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey LEFT JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey
            WHERE j.PublicId = @jobId
            """, new { jobId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AskOpeningRow>> LateOpeningsAsync(long userKey, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AskOpeningRow>(new CommandDefinition("""
            SELECT p.PropertyName, o.PlannedOpenDate, COUNT(*) AS UnitsLate, SUM(u.SignedBeds) AS SignedBeds
            FROM dw.FactOpeningUnit u JOIN dw.FactOpening o ON o.OpeningKey = u.OpeningKey
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = o.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = o.PropertyKey
            WHERE u.ForecastReadyDate > o.PlannedOpenDate AND (u.ReadyDate IS NULL OR u.ReadyDate > @today)
            GROUP BY p.PropertyName, o.PlannedOpenDate
            ORDER BY o.PlannedOpenDate, p.PropertyName
            """, new { userKey, nowUtc, today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<AskFeeRow>> MandatoryFeesAsync(Guid propertyId, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AskFeeRow>(new CommandDefinition("""
            SELECT f.FeeTypeCode, f.MonthlyAmount FROM dw.FactFee f JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
            WHERE p.PublicId = @propertyId AND f.IsMandatory = 1 AND f.ApprovedDate <= @today
            ORDER BY f.FeeTypeCode
            """, new { propertyId, today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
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
