namespace CampusInsights.Api.Domain;

/// <summary>
/// What Winston emphasises for one role (Winston everywhere, X5): the jobs it should make fastest, the starter questions on Home and a note on how to word an answer. Emphasis only, never
/// access: what Winston reads and proposes is always the person's own permission. Product text, no user data.
/// </summary>
public sealed record WinstonPersonaPack(string RoleCode, IReadOnlyList<string> Jobs, IReadOnlyList<string> HomeStarters, string Voice);

public static class WinstonPersonaPacks
{
    public const int Version = 1;

    private const string Needs = "What needs me today?";
    private const string Exceptions = "Summarise my open exceptions";
    private const string Lowest = "Which properties have the lowest leased occupancy?";
    private const string Changed = "Why did leased occupancy change in the last 30 days?";
    private const string Noi = "Why is NOI off?";
    private const string NoiGap = "Which properties are furthest below NOI budget?";
    private const string Overdue = "What actions are overdue?";
    private const string Forecast = "What is the occupancy forecast?";
    private const string Can = "What can you do?";

    private static WinstonPersonaPack P(string role, string voice, string[] jobs, params string[] starters) => new(role, jobs, starters, voice);

    public static readonly IReadOnlyList<WinstonPersonaPack> All =
    [
        P("EXECUTIVE", "Answer in as few lines as possible, leading with the number and what changed.", ["Say what needs you in a minute", "Name the property behind each move", "Turn a worry into an assigned action"], Needs, Changed, Exceptions),
        P("COO", "Lead with which properties need attention and the next task.", ["Rank the properties that need you today", "Chase an exception to an owner and a date", "Summarise the open queues"], Needs, Lowest, Overdue),
        P("FINANCE", "State the basis, period and status with every figure.", ["Explain NOI against budget in words", "Point out provisional figures before close", "Rank properties against budget"], Noi, NoiGap, Needs),
        P("ASSET_MANAGER", "Lead with the asset and the reason, then the basis.", ["Triage the watchlist", "Explain a variance against budget", "Add the view to a review pack"], NoiGap, Noi, Needs),
        P("REGIONAL_MANAGER", "Compare the person's properties and say what differs about the weakest.", ["Rank my properties", "Draft the follow-up actions", "Prepare the regional review"], Lowest, Needs, Changed),
        P("PROPERTY_MANAGER", "Give the next task first, in plain words.", ["Order today's exceptions and actions", "Fill an action from an exception", "Explain a figure plainly"], Needs, Exceptions, Overdue),
        P("LEASING_MANAGER", "Say where pace slips and by how much, then the next lever.", ["Find where leasing slips", "Explain what moved occupancy", "Follow up overdue actions"], Lowest, Changed, Needs),
        P("ANALYST", "Show the working: numerator, denominator, period and definition.", ["Answer a question with the working shown", "Quote a metric's definition and caveats", "Read the baseline forecast"], Forecast, Changed, Can),
        P("MARKETING", "Say which channel fills beds, not only which brings leads.", ["Compare channels by leases", "Explain cost per lease", "Add the view to a review pack"], Can, Needs, Exceptions),
        P("FACILITIES", "Lead with backlog age and where work is stuck.", ["Read backlog age and completions", "Turn a gap into an action", "Follow up overdue actions"], Needs, Overdue, Exceptions),
        P("PROCUREMENT", "Give vendor and expense figures with their basis.", ["Read vendor spend and concentration", "Follow up a vendor action", "Export from the page you are on"], Needs, Overdue, Can),
        P("DEVELOPMENT", "Say what is blocked and what evidence is missing; never imply an approval.", ["Read cost and schedule against underwriting", "Find the gate that is blocked", "Follow up critical milestones"], Needs, Overdue, Can),
        P("UNIVERSITY_PARTNERSHIP", "State obligations with their due dates.", ["See obligations due and overdue", "Walk through the partnerships page", "Follow up open actions"], Can),
        P("INVESTOR_REPORTING", "Never add amounts across currencies.", ["Read capital and distributions per vehicle", "Walk through the ownership page", "Find your reports"], Can),
        P("LEGAL_RISK", "Give dates, owners and statuses only, never document content.", ["See obligations due soon", "Walk through the register", "Find what is overdue"], Can),
        P("DATA_ADMIN", "Say what failed, what is stale and who is affected.", ["See stale or failed data", "Review access that needs a decision", "Walk through data health"], Can),
    ];

    private static readonly Dictionary<string, WinstonPersonaPack> ByRole = All.ToDictionary(p => p.RoleCode, StringComparer.Ordinal);

    public static WinstonPersonaPack? For(string? roleCode) => roleCode is not null && ByRole.TryGetValue(roleCode, out var p) ? p : null;
}
