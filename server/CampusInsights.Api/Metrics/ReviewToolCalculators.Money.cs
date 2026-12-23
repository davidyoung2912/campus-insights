using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the TE3 review tools, all untuned (docs/tool-fixtures.md).</summary>
public static class MoneyToolParameters
{
    public const int Instalments = 3;
    public const decimal RateShiftPercent = 1m;
    public const decimal CoverWeeks = 8m;
    public const int PunchWeeks = 8;
}

/// <summary>Arithmetic of the money review tools (revenue assurance, payments, add-ons, contracts), over records the scoped readers returned. Nothing is written or sent.</summary>
public static partial class ToolCalculators
{
    private static (LeaseCheckRow? Item, ToolChooserData Chooser) ChosenLease(IReadOnlyList<LeaseCheckRow> leases, Func<string, string> name, IReadOnlyDictionary<string, string> choices) =>
        Chosen(leases.Where(l => RevenueReviews.Missed(l) > 0).OrderByDescending(RevenueReviews.Missed).ThenBy(l => l.LeaseCode, StringComparer.Ordinal).ToList(),
            choices, "Lease", l => l.LeaseCode, l => $"{l.LeaseCode}, {name(l.PropertyCode)}");

    public static ToolResultData LeaseBridge(IReadOnlyList<LeaseCheckRow> leases, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var (l, chooser) = ChosenLease(leases, name, choices);
        decimal? contracted = l is null ? null : l.ScheduledRent - l.ContractedConcession;
        decimal? billed = l is null ? null : l.BilledRent - l.BilledConcession;
        var steps = l is null ? [] : new (string Key, string Label, decimal Value)[]
        {
            ("contracted", "Contracted", contracted!.Value), ("notbilled", RevenueReviews.NotBilled, -l.NotBilled), ("short", RevenueReviews.BilledShort, -l.BilledShort),
            ("concession", RevenueReviews.ConcessionOver, -RevenueReviews.OverConcession(l)), ("billed", "Billed", billed!.Value),
        };
        return ReviewResult("lease-bridge", new Dictionary<string, decimal>(),
            [Fact("contracted", "Contracted to date", "CURRENCY", contracted), Fact("billed", "Billed to date", "CURRENCY", billed),
                Fact("missed", "Not billed as contracted", "CURRENCY", l is null ? null : RevenueReviews.Missed(l))],
            "This year's scheduled rent less the contracted concession, up to the as-of date, against what was billed. A month by month split is on the lease's billing, not here. A difference is a fact to check.",
            l is null ? "No lease has a billing difference." : null,
            Rows("From contracted to billed", ["Amount"], steps.Select(s => new ToolTableRowData(s.Key, s.Label, "CURRENCY", [s.Value]))),
            choosers: [chooser]);
    }

    public static ToolResultData WriteOffCompare(IReadOnlyList<LeaseCheckRow> leases, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var (l, chooser) = ChosenLease(leases, name, choices);
        decimal? amount = l is null ? null : l.NotBilled + l.BilledShort;
        var share = l is null ? null : Fraction(l.NotBilled + l.BilledShort, l.ScheduledRent);
        return ReviewResult("writeoff-compare", new Dictionary<string, decimal>(),
            [Fact("backbill", "Back-bill brings in, if paid", "CURRENCY", amount), Fact("writeoff", "Write-off gives up", "CURRENCY", amount),
                Fact("share", "Share of rent scheduled to date", "PERCENT", share), Fact("concession", "Extra concession, neither choice", "CURRENCY", l is null ? null : RevenueReviews.OverConcession(l))],
            "Months missed and short bills. Either choice is asked for on the review and needs a second person. Whether the resident pays is not known.",
            amount == 0m ? "The difference on this lease is a concession past the contract; end it on the review." : l is null ? "No lease has a billing difference." : null,
            choosers: [chooser]);
    }

    public static ToolResultData CoverMessage(IReadOnlyList<LeaseCheckRow> leases, Func<string, string> name)
    {
        var missing = leases.Where(l => !l.HasCover).GroupBy(l => l.PropertyCode).Select(g => (Code: g.Key, Leases: g.Count())).OrderByDescending(x => x.Leases).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
        var total = missing.Sum(m => m.Leases);
        return ReviewResult("cover-message", new Dictionary<string, decimal>(),
            [Fact("missing", "Leases without cover", "COUNT", total), Fact("share", "Share of leases checked", "PERCENT", Fraction(total, leases.Count))],
            "Leases checked with no liability cover on file. Move-in dates are not in this review's records, so the list is by property.",
            total == 0 ? "Every lease has cover on file." : null,
            Rows("By property", ["Leases"], missing.Take(ReviewToolParameters.ListLimit).Select(m => new ToolTableRowData(m.Code, name(m.Code), "COUNT", [m.Leases]))),
            total == 0 ? null : "Our records show no liability cover on file for your lease. Please send us the reference of your policy, or tell us if you need help finding cover.");
    }

