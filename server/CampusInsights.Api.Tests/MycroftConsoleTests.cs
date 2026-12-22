using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Tests;

/// <summary>The pure rules behind the administrator's settings, the pauses and event replay (M8).</summary>
public class MycroftAdminRulesTests
{
    private static readonly IReadOnlySet<string> Kinds = new HashSet<string>(["CREATE_ACTION", "ANNOTATE"]);

    [Fact]
    public void A_boolean_is_true_or_false_and_is_stored_lower_case()
    {
        var def = RuntimeSettingRules.Find(RuntimeSettingRules.WinstonEnabled)!;
        Assert.Equal("false", RuntimeSettingRules.Check(def, " False ", Kinds).Value);
        Assert.False(RuntimeSettingRules.Check(def, "yes", Kinds).Ok);
        Assert.False(RuntimeSettingRules.Check(def, null, Kinds).Ok);
    }

    [Fact]
    public void The_kinds_list_accepts_only_known_kinds_sorted_without_repeats()
    {
        var def = RuntimeSettingRules.Find(RuntimeSettingRules.WinstonDisabledKinds)!;
        Assert.Equal("ANNOTATE,CREATE_ACTION", RuntimeSettingRules.Check(def, "CREATE_ACTION, ANNOTATE,ANNOTATE", Kinds).Value);
        Assert.True(RuntimeSettingRules.Check(def, "", Kinds).Ok);
        var bad = RuntimeSettingRules.Check(def, "DROP_TABLE", Kinds);
        Assert.False(bad.Ok);
        Assert.Contains("DROP_TABLE", bad.Problem);
        Assert.False(RuntimeSettingRules.Check(def, new string('A', 401), Kinds).Ok);
    }

    [Fact]
    public void An_administrators_change_wins_over_the_configuration_which_wins_over_the_default()
    {
        var def = RuntimeSettingRules.Find(RuntimeSettingRules.WinstonEnabled)!;
        Assert.Equal(("false", SettingSources.Database), RuntimeSettingRules.Effective(def, "false", "true"));
        Assert.Equal(("false", SettingSources.Configuration), RuntimeSettingRules.Effective(def, null, "false"));
        Assert.Equal(("true", SettingSources.Default), RuntimeSettingRules.Effective(def, null, null));
    }

    [Fact]
    public void Winston_switches_lay_the_changes_over_the_file()
    {
        var file = new WinstonOptions { Enabled = true, DisabledKinds = ["ANNOTATE"] };
        var none = RuntimeSettingRules.Winston(new Dictionary<string, string>(), file);
        Assert.True(none.Enabled);
        Assert.Equal(["ANNOTATE"], none.DisabledKinds);
        var changed = RuntimeSettingRules.Winston(new Dictionary<string, string> { [RuntimeSettingRules.WinstonEnabled] = "false", [RuntimeSettingRules.WinstonDisabledKinds] = "" }, file);
        Assert.False(changed.Enabled);
        Assert.Empty(changed.DisabledKinds);
    }

    [Fact]
    public void A_stage_is_paused_by_a_change_or_by_the_configuration_and_the_change_wins()
    {
        var on = new Dictionary<string, string> { [RuntimeSettingRules.PauseCode("Evaluator")] = "true" };
        Assert.True(RuntimeSettingRules.StagePaused(on, "Evaluator", null));
        Assert.False(RuntimeSettingRules.StagePaused(on, "Planner", null));
        Assert.True(RuntimeSettingRules.StagePaused(new Dictionary<string, string>(), "Planner", "true"));
        Assert.False(RuntimeSettingRules.StagePaused(new Dictionary<string, string> { [RuntimeSettingRules.PauseCode("Planner")] = "false" }, "Planner", "true"));
        Assert.False(RuntimeSettingRules.StagePaused(new Dictionary<string, string>(), "Planner", "not a bool"));
    }

    [Fact]
    public void A_campus_app_is_on_unless_switched_off_and_an_unreadable_value_leaves_it_on()
    {
        var none = new Dictionary<string, string>();
        Assert.True(RuntimeSettingRules.AppEnabled(none, "family", null));
        Assert.False(RuntimeSettingRules.AppEnabled(none, "family", "false"));
        Assert.True(RuntimeSettingRules.AppEnabled(none, "family", "banana"));
        Assert.True(RuntimeSettingRules.AppEnabled(new Dictionary<string, string> { [RuntimeSettingRules.AppCode("crew")] = "true" }, "crew", "false"));
        Assert.False(RuntimeSettingRules.AppEnabled(new Dictionary<string, string> { [RuntimeSettingRules.AppCode("crew")] = "false" }, "crew", null));
        foreach (var (app, _) in RuntimeSettingRules.SwitchableApps) Assert.NotNull(RuntimeSettingRules.Find(RuntimeSettingRules.AppCode(app)));
    }

