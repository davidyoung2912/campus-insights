using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Decision requests, read only.</summary>
public interface IDecisionReader
{
    Task<DecisionAskList> ListAsync(UserRecord user, CancellationToken ct);
    Task<DecisionAskDetail> GetAsync(UserRecord user, Guid requestId, CancellationToken ct);
    Task<CalibrationData> CalibrationAsync(CancellationToken ct);
}

public interface IDecisionAskService : IDecisionReader
{
    Task<DecisionAskDetail> AskAsync(UserRecord user, DecisionAskRequest request, CancellationToken ct);
    Task<DecisionAskDetail> RespondAsync(UserRecord user, Guid requestId, DecisionRespondRequest request, CancellationToken ct);
    Task<DecisionAskDetail> ReturnAsync(UserRecord user, Guid requestId, DecisionTextRequest request, CancellationToken ct);
    Task<DecisionAskDetail> AnswerAsync(UserRecord user, Guid requestId, DecisionTextRequest request, CancellationToken ct);
    Task<DecisionAskDetail> DecideAsync(UserRecord user, Guid requestId, DecisionChooseRequest request, CancellationToken ct);
    Task<DecisionAskDetail> WithdrawAsync(UserRecord user, Guid requestId, CancellationToken ct);
    Task<DecisionAskDetail> ReviewAsync(UserRecord user, Guid requestId, DecisionReviewRequest request, CancellationToken ct);
    Task<int> SweepAsync(CancellationToken ct);
}

/// <summary>Decision requests (collaboration C8). Only the people named on one can read it; each step checks who is asking.</summary>
public sealed class DecisionAskService(IDecisionAskStore store, IClock clock, IAuditLog audit) : IDecisionAskService
{
    public Task<int> SweepAsync(CancellationToken ct) => store.SweepAsync(clock.UtcNow, clock.Today, ct);

    public async Task<CalibrationData> CalibrationAsync(CancellationToken ct) => new(
        DecisionLab.Calibrate(await store.CalibrationAsync(ct)).Select(l => new CalibrationLineData(l.Kind, l.Figures, l.MedianDifferencePercent, l.WithinTolerance)).ToList(),
        (int)DecisionLab.TolerancePercent, DecisionLab.MinFigures);

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private static string Part(UserRecord user, DecisionRequestRow r, IReadOnlyList<DecisionViewRow> views) =>
        r.DeciderKey == user.Id ? "DECIDER" : r.RequesterKey == user.Id ? "REQUESTER"
        : views.FirstOrDefault(v => v.RequestKey == r.RequestKey && v.UserKey == user.Id)?.RoleCode ?? "COVER";

    private DecisionAskSummary Summary(UserRecord user, DecisionRequestRow r, IReadOnlyList<DecisionViewRow> views)
    {
        var part = Part(user, r, views);
        var live = r.StatusCode is DecisionAskRules.Open or DecisionAskRules.Returned;
        var needsMe = (r.StatusCode == DecisionAskRules.Open && (part == "DECIDER" || r.IsCover))
            || (r.StatusCode == DecisionAskRules.Returned && part == "REQUESTER")
            || (live && views.Any(v => v.RequestKey == r.RequestKey && v.UserKey == user.Id && v.ResponseCode is null));
        return new DecisionAskSummary(r.Id, r.Title, r.StatusCode, r.NeededByDate, live && r.NeededByDate < clock.Today, r.IsCommittee, r.PropertyName, r.RequesterName, r.DeciderName, part, needsMe);
    }

