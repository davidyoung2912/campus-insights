using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IFigureQuestionService
{
    Task<FigureQuestions> ListAsync(UserRecord user, IReadOnlySet<string> have, Guid propertyId, string? anchorKind, string? anchorCode, CancellationToken ct);
    Task<FigureQuestions> AskAsync(UserRecord user, IReadOnlySet<string> have, FigureAskRequest request, CancellationToken ct);
    Task AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid questionId, FigureAnswerRequest request, CancellationToken ct);
}

/// <summary>Questions on a figure (collaboration C3d, ASK-01..03, 06). A figure is seen only by those who may see its property and its kind of number.</summary>
public sealed class FigureQuestionService(IFigureQuestionStore store, ICaseStore cases, IClock clock, IAuditLog audit) : IFigureQuestionService
{
    public async Task<FigureQuestions> ListAsync(UserRecord user, IReadOnlySet<string> have, Guid propertyId, string? anchorKind, string? anchorCode, CancellationToken ct)
    {
        var permission = Permission(have, anchorKind, anchorCode);
        var key = await cases.PropertyKeyAsync(user.Id, clock.UtcNow, propertyId, ct) ?? throw ApiException.NotFound();
        var people = (await cases.PeopleAsync(key, clock.UtcNow, permission, ct)).ToList();
        return new FigureQuestions(await store.ListAsync(user.Id, key, anchorKind!, anchorCode!, ct), people,
            ResponsibilityRules.Duties.Select(d => new CaseDuty(d.Code, d.Label)).ToList());
    }

    public async Task<FigureQuestions> AskAsync(UserRecord user, IReadOnlySet<string> have, FigureAskRequest r, CancellationToken ct)
    {
        var permission = Permission(have, r.AnchorKind, r.AnchorCode);
        var ids = r.UserIds?.Distinct().ToList() ?? [];
        var rowRef = r.RowRef?.Trim() ?? "";
        if (rowRef.Length > FigureQuestionRules.MaxRowRef) throw Invalid("rowRef", "That row name is too long.");
        if (r.DutyCode is not null && !ResponsibilityRules.IsDuty(r.DutyCode)) throw Invalid("dutyCode", "Choose a team from the list.");
        if (r.TermType is { Length: > 20 }) throw Invalid("termType", "Choose a term from the list.");
        if (FigureQuestionRules.Problem(r.Text, ids.Count + (r.DutyCode is null ? 0 : 1), r.RespondBy, clock.Today) is { } problem) throw Invalid("text", problem);
        var key = await cases.PropertyKeyAsync(user.Id, clock.UtcNow, r.PropertyId, ct) ?? throw ApiException.NotFound();
        var id = await store.AskAsync(user.Id, clock.UtcNow, new NewFigureQuestion(key, r.PropertyId, r.AnchorKind!, r.AnchorCode!, rowRef, r.AcademicYearId, r.TermType,
            r.Text!.Trim(), ids, r.DutyCode, r.RespondBy!.Value, permission), ct) ?? throw Invalid("userIds", "Ask someone else who can see this figure.");
        // The question is not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, "FIGURE_ASKED", "QUESTION", id, AuditOutcome.Success, new { r.AnchorKind, r.AnchorCode }, ct);
        return await ListAsync(user, have, r.PropertyId, r.AnchorKind, r.AnchorCode, ct);
    }

    public async Task AnswerAsync(UserRecord user, IReadOnlySet<string> have, Guid questionId, FigureAnswerRequest r, CancellationToken ct)
    {
        var text = CaseRules.Text(r.Text, FigureQuestionRules.MaxAnswer) ?? throw Invalid("text", $"Answer in up to {FigureQuestionRules.MaxAnswer} characters.");
        var question = await store.FindAsync(user.Id, clock.UtcNow, questionId, ct) ?? throw ApiException.NotFound();
        Permission(have, question.AnchorKind, question.AnchorCode);
        if (!question.Asked) throw ApiException.Forbidden("Only someone who was asked can answer.");
        if (question.Answered || !await store.AnswerAsync(user.Id, clock.UtcNow, questionId, question, text, ct)) throw ApiException.Conflict("That question was already answered.");
        await audit.WriteAsync(user.ExternalSubject, "FIGURE_ANSWERED", "QUESTION", questionId, AuditOutcome.Success, null, ct);
    }

    /// <summary>The permission that shows the figure: a review's own, finance for money measures, the portfolio otherwise.</summary>
    private static string Permission(IReadOnlySet<string> have, string? kind, string? code)
    {
        string? permission = null;
        if (kind == FigureQuestionRules.Review) permission = ReviewCatalog.All.FirstOrDefault(r => r.Code == code)?.ReadPermission;
        else if (kind == FigureQuestionRules.Metric && code is not null && MetricRegistry.TryGet(code, out var metric))
            permission = metric!.DomainCode is MetricRegistry.FinanceDomain or MetricRegistry.ExpensesDomain ? PermissionCodes.FinanceRead : PermissionCodes.PortfolioRead;
        if (permission is null) throw Invalid("anchorCode", "That figure cannot be asked about.");
        return have.Contains(permission) ? permission : throw ApiException.NotFound();
    }

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