    [Theory]
    [InlineData("FAMILY", "family")]
    [InlineData("VENDOR", "crew")]
    [InlineData("PROSPECT", "leasing")]
    [InlineData("CONNECT", "connect")]
    [InlineData("LEASING_STAFF", "leasing")]
    [InlineData("RESIDENT", null)]
    [InlineData("EMPLOYEE", null)]
    public void Only_the_four_outside_audiences_have_an_app_switch(string domain, string? app) => Assert.Equal(app, RuntimeSettingRules.AppForDomain(domain));

    [Fact]
    public void The_public_leasing_prefix_is_the_one_the_endpoints_use()
    {
        Assert.True(AppSwitchMiddleware.IsPublicLeasing(new PathString("/api/v1/leasing/public/properties")));
        Assert.False(AppSwitchMiddleware.IsPublicLeasing(new PathString("/api/v1/leasing/me")));
    }

    [Fact]
    public void Every_stage_that_can_be_paused_is_a_real_worker_and_has_a_setting()
    {
        foreach (var (stage, _, _) in RuntimeSettingRules.PausableStages)
            Assert.NotNull(RuntimeSettingRules.Find(RuntimeSettingRules.PauseCode(stage)));
        Assert.Equal(RuntimeSettingRules.PausableStages.Count + RuntimeSettingRules.SwitchableApps.Count + 2, RuntimeSettingRules.Editable.Count);
    }

    [Theory]
    [InlineData("PLANNED", true)]
    [InlineData("SKIPPED", true)]
    [InlineData("FAILED", true)]
    [InlineData("POISON", true)]
    [InlineData("PENDING", false)]
    [InlineData("CLAIMED", false)]
    [InlineData(null, false)]
    public void Only_a_processed_event_can_be_replayed(string? status, bool expected) => Assert.Equal(expected, EventReplayRules.CanReplay(status));

    [Fact]
    public async Task The_cache_is_dropped_on_invalidate_and_a_failing_store_keeps_the_configuration()
    {
        var services = new ServiceCollection();
        var store = new FakeRuntimeSettingStore();
        services.AddSingleton<Data.IRuntimeSettingStore>(store);
        var live = new RuntimeSettings(services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), Options.Create(new WinstonOptions()), new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Assert.True((await live.WinstonAsync(default)).Enabled);
        await store.UpsertAsync(RuntimeSettingRules.WinstonEnabled, "false", "BOOL", "x", Guid.NewGuid(), DateTime.UtcNow, default);
        Assert.True((await live.WinstonAsync(default)).Enabled); // still cached
        live.Invalidate();
        Assert.False((await live.WinstonAsync(default)).Enabled);

        var broken = new RuntimeSettings(new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), Options.Create(new WinstonOptions()), new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        Assert.True((await broken.WinstonAsync(default)).Enabled);
        Assert.False(await broken.StagePausedAsync("Planner", default));
    }
}

