using Dapper;

namespace CampusInsights.Api.Data;

public sealed class NoticeRow
{
    public Guid NoticeId { get; set; }
    public string SeverityCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string? RunbookCode { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
}

public sealed record NewNotice(string Severity, string Title, string Body, string? RunbookCode, DateTime StartsAtUtc, DateTime? EndsAtUtc);

public sealed class FreshnessClassRow
{
    public string ClassCode { get; set; } = "";
    public string ClassName { get; set; } = "";
    public int MaxAgeHours { get; set; }
}

public sealed class DatasetGovernanceRow
{
    public string DatasetCode { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public string BusinessOwnerRoleCode { get; set; } = "";
    public string DataStewardRoleCode { get; set; } = "";
    public string TechnicalCustodianRoleCode { get; set; } = "";
    public string FreshnessClassCode { get; set; } = "";
    public int ClassMaxAgeHours { get; set; }
    public int? CriticalStaleHours { get; set; }
    public DateTime LastRefreshAtUtc { get; set; }
    public string StatusCode { get; set; } = "";
}

public sealed class MetricGovernanceRow
{
    public string MetricCode { get; set; } = "";
    public string MetricName { get; set; } = "";
    public string DomainCode { get; set; } = "";
    public string CertificationStatusCode { get; set; } = "";
    public string OwnerRoleCode { get; set; } = "";
    public string StewardRoleCode { get; set; } = "";
    public string CustodianRoleCode { get; set; } = "";
    public DateOnly? LastReviewedOn { get; set; }
    public int ReviewCycleDays { get; set; }
}

public sealed class AssumptionRow
{
    public string AssumptionCode { get; set; } = "";
    public string AreaCode { get; set; } = "";
    public string Statement { get; set; } = "";
    public string SourceDocument { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string OwnerRoleCode { get; set; } = "";
    public DateOnly? ReviewedOn { get; set; }
}

public sealed class GlossaryRow
{
    public string Term { get; set; } = "";
    public string Definition { get; set; } = "";
    public string? MetricCode { get; set; }
    public string? Synonyms { get; set; }
}

public sealed class MappingRow
{
    public Guid MappingId { get; set; }
    public string MappingTypeCode { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public string SourceValue { get; set; } = "";
    public string TargetCode { get; set; } = "";
    public DateOnly EffectiveStartDate { get; set; }
    public DateOnly? EffectiveEndDate { get; set; }
    public string ApprovalStatusCode { get; set; } = "";
}

public sealed record NewMapping(string Type, string Source, string Value, string Target, DateOnly Start);

/// <summary>One data quality result with the domain and source of its dataset, for the scorecard.</summary>
public sealed class QualityFactRow
{
    public string RuleCode { get; set; } = "";
    public string DatasetCode { get; set; } = "";
    public string? DomainCode { get; set; }
    public string? SourceCode { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime EvaluatedAtUtc { get; set; }
    public bool IsLatest { get; set; }
}

public sealed class CoverageRow
{
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public DateOnly? LatestOccupancy { get; set; }
    public DateOnly? LatestPace { get; set; }
    public DateOnly? LatestFinance { get; set; }
    public DateOnly? LatestReceivable { get; set; }
}

/// <summary>Governance reads and writes: notices, freshness classes, dataset and metric ownership, review dates, assumptions, glossary, mappings and the quality scorecard. Administrators write; the glossary and active notices are read by everyone signed in.</summary>
public interface IGovernanceStore
{
    Task<IReadOnlyList<NoticeRow>> NoticesAsync(bool activeOnly, DateTime now, CancellationToken ct);
    Task<Guid> CreateNoticeAsync(long userKey, NewNotice n, CancellationToken ct);
    Task<bool> ResolveNoticeAsync(Guid noticeId, DateTime now, CancellationToken ct);

    Task<IReadOnlyList<FreshnessClassRow>> ClassesAsync(CancellationToken ct);
    Task<bool> UpdateClassAsync(string classCode, string? name, int? maxAgeHours, CancellationToken ct);
    Task<IReadOnlyList<DatasetGovernanceRow>> DatasetsAsync(CancellationToken ct);
    /// <summary>False when the dataset or the named class does not exist.</summary>
    Task<bool> UpdateDatasetAsync(string datasetCode, string? classCode, int? criticalHours, bool clearCritical, string? owner, string? steward, string? custodian, CancellationToken ct);

