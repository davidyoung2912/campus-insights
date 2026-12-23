using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Commentary, read only.</summary>
public interface ICommentaryReader
{
    Task<CommentaryBoard> BoardAsync(UserRecord user, IReadOnlySet<string> have, DateOnly? period, CancellationToken ct);
}

public interface ICommentaryService : ICommentaryReader
{
    Task<CommentaryBoard> SaveAsync(UserRecord user, IReadOnlySet<string> have, CommentaryRequest request, CancellationToken ct);
    Task<CommentaryBoard> SubmitAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<CommentaryBoard> ReviewAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<CommentaryBoard> ReturnAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CommentaryReturnRequest request, CancellationToken ct);
    Task<CommentaryBoard> LockAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct);
    Task<PackBlockList> PackBlocksAsync(UserRecord user, Guid agreementId, Guid packId, CancellationToken ct);
    Task<PackBlockList> ChoosePackBlocksAsync(UserRecord user, Guid agreementId, Guid packId, PackBlockRequest request, CancellationToken ct);
}

/// <summary>Write-once commentary (collaboration C7). Words are never copied into a notice, Slack or the audit log.</summary>
public sealed class CommentaryService(ICommentaryStore store, ICycleService cycles, IPartnerWorkStore packs, IClock clock, IAuditLog audit) : ICommentaryService
{
    /// <summary>How many months back can be chosen.</summary>
    private const int Months = 6;

    private sealed record Access(bool Finance, bool Actions, bool Leads);

    private static Access AccessOf(IReadOnlySet<string> have) => new(have.Contains(PermissionCodes.FinanceRead), have.Contains(PermissionCodes.ActionsWrite), CycleService.MayManage(have));

    private DateOnly LastMonth => new DateOnly(clock.Today.Year, clock.Today.Month, 1).AddMonths(-1);

    public async Task<CommentaryBoard> BoardAsync(UserRecord user, IReadOnlySet<string> have, DateOnly? period, CancellationToken ct)
    {
        var month = period is { } p ? new DateOnly(p.Year, p.Month, 1) : LastMonth;
        if (month > clock.Today) throw Invalid("period", "Choose a month that has started.");
        var access = AccessOf(have);
        var places = await store.PlacesAsync(user.Id, clock.UtcNow, ct);
        var blocks = await store.BlocksAsync(month.AddMonths(-1), month, ct);
        var figures = access.Finance ? (await store.FiguresAsync(month, ct)).ToLookup(f => f.PropertyKey) : Enumerable.Empty<CommentaryFigure>().ToLookup(f => f.PropertyKey);
        var actions = await store.OpenActionsAsync(ct);
        var keys = places.Where(x => x.PropertyKey is not null).Select(x => x.PropertyKey!.Value).ToList();
        var allReaders = (await store.ReadersAsync(keys, false, clock.UtcNow, ct)).ToLookup(x => x.PropertyKey, x => x.Name);

        var result = places.Where(x => x.Level == CommentaryRules.PropertyLevel || access.Finance).Select(place =>
        {
            var mine = blocks.Where(b => b.LevelCode == place.Level && b.PlaceId == place.Id).ToList();
            var money = place.PropertyKey is { } k ? figures[k].ToDictionary(f => f.CategoryCode) : new Dictionary<string, CommentaryFigure>();
            var material = money.Values.Where(f => PlanReviews.IsMaterial(f.Actual, f.Budget)).OrderByDescending(f => Math.Abs(f.Actual - f.Budget)).Select(f => f.CategoryCode).ToList();
            var subjects = (place.Level == CommentaryRules.PropertyLevel ? CommentaryRules.Narrative.Select(n => n.Code) : [CommentaryRules.Overall])
                .Concat(material).Concat(mine.Where(b => b.PeriodStartDate == month).Select(b => b.SubjectCode)).Distinct();

            var slots = subjects.Where(s => CommentaryRules.MayRead(place.Level, s, access.Finance)).Select(subject =>
            {
                var block = mine.FirstOrDefault(b => b.PeriodStartDate == month && b.SubjectCode == subject);
                var before = mine.FirstOrDefault(b => b.PeriodStartDate < month && b.SubjectCode == subject);
                var figure = money.GetValueOrDefault(subject);
                var draft = block is null || block.StatusCode == CommentaryRules.Draft;
                var mayWrite = CommentaryRules.MayWrite(place.Level, subject, access.Finance, access.Actions, access.Leads);
                var mayReview = block is not null && CommentaryRules.MayReview(place.Level, subject, access.Finance, access.Leads, user.Id, block.AuthorUserKey);
                return new CommentarySlot(block?.Id, subject, CommentaryRules.Label(subject),
                    place.Level == CommentaryRules.PropertyLevel && (subject == CommentaryRules.Overall || material.Contains(subject)),
                    block?.StatusCode, block?.WhatText, block?.WhyText, block?.DoingText, block?.HelpText, block?.AuthorName, block?.ReviewerName, block?.ReturnQuestion,
                    figure?.Actual, figure?.Budget, block?.ReviewedActual, block?.ReviewedBudget,
                    block is not null && CommentaryRules.Changed(block.ReviewedActual, block.ReviewedBudget, figure?.Actual, figure?.Budget),
                    block is null && mayWrite && figure is not null ? CommentaryRules.DraftFromFigures(subject, figure.Actual, figure.Budget, actions.GetValueOrDefault(place.PropertyKey!.Value)) : null,
                    before is null ? null : new CommentaryPrevious(before.WhatText, before.DoingText, before.StatusCode),
                    draft && mayWrite,
                    block?.StatusCode == CommentaryRules.Submitted && mayReview,
                    block?.StatusCode == CommentaryRules.Reviewed && access.Leads && CommentaryRules.MayRead(place.Level, subject, access.Finance));
            }).ToList();
            var readers = place.PropertyKey is { } key ? allReaders[key].ToList() : [];
            return new CommentaryPlace(place.Level, place.Id, place.Name, place.RegionId, readers, slots);
        }).ToList();

        var periods = Enumerable.Range(0, Months).Select(i => LastMonth.AddMonths(-i)).ToList();
        return new CommentaryBoard(month, periods, result);
    }