    public static ToolResultData AidInstalments(IReadOnlyList<UnpaidRentRow> unpaid, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var count = (int)(Typed(inputs, "instalments") ?? MoneyToolParameters.Instalments);
        var leases = unpaid.GroupBy(u => u.LeaseCode).Select(g => (Code: g.Key, g.First().PropertyCode, Owed: g.Sum(u => u.Amount), Aid: g.Min(u => u.NextAidDate)))
            .OrderByDescending(x => x.Owed).ThenBy(x => x.Code, StringComparer.Ordinal).Select(x => new AidLease(x.Code, x.PropertyCode, x.Owed, x.Aid)).ToList();
        var (l, chooser) = Chosen(leases, choices, "Lease", x => x.Code, x => $"{x.Code}, {name(x.PropertyCode)}");
        var first = l?.Aid ?? asOf;
        // Equal parts rounded down to the cent; the last takes what is left, so they add up.
        decimal? part = l is null ? null : Math.Floor(l.Owed / count * 100m) / 100m;
        var parts = l is null ? [] : Enumerable.Range(0, count).Select(i => (Day: first.AddMonths(i), Amount: i == count - 1 ? l.Owed - part!.Value * (count - 1) : part!.Value)).ToList();
        return ReviewResult("aid-instalments", inputs,
            [Fact("owed", "Rent unpaid", "CURRENCY", l?.Owed), Fact("part", "Each instalment", "CURRENCY", part)],
            l is { Aid: null } ? "No aid day is scheduled ahead, so the instalments start at the as-of date, a month apart. A plan is proposed on the review and needs a second person."
                : "Instalments a month apart from the campus's next aid day. Whether this resident receives aid is not known. A plan is proposed on the review.",
            l is null ? "No rent is unpaid past the grace days." : $"{count} of them, from {Day(first)} to {Day(first.AddMonths(count - 1))}.",
            Rows("Schedule", ["Amount"], parts.Select((p, i) => new ToolTableRowData($"i{i + 1}", Day(p.Day), "CURRENCY", [p.Amount]))),
            used: [Used("instalments", count, inputs)], choosers: [chooser]);
    }

    private sealed record AidLease(string Code, string PropertyCode, decimal Owed, DateOnly? Aid);

    public static ToolResultData AutopayEffect(IReadOnlyList<PaymentMixRow> mix, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs)
    {
        var target = Typed(inputs, "targetPercent") ?? PaymentReviews.AutopayTarget * 100m;
        var due = mix.Sum(m => m.Due);
        var on = mix.Sum(m => m.Autopay);
        int Short(int d, int a) => Math.Max(0, (int)Math.Ceiling(d * target / 100m) - a);
        var properties = mix.GroupBy(m => m.PropertyCode).Select(g => (Code: g.Key, More: Short(g.Sum(m => m.Due), g.Sum(m => m.Autopay))))
            .Where(p => p.More > 0).OrderByDescending(p => p.More).ThenBy(p => p.Code, StringComparer.Ordinal).ToList();
        return ReviewResult("autopay-effect", inputs,
            [Fact("share", "On autopay now", "PERCENT", Fraction(on, due)), Fact("more", "More payments needed", "COUNT", due == 0 ? null : Short(due, on))],
            "Rent payments due in the last year. The count is payments, not residents. Autopay is not said to change late payment.",
            due == 0 ? "No payment has fallen due." : Short(due, on) == 0 ? "The target is already met overall." : null,
            Rows("Short of the target, by property", ["Payments"], properties.Take(ReviewToolParameters.ListLimit).Select(p => new ToolTableRowData(p.Code, name(p.Code), "COUNT", [p.More]))),
            used: [Used("targetPercent", target, inputs)]);
    }

    public static ToolResultData MethodCost(IReadOnlyList<PaymentMixRow> mix)
    {
        var methods = mix.GroupBy(m => m.MethodCode).Select(g => (Code: g.Key, Due: g.Sum(m => m.Due), Amount: g.Sum(m => m.Amount), Cost: g.Sum(m => m.Cost)))
            .OrderByDescending(m => m.Cost).ThenBy(m => m.Code, StringComparer.Ordinal).ToList();
        var cost = methods.Sum(m => m.Cost);
        var share = Fraction(cost, methods.Sum(m => m.Amount));
        return ReviewResult("method-cost", new Dictionary<string, decimal>(),
            [Fact("cost", "Processing cost", "CURRENCY", cost), Fact("share", "Cost as a share of money received", "PERCENT", share)],
            "Rent payments due in the last year, by the method used. Table values are cost for each 100 received.",
            methods.Count == 0 ? "No payment has fallen due." : null,
            Rows("Cost per 100 received", ["Per 100", "Cost"], methods.Select(m => new ToolTableRowData(m.Code, ReviewCatalog.Words(m.Code), "NUMBER",
                [m.Amount == 0m ? null : Math.Round(m.Cost * 100m / m.Amount, 2, MidpointRounding.AwayFromZero), m.Cost]))));
    }