    Task<IReadOnlyList<MetricGovernanceRow>> MetricsAsync(CancellationToken ct);
    Task<bool> UpdateMetricAsync(string metricCode, string? owner, string? steward, string? custodian, int? cycleDays, CancellationToken ct);
    Task<bool> RecordReviewAsync(string metricCode, DateOnly today, CancellationToken ct);

    Task<IReadOnlyList<AssumptionRow>> AssumptionsAsync(CancellationToken ct);
    Task<bool> SetAssumptionStatusAsync(string code, string status, DateOnly today, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<GlossaryRow>> GlossaryAsync(CancellationToken ct);

    Task<IReadOnlyList<MappingRow>> MappingsAsync(string? type, CancellationToken ct);
    Task<Guid> CreateMappingAsync(NewMapping m, CancellationToken ct);
    /// <summary>Sets the end date of a mapping that has none yet. False when it does not exist or already ends.</summary>
    Task<bool> EndMappingAsync(Guid mappingId, DateOnly end, CancellationToken ct);

    Task<IReadOnlyList<QualityFactRow>> QualityFactsAsync(CancellationToken ct);
    Task<IReadOnlyList<CoverageRow>> CoverageAsync(DateOnly asOf, CancellationToken ct);
}

public sealed class DapperGovernanceStore(IDbConnectionFactory db) : IGovernanceStore
{
    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);

    public async Task<IReadOnlyList<NoticeRow>> NoticesAsync(bool activeOnly, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<NoticeRow>(new CommandDefinition("""
            SELECT TOP (100) n.PublicId AS NoticeId, n.SeverityCode, n.Title, n.Body, n.RunbookCode, n.StartsAtUtc, n.EndsAtUtc, n.ResolvedAtUtc
            FROM ops.ServiceNotice n
            WHERE @activeOnly = 0 OR (n.ResolvedAtUtc IS NULL AND n.StartsAtUtc <= @now AND (n.EndsAtUtc IS NULL OR n.EndsAtUtc > @now))
            ORDER BY CASE n.SeverityCode WHEN N'INCIDENT' THEN 0 WHEN N'WARNING' THEN 1 ELSE 2 END, n.StartsAtUtc DESC
            """, new { activeOnly = activeOnly ? 1 : 0, now }, cancellationToken: ct))).ToList();
        foreach (var r in rows)
        {
            r.StartsAtUtc = Utc(r.StartsAtUtc);
            if (r.EndsAtUtc is { } e) r.EndsAtUtc = Utc(e);
            if (r.ResolvedAtUtc is { } x) r.ResolvedAtUtc = Utc(x);
        }
        return rows;
    }

