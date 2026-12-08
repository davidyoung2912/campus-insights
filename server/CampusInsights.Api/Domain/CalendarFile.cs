using System.Globalization;
using System.Text;

namespace CampusInsights.Api.Domain;

public sealed record CalendarEntry(Guid Id, DateOnly Date, string Title);

/// <summary>An iCalendar file of all-day dates (R8). Pure. Only a title and a date leave the app: no description, people or property.</summary>
public static class CalendarFile
{
    public const string ContentType = "text/calendar; charset=utf-8";

    /// <summary>RFC 5545 limits a line to 75 octets; this folds on characters well inside that for plain text.</summary>
    private const int FoldAt = 60;

    public static byte[] Write(IEnumerable<CalendarEntry> entries, DateTime stampUtc)
    {
        var sb = new StringBuilder();
        void Line(string text)
        {
            for (var i = 0; i < text.Length; i += FoldAt)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(text, i, Math.Min(FoldAt, text.Length - i)).Append("\r\n");
            }
        }
        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//Campus Insights//Demonstration//EN");
        foreach (var e in entries)
        {
            Line("BEGIN:VEVENT");
            Line($"UID:{e.Id:D}@campus-insights");
            Line("DTSTAMP:" + stampUtc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture));
            Line("DTSTART;VALUE=DATE:" + e.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
            Line("SUMMARY:" + Escape(e.Title));
            Line("END:VEVENT");
        }
        Line("END:VCALENDAR");
        return new UTF8Encoding(false).GetBytes(sb.ToString());
    }

    public static string Escape(string text)
        => text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");
}