    public static ToolResultData UnbilledAddOns(AddOnFacts facts, DateOnly asOf)
    {
        var price = facts.Stock.ToDictionary(s => (s.PropertyCode, s.KindCode), s => s.MonthlyPrice);
        // Months begun from the start to the as-of date, counting the first.
        int Months(DateOnly start) => (asOf.Year - start.Year) * 12 + asOf.Month - start.Month + 1;
        var lines = facts.Leases.Where(l => !l.IsWaiting).Select(l => (l.KindCode, Price: price.GetValueOrDefault((l.PropertyCode, l.KindCode)), Months: Months(l.StartDate))).ToList();
        var kinds = lines.GroupBy(l => l.KindCode).Select(g => (Code: g.Key, Count: g.Count(), Monthly: g.Sum(l => l.Price))).OrderByDescending(k => k.Monthly).ThenBy(k => k.Code, StringComparer.Ordinal).ToList();
        return ReviewResult("unbilled-addons", new Dictionary<string, decimal>(),
            [Fact("items", "In use and not billed", "COUNT", lines.Count), Fact("monthly", "A month at the listed price", "CURRENCY", lines.Sum(l => l.Price)),
                Fact("since", "Since each started, estimate", "CURRENCY", lines.Sum(l => l.Price * l.Months))],
            "The estimate counts every month begun since the start at today's listed price. It is not money owed until a person has checked the lease.",
            lines.Count == 0 ? "Everything in use is billed." : null,
            Rows("By kind, a month", ["Amount"], kinds.Select(k => new ToolTableRowData(k.Code, $"{ReviewCatalog.Words(k.Code)} ({N0(k.Count)})", "CURRENCY", [k.Monthly]))));
    }

