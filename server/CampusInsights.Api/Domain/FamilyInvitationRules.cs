using System.Security.Cryptography;
using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Family invitation and activation (FAM1, docs/campus-ecosystem-plan.md section 6). Pure rules: the token and its hash, the lifetime, the effective state, the plain-language
/// permissions the invitee reviews, and the checks on an acceptance. A family relationship comes from a resident's record (a guarantor, an authorized payer or an emergency contact),
/// is offered by invitation, and is accepted by the invitee's OWN new account, never the student's. Nothing is sent: the verification is simulated and the code is a demonstration value.
/// </summary>
public static class FamilyInvitationRules
{
    public const int Version = 1;

    /// <summary>Days an invitation stays open. A starting value, untuned.</summary>
    public const int LifetimeDays = 14;

    /// <summary>The simulated email and phone code. Nothing is sent anywhere; the invitation page shows it as "the message that would be sent", so the demonstration can be walked end to end.</summary>
    public const string DemoVerificationCode = "246810";

    public const int MinPasswordLength = 12;

    public const string Pending = "PENDING", Accepted = "ACCEPTED", Expired = "EXPIRED", Revoked = "REVOKED";

    /// <summary>The relationship codes staff may offer: those that stand for a source record. A family supporter or move-in delegate is the resident's own choice (FAM6).</summary>
    public static bool CanInvite(string? relationshipCode) => relationshipCode is "GUARANTOR" or "PAYER" or "EMERGENCY";

    /// <summary>A fresh random token, URL-safe. It is shown once to the person who offers the invitation and only its hash is stored.</summary>
    public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    public static byte[] HashToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    public static DateTime ExpiryFrom(DateTime nowUtc) => nowUtc.AddDays(LifetimeDays);

    /// <summary>The state a reader sees: a pending invitation past its expiry is EXPIRED, whatever the stored value says.</summary>
    public static string EffectiveStatus(string stored, DateTime expiresAtUtc, DateTime nowUtc) =>
        stored == Pending && expiresAtUtc <= nowUtc ? Expired : stored;

    /// <summary>A mail address with only its first letter and domain showing, for the staff support view.</summary>
    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        return at < 1 ? "***" : email[0] + "***" + email[at..];
    }

    public static bool LooksLikeEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && email.Length <= 200 && email.Count(c => c == '@') == 1 && !email.StartsWith('@') && !email.EndsWith('@') && email.Contains('.', StringComparison.Ordinal) && !email.Any(char.IsWhiteSpace);

    /// <summary>What the invitee is told they will and will not see, in plain words. Always ends with what stays private.</summary>
    public static IReadOnlyList<string> WillSee(string relationshipCode) => relationshipCode switch
    {
        "GUARANTOR" => ["The charges and due dates on the lease you guarantee", "The guarantor documents and insurance status you are asked for", "Move-in arrival notices for the resident"],
        "PAYER" => ["The charges you are authorized to pay", "Confirmation when a payment is recorded"],
        "EMERGENCY" => ["Emergency notices for the property the resident lives at"],
        "SUPPORTER" => ["Public property and move-in information", "Only what the resident chooses to share, until they stop sharing it"],
        "DELEGATE" => ["The arrival details and tasks the resident gives you, until your access ends"],
        _ => [],
    };

    public static IReadOnlyList<string> WillNotSee() =>
        ["The resident's messages, requests or service history", "Community activity, or anything the resident has not chosen to share", "Any other resident"];

    /// <summary>The problems with an acceptance, by field. Empty when it is fine. The password is never echoed back.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckAcceptance(string? displayName, string? password, string? verificationCode, bool confirmed)
    {
        var errors = new Dictionary<string, string[]>();
        var name = displayName?.Trim() ?? "";
        if (name.Length is < 1 or > 80) errors["displayName"] = ["Enter the name you want shown, up to 80 characters."];
        if (password is null || password.Length < MinPasswordLength) errors["password"] = [$"Use at least {MinPasswordLength} characters."];
        else if (password.Length > 200) errors["password"] = ["Use at most 200 characters."];
        if (!string.Equals(verificationCode?.Trim(), DemoVerificationCode, StringComparison.Ordinal)) errors["verificationCode"] = ["That code does not match."];
        if (!confirmed) errors["confirmed"] = ["Confirm that you have reviewed what this relationship allows."];
        return errors;
    }
}
