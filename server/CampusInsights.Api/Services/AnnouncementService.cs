using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Announcements, read only.</summary>
public interface IAnnouncementReader
{
    Task<AnnouncementList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<AnnouncementDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
}

public interface IAnnouncementService : IAnnouncementReader
{
    Task<AnnouncementDetail> CreateAsync(UserRecord user, IReadOnlySet<string> have, AnnouncementRequest request, CancellationToken ct);
    Task<AnnouncementDetail> DecideAsync(UserRecord user, IReadOnlySet<string> have, Guid id, AnnouncementDecisionRequest request, CancellationToken ct);
    Task<AnnouncementDetail> ConfirmAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<AnnouncementDetail> RemindAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<AnnouncementDetail> WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<AnnouncementDetail> AskAsync(UserRecord user, IReadOnlySet<string> have, Guid id, AnnouncementQuestionRequest request, CancellationToken ct);
    Task<AnnouncementDetail> AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid id, Guid questionId, AnnouncementAnswerRequest request, CancellationToken ct);
}

/// <summary>
/// Announcements (collaboration C4c, BRD-01..04, 06). Staff read what was addressed to them; writing and approving need ACTIONS.WRITE and access to the whole scope.
/// </summary>
public sealed class AnnouncementService(IAnnouncementStore store, IClock clock, IAuditLog audit) : IAnnouncementService
{
    private static bool Writes(UserRecord user, IReadOnlySet<string> have) => user.AccessDomainCode == AccessRules.Employee && have.Contains(PermissionCodes.ActionsWrite);

