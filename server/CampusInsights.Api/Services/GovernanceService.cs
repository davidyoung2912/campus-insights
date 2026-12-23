using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IGovernanceReader
{
    Task<DataGovernanceData> DataGovernanceAsync(CancellationToken ct);
    Task<CertificationCalendarData> CalendarAsync(CancellationToken ct);
}

public interface IGovernanceService : IGovernanceReader
{
    Task<ServiceNoticeListData> ActiveNoticesAsync(CancellationToken ct);
    Task<ServiceNoticeListData> AllNoticesAsync(CancellationToken ct);
    Task<ServiceNoticeData> CreateNoticeAsync(UserRecord user, ServiceNoticeCreateRequest request, CancellationToken ct);
    Task<ServiceNoticeData> ResolveNoticeAsync(UserRecord user, Guid noticeId, CancellationToken ct);

    Task<DataGovernanceData> UpdateClassAsync(UserRecord user, string classCode, FreshnessClassUpdateRequest request, CancellationToken ct);
    Task<DataGovernanceData> UpdateDatasetAsync(UserRecord user, string datasetCode, DatasetGovernanceUpdateRequest request, CancellationToken ct);

    Task<CertificationCalendarData> UpdateMetricAsync(UserRecord user, string metricCode, MetricGovernanceUpdateRequest request, CancellationToken ct);
    Task<CertificationCalendarData> ReviewAsync(UserRecord user, string metricCode, CancellationToken ct);

    Task<AssumptionListData> AssumptionsAsync(CancellationToken ct);
    Task<AssumptionListData> SetAssumptionAsync(UserRecord user, string code, AssumptionUpdateRequest request, CancellationToken ct);
    Task<GlossaryData> GlossaryAsync(string? search, CancellationToken ct);
    Task<LineageData> LineageAsync(string? metricCode, CancellationToken ct);
    SourceContractListData Contracts();

    Task<MappingListData> MappingsAsync(string? type, DateOnly? asOf, CancellationToken ct);
    Task<MappingData> CreateMappingAsync(UserRecord user, MappingCreateRequest request, CancellationToken ct);
    Task<MappingListData> EndMappingAsync(UserRecord user, Guid mappingId, MappingEndRequest request, CancellationToken ct);

    Task<ScorecardData> ScorecardAsync(DateOnly? asOf, CancellationToken ct);
}

