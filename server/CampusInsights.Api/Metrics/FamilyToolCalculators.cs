using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// The arithmetic and words of Campus Family's money and document tools (docs/tool-expansion-plan.md, TA3). Pure; every row is one the relationship's own pages show. Nothing is paid,
/// signed or sent, a missing value is Unavailable and no tool says what a guarantor owes.
/// </summary>
public static partial class ToolCalculators
{
    /// <summary>The starting day of "Due by a date". Untuned.</summary>
    public const int FamilyDueByDays = 14;

    private static IEnumerable<FamilyChargeData> OpenCharges(FamilyChargesData c) => c.Charges.Where(x => x.State != FamilyMoneyRules.Paid).OrderBy(x => x.DueDate);

    private static string ChargeLine(FamilyChargeData c) => $"- {c.Title}: {Money(c.Amount)}, due {Day(c.DueDate)}{(c.State == FamilyMoneyRules.Overdue ? " (overdue)" : "")}";

    public static ToolResultData FamilyDueBy(DateOnly today, FamilyChargesData charges, DateOnly? by)
    {
        var day = by ?? today.AddDays(FamilyDueByDays);
        var due = OpenCharges(charges).Where(c => c.DueDate <= day).ToList();
        return Living("family-due-by",
        [
            Fact("total", $"Due by {Day(day)}", "CURRENCY", due.Sum(c => c.Amount)),
            Fact("overdue", "Of it overdue", "CURRENCY", due.Where(c => c.State == FamilyMoneyRules.Overdue).Sum(c => c.Amount)),
            Fact("count", "Charges", "COUNT", due.Count),
        ], due.Select(ChargeLine).ToList(), "The charges your relationship can see that are not paid.", due.Count == 0 ? "Nothing falls due by then." : null);
    }

    public static ToolResultData FamilyAmountCovers(FamilyChargesData charges, decimal? amount)
    {
        const string basis = "Open charges taken in due date order, each in full or not at all. Each charge is paid on its own; part payments are not offered.";
        var open = OpenCharges(charges).ToList();
        if (amount is not { } have) return Living("family-amount-covers", [Fact("open", "Open charges", "CURRENCY", open.Sum(c => c.Amount))], [], basis, "Type an amount.");
        var left = have;
        var covered = new List<FamilyChargeData>();
        foreach (var c in open)
        {
            if (c.Amount > left) break;
            left -= c.Amount;
            covered.Add(c);
        }
        var next = open.Skip(covered.Count).FirstOrDefault();
        return Living("family-amount-covers",
        [
            Fact("covered", "Charges covered", "COUNT", covered.Count),
            Fact("left", "Left over", "CURRENCY", left),
            Fact("short", "Still needed for the next", "CURRENCY", next is null ? 0m : next.Amount - left),
        ], covered.Select(ChargeLine).ToList(), basis, open.Count == 0 ? "No charge is open." : covered.Count == 0 ? "It does not cover the earliest charge." : null);
    }

    public static ToolResultData FamilyAutopayCheck(DateOnly today, FamilyAutopayViewData autopay, FamilyChargesData charges)
    {
        const string basis = "Your recorded choice against the charges and authority on file. Nothing is charged by itself in this demonstration.";
        var open = OpenCharges(charges).ToList();
        var m = autopay.Mandate;
        var over = m is null ? [] : open.Where(c => c.Amount > m.LimitAmount).ToList();
        var after = m is null ? [] : open.Where(c => c.DueDate > m.EndDate).ToList();
        List<string> working = [.. over.Select(c => $"Above the limit: {c.Title}, {Money(c.Amount)}."), .. after.Select(c => $"Due after autopay ends: {c.Title}, {Day(c.DueDate)}.")];
        if (autopay.AuthorityEnds is { } ends) working.Add($"Your authority ends {Day(ends)}.");
        return Living("family-autopay-check",
        [
            Fact("limit", "Autopay limit", "CURRENCY", m?.LimitAmount),
            Fact("over", "Open charges above it", "COUNT", m is null ? null : over.Count),
            Fact("authority", "Days of authority left", "DAYS", autopay.AuthorityEnds is { } e ? Math.Max(0, e.DayNumber - today.DayNumber) : null),
        ], working, basis, m is null ? "No autopay is set." : m.Lapsed ? "Your autopay has lapsed." : over.Count + after.Count == 0 ? "Every open charge is within your limit and end date." : null);
    }