    public async Task<DecisionAskList> ListAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.ListAsync(user.Id, clock.UtcNow, clock.Today, null, ct);
        var views = await store.ViewsAsync(rows.Select(r => r.RequestKey).ToList(), ct);
        return new DecisionAskList(rows.Select(r => Summary(user, r, views)).ToList(), await store.PeopleAsync(user.Id, ct));
    }

    /// <summary>A request the person is not named on is not found.</summary>
    private async Task<DecisionRequestRow> FindAsync(UserRecord user, Guid requestId, CancellationToken ct) =>
        (await store.ListAsync(user.Id, clock.UtcNow, clock.Today, requestId, ct)).FirstOrDefault() ?? throw ApiException.NotFound();

    public async Task<DecisionAskDetail> GetAsync(UserRecord user, Guid requestId, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        var views = await store.ViewsAsync([r.RequestKey], ct);
        var voters = views.Count(v => v.RoleCode == DecisionAskRules.Voter);
        var votes = views.Count(v => v.RoleCode == DecisionAskRules.Voter && v.ResponseCode is not null);
        var cannot = DecisionAskRules.CannotDecide(r.StatusCode, r.IsCommittee, voters, votes);
        var decides = r.DeciderKey == user.Id || r.IsCover;
        var live = r.StatusCode is DecisionAskRules.Open or DecisionAskRules.Returned;
        var mine = r.RequesterKey == user.Id;
        return new DecisionAskDetail(Summary(user, r, views), r.QuestionText, r.OptionsText.Split('\n'), r.RecommendedOption, r.RecommendationText,
            views.Select(v => new DecisionViewData(v.Name, v.RoleCode, v.ResponseCode, v.OptionNo, v.NoteText, v.RespondByDate, v.RespondedAtUtc)).ToList(),
            await store.HistoryAsync(r.RequestKey, ct), r.ChosenOption, r.ReasonText, r.DecidedByName, r.CoveringName, r.ReviewDate, r.ReviewOutcomeCode, r.ReviewNote,
            r.IsCommittee ? DecisionAskRules.VotesNeeded(voters) : 0, votes, decides && live ? cannot : null,
            live && views.Any(v => v.UserKey == user.Id), decides && r.StatusCode == DecisionAskRules.Open, mine && r.StatusCode == DecisionAskRules.Returned,
            decides && cannot is null, mine && live, (mine || decides) && r.StatusCode == DecisionAskRules.Decided && r.ReviewOutcomeCode is null, r.CaseId,
            r.KindCode, await store.FiguresAsync(r.RequestKey, ct));
    }

    public async Task<DecisionAskDetail> AskAsync(UserRecord user, DecisionAskRequest q, CancellationToken ct)
    {
        var draft = new DecisionAskRules.Draft(q.Title, q.Question, q.Options, q.RecommendedOption, q.Recommendation, q.DeciderId, q.ConsultedIds, q.VoterIds, q.IsCommittee, q.NeededBy, q.ReviewDate);
        var problems = DecisionAskRules.Problems(draft, user.PublicId, clock.Today);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        var figures = (q.Figures ?? []).Select(f => new FigureDraft(f.Option, f.Label, f.Unit, f.Projected, f.Basis)).ToList();
        var kind = string.IsNullOrWhiteSpace(q.Kind) ? null : q.Kind;
        if (DecisionLab.Problem(kind, figures, q.Options!.Count) is { } wrong) throw Bad("figures", wrong);
        var others = (q.IsCommittee ? q.VoterIds : q.ConsultedIds) ?? [];
        var note = q.Recommendation?.Trim();
        var (problem, id) = await store.CreateAsync(user.Id, clock.UtcNow, new DecisionSave(q.Title!.Trim(), q.Question!.Trim(), q.Options!.Select(o => o.Trim()).ToList(), q.RecommendedOption!.Value,
            string.IsNullOrEmpty(note) ? null : note, q.DeciderId!.Value, others, q.IsCommittee, q.NeededBy!.Value, DecisionAskRules.RespondBy(q.NeededBy.Value, clock.Today), q.ReviewDate, q.PropertyId, q.CaseId, kind, figures), ct);
        if (problem == DecisionSaveProblem.Property) throw Bad("propertyId", "That property was not found.");
        if (problem == DecisionSaveProblem.Case) throw Bad("caseId", "That case was not found.");
        if (problem == DecisionSaveProblem.Person) throw Bad("deciderId", "Someone named is not current staff or cannot see this property.");
        await audit.WriteAsync(user.ExternalSubject, "DECISION_ASKED", "DECISION_REQUEST", id, AuditOutcome.Success, new { committee = q.IsCommittee }, ct);
        return await GetAsync(user, id, ct);
    }

    private async Task<DecisionAskDetail> Done(UserRecord user, Guid requestId, bool moved, string code, object? detail, CancellationToken ct)
    {
        if (!moved) throw ApiException.Conflict("The request has changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, code, "DECISION_REQUEST", requestId, AuditOutcome.Success, detail, ct);
        return await GetAsync(user, requestId, ct);
    }

    public async Task<DecisionAskDetail> RespondAsync(UserRecord user, Guid requestId, DecisionRespondRequest q, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        var view = (await store.ViewsAsync([r.RequestKey], ct)).FirstOrDefault(v => v.UserKey == user.Id) ?? throw ApiException.Forbidden("Your view was not asked.");
        if (!DecisionAskRules.ValidResponse(view.RoleCode, q.Response, q.Option, r.OptionsText.Split('\n').Length)) throw Bad("response", "Choose an answer that fits your part.");
        var note = q.Note?.Trim();
        if (note is { Length: > DecisionAskRules.MaxNote }) throw Bad("note", $"Keep the note to {DecisionAskRules.MaxNote} characters.");
        return await Done(user, requestId, await store.RespondAsync(r, user.Id, clock.UtcNow, q.Response!, q.Option, string.IsNullOrEmpty(note) ? null : note, ct), "DECISION_VIEW_GIVEN", null, ct);
    }

    private static string Text(string? text, string field) => text?.Trim() is { Length: > 0 and <= DecisionAskRules.MaxNote } t ? t : throw Bad(field, $"Write at most {DecisionAskRules.MaxNote} characters.");

    public async Task<DecisionAskDetail> ReturnAsync(UserRecord user, Guid requestId, DecisionTextRequest q, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        if (r.DeciderKey != user.Id && !r.IsCover) throw ApiException.Forbidden("Only the decider can return it.");
        return await Done(user, requestId, await store.ReturnAsync(r, user.Id, clock.UtcNow, Text(q.Text, "text"), ct), "DECISION_RETURNED", null, ct);
    }

    public async Task<DecisionAskDetail> AnswerAsync(UserRecord user, Guid requestId, DecisionTextRequest q, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        if (r.RequesterKey != user.Id) throw ApiException.Forbidden("Only the person who asked can answer.");
        return await Done(user, requestId, await store.AnswerAsync(r, user.Id, clock.UtcNow, Text(q.Text, "text"), ct), "DECISION_ANSWERED", null, ct);
    }

    public async Task<DecisionAskDetail> DecideAsync(UserRecord user, Guid requestId, DecisionChooseRequest q, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        if (r.DeciderKey != user.Id && !r.IsCover) throw ApiException.Forbidden("Only the decider or their cover can decide.");
        var views = await store.ViewsAsync([r.RequestKey], ct);
        var voters = views.Where(v => v.RoleCode == DecisionAskRules.Voter).ToList();
        if (DecisionAskRules.CannotDecide(r.StatusCode, r.IsCommittee, voters.Count, voters.Count(v => v.ResponseCode is not null)) is { } why) throw ApiException.Conflict(why);
        if (q.Option < 1 || q.Option > r.OptionsText.Split('\n').Length) throw Bad("option", "Choose one of the options.");
        if (q.Reason?.Trim() is not { Length: > 0 and <= DecisionAskRules.MaxReason } reason) throw Bad("reason", $"Say why, in at most {DecisionAskRules.MaxReason} characters.");
        return await Done(user, requestId, await store.DecideAsync(r, user.Id, clock.UtcNow, clock.Today, q.Option, reason, ct), "DECISION_MADE", new { q.Option, cover = r.IsCover }, ct);
    }

    public async Task<DecisionAskDetail> WithdrawAsync(UserRecord user, Guid requestId, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        if (r.RequesterKey != user.Id) throw ApiException.Forbidden("Only the person who asked can withdraw it.");
        if (r.StatusCode is not (DecisionAskRules.Open or DecisionAskRules.Returned)) throw ApiException.Conflict("It is closed.");
        return await Done(user, requestId, await store.WithdrawAsync(r, user.Id, clock.UtcNow, ct), "DECISION_WITHDRAWN", null, ct);
    }

    public async Task<DecisionAskDetail> ReviewAsync(UserRecord user, Guid requestId, DecisionReviewRequest q, CancellationToken ct)
    {
        var r = await FindAsync(user, requestId, ct);
        if (r.RequesterKey != user.Id && r.DeciderKey != user.Id) throw ApiException.Forbidden("Only the requester or the decider can review it.");
        if (r.StatusCode != DecisionAskRules.Decided || r.ReviewOutcomeCode is not null) throw ApiException.Conflict("It cannot be reviewed now.");
        if (q.Outcome is null || !DecisionAskRules.Outcomes.Contains(q.Outcome)) throw Bad("outcome", "Choose what happened.");
        var note = Text(q.Note, "note");
        var actuals = q.Actuals ?? [];
        if (actuals.Any(a => Math.Abs(a.Actual) > DecisionLab.MaxValue)) throw Bad("actuals", "A figure is out of range.");
        return await Done(user, requestId, await store.ReviewAsync(r, user.Id, clock.UtcNow, q.Outcome, note, actuals, ct), "DECISION_REVIEWED", new { q.Outcome }, ct);
    }
}
