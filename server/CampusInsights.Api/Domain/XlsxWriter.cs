using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace CampusInsights.Api.Domain;

/// <summary>
/// A minimal .xlsx (Office Open XML), built with the framework's zip support and no library. Pure, so it is unit tested. Text is always written as a string cell (never a
/// formula), so a value starting with <c>=</c> cannot run; numbers are number cells. Comment lines come first, then the header row and the data rows.
/// </summary>
public static class XlsxWriter
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public sealed record Sheet(string Name, IReadOnlyList<string> Comments, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<object?>> Rows);

    public static byte[] Write(string sheetName, IEnumerable<string> comments, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows)
        => Write([new Sheet(sheetName, comments.ToList(), headers, rows.ToList())]);

    /// <summary>One workbook with a sheet for each entry. Names are made legal and, when two collide, numbered.</summary>
    public static byte[] Write(IReadOnlyList<Sheet> sheets)
    {
        if (sheets.Count == 0) throw new ArgumentException("A workbook needs a sheet.", nameof(sheets));
        var names = UniqueNames(sheets.Select(x => x.Name));
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var numbers = Enumerable.Range(1, sheets.Count).ToList();
            Add(zip, "[Content_Types].xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>"""
                + string.Concat(numbers.Select(n => $"""<Override PartName="/xl/worksheets/sheet{n}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""")) + "</Types>");
            Add(zip, "_rels/.rels", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            Add(zip, "xl/workbook.xml", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets>"""
                + string.Concat(numbers.Select(n => $"""<sheet name="{Xml(names[n - 1])}" sheetId="{n}" r:id="rId{n}"/>""")) + "</sheets></workbook>");
            Add(zip, "xl/_rels/workbook.xml.rels", """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">"""
                + string.Concat(numbers.Select(n => $"""<Relationship Id="rId{n}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{n}.xml"/>""")) + "</Relationships>");

            foreach (var n in numbers)
            {
                var sheet = sheets[n - 1];
                var sb = new StringBuilder("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>""");
                var r = 0;
                foreach (var c in sheet.Comments) Row(sb, ++r, [c]);
                Row(sb, ++r, sheet.Headers.Cast<object?>().ToList());
                foreach (var row in sheet.Rows) Row(sb, ++r, row);
                sb.Append("</sheetData></worksheet>");
                Add(zip, $"xl/worksheets/sheet{n}.xml", sb.ToString());
            }
        }
        return ms.ToArray();
    }

    public static IReadOnlyList<string> UniqueNames(IEnumerable<string> wanted)
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new List<string>();
        foreach (var name in wanted.Select(SheetName))
        {
            var candidate = name;
            for (var i = 2; !taken.Add(candidate); i++)
            {
                var suffix = " " + i.ToString(CultureInfo.InvariantCulture);
                candidate = name[..Math.Min(name.Length, 31 - suffix.Length)] + suffix;
            }
            names.Add(candidate);
        }
        return names;
    }

    /// <summary>Excel sheet names: up to 31 characters, none of <c>\ / ? * [ ] :</c>, not empty.</summary>
    public static string SheetName(string name)
    {
        var clean = new string(name.Where(ch => "\\/?*[]:".IndexOf(ch) < 0).ToArray()).Trim();
        return clean.Length == 0 ? "Sheet1" : clean.Length > 31 ? clean[..31] : clean;
    }

    public static string ColumnName(int index)
    {
        var s = "";
        for (var n = index + 1; n > 0; n = (n - 1) / 26) s = (char)('A' + (n - 1) % 26) + s;
        return s;
    }

    private static void Row(StringBuilder sb, int number, IReadOnlyList<object?> cells)
    {
        sb.Append("<row r=\"").Append(number).Append("\">");
        for (var i = 0; i < cells.Count; i++)
        {
            var at = ColumnName(i) + number.ToString(CultureInfo.InvariantCulture);
            switch (cells[i])
            {
                case null: break;
                case bool b: sb.Append("<c r=\"").Append(at).Append("\" t=\"b\"><v>").Append(b ? 1 : 0).Append("</v></c>"); break;
                case decimal or double or float or int or long or short or byte:
                    sb.Append("<c r=\"").Append(at).Append("\"><v>").Append(Convert.ToString(cells[i], CultureInfo.InvariantCulture)).Append("</v></c>"); break;
                default:
                    var text = cells[i] switch { DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), DateTime d => d.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture), Guid g => g.ToString("D"), var o => Convert.ToString(o, CultureInfo.InvariantCulture) ?? "" };
                    sb.Append("<c r=\"").Append(at).Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">").Append(Xml(text)).Append("</t></is></c>"); break;
            }
        }
        sb.Append("</row>");
    }

    /// <summary>Escapes XML text and drops characters XML 1.0 cannot carry.</summary>
    public static string Xml(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch < 0x20 && ch is not ('\t' or '\n' or '\r')) continue;
            if (ch is '￾' or '￿') continue;
            sb.Append(ch switch { '&' => "&amp;", '<' => "&lt;", '>' => "&gt;", '"' => "&quot;", '\'' => "&apos;", _ => ch.ToString() });
        }
        return sb.ToString();
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Fastest);
        using var w = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        w.Write(content);
    }
}