    public static ToolResultData FamilyYearPaid(DateOnly today, FamilyChargesData charges)
    {
        var paid = charges.Charges.Where(c => c.PaidAtUtc is { } at && at.Year == today.Year).OrderBy(c => c.PaidAtUtc).ToList();
        var lines = paid.Select(c => $"- {c.Title}: {Money(c.Amount)}, paid {Day(DateOnly.FromDateTime(c.PaidAtUtc!.Value))}").ToList();
        return Living("family-year-paid",
        [
            Fact("total", $"Paid in {today.Year}", "CURRENCY", paid.Sum(c => c.Amount)),
            Fact("count", "Charges", "COUNT", paid.Count),
        ], lines, "Charges marked paid this calendar year. It is not a tax statement.", paid.Count == 0 ? "Nothing is marked paid this year." : null,
            paid.Count == 0 ? null : Lines([$"Paid in {today.Year}: {Money(paid.Sum(c => c.Amount))}"], lines));
    }

    private static string PaymentText(FamilyPaymentData p) =>
        $"{p.TransactionReference}: {p.ChargeTitle}, {Money(p.Amount)}, {p.StatusLabel}, {Day(DateOnly.FromDateTime(p.CreatedAtUtc))}{(p.ReceiptReference is null ? "" : $", receipt {p.ReceiptReference}")}";

    public static ToolResultData FamilyPaymentFinder(FamilyPaymentsData payments, string? find)
    {
        var text = find?.Trim();
        var found = string.IsNullOrEmpty(text) ? [] : payments.Payments.Where(p =>
            new[] { p.TransactionReference, p.ReceiptReference, p.StatementReference, p.ChargeTitle, p.StatusLabel, p.Amount.ToString("0.00", CultureInfo.InvariantCulture) }
                .Any(v => v?.Contains(text, StringComparison.OrdinalIgnoreCase) == true)).ToList();
        return Living("family-payment-finder", [Fact("found", "Found", "COUNT", string.IsNullOrEmpty(text) ? null : found.Count)],
            found.Select(PaymentText).ToList(), "Your own payments only.",
            string.IsNullOrEmpty(text) ? "Type a reference, charge or amount." : found.Count == 0 ? "No payment of yours matches." : null);
    }

    public static ToolResultData FamilyAuthorityRunway(DateOnly today, FamilyPayerAuthorityData authority, FamilyChargesData? charges)
    {
        var r = authority.Record;
        var after = r is null || charges is null ? [] : OpenCharges(charges).Where(c => c.DueDate > r.ExpiryDate).ToList();
        return Living("family-authority-runway",
        [
            Fact("days", "Days left", "DAYS", r is null ? null : Math.Max(0, r.ExpiryDate.DayNumber - today.DayNumber)),
            Fact("open", "Open charges", "COUNT", charges is null ? null : OpenCharges(charges).Count()),
            Fact("after", "Due after it ends", "COUNT", r is null || charges is null ? null : after.Count),
        ], after.Select(ChargeLine).ToList(), "Your authority record and the charges you can see.",
            r is null ? "No payment authority is recorded for you." : r.ExpiryDate < today ? $"Your authority ended on {Day(r.ExpiryDate)}." : $"Your authority runs to {Day(r.ExpiryDate)}, {Away(r.ExpiryDate, today)}.");
    }

    public static ToolResultData FamilyDisputeDraft(FamilyPaymentsData payments, string? wanted)
    {
        var (picked, chooser) = Choose("payment", "Payment", payments.Payments, p => p.TransactionReference, p => $"{p.ChargeTitle}, {Money(p.Amount)} ({p.TransactionReference})", wanted);
        return Living("family-dispute-draft", [], [], "A starting note. Say what you think is wrong before you send it from Payment support.",
            picked is null ? "You have no payment to write about." : null,
            picked is null ? null : Lines([$"I would like this payment looked at: {PaymentText(picked)}.", "What I think is wrong: ", "What I would like to happen: "]), chooser);
    }

    /// <summary>Monday to Friday after today, up to and including the day. Holidays are not known.</summary>
    public static int WorkingDaysUntil(DateOnly today, DateOnly due)
    {
        var count = 0;
        for (var d = today.AddDays(1); d <= due; d = d.AddDays(1))
            if (d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) count++;
        return count;
    }

    public static ToolResultData FamilyDoBy(DateOnly today, FamilyTasksData tasks)
    {
        var open = tasks.Tasks.Where(t => t.State != FamilyTaskRules.Done).OrderBy(t => t.DueDate).ToList();
        var rows = open.Select(t => new ToolTableRowData(t.Code, $"{t.Title}, {Day(t.DueDate)}", "DAYS", [WorkingDaysUntil(today, t.DueDate)])).ToList();
        return Living("family-do-by",
        [
            Fact("open", "Open tasks", "COUNT", open.Count),
            Fact("overdue", "Overdue", "COUNT", open.Count(t => t.State == FamilyTaskRules.Overdue)),
        ], open.Select(t => $"{t.Title}: due {Day(t.DueDate)}, {Away(t.DueDate, today)}.").ToList(), "Working days are Monday to Friday; holidays are not counted.",
            open.Count == 0 ? "No task is open." : null, table: rows.Count == 0 ? null : new ToolTableData("Working days left", ["Days"], rows));
    }