    public async Task<Guid> CreateNoticeAsync(long userKey, NewNotice n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO ops.ServiceNotice(SeverityCode, Title, Body, RunbookCode, StartsAtUtc, EndsAtUtc, CreatedByUserKey) OUTPUT inserted.PublicId INTO @out
            VALUES(@Severity, @Title, @Body, @RunbookCode, @StartsAtUtc, @EndsAtUtc, @userKey);
            SELECT PublicId FROM @out;
            """, new { n.Severity, n.Title, n.Body, n.RunbookCode, n.StartsAtUtc, n.EndsAtUtc, userKey }, cancellationToken: ct));
    }

    public async Task<bool> ResolveNoticeAsync(Guid noticeId, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE ops.ServiceNotice SET ResolvedAtUtc = @now WHERE PublicId = @noticeId AND ResolvedAtUtc IS NULL", new { noticeId, now }, cancellationToken: ct)) == 1;
    }

    public async Task<IReadOnlyList<FreshnessClassRow>> ClassesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<FreshnessClassRow>(new CommandDefinition("SELECT ClassCode, ClassName, MaxAgeHours FROM ops.FreshnessClass ORDER BY MaxAgeHours", cancellationToken: ct))).ToList();
    }

    public async Task<bool> UpdateClassAsync(string classCode, string? name, int? maxAgeHours, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE ops.FreshnessClass SET ClassName = COALESCE(@name, ClassName), MaxAgeHours = COALESCE(@maxAgeHours, MaxAgeHours) WHERE ClassCode = @classCode",
            new { classCode, name, maxAgeHours }, cancellationToken: ct)) == 1;
    }

    public async Task<IReadOnlyList<DatasetGovernanceRow>> DatasetsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<DatasetGovernanceRow>(new CommandDefinition("""
            SELECT g.DatasetCode, s.SourceCode, g.BusinessOwnerRoleCode, g.DataStewardRoleCode, g.TechnicalCustodianRoleCode, fc.ClassCode AS FreshnessClassCode, fc.MaxAgeHours AS ClassMaxAgeHours,
                   g.CriticalStaleHours, d.LastRefreshAtUtc, d.DataStatusCode AS StatusCode
            FROM ops.DatasetGovernance g
            JOIN ops.FreshnessClass fc ON fc.FreshnessClassKey = g.FreshnessClassKey
            JOIN ops.DatasetRefresh d ON d.DatasetCode = g.DatasetCode
            JOIN ref.SourceSystem s ON s.SourceSystemId = d.SourceSystemId
            ORDER BY g.DatasetCode
            """, cancellationToken: ct))).ToList();
        foreach (var r in rows) r.LastRefreshAtUtc = Utc(r.LastRefreshAtUtc);
        return rows;
    }

    public async Task<bool> UpdateDatasetAsync(string datasetCode, string? classCode, int? criticalHours, bool clearCritical, string? owner, string? steward, string? custodian, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        long? classKey = null;
        if (classCode is not null)
        {
            classKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT FreshnessClassKey FROM ops.FreshnessClass WHERE ClassCode = @classCode", new { classCode }, cancellationToken: ct));
            if (classKey is null) return false;
        }
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE ops.DatasetGovernance SET FreshnessClassKey = COALESCE(@classKey, FreshnessClassKey),
                CriticalStaleHours = CASE WHEN @clearCritical = 1 THEN NULL WHEN @criticalHours IS NOT NULL THEN @criticalHours ELSE CriticalStaleHours END,
                BusinessOwnerRoleCode = COALESCE(@owner, BusinessOwnerRoleCode), DataStewardRoleCode = COALESCE(@steward, DataStewardRoleCode),
                TechnicalCustodianRoleCode = COALESCE(@custodian, TechnicalCustodianRoleCode)
            WHERE DatasetCode = @datasetCode
            """, new { datasetCode, classKey, criticalHours, clearCritical = clearCritical ? 1 : 0, owner, steward, custodian }, cancellationToken: ct)) == 1;
    }

    public async Task<IReadOnlyList<MetricGovernanceRow>> MetricsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MetricGovernanceRow>(new CommandDefinition("""
            SELECT MetricCode, MetricName, DomainCode, CertificationStatusCode, OwnerRoleCode, StewardRoleCode, CustodianRoleCode, LastReviewedOn, ReviewCycleDays
            FROM ops.MetricDefinition WHERE IsActive = 1 ORDER BY MetricCode
            """, cancellationToken: ct))).ToList();
    }

