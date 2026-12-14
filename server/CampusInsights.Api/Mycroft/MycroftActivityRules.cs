using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Mycroft;

/// <summary>What Mycroft has done, as one timeline (M4). Pure: merging the branches the store reads, and counting per hour. The kinds are the branches of the store.</summary>
public static class MycroftActivityRules
{
    public const string Capture = "CAPTURE";
    public const string Evaluation = "EVALUATION";
    public const string Finding = "FINDING";
    public const string Delivery = "DELIVERY";
    public const string Simulator = "SIMULATOR";
    public const string Admin = "ADMIN";

    public static readonly IReadOnlyList<string> Kinds = [Capture, Evaluation, Finding, Delivery, Simulator, Admin];

    public const int DefaultWindowHours = 24;
    public const int MaxWindowHours = 168;
    public const int BucketHours = 24;

    public static int ClampWindow(int? hours) => hours is null or <= 0 ? DefaultWindowHours : Math.Min(hours.Value, MaxWindowHours);

    /// <summary>Newest first, at most <paramref name="limit"/>. Equal times keep the kind order so the list does not shuffle between refreshes.</summary>
    public static IReadOnlyList<MycroftActivityItem> Merge(IEnumerable<IEnumerable<MycroftActivityItem>> branches, int limit) =>
        branches.SelectMany(b => b).OrderByDescending(i => i.AtUtc).ThenBy(i => Array.IndexOf(Kinds.ToArray(), i.Kind)).Take(limit).ToList();

    /// <summary>Counts per hour over the last <see cref="BucketHours"/> hours, oldest first: index <c>BucketHours - 1</c> is the hour that contains <paramref name="nowUtc"/>. Times outside the span are ignored.</summary>
    public static IReadOnlyList<int> Buckets(IEnumerable<DateTime> times, DateTime nowUtc)
    {
        var counts = new int[BucketHours];
        foreach (var t in times)
        {
            var hoursAgo = (int)Math.Floor((nowUtc - t).TotalHours);
            if (hoursAgo < 0 || hoursAgo >= BucketHours) continue;
            counts[BucketHours - 1 - hoursAgo]++;
        }
        return counts;
    }
}
