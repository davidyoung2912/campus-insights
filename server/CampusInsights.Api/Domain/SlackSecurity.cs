using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CampusInsights.Api.Domain;

public enum SlackSignatureResult { Ok, Missing, Stale, Bad }

/// <summary>Slack's request signature (SLK-030): HMAC SHA-256 of <c>v0:{timestamp}:{raw body}</c>, a five-minute window and a constant-time compare. Pure.</summary>
public static class SlackSecurity
{
    public const string SignatureHeader = "X-Slack-Signature";
    public const string TimestampHeader = "X-Slack-Request-Timestamp";
    public const int WindowSeconds = 300;

    public static long Seconds(DateTime utc) => (long)(utc - DateTime.UnixEpoch).TotalSeconds;

    public static string Sign(string secret, string timestamp, string body)
        => "v0=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"v0:{timestamp}:{body}"))).ToLowerInvariant();

    public static SlackSignatureResult Verify(string secret, string? timestamp, string? signature, string body, DateTime nowUtc)
    {
        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(signature) || !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var sent))
            return SlackSignatureResult.Missing;
        if (Math.Abs(Seconds(nowUtc) - sent) > WindowSeconds) return SlackSignatureResult.Stale;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sign(secret, timestamp!, body)), Encoding.UTF8.GetBytes(signature))
            ? SlackSignatureResult.Ok : SlackSignatureResult.Bad;
    }
}