    public async Task<CommentaryBoard> SaveAsync(UserRecord user, IReadOnlySet<string> have, CommentaryRequest r, CancellationToken ct)
    {
        if (r.PeriodStart is not { } p || p.Day != 1 || p > clock.Today) throw Invalid("periodStart", "Choose a month that has started.");
        var place = (await store.PlacesAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(x => x.Id == r.PlaceId && x.Level == r.Level) ?? throw ApiException.NotFound();
        var access = AccessOf(have);
        var subject = r.SubjectCode ?? "";
        var known = CommentaryRules.Narrative.Any(n => n.Code == subject)
            || (access.Finance && (await store.FiguresAsync(p, ct)).Any(f => f.PropertyKey == place.PropertyKey && f.CategoryCode == subject));
        if (!known) throw Invalid("subjectCode", "Choose a subject.");
        if (!CommentaryRules.MayWrite(place.Level, subject, access.Finance, access.Actions, access.Leads)) throw ApiException.Forbidden("You cannot write this block.");
        if (CommentaryRules.Problem(r.What, r.Why, r.Doing, r.Help, false) is { } problem) throw Invalid(problem.Field, problem.Problem);
        if (!await store.SaveDraftAsync(place, p, subject, r.What!.Trim(), Clean(r.Why), Clean(r.Doing), Clean(r.Help), user.Id, clock.UtcNow, ct))
            throw ApiException.Conflict("It has been submitted. It can be returned to you with a question.");
        await audit.WriteAsync(user.ExternalSubject, "COMMENTARY_SAVED", "COMMENTARY", null, AuditOutcome.Success, new { place.Level, subject, period = p }, ct);
        return await BoardAsync(user, have, p, ct);
    }

    /// <summary>A block the person may read; not found otherwise, so its existence is not told.</summary>
    private async Task<CommentaryRow> ReadableAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var block = await store.FindAsync(id, ct) ?? throw ApiException.NotFound();
        var places = await store.PlacesAsync(user.Id, clock.UtcNow, ct);
        if (!places.Any(x => x.Id == block.PlaceId) || !CommentaryRules.MayRead(block.LevelCode, block.SubjectCode, AccessOf(have).Finance)) throw ApiException.NotFound();
        return block;
    }

    private void RequireReviewer(UserRecord user, IReadOnlySet<string> have, CommentaryRow block)
    {
        var access = AccessOf(have);
        if (!CommentaryRules.MayReview(block.LevelCode, block.SubjectCode, access.Finance, access.Leads, user.Id, block.AuthorUserKey))
            throw ApiException.Forbidden("A manager other than the author reviews it.");
    }

    private async Task<CommentaryBoard> DoneAsync(UserRecord user, IReadOnlySet<string> have, CommentaryRow block, string action, CancellationToken ct)
    {
        await audit.WriteAsync(user.ExternalSubject, action, "COMMENTARY", block.Id, AuditOutcome.Success, null, ct);
        // Cycle steps that rest on commentary move on at once.
        await cycles.SweepAsync(ct);
        return await BoardAsync(user, have, block.PeriodStartDate, ct);
    }