    public async Task<AnnouncementList> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        var writes = Writes(user, have);
        var rows = await store.ListAsync(user.Id, clock.UtcNow, clock.Today, writes, ct);
        var properties = writes ? await store.PropertiesAsync(user.Id, clock.UtcNow, ct) : [];
        var regions = writes ? await store.RegionsAsync(user.Id, clock.UtcNow, ct) : [];
        var company = writes && await store.CoversCompanyAsync(user.Id, clock.UtcNow, ct);
        return new AnnouncementList(rows.Select(r => Summary(user, writes, r)).ToList(), writes, company,
            properties.Select(p => new AnnouncementPlace(p.Id, p.Name)).ToList(), regions.Select(p => new AnnouncementPlace(p.Id, p.Name)).ToList(),
            ResponsibilityRules.Duties.Select(d => new AnnouncementOption(d.Code, d.Label)).ToList(),
            AnnouncementRules.Sources.Select(s => new AnnouncementOption(s.Code, s.Label)).ToList());
    }

    public async Task<AnnouncementDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var (row, writes) = await FindAsync(user, have, id, ct);
        var mine = row.ByKey == user.Id;
        var manages = mine || writes && row.Covers;
        var live = row.State == AnnouncementRules.Published;
        var coverage = manages && row.Audience == AnnouncementRules.Staff && live ? await store.CoverageAsync(row.Key, ct) : [];
        var questions = row.Audience == AnnouncementRules.Staff ? await store.QuestionsAsync(row.Key, user.Id, manages, ct) : [];
        return new AnnouncementDetail(Summary(user, writes, row), row.Body, row.SourceType, row.SourceText, row.PostToSlack,
            row.DutyCode is null ? null : ResponsibilityRules.Label(row.DutyCode),
            live && row.Addressed, live && mine && row.NeedsConfirm, mine && (row.State == AnnouncementRules.Pending || live && row.Audience == AnnouncementRules.Staff),
            coverage, questions);
    }

    public async Task<AnnouncementDetail> CreateAsync(UserRecord user, IReadOnlySet<string> have, AnnouncementRequest r, CancellationToken ct)
    {
        if (!Writes(user, have)) throw ApiException.Forbidden();
        var source = string.IsNullOrWhiteSpace(r.SourceText) ? null : r.SourceText.Trim();
        var effective = r.EffectiveDate ?? clock.Today;
        var expiry = r.ExpiryDate ?? effective.AddDays(14);
        if (AnnouncementRules.Problem(r.Audience, r.Scope, r.Title, r.Body, effective, expiry, clock.Today, r.NeedsConfirm, r.PostToSlack, r.DutyCode, r.SourceType, source) is { } problem)
            throw Invalid("title", problem);
        long? propertyKey = null, regionKey = null;
        if (r.Scope == AnnouncementRules.Property)
            propertyKey = (await store.PropertiesAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(p => p.Id == r.PropertyId)?.Key ?? throw Invalid("propertyId", "Choose one of your properties.");
        else if (r.Scope == AnnouncementRules.Region)
            regionKey = (await store.RegionsAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(p => p.Id == r.RegionId)?.Key ?? throw Invalid("regionId", "Choose a region you look after in full.");
        else if (!await store.CoversCompanyAsync(user.Id, clock.UtcNow, ct)) throw Invalid("scope", "Only someone who looks after every property can write to the company.");
        var state = AnnouncementRules.NeedsApproval(r.Audience!, r.Scope!) ? AnnouncementRules.Pending : AnnouncementRules.Published;
        var id = await store.CreateAsync(user.Id, clock.UtcNow, clock.Today, new NewAnnouncement(r.Audience!, r.Scope!, propertyKey, regionKey, r.DutyCode, r.Title!.Trim(), r.Body!.Trim(),
            effective, expiry, r.NeedsConfirm, r.PostToSlack, r.SourceType, source, state), ct);
        // The message is not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "ANNOUNCEMENT_WRITTEN", "ANNOUNCEMENT", id, AuditOutcome.Success, new { r.Audience, r.Scope, state }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<AnnouncementDetail> DecideAsync(UserRecord user, IReadOnlySet<string> have, Guid id, AnnouncementDecisionRequest r, CancellationToken ct)
    {
        var (row, writes) = await FindAsync(user, have, id, ct);
        if (!CanDecide(user, writes, row)) throw ApiException.Forbidden("A second person who looks after the whole scope approves this.");
        if (r.Approve && row.ExpiryDate < clock.Today) throw ApiException.Conflict("Its end date has passed.");
        if (!await store.DecideAsync(user.Id, clock.UtcNow, clock.Today, row, r.Approve, ct)) throw ApiException.Conflict("Someone already decided it.");
        await audit.WriteAsync(user.ExternalSubject, r.Approve ? "ANNOUNCEMENT_APPROVED" : "ANNOUNCEMENT_RETURNED", "ANNOUNCEMENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<AnnouncementDetail> ConfirmAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var (row, _) = await FindAsync(user, have, id, ct);
        if (row.State != AnnouncementRules.Published || !row.Addressed) throw ApiException.Conflict("There is nothing to confirm.");
        await store.ConfirmAsync(user.Id, clock.UtcNow, row.Key, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<AnnouncementDetail> RemindAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var (row, _) = await FindAsync(user, have, id, ct);
        if (row.ByKey != user.Id || row.State != AnnouncementRules.Published || !row.NeedsConfirm) throw ApiException.Forbidden();
        if (await store.RemindAsync(user.Id, clock.UtcNow, clock.Today, row, ct) == 0) throw ApiException.Conflict("Nobody is left to remind, or they were reminded today.");
        await audit.WriteAsync(user.ExternalSubject, "ANNOUNCEMENT_REMINDED", "ANNOUNCEMENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<AnnouncementDetail> WithdrawAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var (row, _) = await FindAsync(user, have, id, ct);
        if (row.ByKey != user.Id) throw ApiException.Forbidden("Only who wrote it can withdraw it.");
        // Residents and families have already been given their copy, so only a waiting or staff announcement is withdrawn.
        if (row.State != AnnouncementRules.Pending && (row.State != AnnouncementRules.Published || row.Audience != AnnouncementRules.Staff)) throw ApiException.Conflict("It can no longer be withdrawn.");
        await store.WithdrawAsync(row.Key, ct);
        await audit.WriteAsync(user.ExternalSubject, "ANNOUNCEMENT_WITHDRAWN", "ANNOUNCEMENT", id, AuditOutcome.Success, null, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<AnnouncementDetail> AskAsync(UserRecord user, IReadOnlySet<string> have, Guid id, AnnouncementQuestionRequest r, CancellationToken ct)
    {
        var text = CaseRules.Text(r.Text, AnnouncementRules.MaxQuestion) ?? throw Invalid("text", $"Ask in up to {AnnouncementRules.MaxQuestion} characters.");
        var (row, _) = await FindAsync(user, have, id, ct);
        if (row.State != AnnouncementRules.Published || !row.Addressed) throw ApiException.Forbidden();
        await store.AskAsync(user.Id, clock.UtcNow, row, text, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<AnnouncementDetail> AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid id, Guid questionId, AnnouncementAnswerRequest r, CancellationToken ct)
    {
        var text = CaseRules.Text(r.Text, AnnouncementRules.MaxAnswer) ?? throw Invalid("text", $"Answer in up to {AnnouncementRules.MaxAnswer} characters.");
        var (row, writes) = await FindAsync(user, have, id, ct);
        if (row.ByKey != user.Id && !(writes && row.Covers)) throw ApiException.Forbidden();
        if (!await store.AnswerAsync(user.Id, clock.UtcNow, row, questionId, text, ct)) throw ApiException.Conflict("That question was already answered.");
        return await GetAsync(user, have, id, ct);
    }

    /// <summary>Seen by who it was sent to, who wrote it, and staff who write announcements and look after the whole scope.</summary>
    private async Task<(AnnouncementRecord Row, bool Writes)> FindAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var writes = Writes(user, have);
        var row = await store.FindAsync(user.Id, clock.UtcNow, id, ct);
        if (row is null || !(row.ByKey == user.Id || row.Addressed || writes && row.Covers)) throw ApiException.NotFound();
        return (row, writes);
    }

    private static bool CanDecide(UserRecord user, bool writes, AnnouncementRecord r) => writes && r.Covers && r.State == AnnouncementRules.Pending && r.ByKey != user.Id;

    private static AnnouncementSummary Summary(UserRecord user, bool writes, AnnouncementRecord r) =>
        new(r.Id, r.Audience, r.Scope, r.ScopeName, r.Title, r.EffectiveDate, r.ExpiryDate, r.State, r.ByName, r.NeedsConfirm,
            r.NeedsConfirm && r.Addressed && !r.Confirmed && r.State == AnnouncementRules.Published, r.Confirmed, CanDecide(user, writes, r), r.ByKey == user.Id);

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
