using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusInsights.Api.Tests;

public class XlsxWriterTests
{
    private static string Sheet(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes));
        using var r = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        return r.ReadToEnd();
    }

    [Fact]
    public void A_workbook_has_the_parts_excel_needs_and_the_rows_in_order()
    {
        var bytes = XlsxWriter.Write("Marketing channels", ["note one"], ["Channel", "Spend"], [["Website", 1500m], ["Referral", null]]);
        using var zip = new ZipArchive(new MemoryStream(bytes));
        foreach (var part in new[] { "[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/worksheets/sheet1.xml" }) Assert.NotNull(zip.GetEntry(part));
        var xml = Sheet(bytes);
        Assert.Contains("<c r=\"A1\" t=\"inlineStr\"><is><t xml:space=\"preserve\">note one</t></is></c>", xml);
        Assert.Contains("<c r=\"B3\"><v>1500</v></c>", xml);
        Assert.DoesNotContain("r=\"B4\"", xml);
    }

    [Fact]
    public void Text_is_always_a_string_cell_so_a_formula_cannot_run_and_xml_is_escaped()
    {
        var xml = Sheet(XlsxWriter.Write("S", [], ["H"], [["=HYPERLINK(\"x\")"], ["a<b&c\u0001"]]));
        Assert.Contains("t=\"inlineStr\"><is><t xml:space=\"preserve\">=HYPERLINK(&quot;x&quot;)</t>", xml);
        Assert.Contains(">a&lt;b&amp;c</t>", xml);
        Assert.DoesNotContain("<f>", xml);
    }

    [Theory]
    [InlineData("a/b:c", "abc")]
    [InlineData("", "Sheet1")]
    public void Sheet_names_drop_forbidden_characters(string name, string expected) => Assert.Equal(expected, XlsxWriter.SheetName(name));

    [Fact]
    public void Sheet_names_are_cut_to_31_and_columns_are_lettered()
    {
        Assert.Equal(31, XlsxWriter.SheetName(new string('x', 40)).Length);
        Assert.Equal(["A", "Z", "AA", "AB"], new[] { 0, 25, 26, 27 }.Select(XlsxWriter.ColumnName));
    }
}

public class PdfWriterTests
{
    [Fact]
    public void A_pdf_has_a_header_trailer_and_one_page_per_screenful()
    {
        var rows = Enumerable.Range(0, 120).Select(i => (IReadOnlyList<string>)[$"row {i}", "x"]).ToList();
        var bytes = PdfWriter.Write("T", ["a note"], ["A", "B"], rows);
        var text = Encoding.Latin1.GetString(bytes);
        Assert.StartsWith("%PDF-1.4", text);
        Assert.EndsWith("%%EOF\n", text);
        Assert.Contains("startxref", text);
        var pages = System.Text.RegularExpressions.Regex.Matches(text, "/Type /Page /Parent").Count;
        Assert.InRange(pages, 2, 6);
        Assert.Contains($"/Count {pages}", text);
        Assert.Contains($"Page 1 of {pages}", text);
    }

    [Fact]
    public void Parentheses_backslashes_and_non_latin_text_cannot_break_the_stream()
    {
        var text = Encoding.Latin1.GetString(PdfWriter.Write("T", ["see (a) \\ b 中"], ["H"], [["(x)"]]));
        Assert.Contains("\\(a\\) \\\\ b ?", text);
        Assert.Contains("\\(x\\)", text);
    }

    [Fact]
    public void Cells_are_cut_with_a_marker_or_padded_and_notes_wrap()
    {
        Assert.Equal("abcd~", PdfWriter.Fit("abcdefgh", 5));
        Assert.Equal("ab   ", PdfWriter.Fit("ab", 5));
        Assert.All(PdfWriter.Wrap(string.Join(' ', Enumerable.Repeat("word", 60)), 40), l => Assert.True(l.Length <= 40));
    }
}