    public async Task<CommentaryBoard> SubmitAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var block = await ReadableAsync(user, have, id, ct);
        if (CommentaryRules.Problem(block.WhatText, block.WhyText, block.DoingText, block.HelpText, true) is { } problem) throw Invalid(problem.Field, problem.Problem);
        if (!await store.SubmitAsync(block.CommentaryKey, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Only its writer can submit a draft.");
        if (block.PropertyKey is not null) await store.NotifyAsync("COMMENTARY_SUBMITTED", block, user.Id, clock.UtcNow, ct);
        return await DoneAsync(user, have, block, "COMMENTARY_SUBMITTED", ct);
    }

    public async Task<CommentaryBoard> ReviewAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var block = await ReadableAsync(user, have, id, ct);
        RequireReviewer(user, have, block);
        var figure = block.PropertyKey is { } key && CommentaryRules.IsMoney(block.SubjectCode)
            ? (await store.FiguresAsync(block.PeriodStartDate, ct)).FirstOrDefault(f => f.PropertyKey == key && f.CategoryCode == block.SubjectCode) : null;
        if (!await store.ReviewAsync(block.CommentaryKey, user.Id, clock.UtcNow, figure?.Actual, figure?.Budget, ct)) throw ApiException.Conflict("It is not waiting for review.");
        return await DoneAsync(user, have, block, "COMMENTARY_REVIEWED", ct);
    }

    public async Task<CommentaryBoard> ReturnAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CommentaryReturnRequest r, CancellationToken ct)
    {
        var block = await ReadableAsync(user, have, id, ct);
        RequireReviewer(user, have, block);
        var question = r.Question?.Trim() ?? "";
        if (question.Length is < 5 or > 300) throw Invalid("question", "Ask in 5 to 300 characters.");
        if (!await store.ReturnAsync(block.CommentaryKey, user.Id, clock.UtcNow, question, ct)) throw ApiException.Conflict("It cannot be returned now.");
        await store.NotifyAsync("COMMENTARY_RETURNED", block, user.Id, clock.UtcNow, ct);
        return await DoneAsync(user, have, block, "COMMENTARY_RETURNED", ct);
    }

    public async Task<CommentaryBoard> LockAsync(UserRecord user, IReadOnlySet<string> have, Guid id, CancellationToken ct)
    {
        var block = await ReadableAsync(user, have, id, ct);
        if (!AccessOf(have).Leads) throw ApiException.Forbidden("A manager locks it.");
        if (!await store.LockAsync(block.CommentaryKey, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("Only a reviewed block can be locked.");
        return await DoneAsync(user, have, block, "COMMENTARY_LOCKED", ct);
    }

    public async Task<PackBlockList> PackBlocksAsync(UserRecord user, Guid agreementId, Guid packId, CancellationToken ct)
    {
        // The agreement's own grant decides; a pack of another agreement is not found.
        var mine = await packs.PacksAsync(user.Id, clock.UtcNow, agreementId, ct) ?? throw ApiException.NotFound();
        var pack = mine.FirstOrDefault(p => p.PackId == packId) ?? throw ApiException.NotFound();
        var draft = pack.StatusCode == CommentaryRules.Draft;
        var chosen = await store.PackBlocksAsync(packId, ct);
        var items = (await store.PackCandidatesAsync(packId, ct)).Where(b => draft || chosen.Contains(b.CommentaryKey)).ToList();
        var names = (await store.PlacesAsync(user.Id, clock.UtcNow, ct)).ToDictionary(p => p.Id, p => p.Name);
        return new PackBlockList(items.Select(b => new PackBlockData(b.Id, names.GetValueOrDefault(b.PlaceId, "This property"), b.PeriodStartDate, CommentaryRules.Label(b.SubjectCode),
            b.WhatText, b.WhyText, b.DoingText, chosen.Contains(b.CommentaryKey))).ToList(), draft);
    }

    public async Task<PackBlockList> ChoosePackBlocksAsync(UserRecord user, Guid agreementId, Guid packId, PackBlockRequest r, CancellationToken ct)
    {
        var current = await PackBlocksAsync(user, agreementId, packId, ct);
        var ids = (r.BlockIds ?? []).Distinct().ToList();
        if (ids.Any(id => current.Items.All(i => i.Id != id))) throw Invalid("blockIds", "Choose from the locked blocks listed.");
        var keys = (await store.PackCandidatesAsync(packId, ct)).Where(b => ids.Contains(b.Id)).Select(b => b.CommentaryKey).ToList();
        if (!await store.SetPackBlocksAsync(packId, keys, user.Id, clock.UtcNow, ct)) throw ApiException.Conflict("An approved pack does not change.");
        await audit.WriteAsync(user.ExternalSubject, "PARTNER_PACK_BLOCKS_CHOSEN", "PARTNER_PACK", packId, AuditOutcome.Success, new { keys.Count }, ct);
        return await PackBlocksAsync(user, agreementId, packId, ct);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
