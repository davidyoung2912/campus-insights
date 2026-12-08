using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Metrics;

/// <summary>The finance and asset tools (docs/tool-drawer-plan.md, T3): what-ifs and summaries over figures the finance and asset services returned.</summary>
public static partial class ToolCalculators
{
    private static string Month(DateOnly d) => d.ToString("MMM yyyy", CultureInfo.InvariantCulture);
    private static string Span(FinancePeriod p) => p.FromMonth == p.ToMonth ? Month(p.FromMonth) : $"{Month(p.FromMonth)} to {Month(p.ToMonth)}";
    private static decimal Cents(decimal v) => Math.Round(v, 2);

    public static ToolResultData NoiSensitivity(FinancePeriod period, string currency, BasisTotals actual, BasisTotals budget, IReadOnlyDictionary<string, decimal> inputs)
    {
        var revenueMove = Typed(inputs, "revenuePercent") ?? 0m;
        var costMove = Typed(inputs, "expensePercent") ?? 0m;
        decimal? revenue = null, expenses = null, newRevenue = null, newExpenses = null, controllable = null, newControllable = null;
        var working = new List<string> { $"Actuals for {Span(period)}." };
        if (!actual.HasRows) working.Add("There are no mapped ledger lines in this period, so there is nothing to move.");
        else
        {
            revenue = actual.NetRevenue;
            expenses = actual.Expenses;
            controllable = actual.ControllableExpenses;
            newRevenue = Cents(actual.NetRevenue * (1m + revenueMove / 100m));
            newControllable = Cents(actual.ControllableExpenses * (1m + costMove / 100m));
            newExpenses = actual.Expenses - actual.ControllableExpenses + newControllable;
            working.Add($"Net revenue {Money(revenue.Value, currency)} moved by {N1(revenueMove)}% is {Money(newRevenue.Value, currency)}.");
            working.Add($"Controllable expense {Money(controllable.Value, currency)} moved by {N1(costMove)}% is {Money(newControllable.Value, currency)}. Other expense stays as it is.");
        }
        var noi = revenue - expenses;
        var newNoi = newRevenue - newExpenses;
        decimal? Margin(decimal? n, decimal? r) => r is { } x && x != 0m ? n / x : null;
        decimal? planned = budget.HasRows ? budget.Noi : null;
        return new ToolResultData("noi-sense", inputs.Count > 0, currency,
            [
                new ToolInputValueData("revenuePercent", revenueMove, !inputs.ContainsKey("revenuePercent")),
                new ToolInputValueData("expensePercent", costMove, !inputs.ContainsKey("expensePercent")),
            ],
            [],
            new ToolComparisonData("Actual", "With your changes",
            [
                Line("noi", "Net operating income", "CURRENCY", noi, newNoi),
                Line("margin", "NOI margin", "PERCENT", Margin(noi, revenue), Margin(newNoi, newRevenue)),
                Line("vs-budget", "NOI less budget", "CURRENCY", noi - planned, newNoi - planned),
                Line("revenue", "Net revenue", "CURRENCY", revenue, newRevenue),
                Line("controllable", "Controllable expense", "CURRENCY", controllable, newControllable),
            ]),
            null, working,
            "Straight-line: revenue and controllable expense move by the percent typed over the whole period, and nothing else changes. Net revenue is operating revenue less concessions.");
    }

