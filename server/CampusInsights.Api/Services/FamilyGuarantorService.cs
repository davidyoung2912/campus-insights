using System.Security.Cryptography;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilyGuarantorService
{
    Task<FamilyGuarantyData> GuarantyAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyGuarantyHistoryData> HistoryAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyCasesData> CasesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyCasesData> AskAsync(UserRecord user, Guid? relationshipId, CreateFamilyCaseRequest request, CancellationToken ct);
}

/// <summary>
/// FAM9. A guarantor reads their own matched obligation, its dated records, their own actions and their own cases. These stay open after the guaranty ends; the other guarantor pages do not
/// (the Documents, Money and Move-in services check the same end date). Cases and the view log reuse the family tables of FAM6 and FAM7.
/// </summary>
public sealed class FamilyGuarantorService(IFamilyGuarantorStore store, IFamilySupporterStore family, IAuditLog audit, IClock clock) : IFamilyGuarantorService
{
    public async Task<FamilyGuarantyData> GuarantyAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var rows = await store.VersionsAsync(x.RelationshipKey, clock.UtcNow, ct);
        var current = rows.Count > 0 ? rows[0] : null;
        var match = FamilyGuarantyRules.Match(current?.MatchCode);
        FamilyGuarantyRecordData? record = null;
        IReadOnlyList<FamilyGuarantyChangeData> changes = [];
        if (match == FamilyGuarantyRules.Matched && current is not null)
        {
            var from = DateOnly.FromDateTime(current.EffectiveDate);
            var to = DateOnly.FromDateTime(current.EndDate);
            var state = FamilyGuarantyRules.State(from, to, clock.Today);
            record = new FamilyGuarantyRecordData(current.SourceReference, FamilyGuarantyRules.CoveredLabel(current.CoveredCode), current.LimitAmount, from, to, state,
                FamilyGuarantyRules.StateLabel(state), FamilyGuarantyRules.Summary(current.CoveredCode, current.LimitAmount, from, to));
            changes = rows.Select(v => new FamilyGuarantyChangeData(v.VersionNo, FamilyGuarantyRules.KindLabel(v.KindCode), v.RecordedUtc, FamilyGuarantyRules.CoveredLabel(v.CoveredCode),
                v.LimitAmount, DateOnly.FromDateTime(v.EffectiveDate), DateOnly.FromDateTime(v.EndDate), v.VersionNo == current.VersionNo)).ToList();
            await family.LogAsync(x.RelationshipKey, FamilyGuarantyRules.ViewedCode, clock.UtcNow, ct);
        }
        return new FamilyGuarantyData(match, FamilyGuarantyRules.MatchText(match), x.PropertyName, record, changes,
            "These records come from a simulated source and are a plain summary, not legal advice. When the guaranty ends, your access to its tasks, payments and move-in pages ends with it.", clock.Today);
    }

    public async Task<FamilyGuarantyHistoryData> HistoryAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var items = (await store.HistoryAsync(user.Id, x.RelationshipKey, x.ResidentProfileKey, ct)).Select(Item).ToList();
        return new FamilyGuarantyHistoryData(items, "Only what you did is listed. Receipts are shown here; no file is made or sent.");
    }

    public async Task<FamilyCasesData> CasesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await CaseListAsync(await ContextAsync(user, relationshipId, ct), ct);

    public async Task<FamilyCasesData> AskAsync(UserRecord user, Guid? relationshipId, CreateFamilyCaseRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var errors = FamilyGuarantyRules.CheckCase(request.TopicCode, request.Message);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var reference = FamilySupporterRules.CaseReference(RandomNumberGenerator.GetBytes(6));
        if (!await family.AddCaseAsync(x.RelationshipKey, reference, request.TopicCode!, request.Message!.Trim(), FamilySupporterRules.MaxOpenCases, clock.UtcNow, ct))
            throw ApiException.Conflict($"You already have {FamilySupporterRules.MaxOpenCases} questions waiting for an answer.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CASE_OPENED", "FamilySupportCase", null, AuditOutcome.Success, new { topic = request.TopicCode }, ct);
        return await CaseListAsync(x, ct);
    }

    private async Task<FamilyCasesData> CaseListAsync(GuarantorContext x, CancellationToken ct)
    {
        var cases = (await family.CasesAsync(x.RelationshipKey, ct)).Select(c => new FamilyCaseData(
            c.ReferenceCode, FamilyGuarantyRules.CaseTopicLabel(c.TopicCode), c.MessageText, c.StatusCode, c.AnswerText, c.CreatedAtUtc, c.AnsweredAtUtc)).ToList();
        return new FamilyCasesData(FamilyGuarantyRules.CaseTopics.Select(t => new FamilyCaseTopicData(t.Code, t.Label)).ToList(), cases,
            "The property team sees that you are the guarantor, which guaranty this is about, and what you write. Never write card, bank or identity numbers.");
    }

    private async Task<GuarantorContext> ContextAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await store.ContextAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.Forbidden("These pages are for a guarantor.");

    private static FamilyGuarantyHistoryItem Item(GuarantorActionRow a) => a.Kind switch
    {
        "SIGNED" => new(a.Kind, "You signed the guaranty", a.OccurredAtUtc, a.Reference),
        "PROOF" => new(a.Kind, "You gave proof of insurance", a.OccurredAtUtc, a.PublicId is { } id ? FamilyGuarantyRules.ProofReceipt(id, a.OccurredAtUtc) : null),
        "PAYMENT" => new(a.Kind, $"You paid: {FamilyMoneyRules.ChargeTitle(a.Code ?? "")}", a.OccurredAtUtc, a.Reference),
        "CHECKLIST" => new(a.Kind, $"You marked done: {FamilyMoveInRules.ChecklistTitle(a.Code ?? "")}", a.OccurredAtUtc, null),
        "CASE" => new(a.Kind, $"You asked: {FamilyGuarantyRules.CaseTopicLabel(a.Code ?? "")}", a.OccurredAtUtc, a.Reference),
        _ => new(a.Kind, "You opened your guaranty record", a.OccurredAtUtc, null),
    };
}
