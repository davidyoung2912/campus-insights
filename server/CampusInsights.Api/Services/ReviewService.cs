using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewSummary>> ListAsync(CancellationToken ct);
    Task<ReviewData> GetAsync(UserRecord user, string reviewCode, Guid? propertyId, CancellationToken ct);
    Task<ReviewData> ActAsync(UserRecord user, string reviewCode, string actionCode, ReviewActionRequest request, CancellationToken ct);
}

/// <summary>
/// Reviews (expansion batch 3). A write rebuilds the caller's own page first and is accepted only if that page offers it, so permission, scope, record state and the second-person
/// rule are checked in one place. The database repeats the state and second-person checks.
/// </summary>
public sealed class ReviewService(IReviewStore store, IAccessService access, IAuditLog audit, IClock clock) : IReviewService
{
    public async Task<IReadOnlyList<ReviewSummary>> ListAsync(CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        return ReviewCatalog.All.Where(r => permissions.Contains(r.ReadPermission)).Select(r => new ReviewSummary(r.Code, r.Title, r.Subtitle)).ToList();
    }

    public async Task<ReviewData> GetAsync(UserRecord user, string reviewCode, Guid? propertyId, CancellationToken ct)
        => (await BuildAsync(user, reviewCode, propertyId, ct)).Built.Data;

    public async Task<ReviewData> ActAsync(UserRecord user, string reviewCode, string actionCode, ReviewActionRequest request, CancellationToken ct)
    {
        var (built, scope, properties) = await BuildAsync(user, reviewCode, request.PropertyId, ct);
        var rule = ReviewCatalog.Rule(reviewCode, actionCode) ?? throw ApiException.NotFound();
        if (!(await access.PermissionsAsync(ct)).Contains(rule.Permission)) throw ApiException.Forbidden();

        ReviewTarget? target = null;
        if (rule.Mode == ReviewMode.Create)
        {
            if (built.Data.Commands.All(a => a.ActionCode != actionCode)) throw Gone();
        }
        else if (request.RowRef is null || !built.Targets.TryGetValue(request.RowRef, out target) || !target.Actions.Contains(actionCode))
        {
            throw Gone();
        }

        var (values, errors) = ReviewCatalog.Read(rule, request.Values, scope.AsOf, properties.Select(p => p.PropertyId).ToList());
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        if (rule.Mode == ReviewMode.Transition)
        {
            if (!await store.TransitionAsync(scope, target!.RecordId!.Value, rule.From, rule.To, rule.SecondPerson, values, ct)) throw Gone();
        }
        else
        {
            var record = new NewReviewRecord(reviewCode, rule.Kind,
                target is null ? values.PropertyId : target.ProjectId is null ? target.PropertyId : null, target?.ProjectId,
                rule.KeepSubject ? target?.SubjectCode : null, TitleFor(rule, target, values), values with { Amount = values.Amount ?? target?.Amount }, rule.To);
            if (!await store.InsertAsync(scope, record, ct)) throw Gone();
        }

        await audit.WriteAsync(user.ExternalSubject, "REVIEW_" + actionCode.ToUpperInvariant().Replace('-', '_'), "REVIEW_RECORD", target?.RecordId, AuditOutcome.Success,
            new { review = reviewCode, subject = target?.SubjectCode }, ct);
        return await GetAsync(user, reviewCode, request.PropertyId, ct);
    }

    /// <summary>What a new record is called: the row it is about, with what the person typed after it.</summary>
    public static string TitleFor(ReviewActionRule rule, ReviewTarget? target, ReviewValues values)
    {
        if (target is not null) return values.Title is null ? target.Title : $"{target.Title}: {values.Title}";
        if (values.Title is not null) return values.Title;
        return values.Choice is null ? rule.Label : $"{rule.Label}: {ReviewCatalog.Words(values.Choice)}";
    }

    private static ApiException Gone() => ApiException.Conflict("That is no longer offered. Reload and try again.");

    private async Task<(BuiltReview Built, ReviewScope Scope, IReadOnlyList<ReviewPropertyRow> Properties)> BuildAsync(UserRecord user, string reviewCode, Guid? propertyId, CancellationToken ct)
    {
        var definition = ReviewCatalog.Find(reviewCode) ?? throw ApiException.NotFound();
        var permissions = await access.PermissionsAsync(ct);
        if (!permissions.Contains(definition.ReadPermission)) throw ApiException.Forbidden();

        var scope = new ReviewScope(user.Id, clock.UtcNow, clock.Today, propertyId);
        var properties = await store.PropertiesAsync(scope, ct);
        if (propertyId is not null && properties.Count == 0) throw ApiException.NotFound();
        var page = new ReviewPage(definition, scope.AsOf, permissions, properties, await store.RecordsAsync(scope, reviewCode, ct), propertyId);

        var built = reviewCode switch
        {
            "contracts" => SupplyReviews.Contracts(page, await store.ContractsAsync(scope, ct)),
            "utilities" => SupplyReviews.Utilities(page, await store.UtilitiesAsync(scope, ct)),
            "market" => GrowthReviews.Market(page, await store.MarketAsync(scope, ct)),
            "experience" => GrowthReviews.Experience(page, await store.ExperienceAsync(scope, ct)),
            "capital" => PlanReviews.Capital(page, await store.CapitalAsync(scope, ct)),
            "close" => PlanReviews.Close(page, await store.CloseAsync(scope, ct)),
            "people" => WorkforceRiskReviews.People(page, await store.PeopleAsync(scope, ct)),
            "risk" => WorkforceRiskReviews.Risk(page, await store.RiskAsync(scope, ct)),
            _ => throw ApiException.NotFound(),
        };
        return (built, scope, properties);
    }
}
