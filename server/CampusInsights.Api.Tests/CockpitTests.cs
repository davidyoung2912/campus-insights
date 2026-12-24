using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>An action store holding one open exception for Harborstone and no actions, so the cockpit queues can be tested without SQL Server. Writes are not used by these tests.</summary>
public sealed class CockpitActionStore : IActionStore
{
    public static readonly Guid ExceptionId = Guid.Parse("e0000000-0000-0000-0000-000000000001");

    public List<ExceptionRow> Exceptions { get; } =
    [
        new() { ExceptionId = ExceptionId, ExceptionCode = "EX-1", ExceptionTypeCode = "LEASING_PACE_BEHIND", SeverityCode = "HIGH", StatusCode = "OPEN", PropertyId = FakeReferenceStore.Harborstone,
            PropertyName = "Harborstone", Title = "Pace behind target", DetectedAtUtc = new DateTime(2026, 10, 30, 0, 0, 0, DateTimeKind.Utc) },
    ];

    public Task<(IReadOnlyList<ExceptionRow> Items, int Total)> ExceptionsAsync(long userKey, DateTime now, ExceptionFilter f, int skip, int take, CancellationToken ct)
    {
        var all = Exceptions.Where(e => f.Status is null || e.StatusCode == f.Status).ToList();
        return Task.FromResult<(IReadOnlyList<ExceptionRow>, int)>((all.Skip(skip).Take(take).ToList(), all.Count));
    }

    public Task<(IReadOnlyList<ActionRow> Items, int Total)> ActionsAsync(long userKey, DateTime now, ActionFilter f, Guid? exceptionId, int skip, int take, CancellationToken ct)
        => Task.FromResult<(IReadOnlyList<ActionRow>, int)>(([], 0));

    public Task<ActionCounts> ActionCountsAsync(long userKey, DateTime now, DateOnly today, Guid? regionId, Guid? propertyId, CancellationToken ct)
        => Task.FromResult(new ActionCounts(0, 0));

    public Task<ExceptionRow?> ExceptionAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid?> CreateExceptionAsync(long userKey, DateTime now, NewException e, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> SetExceptionStatusAsync(long userKey, DateTime now, Guid exceptionId, string expectedStatus, string newStatus, DateTime? resolvedAtUtc, CancellationToken ct) => throw new NotSupportedException();
    public Task<ActionRow?> ActionAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct) => throw new NotSupportedException();
    public Task<(WriteResult Result, Guid? ActionId)> CreateActionAsync(long userKey, DateTime now, NewAction a, CancellationToken ct) => throw new NotSupportedException();
    public Task<WriteResult> UpdateActionAsync(long userKey, DateTime now, Guid actionId, ActionChange change, CancellationToken ct) => throw new NotSupportedException();
    public Task<CommentRow?> AddCommentAsync(long userKey, DateTime now, Guid actionId, string text, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyList<CommentRow>?> CommentsAsync(long userKey, DateTime now, Guid actionId, int take, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyList<AssigneeRow>?> AssigneesAsync(long userKey, DateTime now, Guid propertyId, int take, CancellationToken ct) => throw new NotSupportedException();
    public Task<(IReadOnlyList<NotificationRow> Items, int Total)> NotificationsAsync(long userKey, bool unreadOnly, int skip, int take, CancellationToken ct) => throw new NotSupportedException();
    public Task<NotificationRow?> MarkNotificationReadAsync(long userKey, DateTime now, Guid notificationId, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>The pure workspace configuration (E11-S01): what each persona gets, filtered by what the person may do.</summary>
public class WorkspaceCatalogTests
{
    private static readonly IReadOnlySet<string> Everything = new HashSet<string>
        { PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ActionsWrite, PermissionCodes.ReportsExport };

    [Fact]
    public void The_executive_and_coo_have_their_own_home_dashboards_and_anyone_else_gets_the_default()
    {
        Assert.Equal("executive", WorkspaceCatalog.For("EXECUTIVE").HomeDashboard);
        Assert.Equal("operations", WorkspaceCatalog.For("coo").HomeDashboard);
        Assert.Equal("leasing", WorkspaceCatalog.For("ANALYST").HomeDashboard);
        Assert.Equal("property", WorkspaceCatalog.For("PROPERTY_MANAGER").HomeDashboard);
        Assert.Equal("platform", WorkspaceCatalog.For("DATA_ADMIN").HomeDashboard);
        Assert.Null(WorkspaceCatalog.For(null).HomeDashboard);
        Assert.Same(WorkspaceCatalog.Default, WorkspaceCatalog.For("CFO"));
    }

    [Fact]
    public void Every_configured_tab_exists_and_every_entry_is_versioned()
    {
        foreach (var c in new[] { WorkspaceCatalog.Executive, WorkspaceCatalog.Coo, WorkspaceCatalog.Default })
        {
            Assert.Equal(c.Tabs, WorkspaceCatalog.NavigationFor(c, Everything).Select(t => t.Key));
            Assert.True(c.Version >= 1);
            Assert.StartsWith("/", c.HomeRoute);
        }
    }

    [Fact]
    public void A_tab_without_permission_is_dropped_and_home_and_me_always_remain()
    {
        Assert.Equal(["home", "me"], WorkspaceCatalog.NavigationFor(WorkspaceCatalog.Executive, new HashSet<string>()).Select(t => t.Key));
        Assert.Equal(["home", "performance", "analysis", "me"], WorkspaceCatalog.NavigationFor(WorkspaceCatalog.Coo, new HashSet<string> { PermissionCodes.PortfolioRead }).Select(t => t.Key));
    }

    [Fact]
    public void Permitted_actions_follow_permissions()
    {
        Assert.Contains("report.export", WorkspaceCatalog.ActionsFor(WorkspaceCatalog.Executive, Everything));
        var writeOnly = WorkspaceCatalog.ActionsFor(WorkspaceCatalog.Executive, new HashSet<string> { PermissionCodes.ActionsWrite });
        Assert.Contains("action.create", writeOnly);
        Assert.DoesNotContain("report.export", writeOnly);
        Assert.Empty(WorkspaceCatalog.ActionsFor(WorkspaceCatalog.Executive, new HashSet<string>()));
    }

    [Fact]
    public void The_home_dashboard_opens_only_with_the_permissions_its_endpoint_needs()
    {
        Assert.True(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Coo, Everything));
        Assert.False(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Coo, new HashSet<string> { PermissionCodes.PortfolioRead }));
        Assert.False(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Default, Everything));
    }

    [Fact]
    public void Widget_keys_are_unique_within_a_persona()
    {
        foreach (var c in new[] { WorkspaceCatalog.Executive, WorkspaceCatalog.Coo })
            Assert.Equal(c.Widgets.Count, c.Widgets.Distinct(StringComparer.Ordinal).Count());
    }
}

/// <summary>The workspace and the two cockpit dashboards through the real pipeline over the fixture stores.</summary>
public class CockpitApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string AsOf = "asOfDate=2026-10-31";
    private static readonly string[] Paths = ["/api/v1/dashboards/executive", "/api/v1/dashboards/operations"];

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static JsonElement Widget(JsonElement data, string key) => data.GetProperty("widgets").EnumerateArray().Single(w => w.GetProperty("key").GetString() == key);

