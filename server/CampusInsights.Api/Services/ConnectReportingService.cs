using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IConnectReportingService
{
    Task<ConnectScorecardData> ScorecardAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct);
    Task<ConnectPackagesData> PackagesAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct);
    Task<ConnectStaffPackagesData> StaffAsync(UserRecord user, CancellationToken ct);
    Task<ConnectStaffPackagesData> CreateAsync(UserRecord user, CreateConnectPackageRequest request, CancellationToken ct);
    Task<ConnectStaffPackagesData> SubmitAsync(UserRecord user, Guid packageId, CancellationToken ct);
    Task<ConnectStaffPackagesData> DecideAsync(UserRecord user, Guid packageId, bool approve, DecideConnectPackageRequest? request, CancellationToken ct);
}

/// <summary>
/// CON3. A partner person reads the live scorecard and the approved reporting packages of their own organization's agreements, only while access is in force, the agreement permits the
/// product and their role may see it. Campus staff make a package from the scorecard (frozen, through small-number suppression), submit it, and a second person with
/// <c>REPORTS.APPROVE</c> approves or sends it back (<see cref="ReportApproval"/>). Every change is audited with codes only.
/// </summary>
public sealed class ConnectReportingService(IConnectStore connect, IConnectPackageStore packages, IAuditLog audit, IClock clock) : IConnectReportingService
{
    private const string Basis = "Totals are the property's latest operating snapshot on or before the as-of date. Nothing here describes a resident.";

    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private static string StateOf(ConnectAgreementRow a, DateOnly today) =>
        ConnectRules.State(a.StatusCode, Day(a.EntitlementEndDate), Day(a.AgreementEndDate), DateOnly.FromDateTime(a.NextReviewDate), today);

    private async Task<ConnectAgreementRow> OwnAgreementAsync(UserRecord user, Guid agreementId, Guid? relationshipId, string product, CancellationToken ct)
    {
        var rows = await connect.LoadOwnAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var a = rows.Agreements.FirstOrDefault(x => x.PublicId == agreementId) ?? throw ApiException.NotFound();
        var state = StateOf(a, clock.Today);
        if (!ConnectRules.InForce(state)) throw ApiException.Forbidden(ConnectRules.Reason(state) ?? "Access under this agreement is not in force.");
        if (!ConnectRules.RoleCanSee(rows.RelationshipRoleCode, product) || !ConnectRules.Permits(state, a.Entitlements, product, ConnectRules.View))
            throw ApiException.Forbidden($"This agreement does not permit {ConnectRules.ProductTitle(product).ToLowerInvariant()} for your role.");
        return a;
    }

    internal static IReadOnlyList<ConnectScorecardMeasureData> MeasureData(IEnumerable<ConnectScorecard.Value> values, DateOnly? refreshedOn) =>
        values.Select(v =>
        {
            var m = ConnectScorecard.Find(v.Code);
            return m is null ? null : new ConnectScorecardMeasureData(m.Code, m.Name, m.Unit, m.Definition, m.Source, v.Number, v.HiddenReason, refreshedOn);
        }).OfType<ConnectScorecardMeasureData>().ToList();

