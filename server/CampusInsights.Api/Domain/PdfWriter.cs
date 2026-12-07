using System.Globalization;
using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>
/// A plain text-and-table PDF (landscape A4, Helvetica, no library). Pure, so it is unit tested. The comment lines are wrapped at the top of the first page, the table follows and breaks
/// across pages with its header repeated, and each page is numbered. A cell longer than its column is cut with an ellipsis. Characters outside Latin-1 are written as <c>?</c>.
/// </summary>
public static class PdfWriter
{
    public const string ContentType = "application/pdf";
    private const double Width = 841.89, Height = 595.28, Margin = 36, Line = 11, FontSize = 8, CharWidth = 4.8;

    public static byte[] Write(string title, IEnumerable<string> comments, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var usable = (int)((Width - 2 * Margin) / CharWidth);
        var colWidth = headers.Count == 0 ? usable : Math.Max(6, usable / headers.Count - 1);
        var linesPerPage = (int)((Height - 2 * Margin - 2 * Line) / Line);

        var pages = new List<List<string>>();
        var current = new List<string>();
        void Emit(string text) { if (current.Count >= linesPerPage) { pages.Add(current); current = []; } current.Add(text); }

        Emit("T" + title);
        foreach (var c in comments) foreach (var part in Wrap(c, usable)) Emit("N" + part);
        Emit("N");
        void Header() => Emit("H" + Format(headers, colWidth));
        Header();
        foreach (var row in rows)
        {
            if (current.Count >= linesPerPage) { pages.Add(current); current = []; Header(); }
            Emit("R" + Format(row, colWidth));
        }
        pages.Add(current);

        // Objects: 1 catalog, 2 pages, 3 font, 4 bold font, then a page and its content stream per page.
        var objects = new List<byte[]>();
        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => $"{5 + 2 * i} 0 R"));
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        objects.Add(Ascii($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Courier-Bold /Encoding /WinAnsiEncoding >>"));
        for (var i = 0; i < pages.Count; i++)
        {
            var sb = new StringBuilder("BT\n");
            var y = Height - Margin;
            foreach (var l in pages[i])
            {
                var bold = l[0] is 'T' or 'H';
                sb.Append(FormattableString.Invariant($"/F{(bold ? 2 : 1)} {(l[0] == 'T' ? 10 : FontSize)} Tf 1 0 0 1 {Margin} {y:0.##} Tm ({Escape(l[1..])}) Tj\n"));
                y -= Line;
            }
            sb.Append(FormattableString.Invariant($"/F1 {FontSize} Tf 1 0 0 1 {Margin} {Margin - 14} Tm (Page {i + 1} of {pages.Count}) Tj\nET\n"));
            var content = Latin1(sb.ToString());
            objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Width.ToString("0.##", CultureInfo.InvariantCulture)} {Height.ToString("0.##", CultureInfo.InvariantCulture)}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + 2 * i} 0 R >>"));
            objects.Add([.. Ascii($"<< /Length {content.Length} >>\nstream\n"), .. content, .. Ascii("\nendstream")]);
        }

        using var ms = new MemoryStream();
        void Put(byte[] b) => ms.Write(b);
        Put(Ascii("%PDF-1.4\n"));
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(ms.Position);
            Put(Ascii($"{i + 1} 0 obj\n")); Put(objects[i]); Put(Ascii("\nendobj\n"));
        }
        var xref = ms.Position;
        Put(Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var o in offsets) Put(Ascii($"{o:0000000000} 00000 n \n"));
        Put(Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n"));
        return ms.ToArray();
    }

    private static string Format(IReadOnlyList<string> cells, int width) => string.Join(" ", cells.Select(c => Fit(c, width)));

    /// <summary>The text cut or padded to the width (an ellipsis marks a cut). The font is monospaced, so columns line up.</summary>
    public static string Fit(string text, int width)
    {
        text = text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        return text.Length > width ? text[..Math.Max(1, width - 1)] + "~" : text.PadRight(width);
    }

    public static IEnumerable<string> Wrap(string text, int width)
    {
        text = text.Replace("\r", " ").Replace("\n", " ");
        while (text.Length > width)
        {
            var cut = text.LastIndexOf(' ', width);
            if (cut <= 0) cut = width;
            yield return text[..cut].TrimEnd();
            text = text[cut..].TrimStart();
        }
        yield return text;
    }

    public static string Escape(string text) => text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    private static byte[] Ascii(string s) => Encoding.ASCII.GetBytes(s);

    private static byte[] Latin1(string s) => s.Select(ch => ch is < ' ' and not '\n' ? (byte)' ' : ch <= 0xFF ? (byte)ch : (byte)'?').ToArray();
}
