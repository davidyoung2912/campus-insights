namespace CampusInsights.Api.Contracts;

/// <summary>One relationship a person holds in an app. The id is the relationship's public id; the organization and property are names (business labels), never keys.</summary>
public sealed record ConstituentRelationshipData(Guid Id, string Code, string Name, string? OrganizationName, string? PropertyName);

/// <summary>
/// What a Campus app (Family, Crew, Leasing or Connect) needs after sign-in: who, the relationship in force, the tabs and pages it reaches (Home and Me are always reachable) and
/// every relationship the person holds in this app, so they can switch. The server decides the tabs; the client only draws them.
/// </summary>
public sealed record ConstituentMeData(
    string Product,
    string DisplayName,
    ConstituentRelationshipData Relationship,
    IReadOnlyList<string> Tabs,
    IReadOnlyDictionary<string, string[]> PageAccess,
    IReadOnlyList<ConstituentRelationshipData> Relationships,
    int CatalogVersion,
    /// <summary>For Campus Leasing and Campus Living staff, the names of the properties they are assigned to; empty for everyone else.</summary>
    IReadOnlyList<string> AssignedProperties);