    public async Task<ConnectScorecardData> ScorecardAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct)
    {
        var a = await OwnAgreementAsync(user, agreementId, relationshipId, ConnectRules.Scorecard, ct);
        var s = await connect.SummaryAsync(agreementId, clock.Today, ct) ?? throw ApiException.NotFound();
        return new ConnectScorecardData(a.PublicId, a.AgreementCode, s.PropertyName, clock.Today, s.SnapshotDate, MeasureData(ConnectScorecard.Compute(s.RentableBeds, s.LeasedBeds), s.SnapshotDate),
            ConnectSuppression.Floor, ConnectSuppression.Note + " " + Basis);
    }

    public async Task<ConnectPackagesData> PackagesAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct)
    {
        var a = await OwnAgreementAsync(user, agreementId, relationshipId, ConnectRules.ReportPackage, ct);
        var rows = await packages.ApprovedAsync(agreementId, ct);
        var list = rows.Where(r => ConnectPackageRules.PartnerMaySee(r.StatusCode)).Select(r => new ConnectPackageData(
            r.PackageId, r.Title, DateOnly.FromDateTime(r.AsOfDate), Day(r.SnapshotDate), Day(r.DecidedAtUtc),
            MeasureData(r.Measures.Select(m => new ConnectScorecard.Value(m.MeasureCode, m.ValueNumber, m.HiddenReasonCode)), Day(r.SnapshotDate)))).ToList();
        return new ConnectPackagesData(a.PublicId, a.AgreementCode, clock.Today, list, ConnectSuppression.Floor,
            "A package is a frozen copy of the scorecard that Campus staff made and a second person approved. Its figures do not change after approval.");
    }

    public async Task<ConnectStaffPackagesData> StaffAsync(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var agreements = await connect.ListScopedAsync(user.Id, clock.UtcNow, ct);
        var rows = await packages.ScopedAsync(user.Id, clock.UtcNow, ct);
        var data = agreements.Select(a =>
        {
            var state = StateOf(a, today);
            var problem = ConnectPackageRules.CreateProblem(state, a.Entitlements);
            var mine = rows.Where(r => r.AgreementId == a.PublicId).Select(r => new ConnectStaffPackageData(
                r.PackageId, r.Title, DateOnly.FromDateTime(r.AsOfDate), Day(r.SnapshotDate), r.StatusCode, ConnectPackageRules.StatusLabel(r.StatusCode), r.CreatedByName,
                DateOnly.FromDateTime(r.CreatedAtUtc), Day(r.SubmittedAtUtc), r.DecidedByName, Day(r.DecidedAtUtc), r.DecisionNote, r.CreatedByKey == user.Id,
                ReportApproval.CanSubmit(ReportApproval.Partner, r.StatusCode),
                MeasureData(r.Measures.Select(m => new ConnectScorecard.Value(m.MeasureCode, m.ValueNumber, m.HiddenReasonCode)), Day(r.SnapshotDate)))).ToList();
            return new ConnectStaffAgreementData(a.PublicId, a.OrganizationName, a.AgreementCode, a.PropertyName, state, ConnectRules.StateLabel(state), problem is null, problem, mine);
        }).ToList();
        return new ConnectStaffPackagesData(today, data,
            "A package is frozen when it is made. It reaches the partner only after someone other than its author approves it, and only while the agreement's access is in force.");
    }

    public async Task<ConnectStaffPackagesData> CreateAsync(UserRecord user, CreateConnectPackageRequest request, CancellationToken ct)
    {
        if (request.AgreementId is not { } agreementId) throw Bad("agreementId", "Choose an agreement.");
        if (ConnectPackageRules.TitleProblem(request.Title) is { } tp) throw Bad("title", tp);
        var a = (await connect.ListScopedAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(x => x.PublicId == agreementId) ?? throw ApiException.NotFound();
        if (ConnectPackageRules.CreateProblem(StateOf(a, clock.Today), a.Entitlements) is { } problem) throw ApiException.Conflict(problem);
        var s = await connect.SummaryAsync(agreementId, clock.Today, ct) ?? throw ApiException.NotFound();
        var id = await packages.CreateAsync(user.Id, clock.UtcNow, agreementId, request.Title!.Trim(), clock.Today, s.SnapshotDate, ConnectScorecard.Compute(s.RentableBeds, s.LeasedBeds), ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_PACKAGE_CREATED", "ConnectPackage", id, AuditOutcome.Success, new { agreement = a.AgreementCode }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectStaffPackagesData> SubmitAsync(UserRecord user, Guid packageId, CancellationToken ct)
    {
        var r = await packages.SubmitAsync(user.Id, clock.UtcNow, packageId, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("Only a draft or a sent-back package can be submitted.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_PACKAGE_SUBMITTED", "ConnectPackage", packageId, AuditOutcome.Success, new { }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectStaffPackagesData> DecideAsync(UserRecord user, Guid packageId, bool approve, DecideConnectPackageRequest? request, CancellationToken ct)
    {
        if (ConnectPackageRules.NoteProblem(request?.Note) is { } np) throw Bad("note", np);
        var note = string.IsNullOrWhiteSpace(request?.Note) ? null : request!.Note!.Trim();
        var r = await packages.DecideAsync(user.Id, clock.UtcNow, packageId, approve, note, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("Only a package waiting for approval can be decided.");
        if (r == PartnerResult.SelfDecision) throw ApiException.Forbidden(ReportApproval.DecisionProblem(ReportApproval.Pending, true) ?? "An author cannot approve or reject their own package.");
        await audit.WriteAsync(user.ExternalSubject, approve ? "CONNECT_PACKAGE_APPROVED" : "CONNECT_PACKAGE_REJECTED", "ConnectPackage", packageId, AuditOutcome.Success, new { hasNote = note is not null }, ct);
        return await StaffAsync(user, ct);
    }
}
