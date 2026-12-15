using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IVendorService
{
    Task<CrewCompanyData> CompanyAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<VendorDirectoryData> DirectoryAsync(CancellationToken ct);
    Task<VendorDirectoryData> SetOrganizationStatusAsync(UserRecord actor, Guid organizationId, SetVendorStatusRequest request, CancellationToken ct);
    Task<VendorDirectoryData> SetWorkerStatusAsync(UserRecord actor, Guid workerId, SetVendorStatusRequest request, CancellationToken ct);
}

/// <summary>
/// CRW1. A vendor person reads only their own company through their own crew relationship; what they see of it depends on their role (<see cref="VendorRules"/>). The platform
/// administrator lists every company and may suspend or reinstate a company or a worker, audited. Every state is worked out by the rules, never stored, except a hand-set suspension.
/// </summary>
public sealed class VendorService(IVendorStore store, IAuditLog audit, IClock clock) : IVendorService
{
    public async Task<CrewCompanyData> CompanyAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadOwnAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var today = clock.Today;
        var role = rows.RelationshipRoleCode;
        var expiry = ExpiryMap(rows.Documents);
        var companyState = VendorRules.CompanyState(rows.Org.StatusCode, expiry, today);
        var workers = rows.Workers.Select(w => Worker(w, companyState, today)).ToList();
        var you = workers.FirstOrDefault(w => w.IsYou);
        var visibleWorkers = VendorRules.CanSeeRoster(role) ? workers : [];
        var documents = VendorRules.CanSeeDocuments(role) ? Documents(rows.Documents, today) : [];
        var block = VendorRules.BlockReason(companyState, you?.State ?? companyState);
        return new CrewCompanyData(role, VendorRules.RoleName(role), rows.Org.Name, companyState, VendorRules.StateLabel(companyState), block is null, block,
            rows.Categories.Select(VendorRules.CategoryTitle).ToList(), Coverage(rows.Coverage, today), visibleWorkers, documents, you, today,
            "Names are given names only. A suspended or expired company or worker keeps the jobs already accepted but is not offered new ones. Nothing here is a real company's record.");
    }

    public async Task<VendorDirectoryData> DirectoryAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var all = await store.ListAllAsync(ct);
        var vendors = all.Select(v =>
        {
            var state = VendorRules.CompanyState(v.Org.StatusCode, ExpiryMap(v.Documents), today);
            return new VendorAdminData(v.Org.PublicId, v.Org.Name, v.Org.StatusCode, state, VendorRules.StateLabel(state), v.Categories.Select(VendorRules.CategoryTitle).ToList(),
                Coverage(v.Coverage, today), v.Workers.Select(w => Worker(w, state, today)).ToList(), Documents(v.Documents, today));
        }).ToList();
        return new VendorDirectoryData(today, vendors);
    }

    public async Task<VendorDirectoryData> SetOrganizationStatusAsync(UserRecord actor, Guid organizationId, SetVendorStatusRequest request, CancellationToken ct)
    {
        CheckStatus(request);
        if (!await store.SetOrganizationStatusAsync(organizationId, request.Status!, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(actor.ExternalSubject, "VENDOR_STATUS_SET", "Organization", organizationId, AuditOutcome.Success, new { status = request.Status }, ct);
        return await DirectoryAsync(ct);
    }

    public async Task<VendorDirectoryData> SetWorkerStatusAsync(UserRecord actor, Guid workerId, SetVendorStatusRequest request, CancellationToken ct)
    {
        CheckStatus(request);
        if (!await store.SetWorkerStatusAsync(workerId, request.Status!, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(actor.ExternalSubject, "VENDOR_WORKER_STATUS_SET", "VendorWorker", workerId, AuditOutcome.Success, new { status = request.Status }, ct);
        return await DirectoryAsync(ct);
    }

    private static void CheckStatus(SetVendorStatusRequest request)
    {
        if (!VendorRules.IsSettable(request.Status))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["status"] = ["Choose ACTIVE or SUSPENDED. Expired follows from dates and cannot be set."] });
    }

    private static Dictionary<string, DateOnly?> ExpiryMap(IReadOnlyList<VendorDocumentRow> docs) =>
        docs.ToDictionary(d => d.DocumentCode, d => d.ExpiryDate is { } e ? (DateOnly?)DateOnly.FromDateTime(e) : null);

    private static VendorWorkerData Worker(VendorWorkerRow w, string companyState, DateOnly today)
    {
        DateOnly? until = w.ClearedUntil is { } c ? DateOnly.FromDateTime(c) : null;
        var state = VendorRules.WorkerState(companyState, w.StatusCode, until, today);
        var block = VendorRules.BlockReason(companyState, state);
        return new VendorWorkerData(w.PublicId, w.GivenName, w.RoleCode, VendorRules.RoleName(w.RoleCode), state, VendorRules.StateLabel(state), until, block is null, block, w.IsYou);
    }

    private static List<VendorCoverageData> Coverage(IReadOnlyList<VendorCoverageRow> rows, DateOnly today) =>
        rows.Select(c => { DateOnly? until = c.ApprovedUntil is { } e ? DateOnly.FromDateTime(e) : null; return new VendorCoverageData(c.PropertyName, until, VendorRules.CoverageApproved(until, today)); }).ToList();

    /// <summary>One row for every document code, so a document not on file shows as such rather than not at all.</summary>
    private static List<VendorDocumentData> Documents(IReadOnlyList<VendorDocumentRow> rows, DateOnly today) =>
        VendorRules.DocumentCodes.Select(code =>
        {
            var row = rows.FirstOrDefault(r => r.DocumentCode == code);
            DateOnly? expiry = row?.ExpiryDate is { } e ? DateOnly.FromDateTime(e) : null;
            var state = VendorRules.DocumentState(expiry, today);
            return new VendorDocumentData(code, VendorRules.DocumentTitle(code), row?.ReferenceCode, expiry, state, VendorRules.DocumentStateLabel(state), VendorRules.RequiredDocuments.Contains(code));
        }).ToList();
}
