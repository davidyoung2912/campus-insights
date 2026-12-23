using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

public class NoiTreeTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly DateOnly Month = new(2026, 1, 1);

    private static FinanceLine Line(Guid property, string account, string noiClass, string category, decimal amount) =>
        new(property, "P", property == A ? "Alpha" : "Beta", Month, account, account, noiClass, category, false, "USD", amount, null);

    private static IEnumerable<NoiTreeNode> All(NoiTreeNode n) => new[] { n }.Concat(n.Children.SelectMany(All));

    [Fact]
    public void Parts_add_up_to_their_parent_and_costs_over_budget_lower_noi()
    {
        FinanceLine[] actual = [Line(A, "4000", NoiClasses.Revenue, "RENT", 900), Line(B, "4000", NoiClasses.Revenue, "RENT", 1100), Line(A, "5100", NoiClasses.OperatingExpense, "UTILITIES", 250)];
        FinanceLine[] budget = [Line(A, "4000", NoiClasses.Revenue, "RENT", 1000), Line(B, "4000", NoiClasses.Revenue, "RENT", 1000), Line(A, "5100", NoiClasses.OperatingExpense, "UTILITIES", 200)];

        var root = NoiTree.Build(actual, budget)!;

        Assert.Equal(-50m, root.Impact);
        Assert.All(All(root).Where(n => n.Children.Count > 0), n => Assert.Equal(n.Impact, n.Children.Sum(c => c.Impact)));
        var utilities = All(root).Single(n => n.Level == "CATEGORY" && n.Label == "Utilities");
        Assert.Equal(-50m, utilities.Impact);
        Assert.Equal("Facilities", utilities.OwnerRole);
        Assert.NotEmpty(utilities.Related);
    }

    [Fact]
    public void Without_a_budget_the_difference_is_unknown() =>
        Assert.Null(NoiTree.Build([Line(A, "4000", NoiClasses.Revenue, "RENT", 900)], []));
}
