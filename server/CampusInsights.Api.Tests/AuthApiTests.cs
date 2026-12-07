using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CampusInsights.Api.Tests;

public class AuthApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Guid AnalystId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static Task<HttpResponseMessage> Post(HttpClient c, string path, object? body = null, params (string, string)[] headers)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body ?? new { }) };
        foreach (var (k, v) in headers) req.Headers.Add(k, v);
        return c.SendAsync(req);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private async Task<(string Access, string Refresh)> SignIn(HttpClient c, string who = "demo.analyst")
    {
        var r = await Post(c, "/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = (await Json(r)).GetProperty("data");
        return (data.GetProperty("accessToken").GetString()!, data.GetProperty("refreshToken").GetString()!);
    }

    private static JsonElement Payload(string jwt)
    {
        var part = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        part = part.PadRight(part.Length + (4 - part.Length % 4) % 4, '=');
        return JsonDocument.Parse(Convert.FromBase64String(part)).RootElement.Clone();
    }

    [Fact]
    public async Task Login_returns_an_envelope_with_a_session_and_no_internal_keys()
    {
        var c = factory.CreateClient();
        var r = await Post(c, "/api/v1/auth/login", new { identifier = "demo.analyst@campusinsights.local", password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True(r.Headers.Contains("X-Correlation-Id"));
        var root = await Json(r);
        var meta = root.GetProperty("meta");
        Assert.True(meta.TryGetProperty("requestId", out _));
        Assert.True(meta.TryGetProperty("correlationId", out _));
        var data = root.GetProperty("data");
        var user = data.GetProperty("user");
        Assert.Equal(AnalystId, user.GetProperty("userId").GetGuid());
        Assert.Equal("ANALYST", user.GetProperty("roles")[0].GetString());
        // No numeric surrogate key anywhere in the response.
        Assert.DoesNotContain("\"id\"", root.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("100", user.GetRawText());
    }

    [Fact]
    public async Task The_access_token_carries_only_the_public_id_and_role()
    {
        var (access, _) = await SignIn(factory.CreateClient());
        var p = Payload(access);
        var names = p.EnumerateObject().Select(x => x.Name).ToHashSet();
        Assert.Subset(new HashSet<string> { "sub", "role", "iss", "aud", "exp", "nbf", "iat" }, names);
        Assert.Equal(AnalystId, Guid.Parse(p.GetProperty("sub").GetString()!));
        Assert.Equal(ApiFactory.Audience, p.GetProperty("aud").GetString());
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_user_get_the_same_answer()
    {
        var c = factory.CreateClient();
        var wrong = await Post(c, "/api/v1/auth/login", new { identifier = "demo.coo", password = "nope" });
        var unknown = await Post(c, "/api/v1/auth/login", new { identifier = "nobody", password = "nope" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal("application/problem+json", wrong.Content.Headers.ContentType?.MediaType);
        var a = await Json(wrong);
        var b = await Json(unknown);
        Assert.Equal("unauthenticated", a.GetProperty("code").GetString());
        Assert.Equal(a.GetProperty("title").GetString(), b.GetProperty("title").GetString());
        Assert.True(a.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Missing_credentials_are_a_validation_error()
    {
        var r = await Post(factory.CreateClient(), "/api/v1/auth/login", new { identifier = "", password = "" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("validation_failed", (await Json(r)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_even_for_the_right_password()
    {
        var c = factory.CreateClient();
        for (var i = 0; i < 5; i++) await Post(c, "/api/v1/auth/login", new { identifier = "demo.cfo", password = "nope" });
        var r = await Post(c, "/api/v1/auth/login", new { identifier = "demo.cfo", password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_and_a_spent_token_ends_the_whole_family()
    {
        var c = factory.CreateClient();
        var (_, refresh1) = await SignIn(c);
        var second = await Post(c, "/api/v1/auth/refresh", new { refreshToken = refresh1 });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var refresh2 = (await Json(second)).GetProperty("data").GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(refresh1, refresh2);

        // The first token was spent: presenting it again is treated as theft and ends the family, including the new token.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(c, "/api/v1/auth/refresh", new { refreshToken = refresh1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(c, "/api/v1/auth/refresh", new { refreshToken = refresh2 })).StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var c = factory.CreateClient();
        var (access, refresh) = await SignIn(c);
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(c, "/api/v1/auth/logout", new { refreshToken = refresh })).StatusCode);
        var anon = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(anon, "/api/v1/auth/refresh", new { refreshToken = refresh })).StatusCode);
    }

    [Fact]
    public async Task One_person_cannot_sign_out_another_persons_session()
    {
        var a = factory.CreateClient();
        var (_, analystRefresh) = await SignIn(a, "demo.analyst");
        var coo = factory.CreateClient();
        var (cooAccess, _) = await SignIn(coo, "demo.coo");
        coo.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cooAccess);
        await Post(coo, "/api/v1/auth/logout", new { refreshToken = analystRefresh });
        Assert.Equal(HttpStatusCode.OK, (await Post(a, "/api/v1/auth/refresh", new { refreshToken = analystRefresh })).StatusCode);
    }

    [Fact]
    public async Task The_refresh_cookie_is_httponly_and_only_used_when_the_client_opts_in()
    {
        var c = factory.CreateClient();
        var login = await Post(c, "/api/v1/auth/login", new { identifier = "demo.analyst", password = ApiFactory.DemoPassword }, ("X-CI-Cookie", "session"));
        var cookie = login.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith("ci_refresh="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("", (await Json(login)).GetProperty("data").GetProperty("refreshToken").GetString());
        var value = cookie.Split(';')[0];

        var viaCookie = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh") { Content = JsonContent.Create(new { }) };
        viaCookie.Headers.Add("Cookie", value);
        viaCookie.Headers.Add("X-CI-Cookie", "session");
        Assert.Equal(HttpStatusCode.OK, (await c.SendAsync(viaCookie)).StatusCode);

        // The same cookie without the opt-in header is ignored (it doubles as the CSRF guard).
        var noHeader = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh") { Content = JsonContent.Create(new { }) };
        noHeader.Headers.Add("Cookie", value);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SendAsync(noHeader)).StatusCode);
    }

    private async Task<HttpStatusCode> LogoutWith(string? bearer)
    {
        var c = factory.CreateClient();
        if (bearer is not null) c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return (await Post(c, "/api/v1/auth/logout")).StatusCode;
    }

    private static string Token(Func<SecurityTokenDescriptor, SecurityTokenDescriptor>? tweak = null, string key = ApiFactory.SigningKey, string? sub = null)
    {
        var now = DateTime.UtcNow;
        var d = new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.Issuer,
            Audience = ApiFactory.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(10),
            Claims = new Dictionary<string, object> { ["sub"] = sub ?? AnalystId.ToString(), ["role"] = new[] { "ANALYST" } },
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(tweak is null ? d : tweak(d));
    }

    [Fact]
    public async Task A_valid_token_passes_and_every_kind_of_bad_token_is_rejected()
    {
        Assert.Equal(HttpStatusCode.NoContent, await LogoutWith(Token()));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(null));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith("not.a.token"));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(Token(d => { d.Expires = DateTime.UtcNow.AddMinutes(-5); d.NotBefore = DateTime.UtcNow.AddMinutes(-10); d.IssuedAt = DateTime.UtcNow.AddMinutes(-10); return d; })));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(Token(d => { d.Audience = "someone-else"; return d; })));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(Token(d => { d.Issuer = "someone-else"; return d; })));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(Token(key: "a-different-signing-key-a-different-signing-key-0000")));
        Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(Token(sub: Guid.NewGuid().ToString())));   // a user that does not exist
    }

    [Fact]
    public async Task A_token_for_a_disabled_user_stops_working_at_once()
    {
        factory.Users.Get("demo.coo").UserStatusCode = "DISABLED";
        try { Assert.Equal(HttpStatusCode.Unauthorized, await LogoutWith(Token(sub: "22222222-2222-2222-2222-222222222222"))); }
        finally { factory.Users.Get("demo.coo").UserStatusCode = "ACTIVE"; }
    }

    [Fact]
    public async Task Health_live_is_open_and_ready_reports_a_missing_database_without_detail()
    {
        var c = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/health/live")).StatusCode);
        var ready = await c.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("application/problem+json", ready.Content.Headers.ContentType?.MediaType);
        var body = await ready.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret", body);
        Assert.DoesNotContain("Server=", body);
    }

    [Fact]
    public async Task An_unknown_route_is_a_problem_details_404_and_an_inbound_correlation_id_is_echoed()
    {
        var c = factory.CreateClient();
        var id = Guid.NewGuid();
        var req = new HttpRequestMessage(HttpMethod.Get, "/health/nothing-here");
        req.Headers.Add("X-Correlation-Id", id.ToString());
        var r = await c.SendAsync(req);
        Assert.Equal(id.ToString(), r.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }

    [Fact]
    public async Task Responses_carry_security_headers_and_api_responses_are_not_cacheable()
    {
        var r = await Post(factory.CreateClient(), "/api/v1/auth/login", new { identifier = "demo.analyst", password = ApiFactory.DemoPassword });
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", r.Headers.GetValues("Cache-Control").Single());
    }
}
