namespace CampusInsights.Api.Domain;

/// <summary>Starting values for community life (Campus Living CL10b): events, announcements, the board, clubs, the packing list and bill split. Untuned; listed in docs/kpi-fixtures.md section 44d.</summary>
public static class CommunityLifeParameters
{
    public const int MaxUpcomingRsvps = 6, MaxDietTags = 4, MaxOpenPosts = 3, MaxTitle = 60, MaxBody = 200, ReportsToHold = 2, MaxClubs = 5, EarlierDays = 30, EventWindowDays = 60, EventLookbackDays = 7, MaxBillAgeDays = 60;
    public const decimal MaxBillAmount = 2000m;
}

public sealed record LifeOption(string Code, string Label);
public sealed record PackingItem(string Code, string Label, string Group);

/// <summary>A payment that settles balances: from one member to another, in cents. Positions are the member order.</summary>
public sealed record Transfer(int From, int To, long Cents);

/// <summary>
/// Community life (plan CL10b), pure. Events carry dietary tags that only the resident and the host see as counts; the board is moderated (a post is pending until the property team
/// approves it, and two reports hold it); clubs are joined and left freely up to a limit; the packing list is a claim on a fixed catalogue; bill split is shares only, worked out in cents
/// so the shares always add to the bill, and it never moves money.
/// </summary>
public static class CommunityLifeRules
{
    public static readonly IReadOnlyList<LifeOption> EventKinds = [new("SOCIAL", "Social"), new("STUDY", "Study"), new("WELLNESS", "Wellness"), new("CULTURE", "Culture"), new("FOOD", "Food")];

    public static readonly IReadOnlyList<LifeOption> Diets =
    [
        new("VEGETARIAN", "Vegetarian"), new("VEGAN", "Vegan"), new("HALAL", "Halal"), new("KOSHER", "Kosher"), new("GLUTEN_FREE", "Gluten free"), new("NUT_FREE", "Nut free"), new("DAIRY_FREE", "Dairy free"),
    ];

    public static readonly IReadOnlyList<LifeOption> AnnouncementCategories =
        [new("NOTICE", "Notice"), new("MAINTENANCE", "Maintenance"), new("SAFETY", "Safety"), new("EVENT", "Event"), new("COMMUNITY", "Community")];

    public static readonly IReadOnlyList<LifeOption> BoardCategories =
        [new("LOST", "Lost"), new("FOUND", "Found"), new("SWAP", "Swap"), new("ASK", "Ask a neighbour"), new("FREE", "Free to a good home")];

    public static readonly IReadOnlyList<LifeOption> ReportReasons = [new("OFFENSIVE", "Offensive"), new("SPAM", "Spam"), new("PERSONAL", "Shares personal details"), new("OTHER", "Something else")];

    public static readonly IReadOnlyList<LifeOption> BillKinds =
        [new("INTERNET", "Internet"), new("ELECTRIC", "Electricity"), new("WATER", "Water"), new("GROCERIES", "Groceries"), new("CLEANING", "Cleaning supplies"), new("OTHER", "Something else")];

    public static readonly IReadOnlyList<PackingItem> Packing =
    [
        new("KETTLE", "Kettle", "Kitchen"), new("TOASTER", "Toaster", "Kitchen"), new("MICROWAVE", "Microwave", "Kitchen"), new("DISH_RACK", "Dish rack", "Kitchen"),
        new("VACUUM", "Vacuum cleaner", "Cleaning"), new("MOP", "Mop and bucket", "Cleaning"), new("BIN_BAGS", "Bin bags and cleaning spray", "Cleaning"),
        new("TV", "Television", "Living room"), new("LAMP", "Floor lamp", "Living room"), new("POWER_STRIP", "Extension lead", "Living room"), new("FAN", "Fan", "Living room"), new("TOILET_PAPER", "First toilet paper and soap", "Bathroom"),
    ];