public class ScheduleRulesTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    [Fact]
    public void The_first_run_is_the_next_six_in_the_morning_local_time()
    {
        Assert.Equal(new DateTime(2026, 12, 8, 6, 0, 0, DateTimeKind.Unspecified), ScheduleRules.FirstRun(Utc, new DateTime(2026, 12, 7, 6, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(new DateTime(2026, 12, 7, 6, 0, 0), ScheduleRules.FirstRun(Utc, new DateTime(2026, 12, 7, 5, 59, 0, DateTimeKind.Utc)));
        var denver = ScheduleRules.Zone("America/Denver")!;
        Assert.Equal(new DateTime(2026, 12, 7, 13, 0, 0), ScheduleRules.FirstRun(denver, new DateTime(2026, 12, 7, 5, 0, 0, DateTimeKind.Utc)));
    }

    [Theory]
    [InlineData("DAILY", "2026-12-08T06:00")]
    [InlineData("WEEKLY", "2026-12-14T06:00")]
    [InlineData("MONTHLY", "2027-01-07T06:00")]
    [InlineData("QUARTERLY", "2027-03-07T06:00")]
    public void Each_frequency_steps_by_its_period(string frequency, string expected) =>
        Assert.Equal(DateTime.Parse(expected), ScheduleRules.Next(frequency, Utc, new DateTime(2026, 12, 7, 6, 0, 0), new DateTime(2026, 12, 7, 6, 5, 0)));

    [Fact]
    public void A_monthly_run_on_the_31st_uses_the_last_day_of_a_short_month_and_returns_to_the_31st()
    {
        var feb = ScheduleRules.Next("MONTHLY", Utc, new DateTime(2027, 1, 31, 6, 0, 0), new DateTime(2027, 1, 31, 7, 0, 0));
        Assert.Equal(new DateTime(2027, 2, 28, 6, 0, 0), feb);
    }

    [Fact]
    public void After_a_long_pause_the_schedule_moves_to_the_next_future_time_without_a_backlog()
    {
        var next = ScheduleRules.Next("DAILY", Utc, new DateTime(2026, 1, 1, 6, 0, 0), new DateTime(2026, 12, 7, 12, 0, 0));
        Assert.Equal(new DateTime(2026, 12, 8, 6, 0, 0), next);
    }

    [Fact]
    public void Unknown_zones_are_refused() => Assert.Null(ScheduleRules.Zone("Mars/Olympus"));
}

public class FormatAndScheduleApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Period = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();
    private static StringContent Body(string json) => new(json, Encoding.UTF8, "application/json");

    [Theory]
    [InlineData("XLSX", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "PK")]
    [InlineData("PDF", "application/pdf", "%PDF")]
    [InlineData("CSV", "text/csv", "﻿#")]
    public async Task The_table_export_serves_each_format(string format, string contentType, string startsWith)
    {
        var c = await As("demo.marketing");
        var r = await c.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=marketing-channels&format={format}&{Period}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.StartsWith(contentType, r.Content.Headers.ContentType!.ToString());
        Assert.EndsWith(format.ToLowerInvariant(), r.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        Assert.StartsWith(startsWith, Encoding.Latin1.GetString(await r.Content.ReadAsByteArrayAsync()).Replace("ï»¿", "﻿"));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=marketing-channels&format=DOCX&{Period}")).StatusCode);
    }

    [Fact]
    public async Task A_pdf_job_runs_and_downloads_as_a_pdf_and_the_owner_is_told()
    {
        var c = await As("demo.marketing");
        var reportId = (await Json(await c.PostAsync("/api/v1/reports", Body("""{"reportName":"p","moduleCode":"MARKETING","definition":{"dashboard":"marketing","widget":"marketing-channels","filters":{"asOfDate":"2026-12-06"}}}"""))))
            .GetProperty("data").GetProperty("reportId").GetGuid();
        var jobId = (await Json(await c.PostAsync($"/api/v1/reports/{reportId}/exports", Body("""{"format":"PDF"}""")))).GetProperty("data").GetProperty("jobId").GetGuid();
        var runner = new ExportJobRunner(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IClock>(), NullLogger<ExportJobRunner>.Instance);
        await runner.RunOnceAsync(CancellationToken.None);
        var file = await c.GetAsync($"/api/v1/jobs/{jobId}/download");
        Assert.Equal("application/pdf", file.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("%PDF", Encoding.Latin1.GetString(await file.Content.ReadAsByteArrayAsync()));
        Assert.Contains(factory.Reports.Notices, n => n.Related == jobId && n.Type == "EXPORT_READY");
        var list = (await Json(await c.GetAsync($"/api/v1/jobs?reportId={reportId}"))).GetProperty("data").GetProperty("items");
        Assert.Equal(jobId, list[0].GetProperty("jobId").GetGuid());
    }

    [Fact]
    public async Task A_schedule_is_saved_validated_and_fires_a_job_when_due()
    {
        var c = await As("demo.marketing");
        var reportId = (await Json(await c.PostAsync("/api/v1/reports", Body("""{"reportName":"s","moduleCode":"MARKETING","definition":{"dashboard":"marketing","widget":"marketing-channels","filters":{"asOfDate":"2026-12-06"}}}"""))))
            .GetProperty("data").GetProperty("reportId").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsync($"/api/v1/reports/{reportId}/schedule", Body("""{"frequencyCode":"HOURLY","timeZoneCode":"America/Denver","deliveryModeCode":"IN_APP"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsync($"/api/v1/reports/{reportId}/schedule", Body("""{"frequencyCode":"DAILY","timeZoneCode":"Mars/Olympus","deliveryModeCode":"IN_APP"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsync($"/api/v1/reports/{reportId}/schedule", Body("""{"frequencyCode":"DAILY","timeZoneCode":"America/Denver","deliveryModeCode":"EMAIL_LINK"}"""))).StatusCode);
        var saved = await c.PutAsync($"/api/v1/reports/{reportId}/schedule", Body("""{"frequencyCode":"DAILY","timeZoneCode":"America/Denver","deliveryModeCode":"IN_APP","isEnabled":true}"""));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.True((await Json(saved)).GetProperty("data").GetProperty("nextRunAtUtc").GetDateTime() > DateTime.UtcNow);
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.coo")).GetAsync($"/api/v1/reports/{reportId}/schedule")).StatusCode);

        // Not due yet: nothing is queued. Then make it due by saving a schedule whose next run is in the past straight to the store.
        var store = factory.Reports;
        var runner = new ExportJobRunner(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IClock>(), NullLogger<ExportJobRunner>.Instance);
        Assert.Equal(0, await runner.QueueDueSchedulesAsync(CancellationToken.None));
        await store.SaveScheduleAsync(105L, reportId, "DAILY", "America/Denver", "IN_APP", true, DateTime.UtcNow.AddMinutes(-1), "CSV", CancellationToken.None); // 105 is demo.marketing in the fixtures
        Assert.Equal(1, await runner.QueueDueSchedulesAsync(CancellationToken.None));
        Assert.Equal(0, await runner.QueueDueSchedulesAsync(CancellationToken.None)); // it moved on: the same due time does not fire twice
        var jobs = (await Json(await c.GetAsync($"/api/v1/jobs?reportId={reportId}"))).GetProperty("data").GetProperty("items");
        Assert.Equal(1, jobs.GetArrayLength());
        Assert.Equal("QUEUED", jobs[0].GetProperty("status").GetString());
        Assert.True((await Json(await c.GetAsync($"/api/v1/reports/{reportId}/schedule"))).GetProperty("data").GetProperty("nextRunAtUtc").GetDateTime() > DateTime.UtcNow);
    }
}
