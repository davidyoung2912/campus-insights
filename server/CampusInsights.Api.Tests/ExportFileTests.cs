using System.IO.Compression;
using System.Text;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class ExportFileTests
{
    [Fact]
    public void A_review_workbook_has_a_figures_sheet_and_one_sheet_per_list()
    {
        var list = new ReviewList("risks", "Risk register", [new TableColumn("risk", "Risk", "TEXT")],
            [new ReviewListRow("r1", new Dictionary<string, object?> { ["risk"] = "=SUM(A1)" }, [])], "None", 4);
        var review = new ReviewData("risk", "Risk and insurance", new DateOnly(2026, 12, 1), [new ReviewFigure("open", "Open risks", "COUNT", null)], [], [list], [], "Basis.");

        var sheets = ReviewWorkbook.Sheets(review);
        Assert.Equal(["Figures", "Risk register"], sheets.Select(s => s.Name).ToArray());
        Assert.Contains("The first 1 of 4 rows, as on the page.", sheets[1].Comments);

        using var zip = new ZipArchive(new MemoryStream(XlsxWriter.Write(sheets)));
        using var second = new StreamReader(zip.GetEntry("xl/worksheets/sheet2.xml")!.Open());
        var xml = second.ReadToEnd();
        Assert.Contains("t=\"inlineStr\"><is><t xml:space=\"preserve\">=SUM(A1)", xml);
        Assert.DoesNotContain("<f>", xml);
    }

    [Fact]
    public void Sheet_names_that_collide_are_numbered_within_the_limit()
    {
        var long31 = new string('a', 31);
        Assert.Equal(["Figures", "figures 2", long31, new string('a', 29) + " 2"], XlsxWriter.UniqueNames(["Figures", "figures", long31, long31]).ToArray());
    }

    [Fact]
    public void A_calendar_escapes_its_title_and_folds_long_lines()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var text = Encoding.UTF8.GetString(CalendarFile.Write([new CalendarEntry(id, new DateOnly(2026, 12, 9), "ACT-1 Call; confirm, then close " + new string('x', 80))], new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc)));
        Assert.Contains("DTSTART;VALUE=DATE:20261209\r\n", text);
        Assert.Contains("DTSTAMP:20261201T080000Z\r\n", text);
        Assert.Contains(@"ACT-1 Call\; confirm\, then close", text);
        Assert.All(text.Split("\r\n"), line => Assert.True(line.Length <= 75));
    }
}
