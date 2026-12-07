using System.Globalization;
using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>
/// CSV text for an export. Pure, so it is unit tested. Two rules matter: a text cell that a spreadsheet could read as a formula (it starts with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>,
/// a tab or a carriage return) is prefixed with an apostrophe so it stays text, and a cell with a comma, quote or line break is quoted. Real numbers are written as numbers (a negative
/// amount keeps its minus sign); only strings are guarded. Lines end with CRLF (RFC 4180).
/// </summary>
public static class CsvWriter
{
    private const string Eol = "\r\n";

    public static string Cell(object? value)
    {
        switch (value)
        {
            case null: return "";
            case bool b: return b ? "true" : "false";
            case decimal d: return d.ToString(CultureInfo.InvariantCulture);
            case double d: return d.ToString("R", CultureInfo.InvariantCulture);
            case float f: return f.ToString("R", CultureInfo.InvariantCulture);
            case int or long or short or byte: return Convert.ToString(value, CultureInfo.InvariantCulture)!;
            case DateOnly d: return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            case DateTime d: return d.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            case Guid g: return g.ToString("D");
        }
        return Text(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
    }

    /// <summary>A text cell: formula-safe, then quoted when it needs to be.</summary>
    public static string Text(string text)
    {
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r') text = "'" + text;
        return text.AsSpan().IndexOfAny(",\"\r\n") >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
    }

    /// <summary>A comment line (<c>#</c> first), with line breaks flattened so a note can never start a new row.</summary>
    public static string Comment(string text) => "# " + text.Replace("\r", " ").Replace("\n", " ");

    public static string Write(IEnumerable<string> comments, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows)
    {
        var sb = new StringBuilder();
        foreach (var c in comments) sb.Append(Comment(c)).Append(Eol);
        sb.Append(string.Join(",", headers.Select(h => Text(h)))).Append(Eol);
        foreach (var row in rows) sb.Append(string.Join(",", row.Select(Cell))).Append(Eol);
        return sb.ToString();
    }
}