/// <summary>
/// Governance and operations (Phase 16 part C). Reads are open to administrators except the glossary and active notices, which every signed-in person reads. Every change is audited and
/// checked here before the store sees it. Nothing in this service decides a business rule: it keeps the catalogue of who owns, reviews and defines what.
/// </summary>
public sealed class GovernanceService(IGovernanceStore store, IAuditLog audit, IClock clock) : IGovernanceService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private DateOnly Today() => clock.Today;
    private static string? Role(string? value, string field)
    {
        if (value is null) return null;
        var v = value.Trim().ToUpperInvariant();
        return Governance.IsCode(v, 50) ? v : throw Bad(field, "Use 1 to 50 letters, digits, dots, hyphens or underscores.");
    }

    // ---- service notices (OPS-003) ----

    private static ServiceNoticeData Map(NoticeRow r, DateTime now) => new(r.NoticeId, r.SeverityCode, r.Title, r.Body, r.RunbookCode, r.StartsAtUtc, r.EndsAtUtc, r.ResolvedAtUtc,
        Governance.NoticeActive(r.StartsAtUtc, r.EndsAtUtc, r.ResolvedAtUtc, now));

    public async Task<ServiceNoticeListData> ActiveNoticesAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        return new((await store.NoticesAsync(true, now, ct)).Select(r => Map(r, now)).ToList());
    }

    public async Task<ServiceNoticeListData> AllNoticesAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        return new((await store.NoticesAsync(false, now, ct)).Select(r => Map(r, now)).ToList());
    }

    public async Task<ServiceNoticeData> CreateNoticeAsync(UserRecord user, ServiceNoticeCreateRequest r, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var errors = new Dictionary<string, string[]>();
        var severity = r.SeverityCode?.Trim().ToUpperInvariant();
        if (severity is null || !Governance.NoticeSeverities.Contains(severity)) errors["severityCode"] = [$"Use one of {string.Join(", ", Governance.NoticeSeverities.Order())}."];
        var title = r.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 160) errors["title"] = ["A title of 1 to 160 characters is required."];
        var body = r.Body?.Trim();
        if (string.IsNullOrEmpty(body) || body.Length > 1000) errors["body"] = ["A message of 1 to 1000 characters is required."];
        var runbook = string.IsNullOrWhiteSpace(r.RunbookCode) ? null : r.RunbookCode.Trim().ToLowerInvariant();
        if (runbook is not null && !Governance.IsCode(runbook, 80)) errors["runbookCode"] = ["Use the runbook's file name without the extension."];
        var starts = r.StartsAtUtc?.ToUniversalTime() ?? now;
        if (r.EndsAtUtc is { } e && e.ToUniversalTime() <= starts) errors["endsAtUtc"] = ["The end must be after the start."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        var id = await store.CreateNoticeAsync(user.Id, new NewNotice(severity!, title!, body!, runbook, starts, r.EndsAtUtc?.ToUniversalTime()), ct);
        await audit.WriteAsync(user.ExternalSubject, "SERVICE_NOTICE_CREATED", "SERVICE_NOTICE", id, AuditOutcome.Success, new { severity, runbook }, ct);
        var row = (await store.NoticesAsync(false, now, ct)).FirstOrDefault(x => x.NoticeId == id) ?? throw ApiException.NotFound();
        return Map(row, now);
    }

    public async Task<ServiceNoticeData> ResolveNoticeAsync(UserRecord user, Guid noticeId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        if (!await store.ResolveNoticeAsync(noticeId, now, ct)) throw ApiException.NotFound("The notice does not exist or is already resolved.");
        await audit.WriteAsync(user.ExternalSubject, "SERVICE_NOTICE_RESOLVED", "SERVICE_NOTICE", noticeId, AuditOutcome.Success, null, ct);
        var row = (await store.NoticesAsync(false, now, ct)).FirstOrDefault(x => x.NoticeId == noticeId) ?? throw ApiException.NotFound();
        return Map(row, now);
    }

    // ---- freshness classes and dataset ownership (OPS-002, GOV-001) ----

    public async Task<DataGovernanceData> DataGovernanceAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var classes = (await store.ClassesAsync(ct)).Select(c => new FreshnessClassData(c.ClassCode, c.ClassName, c.MaxAgeHours)).ToList();
        var datasets = (await store.DatasetsAsync(ct)).Select(d =>
        {
            var f = Governance.Freshness(d.LastRefreshAtUtc, now, d.ClassMaxAgeHours, d.CriticalStaleHours);
            return new DatasetGovernanceData(d.DatasetCode, d.SourceCode, d.BusinessOwnerRoleCode, d.DataStewardRoleCode, d.TechnicalCustodianRoleCode, d.FreshnessClassCode, d.CriticalStaleHours,
                d.LastRefreshAtUtc, d.StatusCode, f.AgeHours, f.LimitHours, f.LimitSource, f.IsOverdue);
        }).ToList();
        return new DataGovernanceData(datasets, classes, datasets.Count(d => d.IsOverdue));
    }

    public async Task<DataGovernanceData> UpdateClassAsync(UserRecord user, string classCode, FreshnessClassUpdateRequest r, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (r.MaxAgeHours is < 1 or > 87600) errors["maxAgeHours"] = ["Use 1 to 87600 hours."];
        var name = r.ClassName?.Trim();
        if (r.ClassName is not null && (name!.Length is 0 or > 80)) errors["className"] = ["A name of 1 to 80 characters."];
        if (r.MaxAgeHours is null && r.ClassName is null) errors["body"] = ["Give at least one field to change."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.UpdateClassAsync(classCode.ToUpperInvariant(), name, r.MaxAgeHours, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "FRESHNESS_CLASS_CHANGED", "FRESHNESS_CLASS", null, AuditOutcome.Success, new { classCode = classCode.ToUpperInvariant(), r.MaxAgeHours }, ct);
        return await DataGovernanceAsync(ct);
    }

    public async Task<DataGovernanceData> UpdateDatasetAsync(UserRecord user, string datasetCode, DatasetGovernanceUpdateRequest r, CancellationToken ct)
    {
        if (!DataOps.IsDatasetCode(datasetCode)) throw ApiException.NotFound();
        var errors = new Dictionary<string, string[]>();
        var cls = r.FreshnessClassCode?.Trim().ToUpperInvariant();
        if (cls is not null && !Governance.IsCode(cls, 30)) errors["freshnessClassCode"] = ["Use a class code from the list."];
        if (r.CriticalStaleHours is < 1 or > 87600) errors["criticalStaleHours"] = ["Use 1 to 87600 hours."];
        if (r.CriticalStaleHours is not null && r.ClearCriticalStaleHours == true) errors["criticalStaleHours"] = ["Set a limit or clear it, not both."];
        var owner = Role(r.BusinessOwnerRoleCode, "businessOwnerRoleCode");
        var steward = Role(r.DataStewardRoleCode, "dataStewardRoleCode");
        var custodian = Role(r.TechnicalCustodianRoleCode, "technicalCustodianRoleCode");
        if (cls is null && r.CriticalStaleHours is null && r.ClearCriticalStaleHours != true && owner is null && steward is null && custodian is null) errors["body"] = ["Give at least one field to change."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.UpdateDatasetAsync(datasetCode, cls, r.CriticalStaleHours, r.ClearCriticalStaleHours == true, owner, steward, custodian, ct)) throw ApiException.NotFound("The dataset or class was not found.");
        await audit.WriteAsync(user.ExternalSubject, "DATASET_GOVERNANCE_CHANGED", "DATASET", null, AuditOutcome.Success, new { datasetCode, freshnessClass = cls, r.CriticalStaleHours, owner, steward, custodian }, ct);
        return await DataGovernanceAsync(ct);
    }

    // ---- certification calendar (GOV-004) ----

    public async Task<CertificationCalendarData> CalendarAsync(CancellationToken ct)
    {
        var today = Today();
        var items = (await store.MetricsAsync(ct)).Select(m =>
        {
            var s = Governance.Review(m.LastReviewedOn, m.ReviewCycleDays, today);
            return new CertificationCalendarItem(m.MetricCode, m.MetricName, m.DomainCode, m.CertificationStatusCode, m.OwnerRoleCode, m.StewardRoleCode, m.CustodianRoleCode, m.LastReviewedOn,
                m.ReviewCycleDays, s.NextReviewOn, s.DaysUntilDue, s.StatusCode);
        }).OrderBy(i => Governance.ReviewRank(i.ReviewStatusCode)).ThenBy(i => i.NextReviewOn).ThenBy(i => i.MetricCode, StringComparer.Ordinal).ToList();
        return new CertificationCalendarData(items, items.Count(i => i.ReviewStatusCode == "OVERDUE"), items.Count(i => i.ReviewStatusCode == "DUE_SOON"), items.Count(i => i.ReviewStatusCode == "NEVER_REVIEWED"));
    }

    private static string MetricCodeOrThrow(string metricCode) =>
        System.Text.RegularExpressions.Regex.IsMatch(metricCode ?? "", "^[A-Za-z0-9]{2,4}-[0-9]{3}$") ? metricCode!.ToUpperInvariant() : throw ApiException.NotFound();

    public async Task<CertificationCalendarData> UpdateMetricAsync(UserRecord user, string metricCode, MetricGovernanceUpdateRequest r, CancellationToken ct)
    {
        var code = MetricCodeOrThrow(metricCode);
        var owner = Role(r.OwnerRoleCode, "ownerRoleCode");
        var steward = Role(r.StewardRoleCode, "stewardRoleCode");
        var custodian = Role(r.CustodianRoleCode, "custodianRoleCode");
        if (r.ReviewCycleDays is < 7 or > 730) throw Bad("reviewCycleDays", "Use 7 to 730 days.");
        if (owner is null && steward is null && custodian is null && r.ReviewCycleDays is null) throw Bad("body", "Give at least one field to change.");
        if (!await store.UpdateMetricAsync(code, owner, steward, custodian, r.ReviewCycleDays, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "METRIC_GOVERNANCE_CHANGED", "METRIC", null, AuditOutcome.Success, new { metricCode = code, owner, steward, custodian, r.ReviewCycleDays }, ct);
        return await CalendarAsync(ct);
    }

    public async Task<CertificationCalendarData> ReviewAsync(UserRecord user, string metricCode, CancellationToken ct)
    {
        var code = MetricCodeOrThrow(metricCode);
        if (!await store.RecordReviewAsync(code, Today(), ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "METRIC_REVIEWED", "METRIC", null, AuditOutcome.Success, new { metricCode = code }, ct);
        return await CalendarAsync(ct);
    }

    // ---- assumptions, glossary, lineage, contracts ----

    private async Task<AssumptionListData> AssumptionListAsync(CancellationToken ct)
    {
        var rows = (await store.AssumptionsAsync(ct)).Select(a => new AssumptionData(a.AssumptionCode, a.AreaCode, a.Statement, a.SourceDocument, a.StatusCode, a.OwnerRoleCode, a.ReviewedOn)).ToList();
        return new AssumptionListData(rows, rows.Count(a => a.StatusCode == "ASSUMED"), rows.Count(a => a.StatusCode == "VERIFIED"), rows.Count(a => a.StatusCode == "RETIRED"));
    }

    public Task<AssumptionListData> AssumptionsAsync(CancellationToken ct) => AssumptionListAsync(ct);

    public async Task<AssumptionListData> SetAssumptionAsync(UserRecord user, string code, AssumptionUpdateRequest r, CancellationToken ct)
    {
        var status = r.StatusCode?.Trim().ToUpperInvariant();
        if (status is null || !Governance.AssumptionStatuses.Contains(status)) throw Bad("statusCode", $"Use one of {string.Join(", ", Governance.AssumptionStatuses.Order())}.");
        if (!Governance.IsCode(code, 30)) throw ApiException.NotFound();
        if (!await store.SetAssumptionStatusAsync(code.ToUpperInvariant(), status, Today(), clock.UtcNow, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "ASSUMPTION_REVIEWED", "ASSUMPTION", null, AuditOutcome.Success, new { assumptionCode = code.ToUpperInvariant(), status }, ct);
        return await AssumptionListAsync(ct);
    }

    public async Task<GlossaryData> GlossaryAsync(string? search, CancellationToken ct)
    {
        if (search is { Length: > 80 }) throw Bad("search", "At most 80 characters.");
        var entries = (await store.GlossaryAsync(ct)).Select(g => new GlossaryEntry(g.Term, g.Definition, g.MetricCode, Governance.SplitSynonyms(g.Synonyms)));
        return new GlossaryData(Governance.SearchGlossary(entries, search).Select(e => new GlossaryTermData(e.Term, e.Definition, e.MetricCode, e.Synonyms)).ToList());
    }

    public async Task<LineageData> LineageAsync(string? metricCode, CancellationToken ct)
    {
        var sources = (await store.DatasetsAsync(ct)).ToDictionary(d => d.DatasetCode, d => d.SourceCode, StringComparer.Ordinal);
        var code = string.IsNullOrWhiteSpace(metricCode) ? null : MetricCodeOrThrow(metricCode.Trim());
        var metrics = (await store.MetricsAsync(ct)).Where(m => code is null || m.MetricCode == code).ToList();
        if (code is not null && metrics.Count == 0) throw ApiException.NotFound();
        var items = metrics.Select(m =>
        {
            var l = IntegrationCatalog.LineageFor(m.DomainCode);
            var datasets = l?.Datasets ?? [];
            var src = datasets.Select(d => sources.TryGetValue(d, out var s) ? s : null).Where(s => s is not null).Select(s => s!).Distinct().Order().ToList();
            return new LineageItem(m.MetricCode, m.MetricName, m.DomainCode, datasets, src, l?.WarehouseObjects ?? [], l?.SemanticObjects ?? [], l is not null);
        }).ToList();
        return new LineageData(items, items.Count(i => !i.Documented));
    }

    public SourceContractListData Contracts() => new(IntegrationCatalog.Contracts);

    // ---- effective-dated mappings (DAT-008) ----

    private static MappingSpan Span(MappingRow m) => new(m.MappingTypeCode, m.SourceCode, m.SourceValue, m.EffectiveStartDate, m.EffectiveEndDate, m.ApprovalStatusCode);

    private static MappingData Map(MappingRow m, DateOnly asOf) =>
        new(m.MappingId, m.MappingTypeCode, m.SourceCode, m.SourceValue, m.TargetCode, m.EffectiveStartDate, m.EffectiveEndDate, m.ApprovalStatusCode,
            m.ApprovalStatusCode == "APPROVED" && m.EffectiveStartDate <= asOf && (m.EffectiveEndDate is null || m.EffectiveEndDate >= asOf));

    public async Task<MappingListData> MappingsAsync(string? type, DateOnly? asOf, CancellationToken ct)
    {
        var t = string.IsNullOrWhiteSpace(type) ? null : type.Trim().ToUpperInvariant();
        if (t is not null && !Governance.MappingTypes.Contains(t)) throw Bad("type", $"Use one of {string.Join(", ", Governance.MappingTypes.Order())}.");
        var date = asOf ?? Today();
        return new MappingListData(date, (await store.MappingsAsync(t, ct)).Select(m => Map(m, date)).ToList());
    }

    public async Task<MappingData> CreateMappingAsync(UserRecord user, MappingCreateRequest r, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var type = r.MappingTypeCode?.Trim().ToUpperInvariant();
        if (type is null || !Governance.MappingTypes.Contains(type)) errors["mappingTypeCode"] = [$"Use one of {string.Join(", ", Governance.MappingTypes.Order())}."];
        var source = r.SourceCode?.Trim().ToUpperInvariant();
        if (!Governance.IsCode(source, 40)) errors["sourceCode"] = ["Use 1 to 40 letters, digits, dots, hyphens or underscores."];
        var value = r.SourceValue?.Trim();
        if (string.IsNullOrEmpty(value) || value.Length > 120) errors["sourceValue"] = ["A value of 1 to 120 characters is required."];
        var target = r.TargetCode?.Trim();
        if (string.IsNullOrEmpty(target) || target.Length > 120) errors["targetCode"] = ["A target of 1 to 120 characters is required."];
        if (r.EffectiveStartDate is null) errors["effectiveStartDate"] = ["A start date is required."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        var candidate = new MappingSpan(type!, source!, value!, r.EffectiveStartDate!.Value, null, "APPROVED");
        var existing = await store.MappingsAsync(type, ct);
        if (existing.Any(m => Governance.Overlaps(Span(m), candidate)))
            throw ApiException.Conflict("An approved mapping for this source value is still in effect from that date. End it first, with an end date before the new start.");
        var id = await store.CreateMappingAsync(new NewMapping(type!, source!, value!, target!, r.EffectiveStartDate.Value), ct);
        await audit.WriteAsync(user.ExternalSubject, "MAPPING_CREATED", "MAPPING", id, AuditOutcome.Success, new { type, source, start = r.EffectiveStartDate }, ct);
        var row = (await store.MappingsAsync(type, ct)).First(m => m.MappingId == id);
        return Map(row, Today());
    }

    public async Task<MappingListData> EndMappingAsync(UserRecord user, Guid mappingId, MappingEndRequest r, CancellationToken ct)
    {
        if (r.EffectiveEndDate is not { } end) throw Bad("effectiveEndDate", "An end date is required.");
        if (!await store.EndMappingAsync(mappingId, end, ct)) throw ApiException.Conflict("The mapping does not exist, already has an end date, or starts after that date.");
        await audit.WriteAsync(user.ExternalSubject, "MAPPING_ENDED", "MAPPING", mappingId, AuditOutcome.Success, new { end }, ct);
        return await MappingsAsync(null, null, ct);
    }

    // ---- data quality scorecard (DAT-009) ----

    public async Task<ScorecardData> ScorecardAsync(DateOnly? asOf, CancellationToken ct)
    {
        var date = asOf ?? Today();
        if (date > Today()) throw Bad("asOfDate", "The as-of date cannot be in the future.");
        var facts = (await store.QualityFactsAsync(ct)).Select(f => new QualityFact(f.DomainCode ?? "UNASSIGNED", f.SourceCode ?? "UNASSIGNED", f.StatusCode, f.EvaluatedAtUtc, f.IsLatest)).ToList();
        static ScorecardRow Row(ScoreLine l) => new(l.Key, l.Label, l.Results, l.Passed, l.Warned, l.Failed, l.PassRatePct);
        var props = (await store.CoverageAsync(date, ct)).Select(p =>
        {
            var covered = new[] { p.LatestOccupancy, p.LatestPace, p.LatestFinance, p.LatestReceivable }.Count(d => Scorecards.Covered(d, date));
            return new PropertyCoverageRow(p.PropertyId, p.PropertyName, p.LatestOccupancy, p.LatestPace, p.LatestFinance, p.LatestReceivable, covered, 4, Scorecards.CoverageStatus(covered, 4));
        }).ToList();
        return new ScorecardData(date, Scorecards.CoverageWindowDays, Scorecards.ByLatest(facts, f => f.Domain).Select(Row).ToList(), Scorecards.ByLatest(facts, f => f.Source).Select(Row).ToList(),
            Scorecards.ByMonth(facts).Select(Row).ToList(), props);
    }
}
