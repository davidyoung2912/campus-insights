using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>What the board reads. A source is null when the person may not read the review it belongs to, so it is absent rather than zero.</summary>
public sealed record OpportunityFacts(
    AssuranceFacts? Assurance = null, PaymentFacts? Payments = null, NetworkFacts? Network = null, SupplyChainFacts? SupplyChain = null, UtilitiesFacts? Utilities = null,
    IReadOnlyList<UnfilledBedsRow>? Beds = null, ChangeFacts? Changes = null, AddOnFacts? AddOns = null, TaxFacts? Tax = null, DepositFacts? Deposits = null, EnergyFacts? Energy = null)
{
    /// <summary>The records of each source review, by review code: what has already been raised.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<ReviewRecordRow>> Records { get; init; } = new Dictionary<string, IReadOnlyList<ReviewRecordRow>>();
}

/// <summary>What the money of a finding means. Findings of different meaning are never ranked in one list.</summary>
public enum OpportunityGroup { Once, Monthly, Estimate, AtRisk }

public sealed record Opportunity(OpportunityGroup Group, string Kind, string ReviewCode, string Subject, string PropertyCode, string What, decimal Amount, string Basis, bool Raised);

/// <summary>
/// The opportunity board (V5a, docs/industry-expansion-v5-plan.md): every finding with money on it, ranked. It adds nothing up across kinds, because one lease can appear
/// in more than one, and it works out nothing its source review does not, except beds below the leasing target.
/// </summary>
public static class OpportunityReviews
{
    public const string Code = "opportunities";

    public const string BillingDifference = "BILLING_DIFFERENCE";
    public const string ExtraConcession = "EXTRA_CONCESSION";
    public const string UnpaidRent = "UNPAID_RENT";
    public const string ServiceCredit = "SERVICE_CREDIT";
    public const string WarrantyClaim = "WARRANTY_CLAIM";
    public const string UtilityOverage = "UTILITY_OVERAGE";
    public const string UnfilledBeds = "UNFILLED_BEDS";
    public const string NotRelet = "NOT_RELET";
    public const string UnbilledAddOn = "UNBILLED_ADDON";
    public const string TaxAppeal = "TAX_APPEAL_SAVING";
    public const string DepositDeadline = "DEPOSIT_DEADLINE";
    public const string EnergyPenalty = "ENERGY_PENALTY";

    /// <summary>A deposit is at risk this many days before its deadline. A starting value, untuned.</summary>
    public const int DeadlineWarningDays = 14;
    /// <summary>The window the service credit looks back over, as the network review does.</summary>
    private const int CreditDays = 30;

    /// <summary>The reviews whose facts the board reads. Each is read only with its own review's permission.</summary>
    public static readonly IReadOnlyList<string> Sources = ["assurance", "payments", "network", "supplychain", "utilities", "leads", "changes", "addons", "tax", "deposits", "energy"];

