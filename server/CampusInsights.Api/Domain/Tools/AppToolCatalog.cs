namespace CampusInsights.Api.Domain;

/// <summary>Who an app's tools are for. Each has its own routes, so one route never mixes audiences (docs/tool-expansion-plan.md, section 4).</summary>
public static class AppToolAudiences
{
    public const string Living = "LIVING";
    public const string Household = "HOUSEHOLD";
    public const string LivingTeam = "LIVING_TEAM";
    public const string Family = "FAMILY";
    public const string LeasingVisitor = "LEASING_VISITOR";
    public const string Leasing = "LEASING";
    public const string LeasingTeam = "LEASING_TEAM";
    public const string Crew = "CREW";
    public const string Connect = "CONNECT";

    public static readonly IReadOnlyList<string> All = [Living, Household, LivingTeam, Family, LeasingVisitor, Leasing, LeasingTeam, Crew, Connect];
}

/// <summary>
/// The calculating tools of the apps with no Insights workspace, one list per audience. The audience's own permission on the route decides access, so an entry carries no personas, and no
/// permissions except on the Living and Leasing teams' lists, whose routes serve several roles; Family's and Leasing's entries name the relationships that get them as personas. Pages are keys of that app's page
/// registry. A tool that reads data (Campus Living's, Family's and Leasing's, TA1 to TA5) does so through its app's own services; the other lists hold calculators that work on typed values.
/// </summary>
public static class AppToolCatalog
{
    public const int Version = 6;

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<ToolSpec>> Lists = new Dictionary<string, IReadOnlyList<ToolSpec>>
    {
        [AppToolAudiences.Living] = LivingToolSpecs.All,
        [AppToolAudiences.Household] = TeamToolSpecs.Household,
        [AppToolAudiences.LivingTeam] = TeamToolSpecs.Team,
        [AppToolAudiences.Family] = FamilyToolSpecs.All,
        [AppToolAudiences.LeasingVisitor] = [Shared("monthly-cost", ["property", "pricing", "compare"]), .. LeasingToolSpecs.Visitor],
        [AppToolAudiences.Leasing] = [Shared("monthly-cost", ["property", "pricing", "compare"]) with { Personas = [LeasingToolSpecs.Verified, LeasingToolSpecs.Applicant, LeasingToolSpecs.Supporter] }, .. LeasingToolSpecs.All],
        [AppToolAudiences.LeasingTeam] = [Shared("monthly-cost", []), .. LeasingTeamToolSpecs.All],
    };

    /// <summary>A calculator the Insights catalogue already has, with the same inputs.</summary>
    private static ToolSpec Shared(string code, string[] pages) =>
        ToolCatalog.All.First(t => t.Code == code) with { Permissions = [], Personas = [], Pages = pages };

    public static IReadOnlyList<ToolSpec> For(string audience) => Lists.TryGetValue(audience, out var tools) ? tools : [];

    public static ToolSpec? Find(string audience, string? code) => For(audience).FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.Ordinal));
}
