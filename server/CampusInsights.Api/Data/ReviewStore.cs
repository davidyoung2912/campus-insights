using CampusInsights.Api.Domain;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

/// <summary>Who is reading, when, and which property the page is narrowed to.</summary>
public sealed record ReviewScope(long UserKey, DateTime Now, DateOnly AsOf, Guid? PropertyId);

public sealed class ReviewPropertyRow
{
    public Guid PropertyId { get; set; }
    public string PropertyCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string CampusName { get; set; } = "";
    public int Beds { get; set; }
}

public sealed class ReviewRecordRow
{
    /// <summary>Order of creation within this read. Not a key.</summary>
    public long Sequence { get; set; }
    public Guid RecordId { get; set; }
    public string KindCode { get; set; } = "";
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public Guid? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string? SubjectCode { get; set; }
    public string Title { get; set; } = "";
    public decimal? Amount { get; set; }
    public decimal? SecondAmount { get; set; }
    public decimal? ThirdAmount { get; set; }
    public decimal? FourthAmount { get; set; }
    public decimal? FifthAmount { get; set; }
    public DateOnly? DecidedDate { get; set; }
    public DateOnly? TargetDate { get; set; }
    public string? ChoiceCode { get; set; }
    public string? Note { get; set; }
    public string StatusCode { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
    public string RequestedByName { get; set; } = "";
    public bool IsMine { get; set; }
}

/// <summary>A record waiting for somebody, for the approvals inbox.</summary>
public sealed class WaitingReviewRow
{
    public string ReviewCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Place { get; set; } = "";
    public decimal? Amount { get; set; }
    public string StatusCode { get; set; } = "";
    public string RequestedByName { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
    public bool IsMine { get; set; }
}

public sealed record NewReviewRecord(string ReviewCode, string KindCode, Guid? PropertyId, Guid? ProjectId, string? SubjectCode, string Title, ReviewValues Values, string StatusCode);

/// <summary>The read half of the review store, for callers that must not write (the tool drawer).</summary>
public interface IReviewFactsReader
{
    Task<IReadOnlyList<ReviewPropertyRow>> PropertiesAsync(ReviewScope scope, CancellationToken ct);
    Task<IReadOnlyList<ReviewRecordRow>> RecordsAsync(ReviewScope scope, string reviewCode, CancellationToken ct);

