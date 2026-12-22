using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Family authorized payer gaps (FAM10, docs/campus-family-personas-plan.md). Pure rules: the payer's authority and its end, the states of a payment as the simulated source reports
/// them, safe next steps after a failure, the autopay mandate, reminder categories, payment cases and fixed billing answers. No card or bank field exists and nothing runs or is sent by
/// itself. Starting values are named constants and untuned.
/// </summary>
public static class FamilyPayerRules
{
    public const string Active = "ACTIVE", Ended = "ENDED", Upcoming = "UPCOMING";
    public const string Pending = "PENDING", Succeeded = "SUCCEEDED", Declined = "DECLINED", Reversed = "REVERSED", Applied = "APPLIED";
    public const string Approve = "APPROVE", Decline = "DECLINE";
    public const string PayDue = "PAY_DUE", PayFailed = "PAY_FAILED", PayConfirmed = "PAY_CONFIRMED";

    /// <summary>The largest amount one autopay payment may be limited to. A starting value, untuned.</summary>
    public const decimal MaxAutopayLimit = 10000m;

    public static string State(DateOnly effective, DateOnly expiry, DateOnly today) => expiry < today ? Ended : effective > today ? Upcoming : Active;

    public static string StateLabel(string state) => state switch { Ended => "Ended", Upcoming => "Not started yet", _ => "In force" };

    public static string BasisLabel(string code) => code switch { "LEASE_PAYER_AUTHORIZATION" => "The payer authorization recorded with the lease", _ => code };

    /// <summary>Why the payer's money pages are closed, or null while they are open. The record, payment history, receipts and help stay open.</summary>
    public static string? ClosedReason(DateTime? expiryDate, DateOnly today) =>
        expiryDate is { } d && DateOnly.FromDateTime(d) < today
            ? $"Your payment authority ended on {Day(DateOnly.FromDateTime(d))}, so you can no longer see or pay charges. Your authority record, payment history, receipts and help stay open."
            : null;

    public static string StatusLabel(string status) => status switch
    {
        Pending => "Waiting to be confirmed",
        Succeeded => "Confirmed, not yet on the account",
        Applied => "Applied to the account",
        Declined => "Declined",
        Reversed => "Reversed",
        _ => status,
    };

    /// <summary>The safe next step for a payment, or null when there is nothing to do. Nothing is ever retried for the person.</summary>
    public static string? NextStep(string status, bool chargeStillDue) => status switch
    {
        Pending => "Wait for it to be confirmed. Do not pay again.",
        Declined when chargeStillDue => "Check with your bank or card issuer, then open the payment page again when you are ready. Nothing is retried for you.",
        Declined => "The charge has since been paid, so there is nothing to do.",
        Reversed when chargeStillDue => "The charge is due again. If you did not expect this, open Payment support with the transaction reference.",
        _ => null,
    };

    /// <summary>A transaction reference: TXN- and six characters that cannot be misread.</summary>
    public static string TransactionReference(ReadOnlySpan<byte> random) => "TXN-" + ArrivalRules.PassCode(random)[3..];

