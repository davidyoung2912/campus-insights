using Anthropic;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services.Ai;

/// <summary>Where the Claude key came from. Screens show this word, never the key or any part of it.</summary>
public enum ClaudeKeySource { None, Override, Configuration, Environment }

/// <summary>The one order in which the key is found, for Winston and Mycroft alike: the committed-empty <c>RemoteAnthropicApiKeyOverride</c> constant in Program.cs, then <c>Ai:ApiKey</c> (user-secrets or <c>Ai__ApiKey</c>), then <c>ANTHROPIC_API_KEY</c>.</summary>
public static class ClaudeKey
{
    public const string EnvironmentVariable = "ANTHROPIC_API_KEY";

    public static (string? Key, ClaudeKeySource Source) Resolve(AiOptions options, Func<string, string?> environment)
    {
        if (!string.IsNullOrWhiteSpace(options.ApiKey)) return (options.ApiKey, options.ApiKeyIsOverride ? ClaudeKeySource.Override : ClaudeKeySource.Configuration);
        var fromEnvironment = environment(EnvironmentVariable);
        return !string.IsNullOrWhiteSpace(fromEnvironment) ? (fromEnvironment, ClaudeKeySource.Environment) : (null, ClaudeKeySource.None);
    }
}

/// <summary>The only place a Claude client is made, so every caller resolves the key one way.</summary>
public interface IClaudeClientFactory
{
    /// <summary>Where the key comes from; <see cref="ClaudeKeySource.None"/> when there is none.</summary>
    ClaudeKeySource Source { get; }

    /// <summary>True when the model path is switched on and a key exists. False means the offline assistant and the templates answer.</summary>
    bool IsConfigured { get; }

    /// <summary>A client carrying the key. Throws when there is none: check <see cref="IsConfigured"/> first.</summary>
    AnthropicClient Create();
}

public sealed class ClaudeClientFactory(IOptions<AiOptions> options, Func<string, string?>? environment = null) : IClaudeClientFactory
{
    private readonly Func<string, string?> env = environment ?? Environment.GetEnvironmentVariable;

    public ClaudeKeySource Source => ClaudeKey.Resolve(options.Value, env).Source;

    public bool IsConfigured => options.Value.Enabled && Source != ClaudeKeySource.None;

    public AnthropicClient Create()
    {
        var (key, _) = ClaudeKey.Resolve(options.Value, env);
        if (key is null) throw new InvalidOperationException("No Claude key is configured.");
        return new AnthropicClient { ApiKey = key };
    }
}