    public static ToolResultData CovenantHeadroom(string currency, IReadOnlyList<AssetPropertyInvestment> properties, IReadOnlyDictionary<string, decimal> inputs, decimal? loanMinimum = null)
    {
        var covenant = Typed(inputs, "covenant") ?? loanMinimum ?? AssetInvestmentParameters.DscrCovenant;
        var covered = properties.Where(p => p.Dscr is { HasValue: true, Numerator: not null, Denominator: not null } && p.DscrNoi is not null).ToList();
        decimal? dscr = null, room = null, share = null, noi = null;
        string? summary = null;
        var working = new List<string>();
        if (loanMinimum is not null && !inputs.ContainsKey("covenant")) working.Add($"Starts at {loanMinimum:0.00} times, the strictest loan minimum in view.");
        if (covered.Count == 0) working.Add("No property in view has both closed NOI and debt service in the last twelve months.");
        else
        {
            var cash = covered.Sum(p => p.Dscr.Numerator!.Value);
            var service = covered.Sum(p => p.Dscr.Denominator!.Value);
            noi = covered.Sum(p => p.DscrNoi!.Value);
            dscr = cash / service;
            room = Cents(cash - covenant * service);
            share = noi > 0m ? room / noi : null;
            working.Add($"NOI {Money(noi.Value, currency)} less reserves leaves {Money(cash, currency)} of cash flow against {Money(service, currency)} of debt service.");
            working.Add($"At {covenant:0.00} times, cash flow must be at least {Money(Cents(covenant * service), currency)}.");
            if (covered.Count > 1) working.Add($"The totals cover {covered.Count} properties. A covenant applies to each loan, so read the list by property.");
            summary = room >= 0m
                ? $"NOI could fall {Money(room.Value, currency)} before coverage reaches {covenant:0.00} times."
                : $"Coverage is already under {covenant:0.00} times: NOI is {Money(-room.Value, currency)} short.";
        }
        var table = covered.Count > 1
            ? new ToolTableData("Room to fall, tightest first", ["NOI could fall"],
                covered.Select(p => (p.Property, Share: p.DscrNoi > 0m ? (p.Dscr.Numerator - covenant * p.Dscr.Denominator) / p.DscrNoi : null))
                    .OrderBy(x => x.Share ?? decimal.MinValue)
                    .Select(x => new ToolTableRowData(x.Property.PropertyCode, x.Property.PropertyName, "PERCENT", [x.Share])).ToList())
            : null;
        return new ToolResultData("dscr", inputs.Count > 0, currency,
            [new ToolInputValueData("covenant", covenant, !inputs.ContainsKey("covenant"))],
            [
                Fact("dscr", "Debt service coverage (times)", "RATIO", dscr),
                Fact("noi", "NOI behind it", "CURRENCY", noi),
                Fact("room", "NOI could fall by", "CURRENCY", room),
                Fact("room-share", "As a share of that NOI", "PERCENT", share, covered.Count == 0 ? NoData : ZeroDenominator),
            ],
            null, table, working,
            "Closed months of the last twelve that have debt service. Cash flow is NOI less the replacement reserve. The covenant is a stand-in starting value: the demonstration data holds no loan terms.", summary);
    }

    public static ToolResultData ValueAtCapRate(string currency, MetricValue impliedCapRate, IReadOnlyDictionary<string, decimal> inputs)
    {
        var change = Typed(inputs, "noiChangePercent") ?? ToolParameters.DefaultNoiChangePercent;
        var typedRate = Typed(inputs, "capRatePercent");
        var noi = impliedCapRate.HasValue ? impliedCapRate.Numerator : null;
        var rate = typedRate / 100m ?? impliedCapRate.Value;
        var newNoi = noi is { } n ? Cents(n * (1m + change / 100m)) : (decimal?)null;
        decimal? At(decimal? amount) => amount is { } a && rate is > 0m ? Cents(a / rate.Value) : null;
        var working = new List<string>();
        if (noi is null) working.Add("An implied cap rate needs twelve closed months of NOI and a value estimate, and this scope does not have both.");
        else if (At(noi) is not { } today) working.Add("The cap rate is not above zero, so no value follows from it.");
        else working.Add($"Trailing NOI {Money(noi.Value, currency)} at {N1(rate!.Value * 100m)}% is {Money(today, currency)}; {Money(newNoi!.Value, currency)} is {Money(At(newNoi)!.Value, currency)}.");
        return new ToolResultData("value", true, currency,
            [
                new ToolInputValueData("noiChangePercent", change, !inputs.ContainsKey("noiChangePercent")),
                new ToolInputValueData("capRatePercent", rate is { } x ? Math.Round(x * 100m, 2) : null, typedRate is null),
            ],
            [
                Fact("implied-cap-rate", "Cap rate implied by the last valuation", "PERCENT", impliedCapRate.Value, impliedCapRate.Reason?.ToString() ?? NoData),
                Fact("latest-value", "Latest value estimate", "CURRENCY", impliedCapRate.HasValue ? impliedCapRate.Denominator : null),
            ],
            new ToolComparisonData("Trailing", "With your change",
            [
                Line("value", "Value at this cap rate", "CURRENCY", At(noi), At(newNoi)),
                Line("noi", "Twelve months of NOI", "CURRENCY", noi, newNoi),
            ]),
            null, working,
            "Value is twelve months of NOI divided by the cap rate. It is an illustration on synthetic value estimates, not an appraisal, and holds the cap rate still as NOI moves.");
    }

