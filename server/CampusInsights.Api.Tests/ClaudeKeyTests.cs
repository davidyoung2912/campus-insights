using CampusInsights.Api.Services.Ai;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Tests;

/// <summary>The key resolves in one documented order, and with none the model path is off so the offline assistant answers.</summary>
public class ClaudeKeyTests
{
    private static string? NoEnv(string _) => null;
    private static string? Env(string name) => name == ClaudeKey.EnvironmentVariable ? "env-key" : null;

    [Fact]
    public void Override_wins_over_configuration_and_environment()
    {
        var (key, source) = ClaudeKey.Resolve(new AiOptions { ApiKey = "override-key", ApiKeyIsOverride = true }, Env);
        Assert.Equal("override-key", key);
        Assert.Equal(ClaudeKeySource.Override, source);
    }

    [Fact]
    public void Configuration_wins_over_environment()
    {
        var (key, source) = ClaudeKey.Resolve(new AiOptions { ApiKey = "config-key" }, Env);
        Assert.Equal("config-key", key);
        Assert.Equal(ClaudeKeySource.Configuration, source);
    }

    [Fact]
    public void Environment_is_used_when_nothing_else_is_set()
    {
        var (key, source) = ClaudeKey.Resolve(new AiOptions(), Env);
        Assert.Equal("env-key", key);
        Assert.Equal(ClaudeKeySource.Environment, source);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_key_is_no_key(string? blank)
    {
        var (key, source) = ClaudeKey.Resolve(new AiOptions { ApiKey = blank }, NoEnv);
        Assert.Null(key);
        Assert.Equal(ClaudeKeySource.None, source);
    }

    [Fact]
    public void With_no_key_the_model_path_is_off_and_create_refuses()
    {
        var factory = new ClaudeClientFactory(Options.Create(new AiOptions()), NoEnv);
        Assert.False(factory.IsConfigured);
        Assert.Throws<InvalidOperationException>(() => factory.Create());
        Assert.False(new AnthropicAiModel(Options.Create(new AiOptions()), factory, null!).IsConfigured);
    }

    [Fact]
    public void A_key_with_the_switch_off_is_still_not_configured()
    {
        var factory = new ClaudeClientFactory(Options.Create(new AiOptions { ApiKey = "k", Enabled = false }), NoEnv);
        Assert.Equal(ClaudeKeySource.Configuration, factory.Source);
        Assert.False(factory.IsConfigured);
    }

    [Fact]
    public void A_key_makes_the_model_path_available()
    {
        var factory = new ClaudeClientFactory(Options.Create(new AiOptions { ApiKey = "k" }), NoEnv);
        Assert.True(factory.IsConfigured);
        Assert.NotNull(factory.Create());
    }
}
