using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewSummary>> ListAsync(CancellationToken ct);
    Task<ReviewData> GetAsync(UserRecord user, string reviewCode, Guid? propertyId, CancellationToken ct, string? measure = null);
    /// <summary>Every finding on the opportunity board the person may read, unranked and uncut, for the value record.</summary>
    Task<(IReadOnlyList<Opportunity> Found, IReadOnlyList<ReviewPropertyRow> Properties)> OpportunitiesAsync(UserRecord user, CancellationToken ct);
    Task<ReviewData> ActAsync(UserRecord user, string reviewCode, string actionCode, ReviewActionRequest request, CancellationToken ct);
    Task<ReviewBulkData> BulkAsync(UserRecord user, string reviewCode, string actionCode, ReviewBulkRequest request, CancellationToken ct);
    Task<ReviewRowDetail> DetailAsync(UserRecord user, string reviewCode, string rowRef, Guid? propertyId, CancellationToken ct);
    Task<ReviewRowDetail> AddLineAsync(UserRecord user, string reviewCode, Guid recordId, ReviewLineRequest request, CancellationToken ct);
    Task<ReviewRowDetail> RemoveLineAsync(UserRecord user, string reviewCode, Guid recordId, Guid lineId, CancellationToken ct);
    Task<ReviewRowDetail> AddEvidenceAsync(UserRecord user, string reviewCode, Guid recordId, ReviewEvidenceRequest request, CancellationToken ct);
}

/// <summary>
/// Reviews (expansion batch 3). A write rebuilds the caller's own page first and is accepted only if that page offers it, so permission, scope, record state and the second-person
/// rule are checked in one place. The database repeats the state and second-person checks.
/// </summary>
public sealed class ReviewService(IReviewStore store, IAccessService access, IAuditLog audit, IClock clock) : IReviewService
{
    public async Task<IReadOnlyList<ReviewSummary>> ListAsync(CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        return ReviewCatalog.All.Where(r => permissions.Contains(r.ReadPermission)).Select(r => new ReviewSummary(r.Code, r.Title, r.Subtitle)).ToList();
    }

    public async Task<ReviewData> GetAsync(UserRecord user, string reviewCode, Guid? propertyId, CancellationToken ct, string? measure = null)
        => (await BuildAsync(user, reviewCode, propertyId, ct, measure)).Built.Data;

    public async Task<ReviewData> ActAsync(UserRecord user, string reviewCode, string actionCode, ReviewActionRequest request, CancellationToken ct)
    {
        var page = await BuildAsync(user, reviewCode, request.PropertyId, ct);
        var rule = await RuleAsync(reviewCode, actionCode, ct);
        await ApplyAsync(user, page, rule, request.RowRef, request.Values, ct);
        return await GetAsync(user, reviewCode, request.PropertyId, ct);
    }

