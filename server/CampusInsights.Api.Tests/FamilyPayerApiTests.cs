using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>FAM10: only an authorized payer reaches the authority, payments, autopay and cases.</summary>
public class FamilyPayerApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Theory]
    [InlineData("demo.living.daily")]
    [InlineData("demo.analyst")]
    [InlineData("demo.family.guarantor")]
    [InlineData("demo.family.emergency")]
    public async Task Nobody_else_reaches_the_payments(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/family/payer/payments")).StatusCode);

    [Fact]
    public async Task A_declined_payment_carries_a_next_step_and_no_key()
    {
        var r = await (await As("demo.family.payer")).GetAsync("/api/v1/family/payer/payments");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadAsStringAsync();
        var payment = JsonDocument.Parse(body).RootElement.GetProperty("data").GetProperty("payments")[0];
        Assert.Contains("Nothing is retried", payment.GetProperty("nextStep").GetString());
        Assert.DoesNotContain("Key\"", body);
    }

    [Fact]
    public async Task The_export_is_a_csv_of_own_payments()
    {
        var r = await (await As("demo.family.payer")).GetAsync("/api/v1/family/payer/payments/export");
        Assert.Equal("text/csv", r.Content.Headers.ContentType?.MediaType);
        Assert.Contains("TXN-TEST01", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Autopay_needs_a_limit_and_a_day() =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await (await As("demo.family.payer")).PutAsJsonAsync("/api/v1/family/payer/autopay", new { limitAmount = 0 })).StatusCode);

    [Fact]
    public async Task A_dispute_needs_one_of_your_own_payments() =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await (await As("demo.family.payer")).PostAsJsonAsync("/api/v1/family/payer/cases",
                new { topicCode = "DISPUTE", message = "I did not make this payment.", transactionReference = "TXN-OTHER1" })).StatusCode);
}
