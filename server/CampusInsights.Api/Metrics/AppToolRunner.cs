using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>Runs an app's calculators on typed values. Nothing is read, written or logged.</summary>
public static class AppToolRunner
{
    public static ToolResultData? Run(string code, IReadOnlyDictionary<string, decimal> inputs) => code switch
    {
        "monthly-cost" => ToolCalculators.MonthlyCost(inputs),
        _ => null,
    };
}