    public async Task<ReviewBulkData> BulkAsync(UserRecord user, string reviewCode, string actionCode, ReviewBulkRequest request, CancellationToken ct)
    {
        var page = await BuildAsync(user, reviewCode, request.PropertyId, ct);
        var rule = await RuleAsync(reviewCode, actionCode, ct);
        if (!ReviewWorkflow.Bulk(rule)) throw ApiException.Conflict("This is done one row at a time.");
        var rows = request.RowRefs?.Distinct(StringComparer.Ordinal).ToList() ?? [];
        if (rows.Count is 0 or > ReviewWorkflow.MaxBulkRows)
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["rowRefs"] = [$"Choose between 1 and {ReviewWorkflow.MaxBulkRows} rows."] });

        // Each row is checked, saved and audited on its own, so one that has moved on does not stop the rest.
        var results = new List<ReviewBulkResult>(rows.Count);
        foreach (var row in rows)
        {
            try
            {
                await ApplyAsync(user, page, rule, row, request.Values, ct);
                results.Add(new ReviewBulkResult(row, true, "Done"));
            }
            catch (ApiException e)
            {
                results.Add(new ReviewBulkResult(row, false, e.Message));
            }
        }
        return new ReviewBulkData(results, await GetAsync(user, reviewCode, request.PropertyId, ct));
    }

    private async Task<ReviewActionRule> RuleAsync(string reviewCode, string actionCode, CancellationToken ct)
    {
        var rule = ReviewCatalog.Rule(reviewCode, actionCode) ?? throw ApiException.NotFound();
        if (!(await access.PermissionsAsync(ct)).Contains(rule.Permission)) throw ApiException.Forbidden();
        return rule;
    }

    /// <summary>One action on one row (or one page command), accepted only when the page just built offers it.</summary>
    private async Task ApplyAsync(UserRecord user, Page page, ReviewActionRule rule, string? rowRef, IReadOnlyDictionary<string, string?>? input, CancellationToken ct)
    {
        var (built, scope, properties, _) = page;
        ReviewTarget? target = null;
        if (rule.Mode == ReviewMode.Create)
        {
            if (built.Data.Commands.All(a => a.ActionCode != rule.ActionCode)) throw Gone();
        }
        else if (rowRef is null || !built.Targets.TryGetValue(rowRef, out target) || !target.Actions.Contains(rule.ActionCode))
        {
            throw Gone();
        }

        var (values, errors) = ReviewCatalog.Read(rule, input, scope.AsOf, properties.Select(p => p.PropertyId).ToList());
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        if (rule.Mode == ReviewMode.Transition)
        {
            if (!await store.TransitionAsync(scope, target!.RecordId!.Value, rule.From, rule.To, rule.SecondPerson, values, ct)) throw Gone();
        }
        else
        {
            var record = new NewReviewRecord(rule.Review, rule.Kind,
                target is null ? values.PropertyId : target.ProjectId is null ? target.PropertyId : null, target?.ProjectId,
                rule.KeepSubject ? target?.SubjectCode : null, TitleFor(rule, target, values), values with { Amount = values.Amount ?? target?.AmountFor(rule.ActionCode) }, rule.To);
            if (!await store.InsertAsync(scope, record, ct)) throw Gone();
        }

        await audit.WriteAsync(user.ExternalSubject, "REVIEW_" + rule.ActionCode.ToUpperInvariant().Replace('-', '_'), "REVIEW_RECORD", target?.RecordId, AuditOutcome.Success,
            new { review = rule.Review, subject = target?.SubjectCode }, ct);
    }

    public async Task<ReviewRowDetail> DetailAsync(UserRecord user, string reviewCode, string rowRef, Guid? propertyId, CancellationToken ct)
    {
        var page = await BuildAsync(user, reviewCode, propertyId, ct);
        if (!page.Built.Data.Lists.SelectMany(l => l.Rows).Any(r => r.RowRef == rowRef)) throw ApiException.NotFound();
        var records = page.Records.Where(r => r.RecordId.ToString() == rowRef || r.SubjectCode == rowRef).OrderByDescending(r => r.Sequence).ToList();
        var parts = await store.PartsAsync(records.Select(r => r.RecordId).ToList(), ct);
        var permissions = await access.PermissionsAsync(ct);
        return new ReviewRowDetail(rowRef, records.Select(r => Describe(reviewCode, r, parts, permissions)).ToList());
    }

    private static ReviewRecordDetail Describe(string review, ReviewRecordRow r, ReviewRecordParts parts, IReadOnlySet<string> permissions)
    {
        var lines = parts.Lines.Where(l => l.RecordId == r.RecordId).Select(l => new ReviewRecordLineData(l.LineId, l.Description, l.Amount)).ToList();
        var history = parts.Events.Where(e => e.RecordId == r.RecordId)
            .Select(e => new ReviewHistoryEntry(e.ToStatusCode, ReviewCatalog.Words(e.ToStatusCode), e.ByName, e.BusinessDate, e.Note)).ToList();
        // A record made before history was kept, or by the seed, still says who raised it and when.
        if (parts.Events.All(e => e.RecordId != r.RecordId || e.FromStatusCode is not null))
            history.Insert(0, new ReviewHistoryEntry("RAISED", "Raised", r.RequestedByName, r.RequestedDate, null));
        var chart = lines.Count < 2 ? null : new ChartWidget("HBAR", "What makes it up",
            [new ChartSeries("lines", "Amount", "CURRENCY", lines.Select(l => new ChartPoint(l.Description, (double)l.Amount)).ToList())]);
        return new ReviewRecordDetail(r.RecordId, r.Title, r.StatusCode, ReviewWorkflow.Stages(review, r.KindCode, r.StatusCode), lines, lines.Count == 0 ? null : lines.Sum(l => l.Amount),
            parts.Evidence.Where(e => e.RecordId == r.RecordId).Select(e => new ReviewEvidenceData(e.Title, e.ReferenceCode, e.AddedByName)).ToList(),
            history, ReviewStatus.IsLive(r.StatusCode) && ReviewWorkflow.Works(review, r.KindCode, permissions), chart);
    }

    public Task<ReviewRowDetail> AddLineAsync(UserRecord user, string reviewCode, Guid recordId, ReviewLineRequest request, CancellationToken ct) =>
        AddToAsync(user, reviewCode, recordId, "REVIEW_LINE_ADDED", ReviewWorkflow.CheckLine(request),
            scope => store.AddLineAsync(scope, recordId, request.Description!.Trim(), request.Amount!.Value, ReviewWorkflow.MaxLines, ct), ct);

    public Task<ReviewRowDetail> RemoveLineAsync(UserRecord user, string reviewCode, Guid recordId, Guid lineId, CancellationToken ct) =>
        AddToAsync(user, reviewCode, recordId, "REVIEW_LINE_REMOVED", [], scope => store.RemoveLineAsync(scope, recordId, lineId, ct), ct);

    public Task<ReviewRowDetail> AddEvidenceAsync(UserRecord user, string reviewCode, Guid recordId, ReviewEvidenceRequest request, CancellationToken ct) =>
        AddToAsync(user, reviewCode, recordId, "REVIEW_EVIDENCE_ADDED", ReviewWorkflow.CheckEvidence(request),
            scope => store.AddEvidenceAsync(scope, recordId, request.Title!.Trim(), request.ReferenceCode!.Trim(), ReviewWorkflow.MaxEvidence, ct), ct);

    private async Task<ReviewRowDetail> AddToAsync(UserRecord user, string reviewCode, Guid recordId, string auditCode, Dictionary<string, string[]> errors,
        Func<ReviewScope, Task<bool>> write, CancellationToken ct)
    {
        var page = await BuildAsync(user, reviewCode, null, ct);
        // A record out of the caller's scope is not in this list, so it reads as not found.
        var record = page.Records.FirstOrDefault(r => r.RecordId == recordId) ?? throw ApiException.NotFound();
        var permissions = await access.PermissionsAsync(ct);
        if (!ReviewWorkflow.Works(reviewCode, record.KindCode, permissions)) throw ApiException.Forbidden();
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await write(page.Scope)) throw Gone();
        await audit.WriteAsync(user.ExternalSubject, auditCode, "REVIEW_RECORD", recordId, AuditOutcome.Success, new { review = reviewCode }, ct);

        var parts = await store.PartsAsync([recordId], ct);
        return new ReviewRowDetail(recordId.ToString(), [Describe(reviewCode, record, parts, permissions)]);
    }

    /// <summary>What a new record is called: the row it is about, with what the person typed after it.</summary>
    public static string TitleFor(ReviewActionRule rule, ReviewTarget? target, ReviewValues values)
    {
        if (target is not null) return values.Title is null ? target.Title : $"{target.Title}: {values.Title}";
        if (values.Title is not null) return values.Title;
        return values.Choice is null ? rule.Label : $"{rule.Label}: {ReviewCatalog.Words(values.Choice)}";
    }

    private static ApiException Gone() => ApiException.Conflict("That is no longer offered. Reload and try again.");

    public async Task<(IReadOnlyList<Opportunity> Found, IReadOnlyList<ReviewPropertyRow> Properties)> OpportunitiesAsync(UserRecord user, CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        var scope = new ReviewScope(user.Id, clock.UtcNow, clock.Today, null);
        var properties = await store.PropertiesAsync(scope, ct);
        var names = properties.ToDictionary(p => p.PropertyCode, p => p.PropertyName, StringComparer.Ordinal);
        var facts = await OpportunitySourcesAsync(store, scope, permissions, ct);
        return (OpportunityReviews.Find(facts, scope.AsOf, code => names.GetValueOrDefault(code) ?? code), properties);
    }

    private sealed record Page(BuiltReview Built, ReviewScope Scope, IReadOnlyList<ReviewPropertyRow> Properties, IReadOnlyList<ReviewRecordRow> Records);

    /// <summary>The board's sources, each read only when the person may read the review it belongs to.</summary>
    internal static async Task<OpportunityFacts> OpportunitySourcesAsync(IReviewFactsReader store, ReviewScope scope, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        bool May(string review) => permissions.Contains(ReviewCatalog.Find(review)!.ReadPermission);
        var records = new Dictionary<string, IReadOnlyList<ReviewRecordRow>>(StringComparer.Ordinal);
        foreach (var review in OpportunityReviews.Sources.Where(May))
            records[review] = await store.RecordsAsync(scope, review, ct);

        return new OpportunityFacts(
            May("assurance") ? await store.AssuranceAsync(scope, ct) : null,
            May("payments") ? await store.PaymentsAsync(scope, ct) : null,
            May("network") ? await store.NetworkAsync(scope, ct) : null,
            May("supplychain") ? await store.SupplyChainAsync(scope, ct) : null,
            May("utilities") ? await store.UtilitiesAsync(scope, ct) : null,
            May("leads") ? await store.UnfilledBedsAsync(scope, ct) : null,
            May("changes") ? await store.ChangesAsync(scope, ct) : null,
            May("addons") ? await store.AddOnsAsync(scope, ct) : null,
            May("tax") ? await store.TaxAsync(scope, ct) : null,
            May("deposits") ? await store.DepositsAsync(scope, ct) : null,
            May("energy") ? await store.EnergyAsync(scope, ct) : null)
        { Records = records };
    }

    /// <summary>The benchmark reads every property in scope; the page's property is only the one picked out.</summary>
    private async Task<BuiltReview> BenchmarkAsync(ReviewPage page, ReviewScope scope, IReadOnlySet<string> permissions, IReadOnlyList<ReviewPropertyRow> properties, string? measureCode, CancellationToken ct)
    {
        var offered = BenchmarkReviews.Measures.Where(m => permissions.Contains(m.Permission)).ToList();
        var measure = measureCode is null ? offered[0] : BenchmarkReviews.Measures.FirstOrDefault(m => m.Code == measureCode) ?? throw ApiException.NotFound();
        if (!offered.Contains(measure)) throw ApiException.Forbidden();
        var rows = await store.BenchmarkAsync(scope with { PropertyId = null }, measure.Code, ct);
        return BenchmarkReviews.Benchmark(page, rows, measure, offered, scope.PropertyId is null ? null : properties.FirstOrDefault()?.PropertyName);
    }

    private async Task<Page> BuildAsync(UserRecord user, string reviewCode, Guid? propertyId, CancellationToken ct, string? measure = null)
    {
        var definition = ReviewCatalog.Find(reviewCode) ?? throw ApiException.NotFound();
        var permissions = await access.PermissionsAsync(ct);
        if (!permissions.Contains(definition.ReadPermission)) throw ApiException.Forbidden();

        var scope = new ReviewScope(user.Id, clock.UtcNow, clock.Today, propertyId);
        var properties = await store.PropertiesAsync(scope, ct);
        if (propertyId is not null && properties.Count == 0) throw ApiException.NotFound();
        var records = await store.RecordsAsync(scope, reviewCode, ct);
        var page = new ReviewPage(definition, scope.AsOf, permissions, properties, records, propertyId);

        var built = reviewCode switch
        {
            "leads" => LeasingWorkReviews.Leads(page, await store.LeadsAsync(scope, ct)),
            "renewals" => LeasingWorkReviews.Renewals(page, await store.RenewalsAsync(scope, ct)),
            "assurance" => RevenueReviews.Assurance(page, await store.AssuranceAsync(scope, ct)),
            "screening" => ScreeningReviews.Screening(page, await store.ScreeningAsync(scope, ct)),
            "changes" => LeaseChangeReviews.Changes(page, await store.ChangesAsync(scope, ct)),
            "assignments" => AssignmentReviews.Assignments(page, await store.AssignmentsAsync(scope, ct)),
            "deposits" => DepositReviews.Deposits(page, await store.DepositsAsync(scope, ct)),
            "payments" => PaymentReviews.Payments(page, await store.PaymentsAsync(scope, ct)),
            "addons" => ResidenceReviews.AddOns(page, await store.AddOnsAsync(scope, ct)),
            "shortstays" => ResidenceReviews.ShortStays(page, await store.ShortStaysAsync(scope, ct)),
            "movedays" => ResidenceReviews.MoveDays(page, await store.MoveDaysAsync(scope, ct)),
            "contracts" => SupplyReviews.Contracts(page, await store.ContractsAsync(scope, ct)),
            "utilities" => SupplyReviews.Utilities(page, await store.UtilitiesAsync(scope, ct)),
            "market" => GrowthReviews.Market(page, await store.MarketAsync(scope, ct)),
            "experience" => GrowthReviews.Experience(page, await store.ExperienceAsync(scope, ct)),
            "capital" => PlanReviews.Capital(page, await store.CapitalAsync(scope, ct)),
            "close" => PlanReviews.Close(page, await store.CloseAsync(scope, ct)),
            "people" => WorkforceRiskReviews.People(page, await store.PeopleAsync(scope, ct)),
            "risk" => WorkforceRiskReviews.Risk(page, await store.RiskAsync(scope, ct)),
            "tax" => TaxReviews.Tax(page, await store.TaxAsync(scope, ct)),
            "cash" => CashReviews.Cash(page, await store.CashAsync(scope, ct)),
            "deals" => DealReviews.Deals(page, await store.DealsAsync(scope, ct)),
            "agreements" => AgreementReviews.Agreements(page, await store.AgreementsAsync(scope, ct)),
            "emergencies" => EmergencyReviews.Emergencies(page, await store.EmergenciesAsync(scope, ct)),
            "energy" => EnergyReviews.Energy(page, await store.EnergyAsync(scope, ct)),
            "licences" => LicenceReviews.Licences(page, await store.LicencesAsync(scope, ct)),
            "condition" => ConditionReviews.Condition(page, await store.ConditionAsync(scope, ct)),
            "fees" => FeeReviews.Fee(page, await store.FeeAsync(scope, ct)),
            "requests" => RequestReviews.Request(page, await store.RequestAsync(scope, ct)),
            "programmes" => ProgrammeReviews.Programme(page, await store.ProgrammeAsync(scope, ct)),
            "reputation" => ReputationReviews.Reputation(page, await store.ReputationAsync(scope, ct)),
            "conduct" => ConductReviews.Conduct(page, await store.ConductAsync(scope, ct)),
            "accommodations" => AccommodationReviews.Accommodation(page, await store.AccommodationAsync(scope, ct)),
            "network" => NetworkReviews.Network(page, await store.NetworkAsync(scope, ct)),
            "access" => AccessReviews.Access(page, await store.AccessAsync(scope, ct)),
            "sharedservices" => SharedServiceReviews.SharedService(page, await store.SharedServiceAsync(scope, ct)),
            "controls" => ControlReviews.Control(page, await store.ControlAsync(scope, ct)),
            "supplychain" => SupplyChainReviews.SupplyChain(page, await store.SupplyChainAsync(scope, ct)),
            "campus" => CampusSignalReviews.CampusSignal(page, await store.CampusSignalAsync(scope, ct)),
            "openings" => OpeningReviews.Openings(page, await store.OpeningsAsync(scope, ct)),
            OpportunityReviews.Code => OpportunityReviews.Board(page, await OpportunitySourcesAsync(store, scope, permissions, ct)),
            BenchmarkReviews.Code => await BenchmarkAsync(page, scope, permissions, properties, measure, ct),
            _ => throw ApiException.NotFound(),
        };
        return new Page(built, scope, properties, records);
    }
}