    public static ToolResultData VarianceNote(FinancePeriod period, string currency, Variance noi, IReadOnlyList<AccountRow> accounts, IReadOnlyDictionary<string, decimal> inputs)
    {
        var count = (int)(Typed(inputs, "accounts") ?? ToolParameters.DefaultNoteAccounts);
        var largest = accounts
            .Where(a => a.NoiClassCode is NoiClasses.Revenue or NoiClasses.ContraRevenue or NoiClasses.OperatingExpense && a.VsBudget.Amount is { } v && v != 0m)
            .OrderByDescending(a => Math.Abs(a.VsBudget.Amount!.Value)).ThenBy(a => a.AccountCode, StringComparer.Ordinal).Take(count).ToList();
        static string Side(decimal amount) => amount > 0m ? "above" : "below";

        var draft = new List<string>();
        if (noi is { Amount: { } gap, Actual: { } actual, Comparison: { } planned })
        {
            draft.Add(gap == 0m
                ? $"{Span(period)}: net operating income was {Money(actual, currency)}, on budget."
                : $"{Span(period)}: net operating income was {Money(actual, currency)}, {Money(Math.Abs(gap), currency)} {Side(gap)} the budget of {Money(planned, currency)}.");
            foreach (var a in largest)
            {
                var amount = a.VsBudget.Amount!.Value;
                // More revenue helps NOI; more concession or expense takes from it.
                var helps = (a.NoiClassCode == NoiClasses.Revenue) == amount > 0m;
                draft.Add($"{a.AccountName} was {Money(Math.Abs(amount), currency)} {Side(amount)} budget ({Money(a.Actual, currency)} against {Money(a.Budget!.Value, currency)}), which {(helps ? "helps" : "reduces")} NOI.");
            }
        }
        return new ToolResultData("variance-note", false, currency,
            [new ToolInputValueData("accounts", count, !inputs.ContainsKey("accounts"))],
            [Fact("noi-variance", "NOI less budget", "CURRENCY", noi.Amount)],
            null,
            largest.Count == 0 ? null : new ToolTableData("Largest accounts against budget", ["Actual less budget"],
                largest.Select(a => new ToolTableRowData(a.AccountCode, a.AccountName, "CURRENCY", [a.VsBudget.Amount])).ToList()),
            [$"The {count} accounts furthest from budget, by size of the difference."],
            "Fixed sentences from the ledger and the approved budget. They say what moved and by how much, never why: add the reason yourself.",
            draft.Count == 0 ? "There is no approved budget for these months, so there is no variance to describe." : null,
            draft.Count == 0 ? null : string.Join("\n", draft));
    }