    public static IReadOnlyDictionary<string, string[]> CheckAutopay(decimal? limit, DateOnly? endDate, DateOnly today, DateOnly authorityEnds)
    {
        var e = new Dictionary<string, string[]>();
        if (limit is not { } l || l <= 0 || l > MaxAutopayLimit || decimal.Round(l, 2) != l)
            e["limitAmount"] = [$"Enter an amount up to {MaxAutopayLimit.ToString("$#,##0", CultureInfo.InvariantCulture)}."];
        if (endDate is not { } d) e["endDate"] = ["Choose the last day."];
        else if (d < today) e["endDate"] = ["The last day cannot be in the past."];
        else if (d > authorityEnds) e["endDate"] = [$"Choose a day no later than {Day(authorityEnds)}, when your authority ends."];
        return e;
    }

    public static readonly IReadOnlyList<(string Code, string Title, string Explanation)> Reminders =
    [
        (PayDue, "A charge is due", "When a charge of yours is due soon or overdue."),
        (PayFailed, "A payment failed", "When a payment of yours was declined or reversed."),
        (PayConfirmed, "A payment was confirmed", "When a payment of yours is confirmed."),
    ];

    public static IReadOnlyDictionary<string, string[]> CheckReminder(string category, bool? enabled, string? channel)
    {
        var e = new Dictionary<string, string[]>();
        if (Reminders.All(r => r.Code != category)) e["category"] = ["That is not a reminder you can choose about."];
        if (enabled is null) e["enabled"] = ["Say whether to turn this on or off."];
        if (FamilySupporterRules.Channels.All(c => c.Code != channel)) e["channel"] = ["Choose email, text message or app notification."];
        return e;
    }

    public static readonly IReadOnlyList<(string Code, string Label)> CaseTopics =
    [
        ("PAYMENT", "A payment did not go as expected"),
        ("DISPUTE", "I dispute a charge or payment"),
        ("REFUND", "A refund or reversal"),
        ("OTHER", "Something else about paying"),
    ];

    public static string CaseTopicLabel(string code) => CaseTopics.FirstOrDefault(t => t.Code == code).Label ?? code;

    public static bool NeedsTransaction(string? topicCode) => topicCode is "DISPUTE" or "REFUND";

    /// <summary>The reference, when given, must be one of the person's own.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckCase(string? topicCode, string? message, string? transaction, IReadOnlyCollection<string> ownTransactions)
    {
        var e = new Dictionary<string, string[]>();
        if (CaseTopics.All(t => t.Code != topicCode)) e["topicCode"] = ["Choose what it is about."];
        // The same message rules as every family case: length, no control characters and no card or identity number.
        if (FamilySupporterRules.CheckCase("OTHER", message).TryGetValue("message", out var problem)) e["message"] = problem;
        if (string.IsNullOrEmpty(transaction))
        {
            if (NeedsTransaction(topicCode)) e["transactionReference"] = ["Choose the payment this is about."];
        }
        else if (!ownTransactions.Contains(transaction)) e["transactionReference"] = ["That is not one of your payments."];
        return e;
    }

    public sealed record Answer(string Code, string Question, string Text, string Basis);

    /// <summary>Fixed questions with fixed wording, each citing what it rests on. There is no open question box and nothing is generated.</summary>
    public static IReadOnlyList<Answer> Answers(decimal balance, IReadOnlyList<string> chargeCodes, DateOnly? authorityEnds) =>
    [
        .. chargeCodes.Distinct().Select(c => new Answer("CHARGE_" + c, $"What is the {FamilyMoneyRules.ChargeTitle(c).ToLowerInvariant()}?", FamilyMoneyRules.ChargeExplanation(c), "The line on your statement")),
        new("BALANCE", "How much is left to pay?", balance == 0 ? "Nothing is waiting to be paid." : $"{balance.ToString("$#,##0.00", CultureInfo.InvariantCulture)} across the charges you may pay.", "Your charges as of now"),
        new("AUTHORITY", "How long may I pay for?", authorityEnds is { } d ? $"Your authority ends after {Day(d)}." : "No end date is recorded. Ask the property team.", "Your payment authority"),
        new("DECLINED", "What if a payment is declined?", "The charge stays due and nothing is retried for you. Check with your bank or card issuer, then pay again when you are ready.", "How payment works here"),
        new("REFUND", "Can I get money back here?", "No. A refund or reversal is decided by the system that owns the payment. Open Payment support with the transaction reference and its status will be shown here.", "How payment works here"),
    ];

    /// <summary>One would-be reminder. It names the charge, never an amount.</summary>
    public static string ReminderText(string category, string chargeCode, bool overdue = false)
    {
        var title = FamilyMoneyRules.ChargeTitle(chargeCode).ToLowerInvariant();
        return category switch
        {
            PayDue => $"Your {title} charge is {(overdue ? "overdue" : "due soon")}.",
            PayFailed => $"A payment for your {title} charge did not go through.",
            _ => $"A payment for your {title} charge was confirmed.",
        };
    }

    public static string Day(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}