    Task<LeadDeskFacts> LeadsAsync(ReviewScope scope, CancellationToken ct);
    Task<RenewalDeskFacts> RenewalsAsync(ReviewScope scope, CancellationToken ct);
    Task<AssuranceFacts> AssuranceAsync(ReviewScope scope, CancellationToken ct);
    Task<ScreeningFacts> ScreeningAsync(ReviewScope scope, CancellationToken ct);
    Task<ChangeFacts> ChangesAsync(ReviewScope scope, CancellationToken ct);
    Task<AssignmentFacts> AssignmentsAsync(ReviewScope scope, CancellationToken ct);
    Task<DepositFacts> DepositsAsync(ReviewScope scope, CancellationToken ct);
    Task<PaymentFacts> PaymentsAsync(ReviewScope scope, CancellationToken ct);
    Task<AddOnFacts> AddOnsAsync(ReviewScope scope, CancellationToken ct);
    Task<ShortStayFacts> ShortStaysAsync(ReviewScope scope, CancellationToken ct);
    Task<TaxFacts> TaxAsync(ReviewScope scope, CancellationToken ct);
    Task<CashFacts> CashAsync(ReviewScope scope, CancellationToken ct);
    Task<DealFacts> DealsAsync(ReviewScope scope, CancellationToken ct);
    Task<AgreementFacts> AgreementsAsync(ReviewScope scope, CancellationToken ct);
    Task<EmergencyFacts> EmergenciesAsync(ReviewScope scope, CancellationToken ct);
    Task<EnergyFacts> EnergyAsync(ReviewScope scope, CancellationToken ct);
    Task<LicenceFacts> LicencesAsync(ReviewScope scope, CancellationToken ct);
    Task<UnitConditionFacts> ConditionAsync(ReviewScope scope, CancellationToken ct);
    Task<FeeFacts> FeeAsync(ReviewScope scope, CancellationToken ct);
    Task<RequestFacts> RequestAsync(ReviewScope scope, CancellationToken ct);
    Task<ProgrammeFacts> ProgrammeAsync(ReviewScope scope, CancellationToken ct);
    Task<ReputationFacts> ReputationAsync(ReviewScope scope, CancellationToken ct);
    Task<ConductFacts> ConductAsync(ReviewScope scope, CancellationToken ct);
    Task<AccommodationFacts> AccommodationAsync(ReviewScope scope, CancellationToken ct);
    Task<NetworkFacts> NetworkAsync(ReviewScope scope, CancellationToken ct);
    Task<AccessFacts> AccessAsync(ReviewScope scope, CancellationToken ct);
    Task<SharedServiceFacts> SharedServiceAsync(ReviewScope scope, CancellationToken ct);
    Task<ControlFacts> ControlAsync(ReviewScope scope, CancellationToken ct);
    Task<SupplyChainFacts> SupplyChainAsync(ReviewScope scope, CancellationToken ct);
    Task<CampusSignalFacts> CampusSignalAsync(ReviewScope scope, CancellationToken ct);
    Task<IReadOnlyList<UnfilledBedsRow>> UnfilledBedsAsync(ReviewScope scope, CancellationToken ct);
    Task<IReadOnlyList<BenchmarkRow>> BenchmarkAsync(ReviewScope scope, string measureCode, CancellationToken ct);
    Task<OpeningFacts> OpeningsAsync(ReviewScope scope, CancellationToken ct);
    Task<MoveDayFacts> MoveDaysAsync(ReviewScope scope, CancellationToken ct);
    Task<ContractFacts> ContractsAsync(ReviewScope scope, CancellationToken ct);
    Task<UtilityFacts> UtilitiesAsync(ReviewScope scope, CancellationToken ct);
    Task<MarketFacts> MarketAsync(ReviewScope scope, CancellationToken ct);
    Task<ExperienceFacts> ExperienceAsync(ReviewScope scope, CancellationToken ct);
    Task<CapitalFacts> CapitalAsync(ReviewScope scope, CancellationToken ct);
    Task<CloseFacts> CloseAsync(ReviewScope scope, CancellationToken ct);
    Task<PeopleFacts> PeopleAsync(ReviewScope scope, CancellationToken ct);
    Task<RiskFacts> RiskAsync(ReviewScope scope, CancellationToken ct);
}

public interface IReviewStore : IReviewFactsReader
{
    Task<ReviewRecordParts> PartsAsync(IReadOnlyList<Guid> recordIds, CancellationToken ct);
    /// <summary>False when the record has moved on or is full.</summary>
    Task<bool> AddLineAsync(ReviewScope scope, Guid recordId, string description, decimal amount, int most, CancellationToken ct);
    Task<bool> RemoveLineAsync(ReviewScope scope, Guid recordId, Guid lineId, CancellationToken ct);
    Task<bool> AddEvidenceAsync(ReviewScope scope, Guid recordId, string title, string referenceCode, int most, CancellationToken ct);
    Task<IReadOnlyList<WaitingReviewRow>> WaitingAsync(long userKey, DateTime now, CancellationToken ct);

    /// <summary>False when the property or project is out of reach, or a live record already covers the subject.</summary>
    Task<bool> InsertAsync(ReviewScope scope, NewReviewRecord record, CancellationToken ct);
    /// <summary>Moves a record on from one of <paramref name="from"/>. False when it has already moved, or the caller asked and may not answer.</summary>
    Task<bool> TransitionAsync(ReviewScope scope, Guid recordId, IReadOnlyList<string> from, string to, bool secondPerson, ReviewValues values, CancellationToken ct);
}

public sealed partial class DapperReviewStore(IDbConnectionFactory db, ICommHub hub) : IReviewStore
{
    /// <summary>The properties the caller may see, narrowed to the page's one. Every fact below joins to this, so nothing outside it is read.</summary>
    private const string Scoped = """
        WITH sp AS(SELECT p.PropertyKey, p.PublicId, p.PropertyCode, p.PropertyName, p.PrimaryCampusKey, p.TotalBedCapacity FROM dw.DimProperty p
                   JOIN app.fnAllowedProperty(@UserKey, @Now) al ON al.PropertyKey = p.PropertyKey
                   WHERE @PropertyId IS NULL OR p.PublicId = @PropertyId)

        """;

    private async Task<IReadOnlyList<T>> Query<T>(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
    }