    public static ToolResultData FamilyInsuranceCover(FamilyTasksData tasks, FamilyGuarantyData guaranty)
    {
        const string basis = "The expiry on file against the end of your guaranty record. The lease itself decides what cover is needed.";
        var expiry = tasks.Documents.FirstOrDefault(d => d.Code == FamilyTaskRules.InsuranceProof)?.ExpiryDate;
        var end = guaranty.Record?.EndDate;
        var gap = expiry is { } x && end is { } e ? Math.Max(0, e.DayNumber - x.DayNumber) : (int?)null;
        List<string> working = [];
        if (expiry is { } p) working.Add($"Policy on file ends {Day(p)}.");
        if (end is { } g) working.Add($"Your guaranty record ends {Day(g)}.");
        return Living("family-insurance-cover", [Fact("gap", "Days not covered", "DAYS", gap)], working, basis,
            expiry is null ? "No proof of insurance with an end date is on file." : end is null ? "No matched guaranty record gives an end date."
            : gap == 0 ? "The policy on file runs to the end of the guaranty record." : "The policy on file ends before the guaranty record does.");
    }

    private static string Limit(decimal? limit) => limit is { } l ? Money(l) : "no stated limit";

    public static ToolResultData FamilyObligationChanges(FamilyGuarantyData guaranty)
    {
        const string basis = "The dated records from the simulated source. A plain summary, not legal advice.";
        var now = guaranty.Changes.FirstOrDefault(c => c.Current);
        var before = now is null ? null : guaranty.Changes.Where(c => c.Version < now.Version).OrderByDescending(c => c.Version).FirstOrDefault();
        if (now is null || before is null)
            return Living("family-obligation-changes", [], [], basis, now is null ? "No matched record is shown to you." : "There is only one record, so nothing has changed.");
        List<string> changes = [];
        if (before.LimitAmount != now.LimitAmount) changes.Add($"Limit: {Limit(before.LimitAmount)} before, {Limit(now.LimitAmount)} now.");
        if (before.CoveredLabel != now.CoveredLabel) changes.Add($"Covers: {before.CoveredLabel} before, {now.CoveredLabel} now.");
        if (before.EffectiveDate != now.EffectiveDate) changes.Add($"Starts: {Day(before.EffectiveDate)} before, {Day(now.EffectiveDate)} now.");
        if (before.EndDate != now.EndDate) changes.Add($"Ends: {Day(before.EndDate)} before, {Day(now.EndDate)} now.");
        return Living("family-obligation-changes", [Fact("changed", "Terms changed", "COUNT", changes.Count)], changes, basis,
            changes.Count == 0 ? "A new record was made with the same terms." : $"{now.KindLabel} recorded {Day(DateOnly.FromDateTime(now.RecordedUtc))}.");
    }

    public static ToolResultData FamilyLimitCharges(FamilyGuarantyData guaranty, FamilyChargesData charges)
    {
        var open = OpenCharges(charges).ToList();
        return Living("family-limit-charges",
        [
            Fact("limit", "Recorded limit", "CURRENCY", guaranty.Record?.LimitAmount),
            Fact("open", "Your open charges", "CURRENCY", open.Sum(c => c.Amount)),
        ], open.Select(ChargeLine).ToList(), "Two figures side by side. It is not a statement of liability: what the guaranty covers is decided by its own words.",
            guaranty.Record is null ? "No matched guaranty record is shown to you." : null);
    }

    public static ToolResultData FamilyReceiptPack(FamilyTasksData tasks, FamilyChargesData charges)
    {
        List<string> lines = [];
        foreach (var d in tasks.Documents)
        {
            if (d.Status == FamilyTaskRules.Signed && d.ReferenceCode is { } r) lines.Add($"- {d.Title}: signed, reference {r}");
            if (d.ReceiptCode is { } receipt) lines.Add($"- {d.Title}: given, receipt {receipt}");
        }
        lines.AddRange(charges.Charges.Where(c => c.ConfirmationReference is not null).Select(c => $"- {c.Title}: {Money(c.Amount)} paid, reference {c.ConfirmationReference}"));
        return Living("family-receipt-pack", [Fact("count", "References", "COUNT", lines.Count)], [], "References only; no document or card detail is held.",
            lines.Count == 0 ? "There is no receipt yet." : null, lines.Count == 0 ? null : Lines([$"Campus Family receipts, {tasks.PropertyName}"], lines));
    }
}
