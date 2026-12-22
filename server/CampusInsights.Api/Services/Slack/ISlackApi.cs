using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

/// <summary>A message to post. <see cref="ThreadTs"/> makes it a reply under that message.</summary>
public sealed record SlackPost(string ChannelRef, string ClientMessageId, string FallbackText, string BlocksJson, string? ThreadTs = null);

/// <summary>Who a consent code turned out to be.</summary>
public sealed record SlackIdentity(string WorkspaceRef, string UserRef);

/// <summary>
/// The one seam to Slack (SIM-01). Nothing outside an implementation knows whether Slack is real. Permalinks and the install exchange are added with
/// the phases that use them.
/// </summary>
public interface ISlackApi
{
    /// <summary>chat.postMessage.</summary>
    Task<SlackReply> PostMessageAsync(SlackPost post, CancellationToken ct);
    /// <summary>chat.update.</summary>
    Task<SlackReply> UpdateMessageAsync(SlackPost post, string ts, CancellationToken ct);
    /// <summary>chat.postEphemeral: an answer only one member sees.</summary>
    Task<SlackReply> PostEphemeralAsync(SlackPost post, string userRef, CancellationToken ct);
    /// <summary>The account-link code exchange. Null when the code is unknown, used or old.</summary>
    Task<SlackIdentity?> ExchangeCodeAsync(string code, CancellationToken ct);
    /// <summary>conversations.open: the channel for a message to one member. Null when there is no such member.</summary>
    Task<string?> OpenDirectAsync(string userRef, CancellationToken ct);
    /// <summary>views.open. False when the trigger is unknown, used or older than three seconds.</summary>
    Task<bool> OpenViewAsync(string triggerId, string viewJson, CancellationToken ct);
    /// <summary>views.publish: one member's App Home.</summary>
    Task PublishHomeAsync(string userRef, string viewJson, CancellationToken ct);
    /// <summary>chat.unfurl: what is shown under the links in one message.</summary>
    Task<bool> UnfurlAsync(string channelRef, string ts, string unfurlsJson, CancellationToken ct);
    /// <summary>conversations.create. The new channel's reference, or null when it could not be made (name_taken among the reasons).</summary>
    Task<string?> CreateChannelAsync(string name, CancellationToken ct);
    /// <summary>conversations.archive.</summary>
    Task ArchiveChannelAsync(string channelRef, CancellationToken ct);
    /// <summary>auth.test.</summary>
    Task<SlackReply> AuthTestAsync(CancellationToken ct);
}
