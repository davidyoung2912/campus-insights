using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilyWorkService
{
    Task<FamilyTasksData> TasksAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    /// <summary>The simulated signing hand-off, confirmed. Only the designated signer, only while the guaranty waits.</summary>
    Task<FamilySignResult> SignAsync(UserRecord user, Guid? relationshipId, Guid documentId, CancellationToken ct);
    Task<FamilyTasksData> SubmitProofAsync(UserRecord user, Guid? relationshipId, Guid documentId, SubmitInsuranceProofRequest request, CancellationToken ct);
}

/// <summary>
/// FAM2. A person reads and acts only through their own family relationship, and only if the catalogue gives that relationship the Documents tab. Every rule that decides what they may do
/// is in <see cref="FamilyTaskRules"/>; the store repeats the ownership and state test in its UPDATE so a second request cannot slip through. Each change is audited with no document,
/// reference or key in the record.
/// </summary>
public sealed class FamilyWorkService(IFamilyWorkStore store, IAuditLog audit, IClock clock) : IFamilyWorkService
{
    public async Task<FamilyTasksData> TasksAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var (rows, rule) = await LoadAsync(user, relationshipId, ct);
        var today = clock.Today;
        var code = rows.Relationship.RelationshipCode;
        var tasks = rows.Tasks.Select(t =>
        {
            var due = DateOnly.FromDateTime(t.DueDate);
            return new FamilyTaskData(t.PublicId, t.TaskCode, FamilyTaskRules.TaskTitle(t.TaskCode), FamilyTaskRules.TaskExplanation(t.TaskCode), due,
                FamilyTaskRules.TaskState(t.StatusCode, due, today), FamilyTaskRules.DaysLeft(t.StatusCode, due, today), t.DocumentCode, t.CompletedAtUtc);
        }).ToList();
        var documents = rows.Documents.Select(d => new FamilyDocumentData(d.PublicId, d.DocumentCode, FamilyTaskRules.DocumentTitle(d.DocumentCode), FamilyTaskRules.DocumentExplanation(d.DocumentCode),
            d.StatusCode, FamilyTaskRules.StatusLabel(d.StatusCode), d.ReferenceCode, d.ExpiryDate is { } e ? DateOnly.FromDateTime(e) : null,
            FamilyTaskRules.CanSign(code, d.IsDesignatedSigner, d.DocumentCode, d.StatusCode), FamilyTaskRules.CanProvideProof(code, d.DocumentCode, d.StatusCode),
            d.DocumentCode == FamilyTaskRules.InsuranceProof ? FamilyGuarantyRules.InsuranceRequirement : null,
            d.DocumentCode == FamilyTaskRules.InsuranceProof && d.ExpiryDate is { } x ? FamilyGuarantyRules.InsuranceReminder(DateOnly.FromDateTime(x), today) : null,
            d.DocumentCode == FamilyTaskRules.InsuranceProof && d.SubmittedAtUtc is { } at ? FamilyGuarantyRules.ProofReceipt(d.PublicId, at) : null,
            d.SubmittedAtUtc)).ToList();
        return new FamilyTasksData(code, rule.Name, rows.Relationship.PropertyName, today, tasks, documents,
            "Documents are a status and a reference code only. Signing opens a simulated page and nothing is sent to a signing or insurance provider; the property team's review is not part of the demonstration.");
    }

    public async Task<FamilySignResult> SignAsync(UserRecord user, Guid? relationshipId, Guid documentId, CancellationToken ct)
    {
        var (rows, _) = await LoadAsync(user, relationshipId, ct);
        var doc = rows.Documents.FirstOrDefault(d => d.PublicId == documentId) ?? throw ApiException.NotFound();
        if (!FamilyTaskRules.CanSign(rows.Relationship.RelationshipCode, doc.IsDesignatedSigner, doc.DocumentCode, doc.StatusCode))
            throw ApiException.Conflict("This document cannot be signed by you right now. Only the named signer can sign, and only while it waits for a signature.");
        var reference = FamilyTaskRules.SigningReference(documentId);
        if (!await store.SignAsync(user.Id, relationshipId, documentId, reference, clock.UtcNow, ct)) throw ApiException.Conflict("This document has already changed. Reload and check its status.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_DOCUMENT_SIGNED", "FamilyDocument", documentId, AuditOutcome.Success, new { document = doc.DocumentCode, simulated = true }, ct);
        return new FamilySignResult(documentId, FamilyTaskRules.Signed, reference, true);
    }

    public async Task<FamilyTasksData> SubmitProofAsync(UserRecord user, Guid? relationshipId, Guid documentId, SubmitInsuranceProofRequest request, CancellationToken ct)
    {
        var (rows, _) = await LoadAsync(user, relationshipId, ct);
        var doc = rows.Documents.FirstOrDefault(d => d.PublicId == documentId) ?? throw ApiException.NotFound();
        if (!FamilyTaskRules.CanProvideProof(rows.Relationship.RelationshipCode, doc.DocumentCode, doc.StatusCode))
            throw ApiException.Conflict("Proof of insurance cannot be given right now. It may already be waiting for review.");
        var errors = FamilyTaskRules.CheckProof(request.ReferenceCode, request.ExpiryDate, clock.Today);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.SubmitProofAsync(user.Id, relationshipId, documentId, FamilyTaskRules.NormalizeReference(request.ReferenceCode), request.ExpiryDate!.Value, clock.UtcNow, ct))
            throw ApiException.Conflict("This document has already changed. Reload and check its status.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_INSURANCE_PROOF_SUBMITTED", "FamilyDocument", documentId, AuditOutcome.Success, new { document = doc.DocumentCode }, ct);
        return await TasksAsync(user, relationshipId, ct);
    }

    private async Task<(FamilyWorkRows Rows, ConstituentRelationshipRule Rule)> LoadAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var rule = ConstituentCatalog.Find("family", rows.Relationship.RelationshipCode);
        if (rule is null || !rule.Tabs.Contains(FamilyTaskRules.RequiredTab)) throw ApiException.Forbidden("Your relationship does not include these pages.");
        if (FamilyGuarantyRules.ClosedReason(rows.Relationship.GuarantyEndDate, clock.Today) is { } closed) throw ApiException.Forbidden(closed);
        return (rows, rule);
    }
}
