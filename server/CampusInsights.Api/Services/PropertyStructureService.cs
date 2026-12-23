using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Reading a property's structure, for callers that must not be able to change it.</summary>
public interface IPropertyStructureReader
{
    Task<PropertyStructureData> StructureAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, DateOnly? asOf, CancellationToken ct);
}

public interface IPropertyStructureService : IPropertyStructureReader
{
    Task<PropertyStructureData> RecordLifecycleAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, LifecycleChangeRequest request, CancellationToken ct);
    Task<PropertyStructureData> ProposeTargetAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, TargetProposalRequest request, CancellationToken ct);
    Task<PropertyStructureData> DecideTargetAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, Guid targetId, bool approve, TargetDecisionRequest? request, CancellationToken ct);
}

/// <summary>
/// The structure of a property (Phase 16 part E): effective-dated lifecycle and parties, sites, annual targets, contacts and document records. Reads follow the caller's property scope; changes are
/// audited; a target is decided by someone other than its proposer.
/// </summary>
public sealed class PropertyStructureService(IPropertyStructureStore store, IAuditLog audit, IClock clock) : IPropertyStructureService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private DateOnly Today => clock.Today;
    private static DateOnly D(DateTime t) => DateOnly.FromDateTime(t);

    public async Task<PropertyStructureData> StructureAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, DateOnly? asOf, CancellationToken ct)
    {
        var rows = await store.StructureAsync(user.Id, clock.UtcNow, propertyId, ct) ?? throw ApiException.NotFound();
        var date = asOf ?? Today;

        var lifecycle = rows.Lifecycle.Select(l => new LifecycleEntry(l.StateCode, D(l.EffectiveStartDate), l.EffectiveEndDate is { } e ? D(e) : null, l.NoteText, l.RecordedBySubject,
            PropertyStructure.InEffect(D(l.EffectiveStartDate), l.EffectiveEndDate is { } x ? D(x) : null, date))).ToList();
        var parties = rows.Parties.Select(p =>
        {
            var visible = p.RoleCode != "LEGAL_ENTITY" || PropertyStructure.LegalEntityVisible(p.IsConfidential, permissions);
            return new PropertyParty(p.RoleCode, visible ? p.Name : "Restricted", p.RelationshipCode, visible ? p.OwnershipPercent : null, D(p.EffectiveStartDate),
                p.EffectiveEndDate is { } e ? D(e) : null, PropertyStructure.InEffect(D(p.EffectiveStartDate), p.EffectiveEndDate is { } x ? D(x) : null, date), !visible);
        }).ToList();
        var parts = rows.Sites.Select(s => new PropertyStructure.SitePart(s.SiteTypeCode, s.BedCount)).ToList();
        var targets = rows.Targets.Select(t =>
        {
            var m = PropertyStructure.Metric(t.MetricCode);
            var canDecide = t.StatusCode == "PROPOSED" && permissions.Contains(PermissionCodes.ForecastPublish) && PropertyStructure.MayDecideTarget(user.Id, t.ProposerKey);
            return new PropertyTargetData(t.TargetId, t.AcademicYearCode, t.MetricCode, m?.Name ?? t.MetricCode, m?.Unit ?? "NUMBER", t.TargetValue, t.StatusCode, t.ProposedByName,
                DateTime.SpecifyKind(t.ProposedAtUtc, DateTimeKind.Utc), t.DecidedByName, t.DecidedAtUtc is { } d ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : null, t.DecisionNote, canDecide);
        }).ToList();
        var docs = rows.Documents.Select(d => new PropertyDocumentData(d.DocumentTypeCode, d.Title, d.ReferenceCode, D(d.DocumentDate), d.ValidToDate is { } v ? D(v) : null, d.ValidToDate is { } z && D(z) < Today)).ToList();

        return new PropertyStructureData(propertyId, rows.Head.PropertyCode, rows.Head.PropertyName, date, PropertyStructure.Configuration(parts), rows.Head.BedCapacity, PropertyStructure.BedsReconcile(parts, rows.Head.BedCapacity),
            lifecycle.FirstOrDefault(l => l.InEffect)?.StateCode, lifecycle, parties, rows.Sites.Select(s => new PropertySiteData(s.SiteName, s.SiteTypeCode, s.BedCount, s.DistanceToCampusKm)).ToList(), targets,
            rows.Contacts.Select(c => new PropertyContactData(c.ContactRoleCode, c.ContactName, c.EmailAddress)).ToList(), docs);
    }

    public async Task<PropertyStructureData> RecordLifecycleAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, LifecycleChangeRequest request, CancellationToken ct)
    {
        var current = await StructureAsync(user, permissions, propertyId, null, ct);
        var open = current.Lifecycle.FirstOrDefault(l => l.EffectiveEndDate is null);
        var state = request.StateCode?.Trim().ToUpperInvariant();
        var note = request.Note?.Trim();
        var problems = PropertyStructure.LifecycleProblems(state, request.EffectiveDate, note, open?.StateCode, open?.EffectiveStartDate, Today);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        var result = await store.RecordLifecycleAsync(user.Id, clock.UtcNow, propertyId, state!, request.EffectiveDate!.Value, string.IsNullOrEmpty(note) ? null : note, user.ExternalSubject, ct);
        if (result == StructureResult.NotFound) throw ApiException.NotFound();
        if (result == StructureResult.Conflict) throw ApiException.Conflict("The property's state changed while you were editing. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, "PROPERTY_LIFECYCLE_CHANGED", "PROPERTY", propertyId, AuditOutcome.Success, new { state, date = request.EffectiveDate }, ct);
        return await StructureAsync(user, permissions, propertyId, null, ct);
    }

    public async Task<PropertyStructureData> ProposeTargetAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, TargetProposalRequest request, CancellationToken ct)
    {
        var metric = request.MetricCode?.Trim().ToUpperInvariant();
        var year = request.AcademicYearCode?.Trim();
        var problems = PropertyStructure.TargetProblems(metric, request.TargetValue, year);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        var (result, id) = await store.ProposeTargetAsync(user.Id, clock.UtcNow, propertyId, year!, metric!, request.TargetValue!.Value, ct);
        if (result == StructureResult.NotFound) throw ApiException.NotFound();
        if (result == StructureResult.UnknownYear) throw Bad("academicYearCode", "That academic year is not known.");
        await audit.WriteAsync(user.ExternalSubject, "PROPERTY_TARGET_PROPOSED", "PROPERTY_TARGET", id, AuditOutcome.Success, new { metric, year }, ct);
        return await StructureAsync(user, permissions, propertyId, null, ct);
    }

    public async Task<PropertyStructureData> DecideTargetAsync(UserRecord user, IReadOnlySet<string> permissions, Guid propertyId, Guid targetId, bool approve, TargetDecisionRequest? request, CancellationToken ct)
    {
        var note = request?.Note?.Trim();
        if (note is { Length: > PropertyStructure.MaxNoteLength }) throw Bad("note", $"Keep the note to {PropertyStructure.MaxNoteLength} characters.");
        var result = await store.DecideTargetAsync(user.Id, clock.UtcNow, propertyId, targetId, approve, string.IsNullOrEmpty(note) ? null : note, ct);
        switch (result)
        {
            case StructureResult.NotFound: throw ApiException.NotFound();
            case StructureResult.Conflict: throw ApiException.Conflict("That target has already been decided or replaced.");
            case StructureResult.SelfDecision: throw ApiException.Forbidden("You cannot decide on a target you proposed.");
        }
        await audit.WriteAsync(user.ExternalSubject, approve ? "PROPERTY_TARGET_APPROVED" : "PROPERTY_TARGET_REJECTED", "PROPERTY_TARGET", targetId, AuditOutcome.Success, null, ct);
        return await StructureAsync(user, permissions, propertyId, null, ct);
    }
}
