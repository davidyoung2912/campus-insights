namespace CampusInsights.Api.Metrics;

/// <summary>A measure kept beside a part of NOI because it may bear on it. It is related, not proven, and is never added into any figure.</summary>
public sealed record NoiRelated(string Label, string Route);

/// <summary>
/// One part of the NOI budget variance. <c>Impact</c> is what it did to NOI (positive raised it). Children add up to their parent exactly.
/// Level is NOI, SECTION, CATEGORY, PROPERTY or ACCOUNT.
/// </summary>
public sealed record NoiTreeNode(string Level, string Label, decimal Actual, decimal Budget, decimal Impact, string Favorability, string? OwnerRole, Guid? PropertyId,
    IReadOnlyList<NoiTreeNode> Children, IReadOnlyList<NoiRelated> Related);

/// <summary>
/// Why did NOI move (industry expansion V6b): the budget-to-actual variance as a tree, NOI, then revenue, concessions and expenses, then reporting category, property and account.
/// Exact arithmetic only, so it states a measured difference from budget, never a cause. Pure.
/// </summary>
public static class NoiTree
{
    /// <summary>Who answers for each reporting category. A starting value, untuned.</summary>
    public static readonly IReadOnlyDictionary<string, string> Owners = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["RENT"] = "Asset Manager", ["OTHER_REVENUE"] = "Property Manager", ["CONCESSION"] = "Leasing Manager", ["BAD_DEBT"] = "Finance",
        ["PAYROLL"] = "COO", ["UTILITIES"] = "Facilities", ["REPAIRS"] = "Facilities", ["CONTRACTS"] = "Procurement", ["INSURANCE"] = "Legal and Risk",
        ["TAXES"] = "Finance", ["MARKETING"] = "Marketing Analyst", ["SUPPLIES"] = "Procurement", ["MANAGEMENT_FEE"] = "COO",
        ["PROFESSIONAL"] = "Finance", ["GROUNDS"] = "Facilities",
    };

    private static readonly IReadOnlyDictionary<string, NoiRelated[]> RelatedTo = new Dictionary<string, NoiRelated[]>(StringComparer.Ordinal)
    {
        ["RENT"] = [new("Occupancy and leasing", "/performance"), new("Revenue assurance", "/reviews/assurance")],
        ["OTHER_REVENUE"] = [new("Add-on revenue", "/reviews/addons")],
        ["CONCESSION"] = [new("Revenue assurance", "/reviews/assurance"), new("Pricing", "/pricing")],
        ["BAD_DEBT"] = [new("Collections", "/collections"), new("Payments and cash timing", "/reviews/payments")],
        ["UTILITIES"] = [new("Utilities", "/reviews/utilities"), new("Energy and sustainability", "/reviews/energy")],
        ["REPAIRS"] = [new("Work orders and equipment", "/maintenance"), new("Turn board", "/turns")],
        ["CONTRACTS"] = [new("Contracts and purchasing", "/reviews/contracts")],
        ["INSURANCE"] = [new("Risk and insurance", "/reviews/risk")],
        ["TAXES"] = [new("Property tax", "/reviews/tax")],
        ["PAYROLL"] = [new("Staffing", "/reviews/people")],
        ["MARKETING"] = [new("Marketing", "/marketing")],
        ["SUPPLIES"] = [new("Stores, turn materials and warranties", "/reviews/supplychain")],
        ["MANAGEMENT_FEE"] = [new("Management agreements", "/reviews/agreements")],
    };

    private static readonly (string NoiClass, string Label)[] Sections =
        [(NoiClasses.Revenue, "Revenue"), (NoiClasses.ContraRevenue, "Concessions and rent credits"), (NoiClasses.OperatingExpense, "Operating expenses")];

    /// <summary>Null when there is no actual or no budget: the difference is then unknown, not zero.</summary>
    public static NoiTreeNode? Build(IReadOnlyCollection<FinanceLine> actuals, IReadOnlyCollection<FinanceLine> budget)
    {
        if (!FinanceCalculator.Totals(actuals).HasRows || !FinanceCalculator.Totals(budget).HasRows) return null;
        var lines = actuals.Select(l => (Line: l, Actual: l.Amount, Budget: 0m)).Concat(budget.Select(l => (Line: l, Actual: 0m, Budget: l.Amount))).ToList();

        var sections = new List<NoiTreeNode>();
        foreach (var (noiClass, sectionLabel) in Sections)
        {
            var inSection = lines.Where(x => x.Line.NoiClassCode == noiClass).ToList();
            if (inSection.Count == 0) continue;
            var sign = noiClass == NoiClasses.Revenue ? 1m : -1m;

            NoiTreeNode Node(string level, string label, IEnumerable<(FinanceLine Line, decimal Actual, decimal Budget)> own, IReadOnlyList<NoiTreeNode> children,
                string? owner = null, Guid? propertyId = null, IReadOnlyList<NoiRelated>? related = null)
            {
                var actual = own.Sum(x => x.Actual);
                var planned = own.Sum(x => x.Budget);
                var impact = sign * (actual - planned);
                return new NoiTreeNode(level, label, actual, planned, impact, FinanceCalculator.Favorability(Direction.HigherIsFavorable, impact), owner, propertyId, children, related ?? []);
            }

            // Largest effect first at every level, so the part that matters is read first.
            IReadOnlyList<NoiTreeNode> Ordered(IEnumerable<NoiTreeNode> nodes) => nodes.OrderByDescending(n => Math.Abs(n.Impact)).ThenBy(n => n.Label, StringComparer.Ordinal).ToList();

            var categories = Ordered(inSection.GroupBy(x => x.Line.CategoryCode).Select(category =>
            {
                var owner = Owners.GetValueOrDefault(category.Key);
                var properties = Ordered(category.GroupBy(x => x.Line.PropertyId).Select(property =>
                {
                    var accounts = Ordered(property.GroupBy(x => x.Line.AccountCode).Select(a => Node("ACCOUNT", $"{a.Key} {a.First().Line.AccountName}", a, [])));
                    return Node("PROPERTY", property.First().Line.PropertyName, property, accounts, owner, property.Key);
                }));
                return Node("CATEGORY", CategoryLabel(category.Key), category, properties, owner, related: RelatedTo.GetValueOrDefault(category.Key));
            }));
            sections.Add(Node("SECTION", sectionLabel, inSection, categories));
        }

        var a = FinanceCalculator.Totals(actuals);
        var b = FinanceCalculator.Totals(budget);
        var variance = a.Noi - b.Noi;
        return new NoiTreeNode("NOI", "Net operating income", a.Noi, b.Noi, variance, FinanceCalculator.Favorability(Direction.HigherIsFavorable, variance), "Finance", null, sections, []);
    }

    private static string CategoryLabel(string code)
    {
        var words = code.Replace('_', ' ').ToLowerInvariant();
        return words.Length == 0 ? code : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