    public static ToolResultData CloseCheck(FinancePeriod period, string currency, IReadOnlyList<FinanceMonth> months, IReadOnlyList<AccountRow> accounts, IReadOnlyList<CloseTaskRow>? tasks = null, DateOnly? asOf = null)
    {
        var open = months.Where(m => m.StatusCode is not (PeriodStatuses.Closed or PeriodStatuses.Restated)).ToList();
        var restated = months.Count(m => m.StatusCode == PeriodStatuses.Restated);
        var unmapped = accounts.Where(a => a.NoiClassCode == NoiClasses.Unmapped).ToList();

        var holding = new List<string>();
        if (open.Count > 0) holding.Add($"{open.Count} of {months.Count} months are not closed ({string.Join(", ", open.Select(m => Month(m.MonthStart)))})");
        if (unmapped.Count > 0) holding.Add($"{unmapped.Count} {(unmapped.Count == 1 ? "account has" : "accounts have")} no approved mapping");
        var summary = holding.Count == 0
            ? $"Every month of {Span(period)} is closed and every account is mapped."
            : $"The figures can still change: {string.Join(", and ", holding)}.";

        var working = open.Select(m => $"{Month(m.MonthStart)}: {(m.StatusCode ?? "no status").ToLowerInvariant()}.").ToList();
        working.Insert(0, $"Checked {Span(period)}.");
        // The close checklist of the latest month it holds.
        var latest = tasks is { Count: > 0 } ? tasks.Max(t => t.MonthStartDate) : (DateOnly?)null;
        var waiting = (tasks ?? []).Where(t => t.MonthStartDate == latest && t.CompletedDate is null).ToList();
        var late = waiting.Count(t => t.DueDate < asOf);
        if (latest is { } m) working.Add(waiting.Count == 0 ? $"Every close task for {Month(m)} is done." : $"{Month(m)} close: {waiting.Count} tasks open, {late} past due.");
        return new ToolResultData("close-check", false, currency, [],
            [
                Fact("months", "Months in the period", "COUNT", months.Count),
                Fact("not-closed", "Months not closed", "COUNT", open.Count),
                Fact("restated", "Months restated after close", "COUNT", restated),
                Fact("unmapped", "Accounts not mapped", "COUNT", unmapped.Count),
                Fact("tasks", "Close tasks open", "COUNT", latest is null ? null : waiting.Count),
            ],
            null,
            unmapped.Count == 0 ? null : new ToolTableData("Accounts left out of the totals", ["Amount left out"],
                unmapped.Select(a => new ToolTableRowData(a.AccountCode, $"{a.AccountCode} {a.AccountName}", "CURRENCY", [a.Actual])).ToList()),
            working, "A month that is open, provisional or without a status, or an account without an approved mapping, keeps finance results provisional.", summary);
    }

    /// <summary>The input key for each aging bucket, in the order of <see cref="ReceivablesParameters.Buckets"/>.</summary>
    public static readonly IReadOnlyDictionary<string, string> CollectKeys = new Dictionary<string, string>
    {
        ["CURRENT"] = "collectCurrent",
        ["1_30"] = "collect1To30",
        ["31_60"] = "collect31To60",
        ["61_90"] = "collect61To90",
        ["90_PLUS"] = "collect90Plus",
    };

    public static ToolResultData Collections(string currency, MetricValue balance, MetricValue delinquent, IReadOnlyList<(string Bucket, MetricValue Value)> buckets, IReadOnlyDictionary<string, decimal> inputs)
    {
        decimal? open = balance.Value, late = delinquent.Numerator, collected = null, lateCollected = null;
        var working = new List<string>();
        if (open is null) working.Add("No property in view has a receivable snapshot on or before the as-of date.");
        else
        {
            collected = 0m;
            lateCollected = 0m;
            foreach (var (bucket, value) in buckets)
            {
                var share = inputs.GetValueOrDefault(CollectKeys[bucket]);
                var amount = Cents((value.Value ?? 0m) * share / 100m);
                collected += amount;
                if (ReceivablesParameters.DelinquentBuckets.Contains(bucket)) lateCollected += amount;
                if (share > 0m) working.Add($"{ReceivablesParameters.Label(bucket)}: {N1(share)}% of {Money(value.Value ?? 0m, currency)} is {Money(amount, currency)}.");
            }
            if (collected == 0m) working.Add("Type the share of each age you think could be collected.");
        }
        var newOpen = open - collected;
        var newLate = late - lateCollected;
        decimal? Rate(decimal? part, decimal? whole) => whole is { } w && w != 0m ? part / w : null;
        return new ToolResultData("collect", inputs.Count > 0, currency,
            buckets.Select(b => new ToolInputValueData(CollectKeys[b.Bucket], inputs.GetValueOrDefault(CollectKeys[b.Bucket]), !inputs.ContainsKey(CollectKeys[b.Bucket]))).ToList(),
            [Fact("collected", "Collected", "CURRENCY", collected)],
            new ToolComparisonData("Today", "After collecting",
            [
                Line("open", "Open balance", "CURRENCY", open, newOpen),
                Line("late", "31 days or more past due", "CURRENCY", late, newLate),
                Line("late-rate", "Share that is 31 days or more", "PERCENT", delinquent.Value, Rate(newLate, newOpen)),
            ]),
            null, working,
            "Takes the typed share off each age of the latest receivable snapshot. It assumes nothing new is billed and nothing gets older, and is not a collections forecast.");
    }
}
