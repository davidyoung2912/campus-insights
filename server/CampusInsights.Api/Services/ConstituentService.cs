using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IConstituentService
{
    /// <summary>The caller's relationship in an app and what it reaches. <paramref name="relationshipId"/> picks one of several; with none the oldest is used.</summary>
    Task<ConstituentMeData> MeAsync(UserRecord user, string product, Guid? relationshipId, CancellationToken ct);
}

/// <summary>
/// A person in a Campus app reads only their own relationships: the store resolves them from the signed-in user, and the catalogue decides what each reaches. A relationship the catalogue
/// does not list gives no access (it is ignored, never guessed). The endpoint's permission has already limited the caller to this app's access domain.
/// </summary>
public sealed class ConstituentService(IConstituentStore store, IClock clock) : IConstituentService
{
    public async Task<ConstituentMeData> MeAsync(UserRecord user, string product, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.ActiveAsync(user.Id, product, clock.UtcNow, ct);
        // A staff account holds only team relationships and a prospect only outside ones; a row that says otherwise is ignored, never honoured.
        var staff = user.AccessDomainCode is AccessRules.LeasingStaff or AccessRules.LivingStaff;
        var known = rows.Select(r => (Row: r, Rule: ConstituentCatalog.Find(product, r.RelationshipCode)))
            .Where(x => x.Rule is not null && (product != "leasing" || ConstituentCatalog.LeasingTeam.Contains(x.Rule.Code) == staff)
                && (product != "living" || ConstituentCatalog.LivingTeam.Contains(x.Rule.Code) == staff)).ToList();
        if (known.Count == 0) throw ApiException.Forbidden("This account has no active relationship in this app.");
        var chosen = relationshipId is { } id ? known.FirstOrDefault(x => x.Row.PublicId == id) : known[0];
        if (chosen.Rule is null) throw ApiException.NotFound();
        var all = known.Select(x => new ConstituentRelationshipData(x.Row.PublicId, x.Rule!.Code, x.Rule.Name, x.Row.OrganizationName, x.Row.PropertyName)).ToList();
        var rule = chosen.Rule;
        var assigned = staff ? await store.AssignedPropertiesAsync(user.Id, clock.UtcNow, ct) : [];
        return new ConstituentMeData(
            product, user.DisplayName, all.First(a => a.Id == chosen.Row.PublicId), rule.Tabs,
            rule.PageAccess.ToDictionary(p => p.Key, p => p.Value.ToArray()), all, ConstituentCatalog.Version, assigned);
    }
}
