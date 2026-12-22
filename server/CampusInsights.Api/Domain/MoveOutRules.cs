namespace CampusInsights.Api.Domain;

/// <summary>Starting values for move-out (Campus Living CL12). Untuned; listed in docs/kpi-fixtures.md section 44f.</summary>
public static class MoveOutParameters
{
    /// <summary>The last days of the lease, ending on its last day, on which an inspection or key return can be booked.</summary>
    public const int BookingDays = 7;
    public const int BookingsPerTime = 3;
    public const int MaxForwardingLine = 120;
    public const int MaxForwardingCity = 60;
}

public static class MoveOutKinds
{
    public const string Inspection = "INSPECTION", Keys = "KEYS";
}

/// <summary>One thing to leave right, with the standard it is checked against and the estimated charge when it is not met.</summary>
public sealed record MoveOutAuditItem(string Code, string Label, string Standard, decimal Estimate);

public sealed record MoveOutBillItem(string Code, string Label, string Why);

/// <summary>The money on the deposit, worked out from the lines. An amount the resident has not agreed to is on hold, never taken as agreed.</summary>
public sealed record DepositFigures(decimal Held, decimal Agreed, decimal OnHold, decimal ToReturn);

/// <summary>
/// Move-out (plan CL12), pure. The self-audit and final-bill lists are data with codes; the estimates are what a charge might be, not a quote. Silence and a dispute both keep a
/// deduction on hold. Nothing here moves money.
/// </summary>
public static class MoveOutRules
{
    public static readonly IReadOnlyList<MoveOutAuditItem> Audit =
    [
        new("audit-kitchen", "Kitchen", "Counters, hob, oven and sink wiped; fridge and cupboards empty.", 85m),
        new("audit-bathroom", "Bathroom", "Toilet, shower and basin clean, with no hair in the drain.", 60m),
        new("audit-floors", "Floors and carpet", "Swept and vacuumed; spills and stains treated.", 60m),
        new("audit-walls", "Walls", "Adhesive hooks and tape removed; marks wiped. Report holes before you leave.", 40m),
        new("audit-windows", "Windows and blinds", "Windows closed and locked; blinds whole and raised.", 35m),
        new("audit-lights", "Lights and outlets", "Every bulb works and no cover is missing.", 15m),
        new("audit-appliances", "Appliances", "Switched off or left as the building asks; microwave and dishwasher empty.", 25m),
        new("audit-furniture", "Furniture", "Every piece that came with the room is back in place.", 75m),
        new("audit-belongings", "Your belongings", "Nothing left in closets, drawers or under the bed.", 50m),
        new("audit-trash", "Trash and recycling", "Bagged and taken to the bins, not left in the hall.", 40m),
    ];

    public static readonly IReadOnlyList<MoveOutBillItem> Bills =
    [
        new("bill-electricity", "Electricity", "Close the account for your lease end date, so it stays on while you are there and the next crew has power."),
        new("bill-internet", "Internet", "Cancel or move your plan and return any hired router."),
        new("bill-insurance", "Renter insurance", "Move the policy to your new home or end it on your lease end date."),
        new("bill-mail", "Post and parcels", "Change your address with the post office and your regular senders."),
        new("bill-subscriptions", "Subscriptions", "Update anything delivered to this address."),
    ];

    public static bool KnownCheck(string code) => Audit.Any(a => a.Code == code) || Bills.Any(b => b.Code == code);

    public static bool IsKind(string? kind) => kind is MoveOutKinds.Inspection or MoveOutKinds.Keys;

    public static readonly IReadOnlyList<int> Times = [9 * 60, 11 * 60, 13 * 60, 15 * 60];

    /// <summary>The days on offer: the last <see cref="MoveOutParameters.BookingDays"/> days of the lease, never today or earlier.</summary>
    public static IReadOnlyList<DateOnly> Dates(DateOnly leaseEnd, DateOnly today) =>
        Enumerable.Range(0, MoveOutParameters.BookingDays).Select(i => leaseEnd.AddDays(i - MoveOutParameters.BookingDays + 1)).Where(d => d > today).ToList();

    public static DepositFigures Figures(decimal held, IEnumerable<(decimal Amount, string Status)> lines)
    {
        var list = lines.ToList();
        var agreed = list.Where(l => l.Status == "ACKNOWLEDGED").Sum(l => l.Amount);
        // A withdrawn charge is not owed; anything else not agreed to (open, seen, disputed, declined or expired) is held.
        var onHold = list.Where(l => l.Status is not ("ACKNOWLEDGED" or "WITHDRAWN")).Sum(l => l.Amount);
        return new DepositFigures(held, agreed, onHold, Math.Max(0m, held - agreed - onHold));
    }

    /// <summary>The field and message of the first problem with a forwarding address, or null.</summary>
    public static (string Field, string Message)? CheckForwarding(string? line, string? city, string? state, string? zip)
    {
        static bool Plain(string? s, int max) => s is { Length: >= 2 } && s.Length <= max && !s.Any(char.IsControl);
        if (!Plain(line, MoveOutParameters.MaxForwardingLine)) return ("line", "Give a street address.");
        if (!Plain(city, MoveOutParameters.MaxForwardingCity)) return ("city", "Give a town or city.");
        if (state is not { Length: 2 } || !state.All(char.IsAsciiLetter)) return ("state", "Use the two-letter state code.");
        if (zip is not { Length: 5 } || !zip.All(char.IsAsciiDigit)) return ("zip", "Use a five-digit ZIP code.");
        return null;
    }
}