    public static IReadOnlyList<Opportunity> Find(OpportunityFacts f, DateOnly asOf, Func<string, string> name)
    {
        var found = new List<Opportunity>();
        bool Raised(string review, string subject) => f.Records.TryGetValue(review, out var records) && records.Any(r => r.SubjectCode == subject && r.StatusCode != ReviewStatus.Rejected);
        void Add(OpportunityGroup group, string kind, string review, string subject, string property, string what, decimal amount, string basis)
        {
            if (amount > 0) found.Add(new Opportunity(group, kind, review, subject, property, what, amount, basis, Raised(review, subject)));
        }

        foreach (var l in f.Assurance?.Leases ?? [])
        {
            Add(OpportunityGroup.Once, BillingDifference, "assurance", l.LeaseCode, l.PropertyCode, l.LeaseCode, l.NotBilled + l.BilledShort, "Charges due this year and not billed, or billed short");
            Add(OpportunityGroup.Once, ExtraConcession, "assurance", l.LeaseCode, l.PropertyCode, l.LeaseCode, RevenueReviews.OverConcession(l), "Concession applied past the contract");
        }
        foreach (var lease in (f.Payments?.Unpaid ?? []).GroupBy(u => u.LeaseCode))
            Add(OpportunityGroup.Once, UnpaidRent, "payments", lease.Key, lease.First().PropertyCode, lease.Key, lease.Sum(u => u.Amount), "Rent unpaid past the grace days");

        if (f.Network is { } network)
        {
            var promise = network.Services.ToDictionary(s => s.PropertyCode, StringComparer.Ordinal);
            var short_ = network.Days.Where(d => d.ServiceDate > asOf.AddDays(-CreditDays) && promise.TryGetValue(d.PropertyCode, out var s) && d.UptimeShare < s.UptimeTarget);
            foreach (var property in short_.GroupBy(d => d.PropertyCode))
                Add(OpportunityGroup.Once, ServiceCredit, "network", property.Key, property.Key, $"Internet at {name(property.Key)}",
                    property.Select(d => d.ServiceDate).Distinct().Count() * promise[property.Key].CreditPerDay, "Days below the contract in the last thirty, at its credit a day");
        }
        foreach (var w in f.SupplyChain?.Warranties ?? [])
            Add(OpportunityGroup.Once, WarrantyClaim, "supplychain", w.CoverCode, w.PropertyCode, $"{w.ItemName} at {name(w.PropertyCode)}", SupplyChainReviews.Missed(w, asOf), "Repairs paid while under warranty and not claimed");
        foreach (var o in f.Utilities?.Overage ?? [])
            Add(OpportunityGroup.Once, UtilityOverage, "utilities", o.OverageCode, o.PropertyCode, $"{ReviewCatalog.Words(o.UtilityCode)}, {o.BuildingCode}", o.OverageAmount, "Use above the resident cap");

        foreach (var b in f.Beds ?? [])
            Add(OpportunityGroup.Monthly, UnfilledBeds, "leads", b.PropertyCode, b.PropertyCode, $"{name(b.PropertyCode)}: {Math.Max(0, b.TargetBeds - b.NetLeasedBeds)} beds",
                Math.Round(Math.Max(0, b.TargetBeds - b.NetLeasedBeds) * (b.MonthlyRentPerBed ?? 0), 2), "Beds below the term's target, at the average signed rent a bed");
        foreach (var l in (f.Changes?.Leases ?? []).Where(l => LeaseChangeReviews.Gone(l) && l.RecoveredAmount is null))
            Add(OpportunityGroup.Monthly, NotRelet, "changes", l.LeaseCode, l.PropertyCode, l.LeaseCode, l.MonthlyRent, "Lease fell through and is not re-let");
        if (f.AddOns is { } addOns)
        {
            var price = addOns.Stock.ToDictionary(s => (s.PropertyCode, s.KindCode), s => s.MonthlyPrice);
            foreach (var l in addOns.Leases.Where(l => !l.IsWaiting))
                Add(OpportunityGroup.Monthly, UnbilledAddOn, "addons", $"{l.LeaseCode}:{l.KindCode}", l.PropertyCode, $"{ReviewCatalog.Words(l.KindCode)} for {l.LeaseCode}",
                    price.GetValueOrDefault((l.PropertyCode, l.KindCode)), "In use and not billed, at the listed price");
        }

        if (f.Tax is { Assessments.Count: > 0 } tax)
        {
            var latest = tax.Assessments.Max(r => r.TaxYear);
            foreach (var r in tax.Assessments.Where(r => r.TaxYear == latest && r.AppealDeadline >= asOf && r.FiledDate is null))
                Add(OpportunityGroup.Estimate, TaxAppeal, "tax", $"{r.PropertyCode}-{r.TaxYear}", r.PropertyCode, $"{name(r.PropertyCode)} {r.TaxYear}",
                    TaxReviews.AppealValue(TaxReviews.Bill(r), TaxReviews.ReductionBase, TaxReviews.FeeBase, TaxReviews.YearsBase), "Estimate at the tax review's middle case, not money owed");
        }

        foreach (var d in (f.Deposits?.Deposits ?? []).Where(d => d.ReturnedDate is null && d.DeadlineDate <= asOf.AddDays(DeadlineWarningDays)))
            Add(OpportunityGroup.AtRisk, DepositDeadline, "deposits", d.LeaseCode, d.PropertyCode, d.LeaseCode, d.HeldAmount,
                d.DeadlineDate < asOf ? "Held deposit past its return deadline" : "Held deposit close to its return deadline");
        if (f.Energy is { Years.Count: > 0 } energy)
        {
            var latest = energy.Years.Max(y => y.CalendarYear);
            foreach (var y in energy.Years.Where(y => y.CalendarYear == latest && y.LimitFromYear <= asOf.Year + EnergyReviews.WarnYears))
                Add(OpportunityGroup.AtRisk, EnergyPenalty, "energy", y.PropertyCode, y.PropertyCode, $"Energy limit at {name(y.PropertyCode)}",
                    EnergyReviews.Penalty(EnergyReviews.Intensity(y.EnergyKbtu, y.FloorAreaSqFt), y.LimitIntensity, y.FloorAreaSqFt), "Estimated penalty a year if nothing changes");
        }

        return found.OrderByDescending(o => o.Amount).ThenBy(o => o.Kind, StringComparer.Ordinal).ThenBy(o => o.Subject, StringComparer.Ordinal).ToList();
    }