    private static object Args(ReviewScope s) => new
    {
        s.UserKey, s.Now, s.AsOf, s.PropertyId,
        YearStart = new DateOnly(s.AsOf.Year, 1, 1),
        UtilityFrom = new DateOnly(s.AsOf.Year, s.AsOf.Month, 1).AddMonths(-25),
        YearAgo = s.AsOf.AddMonths(-12),
        TwoYearsAgo = s.AsOf.AddYears(-2),
    };

    public Task<IReadOnlyList<ReviewPropertyRow>> PropertiesAsync(ReviewScope scope, CancellationToken ct)
        => Query<ReviewPropertyRow>(Scoped + """
            SELECT sp.PublicId AS PropertyId, sp.PropertyCode, sp.PropertyName, c.CampusName, sp.TotalBedCapacity AS Beds FROM sp JOIN dw.DimCampus c ON c.CampusKey = sp.PrimaryCampusKey ORDER BY sp.PropertyName
            """, Args(scope), ct);

    public Task<IReadOnlyList<ReviewRecordRow>> RecordsAsync(ReviewScope scope, string reviewCode, CancellationToken ct)
        => Query<ReviewRecordRow>("""
            SELECT ROW_NUMBER() OVER(ORDER BY r.RequestedDate, r.ReviewRecordKey) AS Sequence, r.PublicId AS RecordId, r.KindCode, p.PublicId AS PropertyId, p.PropertyName,
                   pr.PublicId AS ProjectId, pr.ProjectName, r.SubjectCode, r.Title, r.Amount, r.SecondAmount, r.ThirdAmount, r.FourthAmount, r.FifthAmount, r.DecidedDate, r.TargetDate, r.ChoiceCode, r.Note, r.StatusCode,
                   r.RequestedDate, u.DisplayName AS RequestedByName, CAST(CASE WHEN r.RequestedByUserKey = @UserKey THEN 1 ELSE 0 END AS BIT) AS IsMine
            FROM app.ReviewRecord r
            JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            LEFT JOIN dw.DimProject pr ON pr.ProjectKey = r.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = COALESCE(r.PropertyKey, pr.PropertyKey)
            WHERE r.ReviewCode = @reviewCode
              AND ((r.ProjectKey IS NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@UserKey, @Now) a WHERE a.PropertyKey = r.PropertyKey))
                OR (r.ProjectKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProject(@UserKey, @Now) j WHERE j.ProjectKey = r.ProjectKey)))
              AND (@PropertyId IS NULL OR p.PublicId = @PropertyId)
            """, new { scope.UserKey, scope.Now, scope.PropertyId, reviewCode }, ct);

    public Task<IReadOnlyList<WaitingReviewRow>> WaitingAsync(long userKey, DateTime now, CancellationToken ct)
        => Query<WaitingReviewRow>("""
            SELECT r.ReviewCode, r.KindCode, r.Title, COALESCE(pr.ProjectName, p.PropertyName, N'') AS Place, r.Amount, r.StatusCode, u.DisplayName AS RequestedByName, r.RequestedDate,
                   CAST(CASE WHEN r.RequestedByUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsMine
            FROM app.ReviewRecord r
            JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            LEFT JOIN dw.DimProject pr ON pr.ProjectKey = r.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
            WHERE r.StatusCode IN(N'PENDING', N'REVIEWED')
              AND ((r.ProjectKey IS NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a WHERE a.PropertyKey = r.PropertyKey))
                OR (r.ProjectKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProject(@userKey, @now) j WHERE j.ProjectKey = r.ProjectKey)))
            ORDER BY r.RequestedDate DESC
            """, new { userKey, now }, ct);