    private static string[] Keys(JsonElement data) => data.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()!).ToArray();

    [Fact]
    public async Task Anonymous_callers_get_401_and_users_without_leasing_read_get_403()
    {
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(p)).StatusCode);
        foreach (var who in new[] { "demo.cfo", "demo.dataadmin" })
        {
            var c = await As(who);
            foreach (var p in Paths) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{p}?{AsOf}")).StatusCode);
        }
    }

    [Fact]
    public async Task The_executive_cockpit_has_the_scorecard_the_briefing_the_movements_and_the_exception_queue()
    {
        var data = (await Json(await (await As("demo.analyst")).GetAsync($"{Paths[0]}?{AsOf}"))).GetProperty("data");
        Assert.Equal(("EXECUTIVE", "P01"), (data.GetProperty("dashboardCode").GetString(), data.GetProperty("personaCode").GetString()));
        Assert.Equal(["executive-kpis", "executive-briefing", "portfolio-scorecard", "material-movements", "occupancy-trend", "exception-queue"], Keys(data));
        Assert.Equal(5, Widget(data, "executive-kpis").GetProperty("kpis").GetArrayLength());
        Assert.Equal(5, Widget(data, "portfolio-scorecard").GetProperty("table").GetProperty("rows").GetArrayLength());
        var text = Widget(data, "executive-briefing").GetProperty("text").GetString()!;
        Assert.Contains("Leasing pace is 61.8% of target beds, 6.2 percentage points ahead of the same point last year.", text);
        Assert.Contains("Physical occupancy is 90.1%", text);
        Assert.Contains("104 rentable beds have no lease.", text);
        Assert.Contains("1 open exception needs attention.", text);
        var queue = Widget(data, "exception-queue");
        Assert.Equal("EXCEPTION_LIST", queue.GetProperty("widgetType").GetString());
        Assert.Equal(CockpitActionStore.ExceptionId, queue.GetProperty("items")[0].GetProperty("exceptionId").GetGuid());
    }

    [Fact]
    public async Task Material_movements_list_only_large_changes_largest_first()
    {
        var data = (await Json(await (await As("demo.analyst")).GetAsync($"{Paths[0]}?{AsOf}"))).GetProperty("data");
        var moves = Widget(data, "material-movements").GetProperty("items").EnumerateArray().Select(i => i.GetProperty("value").GetDecimal()).ToList();
        Assert.All(moves, m => Assert.True(Math.Abs(m) >= DashboardParameters.MaterialMovementPoints));
        Assert.Equal(moves.OrderByDescending(Math.Abs).ToList(), moves);
    }

    [Fact]
    public async Task The_operations_cockpit_ranks_properties_needing_attention_and_is_limited_to_the_coos_scope()
    {
        var analyst = (await Json(await (await As("demo.analyst")).GetAsync($"{Paths[1]}?{AsOf}"))).GetProperty("data");
        Assert.Equal(("OPERATIONS", "P02"), (analyst.GetProperty("dashboardCode").GetString(), analyst.GetProperty("personaCode").GetString()));
        Assert.Equal(new[] { "operations-kpis", "operations-briefing", "properties-needing-attention", "property-comparison", "occupancy-trend", "occupied-waffle", "exception-queue", "action-queue" }.Order(), Keys(analyst).Order());
        var values = Widget(analyst, "properties-needing-attention").GetProperty("items").EnumerateArray()
            .Where(i => i.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.Number).Select(i => i.GetProperty("value").GetDecimal()).ToList();
        Assert.Equal(values.Order().ToList(), values);

        var coo = (await Json(await (await As("demo.coo")).GetAsync($"{Paths[1]}?{AsOf}"))).GetProperty("data");
        var rows = Widget(coo, "property-comparison").GetProperty("table").GetProperty("rows").EnumerateArray().ToList();
        Assert.Single(rows);
        Assert.Equal("Strong", rows[0].GetProperty("property").GetString());
    }

    [Fact]
    public async Task The_cockpits_expose_no_internal_keys()
    {
        var c = await As("demo.analyst");
        foreach (var p in Paths)
        {
            var text = await (await c.GetAsync($"{p}?{AsOf}")).Content.ReadAsStringAsync();
            Assert.DoesNotContain("userKey", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task The_workspace_names_the_coo_home_dashboard_widgets_and_actions_and_gives_others_the_plain_home()
    {
        var coo = (await Json(await (await As("demo.coo")).GetAsync("/api/v1/workspace"))).GetProperty("data");
        Assert.Equal("operations", coo.GetProperty("homeDashboard").GetString());
        Assert.Equal("Operations cockpit", coo.GetProperty("workspaceTitle").GetString());
        Assert.Equal(2, coo.GetProperty("configVersion").GetInt32());
        Assert.Contains("exception-queue", coo.GetProperty("homeWidgets").EnumerateArray().Select(w => w.GetString()));
        Assert.Contains("report.export", coo.GetProperty("permittedActions").EnumerateArray().Select(w => w.GetString()));
        Assert.Equal("PRIOR_YEAR", coo.GetProperty("defaultFilters").GetProperty("comparison").GetString());

        var cfo = (await Json(await (await As("demo.cfo")).GetAsync("/api/v1/workspace"))).GetProperty("data");
        Assert.False(cfo.TryGetProperty("homeDashboard", out _));
        Assert.Empty(cfo.GetProperty("homeWidgets").EnumerateArray());
    }

    private static readonly string[] MatrixRoutes =
    [
        "/api/v1/dashboards/leasing", "/api/v1/dashboards/regional", "/api/v1/dashboards/executive", "/api/v1/dashboards/operations", "/api/v1/exceptions", "/api/v1/workspace",
    ];

    /// <summary>
    /// The allowed and denied matrix for the Phase 8 routes beside the earlier dashboards: a user with PORTFOLIO.READ and LEASING.READ may open every dashboard, a finance user
    /// (PORTFOLIO.READ only) gets the exception list but no leasing dashboard, and a data administrator gets identity only. Anonymous callers get 401 everywhere.
    /// </summary>
    public static IEnumerable<object[]> Matrix()
    {
        var expected = new Dictionary<string, HttpStatusCode[]>
        {
            ["demo.analyst"] = [HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK],
            ["demo.coo"] = [HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK],
            ["demo.cfo"] = [HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.OK],
            ["demo.dataadmin"] = [HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.OK],
            ["anonymous"] = Enumerable.Repeat(HttpStatusCode.Unauthorized, 6).ToArray(),
        };
        foreach (var (who, statuses) in expected)
            for (var i = 0; i < MatrixRoutes.Length; i++) yield return [who, MatrixRoutes[i], (int)statuses[i]];
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public async Task Every_user_gets_the_expected_answer_on_every_route(string who, string path, int status)
    {
        var c = who == "anonymous" ? factory.CreateClient() : await As(who);
        var url = path.Contains("/dashboards/") ? $"{path}?{AsOf}" : path;
        Assert.Equal((HttpStatusCode)status, (await c.GetAsync(url)).StatusCode);
    }
}
