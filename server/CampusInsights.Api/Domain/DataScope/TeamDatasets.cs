using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>A dataset a team app may explore, and the permissions any one of which opens it.</summary>
public sealed record TeamDataset(DatasetDef Def, IReadOnlyList<string> AnyOf);

/// <summary>
/// What Campus Leasing's and Campus Living's own staff (DS10), and Campus Crew's and Campus Connect's accounts (DS11), may explore. A separate list from <see cref="DataScopeRegistry.Datasets"/>: the staff routes cannot name
/// these, and the team routes cannot name a staff dataset. Scope is the person's assigned properties, their own company or their own organization, inside each SQL function. No records behind a figure are offered.
/// </summary>
public static class TeamDatasets
{
    private static readonly string[] ManagerOrMarketing = [PermissionCodes.LeasingTeamManage, PermissionCodes.LeasingTeamMarketing];

    public static readonly IReadOnlyList<TeamDataset> Leasing =
    [
        new(DataScopeRegistry.Funnel, ManagerOrMarketing),
        new(DataScopeRegistry.Marketing, [PermissionCodes.LeasingTeamMarketing]),
    ];

    public static readonly IReadOnlyList<TeamDataset> Living =
    [
        new(DataScopeRegistry.Service, [PermissionCodes.LivingManageUse]),
        new(DataScopeRegistry.Events, [PermissionCodes.LivingManageUse]),
        new(DataScopeRegistry.AmenityUse, [PermissionCodes.LivingManageUse]),
    ];

    /// <summary>DS11: a vendor company's own jobs. The role (administrator, dispatcher or supervisor) is checked beside the permission, and again in SQL.</summary>
    public static readonly IReadOnlyList<TeamDataset> Crew = [new(DataScopeRegistry.CrewJobs, [PermissionCodes.CrewUse])];

    /// <summary>DS11: what has been published to a partner. Each also needs an agreement that permits it (PartnerDataScopeService).</summary>
    public static readonly IReadOnlyList<TeamDataset> Connect =
    [
        new(DataScopeRegistry.ConnectPackages, [PermissionCodes.ConnectUse]),
        new(DataScopeRegistry.ConnectObligations, [PermissionCodes.ConnectUse]),
    ];

    /// <summary>The datasets of a catalogue that these permissions open.</summary>
    public static IReadOnlyList<DatasetDef> Open(IReadOnlyList<TeamDataset> catalogue, IReadOnlySet<string> have) =>
        catalogue.Where(d => d.AnyOf.Any(have.Contains)).Select(d => d.Def).ToList();
}