    public const string EventNote = "Dietary needs you add are shared with the host so the food is right. They are never shown to other residents.";
    public const string BoardNote = "Posts are checked by the property team before they appear. Keep them short and plain: no addresses, phone numbers or links. Neighbours are shown as \"A neighbour\".";
    public const string BillNote = "These figures only help you keep track. Nothing is collected or paid here, nothing is owed in law and the property is not involved.";
    public const string PackingNote = "Claim what you will bring so you do not end up with three kettles. You can only release your own claim.";

    // ---- Events -------------------------------------------------------------------------------------------------

    public static LifeOption? Kind(string code) => EventKinds.FirstOrDefault(k => k.Code == code);

    public static (string Field, string Message)? CheckDiet(IReadOnlyList<string>? diet)
    {
        var list = diet ?? [];
        if (list.Count > CommunityLifeParameters.MaxDietTags) return ("diet", $"Pick at most {CommunityLifeParameters.MaxDietTags} dietary needs.");
        if (list.Distinct().Count() != list.Count || list.Any(d => Diets.All(o => o.Code != d))) return ("diet", "Pick dietary needs from the list, each once.");
        return null;
    }

    /// <summary>Places left, or null when there is no limit.</summary>
    public static int? SpotsLeft(int? capacity, int going) => capacity is null ? null : Math.Max(0, capacity.Value - going);

    /// <summary>PAST, GOING (you have a place), FULL or OPEN.</summary>
    public static string EventStatus(DateOnly date, DateOnly today, int? capacity, int going, bool mine) =>
        date < today ? "PAST" : mine ? "GOING" : SpotsLeft(capacity, going) == 0 ? "FULL" : "OPEN";

