using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Reading a project's gates, for callers that must not be able to change them.</summary>
public interface IProjectGateReader
{
    Task<ProjectGatesData> GatesAsync(UserRecord user, Guid projectId, CancellationToken ct);
}

public interface IDevelopmentGateService : IProjectGateReader
{
    Task<ProjectGatesData> RequestAsync(UserRecord user, Guid projectId, GateRequestRequest request, CancellationToken ct);
    Task<ProjectGatesData> AddEvidenceAsync(UserRecord user, Guid projectId, Guid gateId, GateEvidenceRequest request, CancellationToken ct);
    Task<ProjectGatesData> DecideAsync(UserRecord user, Guid projectId, Guid gateId, bool approve, GateDecisionRequest request, CancellationToken ct);
}

/// <summary>Stage gates for a capital project: request in order, attach evidence, decide by someone other than the requester. Every change is audited.</summary>
public sealed class DevelopmentGateService(IDevelopmentGateStore store, IAuditLog audit, IClock clock) : IDevelopmentGateService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    public async Task<ProjectGatesData> GatesAsync(UserRecord user, Guid projectId, CancellationToken ct)
    {
        var (gates, evidence) = await store.GatesAsync(user.Id, clock.UtcNow, projectId, ct) ?? throw ApiException.NotFound();
        var byCode = gates.ToDictionary(g => g.GateCode, g => g);
        var statuses = gates.ToDictionary(g => g.GateCode, g => g.StatusCode);
        var next = StageGates.NextGate(statuses);
        var list = StageGates.Gates.Select(def =>
        {
            if (!byCode.TryGetValue(def.Code, out var g))
                return new StageGateData(def.Code, def.Name, "NOT_REQUESTED", null, null, null, null, null, null, [], next == def.Code, false);
            return new StageGateData(def.Code, def.Name, g.StatusCode, g.GateId, g.RequestedByName, g.RequestedAtUtc, g.DecidedByName, g.DecidedAtUtc, g.DecisionNote,
                evidence.Where(e => e.GateId == g.GateId).Select(e => new GateEvidenceData(e.Title, e.ReferenceCode, e.AddedByName, e.AddedAtUtc)).ToList(),
                next == def.Code && g.StatusCode == "REJECTED", g.StatusCode == "PENDING" && StageGates.MayDecide(user.Id, g.RequesterKey));
        }).ToList();
        return new(projectId, list);
    }

    public async Task<ProjectGatesData> RequestAsync(UserRecord user, Guid projectId, GateRequestRequest request, CancellationToken ct)
    {
        var code = request.GateCode?.Trim().ToUpperInvariant();
        if (!StageGates.IsGate(code)) throw Bad("gateCode", "Choose one of the project's stage gates.");
        var (r, id) = await store.RequestAsync(user.Id, clock.UtcNow, projectId, code!, ct);
        if (r == GateResult.NotFound) throw ApiException.NotFound();
        if (r == GateResult.Conflict) throw ApiException.Conflict("That gate is already waiting for a decision or approved.");
        if (r == GateResult.OutOfOrder) throw ApiException.Conflict("An earlier gate must be approved first.");
        await audit.WriteAsync(user.ExternalSubject, "STAGE_GATE_REQUESTED", "STAGE_GATE", id, AuditOutcome.Success, new { gate = code }, ct);
        return await GatesAsync(user, projectId, ct);
    }

    public async Task<ProjectGatesData> AddEvidenceAsync(UserRecord user, Guid projectId, Guid gateId, GateEvidenceRequest request, CancellationToken ct)
    {
        var problems = StageGates.EvidenceProblems(request.Title, request.ReferenceCode);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        var r = await store.AddEvidenceAsync(user.Id, clock.UtcNow, projectId, gateId, request.Title!.Trim(), request.ReferenceCode!.Trim(), ct);
        if (r == GateResult.NotFound) throw ApiException.NotFound();
        if (r == GateResult.Conflict) throw ApiException.Conflict("Evidence can be added only while the gate is waiting for a decision.");
        if (r == GateResult.Limit) throw ApiException.Conflict($"A gate can have at most {StageGates.MaxEvidencePerGate} evidence items.");
        await audit.WriteAsync(user.ExternalSubject, "STAGE_GATE_EVIDENCE_ADDED", "STAGE_GATE", gateId, AuditOutcome.Success, null, ct);
        return await GatesAsync(user, projectId, ct);
    }

    public async Task<ProjectGatesData> DecideAsync(UserRecord user, Guid projectId, Guid gateId, bool approve, GateDecisionRequest request, CancellationToken ct)
    {
        var note = request.Note?.Trim();
        if (note is { Length: > StageGates.MaxNoteLength }) throw Bad("note", $"Keep the note to {StageGates.MaxNoteLength} characters.");
        if (!approve && string.IsNullOrEmpty(note)) throw Bad("note", "Say why the gate was rejected.");
        var r = await store.DecideAsync(user.Id, clock.UtcNow, projectId, gateId, approve, string.IsNullOrEmpty(note) ? null : note, ct);
        if (r == GateResult.NotFound) throw ApiException.NotFound();
        if (r == GateResult.Conflict) throw ApiException.Conflict("That gate has already been decided.");
        if (r == GateResult.SelfDecision) throw ApiException.Forbidden("A gate is decided by someone other than the person who requested it.");
        if (r == GateResult.NoEvidence) throw ApiException.Conflict("A gate cannot be approved without at least one evidence item.");
        await audit.WriteAsync(user.ExternalSubject, approve ? "STAGE_GATE_APPROVED" : "STAGE_GATE_REJECTED", "STAGE_GATE", gateId, AuditOutcome.Success, null, ct);
        return await GatesAsync(user, projectId, ct);
    }
}
