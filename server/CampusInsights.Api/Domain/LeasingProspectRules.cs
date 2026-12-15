using System.Security.Cryptography;
using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Leasing prospect rules (LSG5), pure. A prospect is a signed-in person who has verified an email address; verification, saved choices, the application hand-off and the Campus Living
/// invitation all hang off that. The code is shown on screen as a simulated message and nothing is sent. The application system is simulated: its status changes only when it "reports", and a
/// lease report is the only thing that issues an invitation. Limits are untuned starting values (docs/kpi-fixtures.md section 59).
/// </summary>
public static class LeasingProspectRules
{
    public const string Email = "EMAIL";
    public const string Phone = "PHONE";
    public static readonly IReadOnlyList<string> Channels = [Email, Phone];

    /// <summary>A code stays good for this long (untuned).</summary>
    public static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(15);
    /// <summary>Wrong tries allowed per code (untuned).</summary>
    public const int MaxAttempts = 5;
    /// <summary>Codes asked for per channel in 24 hours (untuned).</summary>
    public const int StartsPerDay = 5;
    /// <summary>Places a prospect may save (untuned).</summary>
    public const int MaxSaved = 5;

    public const string HandedOff = "HANDED_OFF";
    public const string InReview = "IN_REVIEW";
    public const string LeaseSigned = "LEASE_SIGNED";
    public const string Withdrawn = "WITHDRAWN";
    public static readonly IReadOnlyList<string> Statuses = [HandedOff, InReview, LeaseSigned, Withdrawn];
    /// <summary>What the simulated application system can report.</summary>
    public static readonly IReadOnlyList<string> Reports = [InReview, LeaseSigned, Withdrawn];

    public const string DirectSource = "DIRECT";

    public static bool IsChannel(string? c) => c is not null && Channels.Contains(c);

    public static string NewCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);

    public static bool LooksLikeCode(string? code) => code is { Length: 6 } && code.All(char.IsAsciiDigit);

    /// <summary>The stored form of a code: a hash tied to the person, so a stored value is no use to anyone else and the code itself is never kept.</summary>
    public static byte[] HashCode(string code, Guid person, string channel) => SHA256.HashData(Encoding.UTF8.GetBytes($"{person:N}|{channel}|{code}"));

    public static string MaskPhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length < 3 ? "***" : "***" + digits[^2..];
    }

    public static string SimulatedMessage(string channel, string maskedTarget, string code) =>
        channel == Email ? $"Simulated email to {maskedTarget}: your Campus Leasing code is {code}. It works for 15 minutes. Nothing was sent."
                         : $"Simulated text to {maskedTarget}: your Campus Leasing code is {code}. It works for 15 minutes. Nothing was sent.";

    public static IReadOnlyDictionary<string, string[]> CheckStart(string? channel, string? phone)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsChannel(channel)) errors["channel"] = ["Choose email or phone."];
        else if (channel == Phone && !LeasingLeadRules.LooksLikePhone(phone)) errors["phone"] = ["Enter a phone number with seven to fifteen digits."];
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> CheckConfirm(string? channel, string? code)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsChannel(channel)) errors["channel"] = ["Choose email or phone."];
        if (!LooksLikeCode(code)) errors["code"] = ["Enter the six digits from the message."];
        return errors;
    }

    /// <summary>Contact choices are saved with consent at the current wording. A phone number is needed only when phone is the choice.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckContact(string? followUp, string? phone, bool consent, string? consentVersion)
    {
        var errors = new Dictionary<string, string[]>();
        if (followUp is null || !LeasingLeadRules.FollowUps.Contains(followUp)) errors["followUp"] = ["Choose how you would like us to follow up, or choose not to be contacted."];
        else if (followUp == Phone && !LeasingLeadRules.LooksLikePhone(phone)) errors["phone"] = ["Enter a phone number we can call, or choose email."];
        if (!string.IsNullOrWhiteSpace(phone) && !LeasingLeadRules.LooksLikePhone(phone) && !errors.ContainsKey("phone")) errors["phone"] = ["Enter a phone number with seven to fifteen digits, or leave it empty."];
        if (!consent) errors["consent"] = ["Tick the box to say we may use your details to reply."];
        else if (consentVersion != LeasingLeadRules.ConsentVersion) errors["consent"] = ["The consent wording changed. Reload the page and read it again."];
        return errors;
    }

    public static bool IsOpen(string status) => status is HandedOff or InReview;

    /// <summary>The application system can move an open application forward or close it; nothing leaves a closed state.</summary>
    public static bool CanReport(string from, string to) => from switch
    {
        HandedOff => to is InReview or LeaseSigned or Withdrawn,
        InReview => to is LeaseSigned or Withdrawn,
        _ => false,
    };

    /// <summary>Where the prospect first came from: the oldest lead made with the same email, else a direct sign-in. Kept as a code.</summary>
    public static string Attribution(IEnumerable<(string Source, DateTime At)> leads)
    {
        var first = leads.OrderBy(l => l.At).Select(l => l.Source).FirstOrDefault();
        return string.IsNullOrEmpty(first) ? DirectSource : first;
    }

    public static string SourceLabel(string code) => code switch
    {
        "PUBLIC_SITE" => "The Campus Leasing public pages",
        DirectSource => "You signed in directly",
        _ => "Another page",
    };

    public static string Reference(Guid id) => "SIM-APP-" + id.ToString("N")[..8].ToUpperInvariant();
    public static string InvitationCode(Guid id) => "LIV-" + id.ToString("N")[..8].ToUpperInvariant();

    public static string StatusLabel(string status) => status switch
    {
        HandedOff => "Handed off",
        InReview => "In review",
        LeaseSigned => "Lease signed",
        Withdrawn => "Withdrawn",
        _ => status,
    };

    public static string StatusNote(string status) => status switch
    {
        HandedOff => "The application page has your details. Its own system has not reported anything yet, so there is no status to show.",
        InReview => "The application system says it is reviewing your application.",
        LeaseSigned => "The application system says a lease exists. Your Campus Living invitation is below.",
        Withdrawn => "The application was withdrawn. You can hand off again.",
        _ => "",
    };

    /// <summary>What travels to Campus Living with an invitation, so nothing is entered twice. Words only; the property team's own record is the source of truth.</summary>
    public static readonly IReadOnlyList<string> InvitationCarries = ["Your first name", "The property you applied for", "Where you first heard of us"];
}