    public static BuiltReview Board(ReviewPage page, OpportunityFacts facts)
    {
        var found = Find(facts, page.AsOf, page.Name);

        decimal? Largest(OpportunityGroup group) => found.Where(o => o.Group == group).Select(o => (decimal?)o.Amount).Max();
        page.Figure("findings", "Findings with money", "COUNT", found.Count);
        page.Figure("untouched", "Nothing raised yet", "COUNT", found.Count(o => !o.Raised));
        page.Figure("once", "Largest owed or claimable", "CURRENCY", Largest(OpportunityGroup.Once), "One finding, not a total");
        page.Figure("monthly", "Largest each month", "CURRENCY", Largest(OpportunityGroup.Monthly), "One finding, not a total");

        void ByKind(string title, OpportunityGroup group) => page.Chart("HBAR", title, "Nothing found.",
            ReviewPage.Series(group.ToString(), "Amount", "CURRENCY", found.Where(o => o.Group == group).GroupBy(o => o.Kind)
                .Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Sum(o => o.Amount))).OrderByDescending(x => x.Item2)));
        ByKind("Owed or claimable, by kind", OpportunityGroup.Once);
        ByKind("Each month, by kind", OpportunityGroup.Monthly);

        var kinds = found.Select(o => o.Kind).Distinct().Order(StringComparer.Ordinal).ToList();
        var properties = found.Select(o => o.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("HEATMAP", "Findings by property and kind", "Nothing found.",
            [.. properties.Select(code => ReviewPage.Series(code, page.Name(code), "COUNT",
                kinds.Select(k => (ReviewCatalog.Words(k), (decimal?)found.Count(o => o.PropertyCode == code && o.Kind == k)))))]);

        void Ranked(string key, string title, OpportunityGroup group, string amount, string empty) => page.List(key, title,
            [("What", "TEXT"), ("Property", "TEXT"), ("Kind", "TEXT"), (amount, "CURRENCY"), ("Basis", "TEXT"), ("Raised", "TEXT")],
            found.Where(o => o.Group == group).Select(o => new ReviewLine($"{o.Kind}:{o.Subject}", [o.What, page.Name(o.PropertyCode), ReviewCatalog.Words(o.Kind), o.Amount, o.Basis, o.Raised ? "Yes" : "No"],
                o.What, page.Property(o.PropertyCode)?.PropertyId, Link: new ReviewLink("Open review", $"/reviews/{o.ReviewCode}"))), empty);
        Ranked("once", "Owed or claimable, once", OpportunityGroup.Once, "Amount", "Nothing is owed or claimable.");
        Ranked("monthly", "Each month", OpportunityGroup.Monthly, "A month", "Nothing is being missed each month.");
        Ranked("estimate", "An appeal might save (estimate)", OpportunityGroup.Estimate, "Estimate", "No appeal window is open.");
        Ranked("atrisk", "At risk if a date is missed", OpportunityGroup.AtRisk, "Amount", "Nothing is at risk.");

        return page.Build("Each row is taken from the review that owns it, up to the as-of date, and you see only the kinds your role may read. No amounts are added across kinds: one lease can appear in more than one, and owed, monthly, estimated and at-risk money are not the same thing. Raised means a record already exists on that review.");
    }
}