    /// <summary>One row changed, or false: the record has moved on, is full or already holds that code.</summary>
    private async Task<bool> ChangedAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        try { return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct)) == 1; }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return false; }
    }

    public async Task<bool> InsertAsync(ReviewScope scope, NewReviewRecord record, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var v = record.Values;
        try
        {
            // The record, the first entry of its history and any hand-off message are written together or not at all.
            await using var t = await c.BeginTransactionAsync(ct);
            var made = await c.ExecuteScalarAsync<Guid?>(new CommandDefinition("""
                SET NOCOUNT ON; SET XACT_ABORT ON;
                DECLARE @made TABLE(k BIGINT);
                BEGIN TRANSACTION;
                INSERT INTO app.ReviewRecord(ReviewCode, KindCode, PropertyKey, ProjectKey, SubjectCode, Title, Amount, SecondAmount, ThirdAmount, FourthAmount, FifthAmount, TargetDate, ChoiceCode, Note,
                                             StatusCode, RequestedByUserKey, RequestedDate, UpdatedAtUtc)
                OUTPUT inserted.ReviewRecordKey INTO @made
                SELECT @ReviewCode, @KindCode, p.PropertyKey, pr.ProjectKey, @SubjectCode, LEFT(@Title, 160), @Amount, @SecondAmount, @ThirdAmount, @FourthAmount, @FifthAmount, @TargetDate, @Choice, @Note,
                       @StatusCode, @UserKey, @AsOf, @Now
                FROM (VALUES(1)) one(x)
                LEFT JOIN dw.DimProperty p ON @ProjectId IS NULL AND p.PublicId = @PropertyId
                     AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@UserKey, @Now) a WHERE a.PropertyKey = p.PropertyKey)
                LEFT JOIN dw.DimProject pr ON pr.PublicId = @ProjectId
                     AND EXISTS(SELECT 1 FROM app.fnAllowedProject(@UserKey, @Now) j WHERE j.ProjectKey = pr.ProjectKey)
                WHERE p.PropertyKey IS NOT NULL OR pr.ProjectKey IS NOT NULL;
                INSERT INTO app.ReviewRecordEvent(ReviewRecordKey, ToStatusCode, ByUserKey, AtUtc, BusinessDate, Note) SELECT k, @StatusCode, @UserKey, @Now, @AsOf, @Note FROM @made;
                COMMIT;
                SELECT r.PublicId FROM app.ReviewRecord r JOIN @made m ON m.k = r.ReviewRecordKey;
                """, new
                {
                    record.ReviewCode, record.KindCode, record.PropertyId, record.ProjectId, record.SubjectCode, record.Title, v.Amount, v.SecondAmount, v.ThirdAmount, v.FourthAmount, v.FifthAmount, v.TargetDate,
                    v.Choice, v.Note, record.StatusCode, scope.UserKey, scope.AsOf, scope.Now,
                }, t, cancellationToken: ct));
            if (made is { } id) await ReviewHandoffPublisher.PublishAsync(c, t, hub, record.ReviewCode, record.KindCode, id, scope.UserKey, scope.Now, ct);
            await t.CommitAsync(ct);
            return made is not null;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }

    public async Task<bool> TransitionAsync(ReviewScope scope, Guid recordId, IReadOnlyList<string> from, string to, bool secondPerson, ReviewValues values, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SET NOCOUNT ON; SET XACT_ABORT ON;
            DECLARE @moved TABLE(k BIGINT, was NVARCHAR(20));
            BEGIN TRANSACTION;
            UPDATE app.ReviewRecord SET StatusCode = @to, Note = COALESCE(@Note, Note), SecondAmount = COALESCE(@SecondAmount, SecondAmount),
                   ThirdAmount = COALESCE(@ThirdAmount, ThirdAmount),
                   ReviewedByUserKey = CASE WHEN @to = N'REVIEWED' THEN @UserKey ELSE ReviewedByUserKey END,
                   DecidedByUserKey = CASE WHEN @to IN(N'APPROVED', N'REJECTED', N'DONE') THEN @UserKey ELSE NULL END,
                   DecidedDate = CASE WHEN @to IN(N'APPROVED', N'REJECTED', N'DONE') THEN @AsOf ELSE NULL END, UpdatedAtUtc = @Now
            OUTPUT inserted.ReviewRecordKey, deleted.StatusCode INTO @moved
            WHERE PublicId = @recordId AND StatusCode IN @from AND (@secondPerson = 0 OR RequestedByUserKey <> @UserKey);
            INSERT INTO app.ReviewRecordEvent(ReviewRecordKey, FromStatusCode, ToStatusCode, ByUserKey, AtUtc, BusinessDate, Note) SELECT k, was, @to, @UserKey, @Now, @AsOf, @Note FROM @moved;
            COMMIT;
            SELECT COUNT(*) FROM @moved;
            """, new { to, from, recordId, secondPerson, values.Note, values.SecondAmount, values.ThirdAmount, scope.UserKey, scope.AsOf, scope.Now }, cancellationToken: ct));
        return rows == 1;
    }
}