    public async Task<bool> UpdateMetricAsync(string metricCode, string? owner, string? steward, string? custodian, int? cycleDays, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE ops.MetricDefinition SET OwnerRoleCode = COALESCE(@owner, OwnerRoleCode), StewardRoleCode = COALESCE(@steward, StewardRoleCode),
                CustodianRoleCode = COALESCE(@custodian, CustodianRoleCode), ReviewCycleDays = COALESCE(@cycleDays, ReviewCycleDays)
            WHERE MetricCode = @metricCode AND IsActive = 1
            """, new { metricCode, owner, steward, custodian, cycleDays }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> RecordReviewAsync(string metricCode, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE ops.MetricDefinition SET LastReviewedOn = @today WHERE MetricCode = @metricCode AND IsActive = 1", new { metricCode, today }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<AssumptionRow>> AssumptionsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AssumptionRow>(new CommandDefinition("SELECT AssumptionCode, AreaCode, Statement, SourceDocument, StatusCode, OwnerRoleCode, ReviewedOn FROM ops.Assumption ORDER BY AssumptionCode", cancellationToken: ct))).ToList();
    }

    public async Task<bool> SetAssumptionStatusAsync(string code, string status, DateOnly today, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE ops.Assumption SET StatusCode = @status, ReviewedOn = @today, UpdatedAtUtc = @now WHERE AssumptionCode = @code", new { code, status, today, now }, cancellationToken: ct)) == 1;
    }

    public async Task<IReadOnlyList<GlossaryRow>> GlossaryAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<GlossaryRow>(new CommandDefinition("SELECT Term, Definition, MetricCode, Synonyms FROM ops.GlossaryTerm ORDER BY Term", cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MappingRow>> MappingsAsync(string? type, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MappingRow>(new CommandDefinition("""
            SELECT TOP (1000) PublicId AS MappingId, MappingTypeCode, SourceCode, SourceValue, TargetCode, EffectiveStartDate, EffectiveEndDate, ApprovalStatusCode
            FROM dw.MappingEntry WHERE @type IS NULL OR MappingTypeCode = @type
            ORDER BY MappingTypeCode, SourceCode, SourceValue, EffectiveStartDate
            """, new { type }, cancellationToken: ct))).ToList();
    }

    public async Task<Guid> CreateMappingAsync(NewMapping m, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO dw.MappingEntry(MappingTypeCode, SourceCode, SourceValue, TargetCode, EffectiveStartDate) OUTPUT inserted.PublicId INTO @out
            VALUES(@Type, @Source, @Value, @Target, @Start);
            SELECT PublicId FROM @out;
            """, new { m.Type, m.Source, m.Value, m.Target, m.Start }, cancellationToken: ct));
    }

    public async Task<bool> EndMappingAsync(Guid mappingId, DateOnly end, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE dw.MappingEntry SET EffectiveEndDate = @end WHERE PublicId = @mappingId AND EffectiveEndDate IS NULL AND EffectiveStartDate <= @end", new { mappingId, end }, cancellationToken: ct)) == 1;
    }

    public async Task<IReadOnlyList<QualityFactRow>> QualityFactsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<QualityFactRow>(new CommandDefinition("""
            SELECT r.RuleCode, r.DatasetCode, s.DomainCode, s.SourceCode, x.StatusCode, x.EvaluatedAtUtc,
                   CAST(CASE WHEN x.DataQualityResultKey = (SELECT TOP (1) y.DataQualityResultKey FROM ops.DataQualityResult y WHERE y.DataQualityRuleKey = r.DataQualityRuleKey ORDER BY y.EvaluatedAtUtc DESC, y.DataQualityResultKey DESC) THEN 1 ELSE 0 END AS BIT) AS IsLatest
            FROM ops.DataQualityResult x
            JOIN ops.DataQualityRule r ON r.DataQualityRuleKey = x.DataQualityRuleKey
            LEFT JOIN ops.DatasetRefresh d ON d.DatasetCode = r.DatasetCode
            LEFT JOIN ref.SourceSystem s ON s.SourceSystemId = d.SourceSystemId
            WHERE r.IsActive = 1
            """, cancellationToken: ct))).ToList();
        foreach (var r in rows) r.EvaluatedAtUtc = Utc(r.EvaluatedAtUtc);
        return rows;
    }

    public async Task<IReadOnlyList<CoverageRow>> CoverageAsync(DateOnly asOf, CancellationToken ct)
    {
        var asOfDate = asOf.ToDateTime(TimeOnly.MinValue);
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CoverageRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyName,
                   (SELECT MAX(d.DateValue) FROM dw.FactPropertyOperatingSnapshot s JOIN dw.DimDate d ON d.DateKey = s.SnapshotDateKey WHERE s.PropertyKey = p.PropertyKey AND d.DateValue <= @asOfDate) AS LatestOccupancy,
                   (SELECT MAX(d.DateValue) FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimDate d ON d.DateKey = s.SnapshotDateKey WHERE s.PropertyKey = p.PropertyKey AND d.DateValue <= @asOfDate) AS LatestPace,
                   (SELECT MAX(d.DateValue) FROM dw.FactFinancialTransaction t JOIN dw.DimDate d ON d.DateKey = t.AccountingDateKey WHERE t.PropertyKey = p.PropertyKey AND d.DateValue <= @asOfDate) AS LatestFinance,
                   (SELECT MAX(d.DateValue) FROM dw.FactReceivableSnapshot s JOIN dw.DimDate d ON d.DateKey = s.SnapshotDateKey WHERE s.PropertyKey = p.PropertyKey AND d.DateValue <= @asOfDate) AS LatestReceivable
            FROM dw.DimProperty p WHERE p.IsActive = 1 ORDER BY p.PropertyName
            """, new { asOfDate }, cancellationToken: ct))).ToList();
    }
}
