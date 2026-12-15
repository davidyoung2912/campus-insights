using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>The fixed list of amenities a listing may show, with the words a prospect reads. A property holds codes from this list; nothing else is shown.</summary>
public static class LeasingContent
{
    public static readonly IReadOnlyDictionary<string, string> Amenities = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["STUDY_ROOMS"] = "Study rooms", ["FITNESS"] = "Fitness centre", ["POOL"] = "Pool", ["LAUNDRY"] = "Laundry", ["SHUTTLE"] = "Shuttle to campus", ["BIKE_STORAGE"] = "Bike storage",
        ["PARKING"] = "Parking", ["PET_FRIENDLY"] = "Pet friendly", ["FURNISHED"] = "Furnished options", ["ROOFTOP_LOUNGE"] = "Rooftop lounge", ["GAME_ROOM"] = "Game room",
        ["PACKAGE_LOCKERS"] = "Package lockers", ["QUIET_FLOORS"] = "Quiet floors",
    };

    public static string Label(string code) => Amenities.TryGetValue(code, out var l) ? l : code;
}

/// <summary>
/// LSG1 lead capture rules (pure, tested). A lead needs a name, a valid email, the follow-up the person chose (and a phone number if they chose a call), a recognisable move-in term if one is given
/// and an explicit tick on the consent wording at its current version. A bot check (simulated: a hidden field left empty and a short-lived signed token that cannot be used instantly), a daily
/// cap per email address across properties, and a duplicate rule (the same email and property within 90 days is the same lead) keep the form from being a spam route. <b>All limits are untuned</b>
/// (docs/kpi-fixtures.md section 55). The consent wording is a demonstration text; a real one needs a human read before real use.
/// </summary>
public static class LeasingLeadRules
{
    public const string ConsentVersion = "LSG-CONSENT-1";
    public const string ConsentText = "I agree that a leasing person at this property may use the details I give here to reply to my interest, in the way I chose. I can ask for them to be deleted at any time. This is a demonstration and nothing is sent.";
    public static readonly IReadOnlyList<string> FollowUps = ["EMAIL", "PHONE", "NONE"];

    /// <summary>A token younger than this is a script, not a person filling a form.</summary>
    public static readonly TimeSpan MinimumFillTime = TimeSpan.FromSeconds(3);
    /// <summary>A token older than this has expired and the form asks for a new one.</summary>
    public static readonly TimeSpan MaximumFillTime = TimeSpan.FromMinutes(30);
    /// <summary>Leads one email address may make in a day, across properties.</summary>
    public const int DailyLeadsPerEmail = 5;
    /// <summary>The same email and property inside this many days is the same lead.</summary>
    public const int DuplicateWindowDays = 90;

    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex TermPattern = new(@"^(FALL|SPRING|SUMMER)_\d{4}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string NormalizeEmail(string? email) => (email ?? "").Trim().ToLowerInvariant();
    public static bool LooksLikeEmail(string? email) => NormalizeEmail(email) is { Length: <= 254 } e && EmailPattern.IsMatch(e);

    /// <summary>Digits, spaces, dashes, brackets and a leading plus, seven to fifteen digits.</summary>
    public static bool LooksLikePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone) || phone.Length > 30) return false;
        if (!phone.All(c => char.IsDigit(c) || c is ' ' or '-' or '(' or ')' or '+')) return false;
        var digits = phone.Count(char.IsDigit);
        return digits is >= 7 and <= 15;
    }

    public static bool IsTerm(string? term) => term == "FLEXIBLE" || (term is not null && TermPattern.IsMatch(term));

    public static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at < 1 ? "***" : email[0] + "***" + email[at..];
    }

    public static IReadOnlyDictionary<string, string[]> Check(string? givenName, string? email, string? phone, string? followUp, string? term, bool consent, string? consentVersion)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(givenName) || givenName.Trim().Length > 80 || givenName.Any(char.IsControl)) errors["givenName"] = ["Enter your first name (up to 80 characters)."];
        if (!LooksLikeEmail(email)) errors["email"] = ["Enter a valid email address."];
        if (followUp is null || !FollowUps.Contains(followUp)) errors["followUp"] = ["Choose how you would like us to follow up, or choose not to be contacted."];
        else if (followUp == "PHONE" && !LooksLikePhone(phone)) errors["phone"] = ["Enter a phone number we can call, or choose email."];
        if (!string.IsNullOrWhiteSpace(phone) && !LooksLikePhone(phone) && !errors.ContainsKey("phone")) errors["phone"] = ["Enter a phone number with seven to fifteen digits, or leave it empty."];
        if (term is not null && !IsTerm(term)) errors["moveInTerm"] = ["Choose a move-in term from the list."];
        if (!consent) errors["consent"] = ["Tick the box to say we may use your details to reply."];
        else if (consentVersion != ConsentVersion) errors["consent"] = ["The consent wording changed. Reload the page and read it again."];
        return errors;
    }

}

/// <summary>
/// The simulated bot check. A challenge is a timestamp signed with a key made when the server starts (or set in configuration), so it carries nothing about the visitor and cannot be reused
/// after a restart. The form must hold it for at least <see cref="LeasingLeadRules.MinimumFillTime"/> and send it within <see cref="LeasingLeadRules.MaximumFillTime"/>, with the hidden field empty.
/// A real service would replace this; it is labelled simulated on the page and in the docs.
/// </summary>
public sealed class LeadChallenge(byte[] key)
{
    public static LeadChallenge Create(string? configuredKey) => new(string.IsNullOrWhiteSpace(configuredKey) ? RandomNumberGenerator.GetBytes(32) : Encoding.UTF8.GetBytes(configuredKey));

    public string Issue(DateTime nowUtc)
    {
        var stamp = new DateTimeOffset(nowUtc, TimeSpan.Zero).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        return stamp + "." + Sign(stamp);
    }

    /// <summary>Null when the token is acceptable, otherwise the reason in words for the visitor.</summary>
    public string? Problem(string? token, string? honeypot, DateTime nowUtc)
    {
        if (!string.IsNullOrEmpty(honeypot)) return "The check did not pass. Reload the page and try again.";
        var parts = (token ?? "").Split('.');
        if (parts.Length != 2 || !long.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var seconds)) return "The check is missing. Reload the page and try again.";
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(parts[0])), Encoding.ASCII.GetBytes(parts[1]))) return "The check did not pass. Reload the page and try again.";
        var age = nowUtc - DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
        if (age < LeasingLeadRules.MinimumFillTime) return "That was very quick. Wait a moment and send it again.";
        if (age > LeasingLeadRules.MaximumFillTime) return "The form was open for a long time. Reload the page and try again.";
        return null;
    }

    private string Sign(string stamp) => Convert.ToHexString(HMACSHA256.HashData(key, Encoding.ASCII.GetBytes("lsg1:" + stamp)));
}