    public static ToolResultData WaitingStock(IReadOnlyList<AddOnStockRow> stock, Func<string, string> name)
    {
        var rows = stock.Where(s => s.Waiting > 0).Select(s => (Row: s, Give: Math.Min(s.Waiting, Math.Max(0, s.Capacity - s.InUse))))
            .OrderByDescending(x => x.Give * x.Row.MonthlyPrice).ThenByDescending(x => x.Row.Waiting).ThenBy(x => x.Row.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("waiting-stock", new Dictionary<string, decimal>(),
            [Fact("waiting", "Waiting", "COUNT", rows.Sum(x => x.Row.Waiting)), Fact("give", "Can be given now", "COUNT", rows.Sum(x => x.Give)),
                Fact("monthly", "A month if given", "CURRENCY", rows.Sum(x => x.Give * x.Row.MonthlyPrice))],
            "Free stock is capacity less what is in use. Stock at one property is not offered to another. Space is given on the review.",
            rows.Count == 0 ? "Nobody is waiting." : null,
            Rows("Waiting and free", ["Waiting", "Can give"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Row.PropertyCode}-{x.Row.KindCode}",
                $"{ReviewCatalog.Words(x.Row.KindCode)}, {name(x.Row.PropertyCode)}", "COUNT", [x.Row.Waiting, x.Give]))));
    }

    public static ToolResultData PurchaseApproval(IReadOnlyDictionary<string, decimal> inputs)
    {
        var amount = Typed(inputs, "amount");
        var limit = SupplyParameters.PurchaseApprovalLimit;
        return ReviewResult("purchase-approval", inputs,
            [Fact("limit", "Plan approval is also needed above", "CURRENCY", limit), Fact("headroom", "Below that limit by", "CURRENCY", amount is { } a ? limit - a : null)],
            "The review's own rule: somebody other than the person asking approves every purchase, and a larger one also needs plan approval. The limit is a starting value.",
            amount is not { } v ? "Type an amount."
                : v > limit ? "A second person with supply approval who also holds plan approval." : "A second person with supply approval.");
    }

    public static ToolResultData DuplicateInvoice(IReadOnlyList<InvoiceRow> invoices, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var ordered = invoices.OrderByDescending(i => i.SharedReference).ThenByDescending(i => i.Amount).ThenBy(i => i.InvoiceCode, StringComparer.Ordinal).ToList();
        var (item, chooser) = Chosen(ordered, choices, "Invoice", i => i.InvoiceCode, i => $"{i.InvoiceCode}, {i.VendorName}");
        var alike = item is null ? [] : invoices.Where(i => i.InvoiceCode != item.InvoiceCode && i.VendorName == item.VendorName && i.Amount == item.Amount)
            .OrderBy(i => i.ReceivedDate).ThenBy(i => i.InvoiceCode, StringComparer.Ordinal).ToList();
        return ReviewResult("duplicate-invoice", new Dictionary<string, decimal>(),
            [Fact("amount", "This invoice", "CURRENCY", item?.Amount), Fact("alike", "Others at the same amount", "COUNT", item is null ? null : alike.Count)],
            "Compared with the other invoices waiting to be checked (no purchase order, or a shared vendor reference). A match is a reason to look, not proof.",
            item is null ? "No invoice is waiting to be checked."
                : item.SharedReference ? "The vendor's reference is on more than one invoice." : alike.Count > 0 ? "Another invoice has the same vendor and amount." : "Nothing else looks like it.",
            Rows("Same vendor and amount", ["Amount"], alike.Take(ReviewToolParameters.ListLimit).Select(i => new ToolTableRowData(i.InvoiceCode,
                $"{i.InvoiceCode}, {name(i.PropertyCode)}, {Day(i.ReceivedDate)}", "CURRENCY", [i.Amount]))),
            choosers: [chooser]);
    }

    public static ToolResultData BudgetAfter(IReadOnlyList<SpendRow> spend, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var categories = spend.OrderBy(s => s.CategoryCode, StringComparer.Ordinal).ToList();
        var item = (choices.TryGetValue("category", out var wanted) ? categories.FirstOrDefault(s => s.CategoryCode == wanted) : null) ?? categories.FirstOrDefault();
        var chooser = new ToolChooserData("category", "Category", item?.CategoryCode, categories.Select(s => new ToolOptionData(s.CategoryCode, ReviewCatalog.Words(s.CategoryCode))).ToList());
        var amount = Typed(inputs, "amount") ?? 0m;
        decimal? left = item is null ? null : item.Budget - item.Invoiced - item.Committed - amount;
        return ReviewResult("budget-after", inputs,
            [Fact("budget", "Budget this year", "CURRENCY", item?.Budget), Fact("used", "Invoiced and committed", "CURRENCY", item is null ? null : item.Invoiced + item.Committed),
                Fact("left", "Left after the purchase", "CURRENCY", left), Fact("share", "Share used after it", "PERCENT", item is null ? null : Fraction(item.Invoiced + item.Committed + amount, item.Budget))],
            "The category's budget for the year across the properties in view, less invoices and open orders.",
            left is < 0m ? "This would take the category over its budget." : item is null ? "No category has a budget." : null,
            used: [Used("amount", amount, inputs)], choosers: [chooser]);
    }

    public static ToolResultData ValuePerBed(IReadOnlyList<ContractRow> contracts, IReadOnlyList<ReviewPropertyRow> properties, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var beds = properties.ToDictionary(p => p.PropertyCode, p => p.Beds, StringComparer.Ordinal);
        decimal? PerBed(ContractRow c) => beds.GetValueOrDefault(c.PropertyCode) > 0 ? Math.Round(c.AnnualValue / beds[c.PropertyCode], 2, MidpointRounding.AwayFromZero) : null;
        var (item, chooser) = Chosen(contracts.OrderBy(c => c.EndDate).ThenBy(c => c.ContractCode, StringComparer.Ordinal).ToList(), choices, "Contract",
            c => c.ContractCode, c => $"{c.ContractCode}, {c.VendorName}, {name(c.PropertyCode)}");
        var peers = item is null ? [] : contracts.Where(c => c.CategoryCode == item.CategoryCode).Select(PerBed).OfType<decimal>().Order().ToList();
        decimal? median = peers.Count == 0 ? null : (peers[(peers.Count - 1) / 2] + peers[peers.Count / 2]) / 2m;
        var own = item is null ? null : PerBed(item);
        decimal? gap = own is { } o && median is { } m ? Math.Round((o - m) * beds[item!.PropertyCode], 2, MidpointRounding.AwayFromZero) : null;
        return ReviewResult("value-per-bed", new Dictionary<string, decimal>(),
            [Fact("own", "A bed a year", "CURRENCY", own), Fact("median", "Median of its category", "CURRENCY", median), Fact("gap", "Difference a year", "CURRENCY", gap)],
            "Yearly contract value over the property's beds, against contracts of the same category at the properties you may see. Scope and service level may differ.",
            item is null ? "No contract is on file." : $"{N0(peers.Count)} contracts of this kind are compared.",
            choosers: [chooser]);
    }
}