/// <summary>The administrator's console endpoints (M8): who may read or change, what is audited, and that a change to Winston's switch is seen by everyone.</summary>
public class MycroftConsoleApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Regex InternalKey = new(@"""\w+Key""\s*:", RegexOptions.Compiled);
    private const string Root = "/api/v1/admin/mycroft";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Theory]
    [InlineData("/admin/mycroft/configuration")]
    [InlineData("/admin/mycroft/delivery")]
    [InlineData("/admin/mycroft/findings/1a2b3c4d-0000-4000-8000-00000000b001")]
    [InlineData("/admin/winston/briefing")]
    [InlineData("/admin/winston/evaluation")]
    public async Task The_data_administrator_reads_and_nobody_else_does(string path)
    {
        var ok = await (await As("demo.dataadmin")).GetAsync("/api/v1" + path);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(InternalKey.IsMatch(await ok.Content.ReadAsStringAsync()), "an internal key is exposed");
        foreach (var who in new[] { "demo.analyst", "demo.coo" })
            Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1" + path)).StatusCode);
    }

    [Fact]
    public async Task Switching_Winston_off_is_audited_seen_by_everyone_and_undone_by_clearing()
    {
        var admin = await As("demo.dataadmin");
        var put = await admin.PutAsJsonAsync($"{Root}/configuration/winston.enabled", new { value = "false" });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Contains("SETTING_CHANGED", factory.MycroftAdmin.Audited);

        var pages = await JsonDocument.ParseAsync(await (await (await As("demo.analyst")).GetAsync("/api/v1/winston/pages")).Content.ReadAsStreamAsync());
        Assert.False(pages.RootElement.GetProperty("data").GetProperty("enabled").GetBoolean());

        var config = await JsonDocument.ParseAsync(await put.Content.ReadAsStreamAsync());
        var item = config.RootElement.GetProperty("data").GetProperty("items").EnumerateArray().First(i => i.GetProperty("code").GetString() == "winston.enabled");
        Assert.Equal("DATABASE", item.GetProperty("source").GetString());
        Assert.Equal("false", item.GetProperty("value").GetString());

        Assert.Equal(HttpStatusCode.OK, (await admin.DeleteAsync($"{Root}/configuration/winston.enabled")).StatusCode);
        Assert.Contains("SETTING_CLEARED", factory.MycroftAdmin.Audited);
        pages = await JsonDocument.ParseAsync(await (await (await As("demo.analyst")).GetAsync("/api/v1/winston/pages")).Content.ReadAsStreamAsync());
        Assert.True(pages.RootElement.GetProperty("data").GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task A_bad_value_or_an_unknown_setting_is_refused_and_a_reader_without_the_change_permission_cannot_write()
    {
        var admin = await As("demo.dataadmin");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Root}/configuration/winston.enabled", new { value = "maybe" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Root}/configuration/winston.disabledKinds", new { value = "DROP_TABLE" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"{Root}/configuration/mycroft.capture.pollMs", new { value = "1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.analyst")).PutAsJsonAsync($"{Root}/configuration/winston.enabled", new { value = "false" })).StatusCode);
    }

    [Fact]
    public async Task Replay_puts_back_a_processed_event_audits_it_and_refuses_one_not_yet_processed()
    {
        var admin = await As("demo.dataadmin");
        var ok = await admin.PostAsync($"{Root}/events/{FakeMycroftConsoleStore.ReplayableEvent}/replay", null);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Contains(FakeMycroftConsoleStore.ReplayableEvent, factory.MycroftConsole.Replayed);
        Assert.Contains("EVENT_REPLAYED", factory.MycroftAdmin.Audited);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Root}/events/{FakeMycroftConsoleStore.WaitingEvent}/replay", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"{Root}/events/{Guid.NewGuid()}/replay", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.analyst")).PostAsync($"{Root}/events/{FakeMycroftConsoleStore.ReplayableEvent}/replay", null)).StatusCode);
    }

    [Fact]
    public async Task A_finding_shows_its_audience_and_its_deliveries_and_an_unknown_one_is_not_found()
    {
        var admin = await As("demo.dataadmin");
        using var doc = await JsonDocument.ParseAsync(await (await admin.GetAsync($"{Root}/findings/{FakeMycroftConsoleStore.FindingId}")).Content.ReadAsStreamAsync());
        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(1, data.GetProperty("audience").GetArrayLength());
        Assert.Equal("FAILED", data.GetProperty("deliveries")[0].GetProperty("statusCode").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Root}/findings/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Delivery_counts_failures_and_the_live_connection_count_without_naming_a_connection()
    {
        using var doc = await JsonDocument.ParseAsync(await (await (await As("demo.dataadmin")).GetAsync($"{Root}/delivery")).Content.ReadAsStreamAsync());
        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(24, data.GetProperty("windowHours").GetInt32());
        Assert.Equal(1, data.GetProperty("failures").GetArrayLength());
        Assert.True(data.GetProperty("hubConnections").GetInt32() >= 0);
        Assert.Equal(10, data.GetProperty("feed").GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task A_monitor_malformed_code_is_not_found_not_a_query()
    {
        var admin = await As("demo.dataadmin");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Root}/rules/x'; DROP TABLE y;--")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Root}/rules/ZZZ-999")).StatusCode);
    }
}
