using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IConnectService
{
    Task<ConnectAgreementsData> OwnAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<ConnectPropertySummaryData> SummaryAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct);
    Task<ConnectAgreementDirectoryData> DirectoryAsync(CancellationToken ct);
    Task<ConnectAgreementDirectoryData> SetStatusAsync(UserRecord actor, Guid agreementId, SetConnectStatusRequest request, CancellationToken ct);
    Task<ConnectAgreementDirectoryData> RecordReviewAsync(UserRecord actor, Guid agreementId, CancellationToken ct);
}

/// <summary>
/// CON1. A partner person reads only their own organization's agreements through their own connect relationship, narrowed by their role (<see cref="ConnectRules"/>). An agreement
/// whose access is not in force shows no entitlements and no projects. The platform administrator lists every agreement, may suspend or reinstate one and records its access
/// review, audited. States are worked out from dates, never stored, except a hand-set suspension. Nothing here reads or changes the Insights partnership facts.
/// </summary>
public sealed class ConnectService(IConnectStore store, IAuditLog audit, IClock clock) : IConnectService
{
    public async Task<ConnectAgreementsData> OwnAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadOwnAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var role = rows.RelationshipRoleCode;
        var agreements = rows.Agreements.Select(a => Map(a, clock.Today, product => ConnectRules.RoleCanSee(role, product))).ToList();
        return new ConnectAgreementsData(role, ConstituentCatalog.Find("connect", role)?.Name ?? role, rows.OrganizationName, clock.Today, agreements, ConnectRules.ExcludedData,
            "Only the data products your agreement names are shown, at the level it names. Nothing here is a real organization's record.");
    }

    /// <summary>
    /// CON2. The read-only property summary under one agreement of the person's own organization. Refused (403) unless the access is in force, the agreement permits viewing the property
    /// summary and the person's role may see it; 404 for an agreement that is not the organization's. Counts pass through <see cref="ConnectSuppression"/> before they leave.
    /// </summary>
    public async Task<ConnectPropertySummaryData> SummaryAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadOwnAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var a = rows.Agreements.FirstOrDefault(x => x.PublicId == agreementId) ?? throw ApiException.NotFound();
        var today = clock.Today;
        var state = ConnectRules.State(a.StatusCode, Day(a.EntitlementEndDate), Day(a.AgreementEndDate), DateOnly.FromDateTime(a.NextReviewDate), today);
        if (!ConnectRules.InForce(state)) throw ApiException.Forbidden(ConnectRules.Reason(state) ?? "Access under this agreement is not in force.");
        if (!ConnectRules.RoleCanSee(rows.RelationshipRoleCode, ConnectRules.PropertySummary) || !ConnectRules.Permits(state, a.Entitlements, ConnectRules.PropertySummary, ConnectRules.View))
            throw ApiException.Forbidden("This agreement does not permit the property summary for your role.");
        var data = await store.SummaryAsync(agreementId, today, ct) ?? throw ApiException.NotFound();
        return BuildSummary(a, data, today);
    }

    /// <summary>Pure shaping of the rows: totals through the suppression rule, buildings only at the property level, with secondary suppression against the total.</summary>
    internal static ConnectPropertySummaryData BuildSummary(ConnectAgreementRow a, ConnectSummaryRows data, DateOnly today)
    {
        static ConnectCountData Count(int? v) => new(v, v is null);
        var total = data.RentableBeds is { } r && data.LeasedBeds is { } l ? ConnectSuppression.Apply(r, l) : new ConnectSuppression.Group(null, null, null, null);
        var buildings = new List<ConnectBuildingData>();
        if (a.AggregationLevel == ConnectRules.LevelProperty && data.Buildings.Count > 0)
        {
            var groups = ConnectSuppression.ApplyAll(data.Buildings.Select(b => (b.RentableBeds, b.LeasedBeds)).ToList(), total.Leased is not null);
            for (var i = 0; i < data.Buildings.Count; i++)
                buildings.Add(new ConnectBuildingData(data.Buildings[i].Code, data.Buildings[i].Name, Count(groups[i].Rentable), Count(groups[i].Leased), Count(groups[i].Vacant)));
        }
        return new ConnectPropertySummaryData(a.PublicId, a.AgreementCode, data.PropertyName, a.AggregationLevel, ConnectRules.LevelTitle(a.AggregationLevel), today, data.SnapshotDate,
            Count(total.Rentable), Count(total.Leased), Count(total.Vacant), total.Occupancy, buildings, ConnectSuppression.Floor, ConnectSuppression.Note,
            "Totals are the property's latest operating snapshot on or before the as-of date. Buildings are counted from the lease records, so they can differ slightly from the totals.");
    }

    public async Task<ConnectAgreementDirectoryData> DirectoryAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var all = await store.ListAllAsync(ct);
        // The administrator sees what each agreement is set up to permit, even when access is not in force.
        return new ConnectAgreementDirectoryData(today, all.Select(a => Map(a, today, _ => true, showWhenNotInForce: true)).ToList());
    }

    public async Task<ConnectAgreementDirectoryData> SetStatusAsync(UserRecord actor, Guid agreementId, SetConnectStatusRequest request, CancellationToken ct)
    {
        if (!ConnectRules.IsSettable(request.Status))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["status"] = ["Choose ACTIVE or SUSPENDED. Ended and review states follow from dates and cannot be set."] });
        if (!await store.SetStatusAsync(agreementId, request.Status!, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(actor.ExternalSubject, "CONNECT_AGREEMENT_STATUS_SET", "ConnectAgreement", agreementId, AuditOutcome.Success, new { status = request.Status }, ct);
        return await DirectoryAsync(ct);
    }

    public async Task<ConnectAgreementDirectoryData> RecordReviewAsync(UserRecord actor, Guid agreementId, CancellationToken ct)
    {
        var next = ConnectRules.NextReviewAfter(clock.Today);
        if (!await store.RecordReviewAsync(agreementId, actor.Id, clock.UtcNow, next, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(actor.ExternalSubject, "CONNECT_AGREEMENT_REVIEWED", "ConnectAgreement", agreementId, AuditOutcome.Success, new { nextReviewDate = next }, ct);
        return await DirectoryAsync(ct);
    }

    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;

    private static ConnectAgreementData Map(ConnectAgreementRow a, DateOnly today, Func<string, bool> productVisible, bool showWhenNotInForce = false)
    {
        var entEnd = Day(a.EntitlementEndDate);
        var agrEnd = Day(a.AgreementEndDate);
        var next = DateOnly.FromDateTime(a.NextReviewDate);
        var state = ConnectRules.State(a.StatusCode, entEnd, agrEnd, next, today);
        var inForce = ConnectRules.InForce(state);
        var show = inForce || showWhenNotInForce;
        var endDate = entEnd is null ? agrEnd : agrEnd is null ? entEnd : (entEnd < agrEnd ? entEnd : agrEnd);
        var entitlements = !show ? [] : a.Entitlements
            .Where(e => ConnectRules.IsValidPair(e.Product, e.Action) && productVisible(e.Product))
            .GroupBy(e => e.Product)
            .Select(g =>
            {
                var actions = ConnectRules.Actions.Where(x => g.Any(e => e.Action == x)).ToList();
                return new ConnectEntitlementData(g.Key, ConnectRules.ProductTitle(g.Key), actions, actions.Select(ConnectRules.ActionTitle).ToList());
            })
            .OrderBy(e => ConnectRules.DataProducts.ToList().IndexOf(e.ProductCode)).ToList();
        var projects = !show ? [] : a.Projects.Select(p => new ConnectProjectData(p.Code, p.Name)).ToList();
        return new ConnectAgreementData(a.PublicId, a.OrganizationName, a.AgreementCode, a.UniversityName, a.PropertyName, a.StatusCode, state, ConnectRules.StateLabel(state), inForce,
            ConnectRules.Reason(state), a.AggregationLevel, ConnectRules.LevelTitle(a.AggregationLevel), endDate, next, Day(a.LastReviewedAtUtc), entitlements, projects);
    }
}
