using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Resident notices, read only.</summary>
public interface IResidentNoticeReader
{
    Task<ResidentNoticeList> ListAsync(UserRecord user, CancellationToken ct);
}

public interface IResidentNoticeService : IResidentNoticeReader
{
    Task<ResidentNoticeList> CreateAsync(UserRecord user, ResidentNoticeRequest request, CancellationToken ct);
    Task<ResidentNoticeList> DecideAsync(UserRecord user, Guid id, ResidentNoticeDecisionRequest request, CancellationToken ct);
    Task<ResidentNoticeList> WithdrawAsync(UserRecord user, Guid id, CancellationToken ct);
}

/// <summary>Resident notices (collaboration C6, RES-01..05). Written from parts, always approved by a second person, delivered to residents' updates. Nothing is emailed or texted.</summary>
public sealed class ResidentNoticeService(IResidentNoticeStore store, IResidentCommsStore comms, IIncidentStore places, IClock clock, IAuditLog audit) : IResidentNoticeService
{
    public async Task<ResidentNoticeList> ListAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.ListAsync(user.Id, clock.UtcNow, ct);
        var items = rows.Select(r => new ResidentNoticeData(r.Id, r.PropertyId, r.PropertyName, r.Template, r.AudienceKind, r.AudienceCode, r.Title, r.Body, r.FamilyCopy, r.State, r.ByName,
            DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc), r.SentCount, r.IncidentId is { } i ? IncidentRules.Reference(i) : null,
            r.State == ResidentNoticeRules.Pending && r.ByKey != user.Id, r.State == ResidentNoticeRules.Pending && r.ByKey == user.Id)).ToList();
        var incidents = await store.IncidentsAsync(user.Id, clock.UtcNow, ct);
        return new ResidentNoticeList(items,
            ResidentNoticeRules.Templates.Select(t => new NoticeTemplateData(t.Code, t.Label, t.Opening, t.Parts.Select(p => new NoticePartData(p.Code, p.Label)).ToList())).ToList(),
            (await places.PropertiesAsync(user.Id, clock.UtcNow, ct)).Select(p => new IncidentPlace(p.Id, p.Name)).ToList(),
            incidents);
    }

    public async Task<ResidentNoticeList> CreateAsync(UserRecord user, ResidentNoticeRequest r, CancellationToken ct)
    {
        if (ResidentNoticeRules.Problem(r.Template, r.AudienceKind, r.AudienceCode, r.Parts, r.FamilyCopy) is { } problem) throw Invalid("template", problem);
        var template = ResidentNoticeRules.Find(r.Template)!;
        var code = ResidentAudiences.NeedsCode(r.AudienceKind!) ? r.AudienceCode!.Trim() : null;
        if ((await ReceiversAsync(user, r.PropertyId, r.AudienceKind!, code, ct)).Count == 0) throw Invalid("audienceCode", "No resident matches that audience.");
        var id = await store.CreateAsync(user.Id, clock.UtcNow, new NewResidentNotice(r.PropertyId, template.Code, r.AudienceKind!, code, template.Title,
            ResidentNoticeRules.Compose(template, r.Parts!), r.FamilyCopy, r.IncidentId), ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "RESIDENT_NOTICE_WRITTEN", "RESIDENT_NOTICE", id, AuditOutcome.Success, new { template = template.Code, r.AudienceKind, r.FamilyCopy }, ct);
        return await ListAsync(user, ct);
    }

    public async Task<ResidentNoticeList> DecideAsync(UserRecord user, Guid id, ResidentNoticeDecisionRequest r, CancellationToken ct)
    {
        var row = await store.FindAsync(user.Id, clock.UtcNow, id, ct) ?? throw ApiException.NotFound();
        if (row.State != ResidentNoticeRules.Pending) throw ApiException.Conflict("That notice has already been decided.");
        if (row.ByKey == user.Id) throw ApiException.Forbidden("Someone other than the writer approves a notice.");
        // Residents are read before the decision, so a failure leaves the notice waiting.
        var receivers = r.Approve ? await ReceiversAsync(user, row.PropertyId, row.AudienceKind, row.AudienceCode, ct) : [];
        if (!await store.DecideAsync(user.Id, clock.UtcNow, row.Key, r.Approve ? ResidentNoticeRules.Published : ResidentNoticeRules.Returned, ct))
            throw ApiException.Conflict("That notice has already been decided.");
        if (r.Approve)
        {
            var template = ResidentNoticeRules.Find(row.Template)!;
            var delivery = new DeliveryRequest(ResidentNoticeRules.TouchpointCode(row.Template), TouchpointKinds.Notice, template.CategoryCode, row.Title, row.Body, null, null, null);
            var sent = await comms.DeliverAsync(user.Id, clock.UtcNow, clock.Today, delivery, receivers.Select(m => (m.ProfileKey, m.Stage)).ToList(), ct);
            await store.PublishedAsync(row.Key, sent, clock.UtcNow, ct);
        }
        await audit.WriteAsync(user.ExternalSubject, r.Approve ? "RESIDENT_NOTICE_PUBLISHED" : "RESIDENT_NOTICE_RETURNED", "RESIDENT_NOTICE", id, AuditOutcome.Success, null, ct);
        return await ListAsync(user, ct);
    }

    public async Task<ResidentNoticeList> WithdrawAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        var row = await store.FindAsync(user.Id, clock.UtcNow, id, ct) ?? throw ApiException.NotFound();
        if (row.State != ResidentNoticeRules.Pending || row.ByKey != user.Id) throw ApiException.Conflict("Only your own waiting notice can be withdrawn.");
        await store.WithdrawAsync(row.Key, ct);
        await audit.WriteAsync(user.ExternalSubject, "RESIDENT_NOTICE_WITHDRAWN", "RESIDENT_NOTICE", id, AuditOutcome.Success, null, ct);
        return await ListAsync(user, ct);
    }

    private async Task<IReadOnlyList<AudienceMember>> ReceiversAsync(UserRecord user, Guid propertyId, string kind, string? code, CancellationToken ct)
    {
        var residents = await comms.ResidentsAsync(user.Id, clock.UtcNow, clock.Today, propertyId, ct) ?? throw ApiException.NotFound();
        var members = residents.Select(r => new AudienceMember(r.ProfileKey, r.AccountCode, r.UnitCode, r.BuildingCode,
            LivingStageRules.Resolve(LivingStageRules.FromDates(clock.Today, r.LeaseStart, r.LeaseEnd, r.MoveIn, r.Milestones))));
        return ResidentNoticeRules.Receivers(members, kind, code);
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
