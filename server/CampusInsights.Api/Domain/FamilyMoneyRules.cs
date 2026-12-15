namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Family money (FAM3, docs/campus-ecosystem-plan.md section 6). Pure rules: the plain-language words for each charge (the statement explainer), the state of a due date, who may
/// pay, and the balance. The charges are owned by a simulated authority and only read here (this is not a ledger); paying is a simulated hosted hand-off that returns the authority's
/// confirmation reference. No card or bank field exists anywhere. Starting values are named constants and untuned.
/// </summary>
public static class FamilyMoneyRules
{
    public const int Version = 1;

    /// <summary>A charge due within this many days is "due soon". A starting value, untuned (the same as a task).</summary>
    public const int DueSoonDays = FamilyTaskRules.DueSoonDays;

    /// <summary>The tab of the relationship catalogue that holds these pages. A relationship without it reaches none of this.</summary>
    public const string RequiredTab = "money";

    public const string Currency = "USD";
    public const string Due = "DUE", Paid = "PAID", DueSoon = "DUE_SOON", Overdue = "OVERDUE";

    public static string ChargeTitle(string code) => code switch
    {
        "SECURITY_DEPOSIT" => "Security deposit",
        "FIRST_MONTH_RENT" => "First month's rent",
        "PARKING_PERMIT" => "Parking permit",
        "UTILITY_SETUP" => "Utility set-up fee",
        _ => code,
    };

    /// <summary>What the line on a statement means, in plain words.</summary>
    public static string ChargeExplanation(string code) => code switch
    {
        "SECURITY_DEPOSIT" => "Held against damage or unpaid amounts at the end of the lease. It is returned, less any deductions, after move-out.",
        "FIRST_MONTH_RENT" => "Rent for the first month of the lease, due before move-in. Later months are billed on the monthly statement.",
        "PARKING_PERMIT" => "A permit to park at the property for the lease term. It is only needed if the resident will bring a vehicle.",
        "UTILITY_SETUP" => "A one-time fee for connecting the resident's utilities.",
        _ => "",
    };

    /// <summary>Paid, overdue (before today), due soon (within <see cref="DueSoonDays"/> days) or due.</summary>
    public static string State(string status, DateOnly due, DateOnly today)
    {
        if (status == Paid) return Paid;
        if (due < today) return Overdue;
        return due.DayNumber - today.DayNumber <= DueSoonDays ? DueSoon : Due;
    }

    public static int? DaysLeft(string status, DateOnly due, DateOnly today) => status == Paid ? null : due.DayNumber - today.DayNumber;

    /// <summary>A guarantor or an authorized payer may pay a charge that is still due. Nobody else, and not a charge already paid.</summary>
    public static bool CanPay(string relationshipCode, string status) => (relationshipCode == "GUARANTOR" || relationshipCode == "PAYER") && status == Due;

    /// <summary>What is still unpaid. One currency (the demonstration has only dollars); a paid charge is not part of it.</summary>
    public static decimal BalanceDue(IEnumerable<(decimal Amount, string Status)> lines) => lines.Where(l => l.Status != Paid).Sum(l => l.Amount);

    /// <summary>The reference the simulated payment page would show once its authority confirms: from the charge's public id, never random, so a repeat read is stable.</summary>
    public static string PaymentReference(Guid chargeId) => "PAY-" + chargeId.ToString("N")[..8].ToUpperInvariant();
}