    public static IReadOnlyList<string> SplitCodes(string? codes, IReadOnlyList<LifeOption> allowed) =>
        (codes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(c => allowed.Any(o => o.Code == c)).ToList();

    // ---- Announcements ------------------------------------------------------------------------------------------

    public static bool IsEarlier(DateOnly posted, DateOnly today, bool pinned) => !pinned && today.DayNumber - posted.DayNumber > CommunityLifeParameters.EarlierDays;

    // ---- Board --------------------------------------------------------------------------------------------------

    public static (string Field, string Message)? CheckPost(string? category, string? title, string? body)
    {
        if (BoardCategories.All(c => c.Code != category)) return ("category", "Pick what kind of post it is.");
        var t = title?.Trim() ?? "";
        if (t.Length < 3) return ("title", "Give your post a title of at least 3 characters.");
        if (t.Length > CommunityLifeParameters.MaxTitle) return ("title", $"Keep the title to {CommunityLifeParameters.MaxTitle} characters.");
        var b = body?.Trim() ?? "";
        if (b.Length < 5) return ("body", "Say a little more, at least 5 characters.");
        if (b.Length > CommunityLifeParameters.MaxBody) return ("body", $"Keep it to {CommunityLifeParameters.MaxBody} characters.");
        if (!RequestRules.PlainText(t) || !RequestRules.PlainText(b) || b.Any(char.IsDigit) && DigitRun(b) >= 7) return ("body", "Use plain words: no web or email addresses and no phone numbers.");
        return null;
    }

    private static int DigitRun(string s)
    {
        int best = 0, run = 0;
        foreach (var ch in s) { run = char.IsDigit(ch) || (run > 0 && (ch is ' ' or '-' or '(' or ')')) ? run + (char.IsDigit(ch) ? 1 : 0) : 0; best = Math.Max(best, run); }
        return best;
    }

    /// <summary>Others see only published and closed posts; the author also sees their own pending or held post.</summary>
    public static bool BoardVisible(string state, bool mine) => state is "PUBLISHED" or "RESOLVED" || mine;

    public static bool CanResolve(string state, bool mine) => mine && state == "PUBLISHED";

    public static bool CanReport(string state, bool mine, bool alreadyReported) => !mine && !alreadyReported && state == "PUBLISHED";

    /// <summary>A published post with enough reports is held out of view until the property team looks at it.</summary>
    public static string StateAfterReport(string state, int reports) => state == "PUBLISHED" && reports >= CommunityLifeParameters.ReportsToHold ? "HELD" : state;

    public static string StateLabel(string state) => state switch
    {
        "PENDING" => "Waiting for the property team", "HELD" => "Under review", "RESOLVED" => "Closed", _ => "Published",
    };

    // ---- Clubs --------------------------------------------------------------------------------------------------

    public static bool CanJoinClub(int joined) => joined < CommunityLifeParameters.MaxClubs;

    // ---- Packing ------------------------------------------------------------------------------------------------

    public static PackingItem? FindItem(string code) => Packing.FirstOrDefault(i => i.Code == code);

    // ---- Bills --------------------------------------------------------------------------------------------------

    public static (string Field, string Message)? CheckBill(string? kind, decimal amount, DateOnly date, DateOnly today)
    {
        if (BillKinds.All(k => k.Code != kind)) return ("kind", "Pick what the bill was for.");
        if (amount <= 0 || amount != decimal.Round(amount, 2)) return ("amount", "Enter an amount above zero, in dollars and cents.");
        if (amount > CommunityLifeParameters.MaxBillAmount) return ("amount", $"Keep a single bill to {CommunityLifeParameters.MaxBillAmount:0} or less.");
        if (date > today) return ("date", "The bill cannot be dated in the future.");
        if (today.DayNumber - date.DayNumber > CommunityLifeParameters.MaxBillAgeDays) return ("date", $"Add bills from the last {CommunityLifeParameters.MaxBillAgeDays} days.");
        return null;
    }

    public static long ToCents(decimal amount) => (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Equal shares of one bill in cents. The cents that do not divide evenly go one each to the first members after <paramref name="turn"/>, so over several bills nobody always pays the extra cent.
    /// The shares always add up to the total.
    /// </summary>
    public static long[] Shares(long totalCents, int members, int turn)
    {
        if (members <= 0) return [];
        var shares = Enumerable.Repeat(totalCents / members, members).ToArray();
        var extra = (int)(totalCents % members);
        for (var i = 0; i < extra; i++) shares[((turn + i) % members + members) % members]++;
        return shares;
    }

    /// <summary>Net per member: what they paid less what they owe in shares. Positive is owed to them. Sums to zero.</summary>
    public static long[] Balances(IReadOnlyList<(int PaidBy, long Cents)> bills, int members)
    {
        var net = new long[members];
        for (var b = 0; b < bills.Count; b++)
        {
            var (payer, cents) = bills[b];
            if (payer < 0 || payer >= members) continue;
            net[payer] += cents;
            var shares = Shares(cents, members, b);
            for (var i = 0; i < members; i++) net[i] -= shares[i];
        }
        return net;
    }

    /// <summary>A short list of payments that would settle everything: the largest debt to the largest credit, repeatedly. Ties go to the earlier member.</summary>
    public static IReadOnlyList<Transfer> Settle(IReadOnlyList<long> net)
    {
        var left = net.ToArray();
        var result = new List<Transfer>();
        while (true)
        {
            var debtor = Enumerable.Range(0, left.Length).Where(i => left[i] < 0).OrderBy(i => left[i]).ThenBy(i => i).Cast<int?>().FirstOrDefault();
            var creditor = Enumerable.Range(0, left.Length).Where(i => left[i] > 0).OrderByDescending(i => left[i]).ThenBy(i => i).Cast<int?>().FirstOrDefault();
            if (debtor is null || creditor is null) break;
            var cents = Math.Min(-left[debtor.Value], left[creditor.Value]);
            result.Add(new Transfer(debtor.Value, creditor.Value, cents));
            left[debtor.Value] += cents;
            left[creditor.Value] -= cents;
        }
        return result;
    }
}
