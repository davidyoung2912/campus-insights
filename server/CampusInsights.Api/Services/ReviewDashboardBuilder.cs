using System.Globalization;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Services;

/// <summary>A review's headline figures and first chart, for the Home board. Pure arrangement of what the review page returns, so a widget never shows more than the page does.</summary>
public static class ReviewDashboardBuilder
{
    private static (string Figures, string Chart) Keys(string reviewCode) => reviewCode switch
    {
        "leads" => ("leads-figures", "leads-chart"),
        "renewals" => ("renewals-figures", "renewals-chart"),
        "assurance" => ("assurance-figures", "assurance-chart"),
        "screening" => ("screening-figures", "screening-chart"),
        "changes" => ("changes-figures", "changes-chart"),
        "assignments" => ("assignments-figures", "assignments-chart"),
        "deposits" => ("deposits-figures", "deposits-chart"),
        "payments" => ("payments-figures", "payments-chart"),
        "addons" => ("addons-figures", "addons-chart"),
        "shortstays" => ("shortstays-figures", "shortstays-chart"),
        "movedays" => ("movedays-figures", "movedays-chart"),
        "contracts" => ("contracts-figures", "contracts-chart"),
        "utilities" => ("utilities-figures", "utilities-chart"),
        "market" => ("market-figures", "market-chart"),
        "experience" => ("experience-figures", "experience-chart"),
        "capital" => ("capital-figures", "capital-chart"),
        "close" => ("close-figures", "close-chart"),
        "people" => ("people-figures", "people-chart"),
        "risk" => ("risk-figures", "risk-chart"),
        "tax" => ("tax-figures", "tax-chart"),
        "cash" => ("cash-figures", "cash-chart"),
        "deals" => ("deals-figures", "deals-chart"),
        "agreements" => ("agreements-figures", "agreements-chart"),
        "emergencies" => ("emergencies-figures", "emergencies-chart"),
        "energy" => ("energy-figures", "energy-chart"),
        "licences" => ("licences-figures", "licences-chart"),
        "condition" => ("condition-figures", "condition-chart"),
        "fees" => ("fees-figures", "fees-chart"),
        "requests" => ("requests-figures", "requests-chart"),
        "programmes" => ("programmes-figures", "programmes-chart"),
        "reputation" => ("reputation-figures", "reputation-chart"),
        "conduct" => ("conduct-figures", "conduct-chart"),
        "accommodations" => ("accommodations-figures", "accommodations-chart"),
        "network" => ("network-figures", "network-chart"),
        "access" => ("access-figures", "access-chart"),
        "sharedservices" => ("sharedservices-figures", "sharedservices-chart"),
        "controls" => ("controls-figures", "controls-chart"),
        "supplychain" => ("supplychain-figures", "supplychain-chart"),
        "campus" => ("campus-figures", "campus-chart"),
        "benchmarks" => ("benchmarks-figures", "benchmarks-chart"),
        "opportunities" => ("opportunities-figures", "opportunities-chart"),
        "openings" => ("openings-figures", "openings-chart"),
        _ => throw new ArgumentOutOfRangeException(nameof(reviewCode), reviewCode, null),
    };

    public static string Text(string unit, decimal? value) => value is not { } v
        ? "Not available"
        : unit switch
        {
            "PERCENT" => (v * 100m).ToString("0.#", CultureInfo.InvariantCulture) + "%",
            "CURRENCY" => (v < 0 ? "-$" : "$") + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture),
            "RATIO" => v.ToString("0.00", CultureInfo.InvariantCulture) + "x",
            "SCORE" => v.ToString("0.#", CultureInfo.InvariantCulture),
            _ => v.ToString("N0", CultureInfo.InvariantCulture),
        };

    public static DashboardData Build(ReviewData review, ScopeContext scope)
    {
        var keys = Keys(review.ReviewCode);
        var route = $"/reviews/{review.ReviewCode}";
        var title = $"{review.Title} figures";
        var rows = review.Figures.Select(f => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?> { ["figure"] = f.Label, ["value"] = Text(f.Unit, f.Value) }).ToList();
        var widgets = new List<Widget>
        {
            new(keys.Figures, "TABLE", title, 10, true, Route: route, Table: new DataTableWidget(title,
                [new TableColumn("figure", "Figure", "TEXT", "LEFT", false), new TableColumn("value", "Value", "TEXT", "RIGHT", false)], rows, TotalRows: rows.Count, Route: route)),
        };
        if (review.Charts.Count > 0)
        {
            var chart = review.Charts[0] with { Route = route };
            widgets.Add(new Widget(keys.Chart, chart.WidgetType, chart.Title, 20, true, Chart: chart, Route: route));
        }
        return new DashboardData(review.ReviewCode.ToUpperInvariant(), review.ReviewCode, review.Title, scope, [], widgets, "Across the properties in your scope", ["propertyId"],
            LastUpdatedText: $"Data as of {review.AsOfDate.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");
    }
}
