using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

/// <summary>
/// What a person asks from Slack (collaboration SL4). Commands, shortcuts and modal submits are answered inside the request, because Slack waits three seconds;
/// App Home and link previews are done by the delivery worker.
/// </summary>
public interface ISlackInteractive
{
    /// <summary>The reply for the asker alone, or null when a modal was opened instead.</summary>
    Task<string?> CommandAsync(SlackCommand command, CancellationToken ct);
    Task ShortcutAsync(SlackShortcut shortcut, CancellationToken ct);
    /// <summary>The <c>response_action</c> body, or null to close the modal.</summary>
    Task<string?> SubmitAsync(SlackSubmission submission, CancellationToken ct);
    Task HomeOpenedAsync(string workspaceRef, string userRef, CancellationToken ct);
    Task LinkSharedAsync(SlackEventCall call, CancellationToken ct);
}

/// <summary>
/// Each request runs as the linked person through the same service the app's own screen uses, so permission and scope are the app's. Lists carry a kind, a
/// reference, a date and a link: never a title. Nothing typed is kept or written to the audit log.
/// </summary>
public sealed class SlackInteractive(ISlackInteractiveStore store, ISlackInboundStore inbound, IUserStore users, IIdentityStore identity, IInboxStore inbox,
    ICollaborationStore collaboration, IReviewStore reviews, IResponsibilityService responsibilities, IActionService actions, IEarlyWarningService warnings,
    IIncidentService incidents, IThreadService threads, IThreadStore threadStore, ISlackApi api, SlackOptions options, IAuditLog audit, IClock clock, ISlackConnectStore connect) : ISlackInteractive
{
    private const string Slow = "That took too long to open. Run it again.";
    private const string NoPlaces = "You have no property to choose. Nothing was changed.";

    public async Task<string?> CommandAsync(SlackCommand command, CancellationToken ct)
    {
        if (!await store.ClaimAsync("COMMAND", $"C:{command.WorkspaceRef}:{command.TriggerId}", clock.UtcNow, ct)) return null;
        var person = await PersonAsync(command.WorkspaceRef, command.UserRef, ct);
        if (person is not { User: { } user }) return Refused(person);
        // A shared channel is the other organisation's too (SL5).
        if (await connect.IsSharedChannelAsync(command.ChannelRef, ct)) return Say("Campus One does not answer in channels shared with another organisation.");
        var have = person.Permissions;
        try
        {
            var reply = command.Verb switch
            {
                SlackVerbs.MyWork => SlackInteractiveRules.Reply("My work", SlackInteractiveRules.Lanes(await LanesAsync(user, have, ct), options.AppBaseUrl)),
                SlackVerbs.FindProperty => await FindAsync(user, have, command.Argument, ct),
                SlackVerbs.WhoHandles => await WhoAsync(user, have, command.Argument, ct),
                SlackVerbs.HeadsUp => await OpenAsync(user, have, PermissionCodes.PortfolioRead, command.TriggerId, places => HeadsUp(places, null), ct),
                SlackVerbs.FollowUp => await OpenAsync(user, have, PermissionCodes.ActionsWrite, command.TriggerId, places => SlackInteractiveRules.FollowUpModal(places), ct),
                SlackVerbs.Incident => await OpenAsync(user, have, PermissionCodes.IncidentManage, command.TriggerId, SlackInteractiveRules.IncidentModal, ct),
                _ => SlackInteractiveRules.Reply("What you can ask", SlackInteractiveRules.Help()),
            };
            await AuditAsync(user, "SLACK_COMMAND", new { verb = command.Verb }, AuditOutcome.Success, ct);
            return reply;
        }
        catch (ApiException e)
        {
            await AuditAsync(user, "SLACK_COMMAND", new { verb = command.Verb, status = e.Status }, AuditOutcome.Failure, ct);
            return Say(e.Status == StatusCodes.Status403Forbidden ? SlackResults.Text(SlackResults.Forbidden) : SlackResults.Text(SlackResults.Failed));
        }
    }

    public async Task ShortcutAsync(SlackShortcut shortcut, CancellationToken ct)
    {
        if (!await store.ClaimAsync("SHORTCUT", $"S:{shortcut.WorkspaceRef}:{shortcut.TriggerId}", clock.UtcNow, ct)) return;
        var person = await PersonAsync(shortcut.WorkspaceRef, shortcut.UserRef, ct);
        string? problem;
        if (person is not { User: { } user }) problem = SlackResults.Text(person.Refusal!);
        else
        {
            var have = person.Permissions;
            string? reply = null;
            switch (shortcut.CallbackId)
            {
                case SlackCallbacks.ShortcutAdd:
                    var records = await RecordsAsync(user, have, ct);
                    problem = shortcut.Text.Length == 0 ? "That message has no words to copy." : records.Count == 0 ? "You have no open record to add it to."
                        : await api.OpenViewAsync(shortcut.TriggerId, SlackInteractiveRules.AddModal(records, shortcut.Text), ct) ? null : Slow;
                    break;
                case SlackCallbacks.ShortcutFollowUp:
                    reply = await OpenAsync(user, have, PermissionCodes.ActionsWrite, shortcut.TriggerId, places => SlackInteractiveRules.FollowUpModal(places, shortcut.Text), ct);
                    problem = null;
                    break;
                default:
                    reply = await OpenAsync(user, have, PermissionCodes.PortfolioRead, shortcut.TriggerId, places => HeadsUp(places, shortcut.Text), ct);
                    problem = null;
                    break;
            }
            if (reply is not null) await api.PostEphemeralAsync(Ephemeral(shortcut.ChannelRef, shortcut.TriggerId, reply), shortcut.UserRef, ct);
            await AuditAsync(user, "SLACK_SHORTCUT", new { shortcut = shortcut.CallbackId }, AuditOutcome.Success, ct);
        }
        if (problem is not null) await api.PostEphemeralAsync(Ephemeral(shortcut.ChannelRef, shortcut.TriggerId, Say(problem)), shortcut.UserRef, ct);
    }

    public async Task<string?> SubmitAsync(SlackSubmission submission, CancellationToken ct)
    {
        var dedup = $"V:{submission.WorkspaceRef}:{submission.ViewId}:{submission.Hash}";
        if (!await store.ClaimAsync("VIEW", dedup, clock.UtcNow, ct)) return null;
        var person = await PersonAsync(submission.WorkspaceRef, submission.UserRef, ct);
        if (person is not { User: { } user }) return SlackInteractiveRules.Updated(SlackResults.Text(person.Refusal!));
        try
        {
            var done = await RunAsync(user, person.Permissions, submission, ct);
            await AuditAsync(user, "SLACK_MODAL", new { form = submission.CallbackId }, AuditOutcome.Success, ct);
            return SlackInteractiveRules.Updated(done);
        }
        catch (ApiException e) when (e.Status == StatusCodes.Status400BadRequest)
        {
            // The form stays open to be put right, so this send does not count.
            await store.ReleaseAsync(dedup, ct);
            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (field, problems) in e.Errors ?? new Dictionary<string, string[]>())
                errors[SlackInteractiveRules.BlockOf(field, submission.CallbackId)] = problems.FirstOrDefault() ?? e.Title;
            if (errors.Count == 0) errors[SlackInteractiveRules.BlockOf("", submission.CallbackId)] = e.Title;
            return SlackInteractiveRules.Errors(errors);
        }
        catch (ApiException e)
        {
            await AuditAsync(user, "SLACK_MODAL", new { form = submission.CallbackId, status = e.Status }, AuditOutcome.Failure, ct);
            return SlackInteractiveRules.Updated(SlackResults.Text(e.Status switch
            {
                StatusCodes.Status403Forbidden => SlackResults.Forbidden,
                StatusCodes.Status404NotFound => SlackResults.NotFound,
                _ => SlackResults.Failed,
            }));
        }
    }

    private async Task<string> RunAsync(UserRecord user, IReadOnlySet<string> have, SlackSubmission s, CancellationToken ct)
    {
        string? Value(string block) => s.Values.GetValueOrDefault(block);
        Guid Property() => Guid.TryParse(Value("property"), out var id) ? id : throw Field("propertyId", "Choose a property.");
        DateOnly? Date() => DateOnly.TryParseExact(Value("date"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        void Require(string permission)
        {
            if (!have.Contains(permission)) throw ApiException.Forbidden();
        }

        switch (s.CallbackId)
        {
            case SlackCallbacks.HeadsUp:
                Require(PermissionCodes.PortfolioRead);
                await warnings.RaiseHeadsUpAsync(user, have, new HeadsUpRequest(Property(), Value("duty"), Value("text"), Date()), ct);
                return $"Heads-up raised. {SlackInteractiveRules.Link(options.AppBaseUrl, "/work/ahead", "See what is coming")}";
            case SlackCallbacks.FollowUp:
                Require(PermissionCodes.ActionsWrite);
                var action = await actions.CreateActionAsync(user, new ActionCreateRequest(Value("title"), null, Value("priority"), Date(), user.PublicId, Property(), null, null), ct);
                return $"Action made and assigned to you. {SlackInteractiveRules.Link(options.AppBaseUrl, $"/work/actions/{action.ActionId:D}", "Open it")}";
            case SlackCallbacks.Incident:
                Require(PermissionCodes.IncidentManage);
                var declared = await incidents.DeclareAsync(user, have, new IncidentDeclareRequest(Value("type"), Value("severity"), Value("title"), [Property()]), ct);
                return $"Incident declared. {SlackInteractiveRules.Link(options.AppBaseUrl, $"/work/incidents/{declared.Summary.Id:D}", "Open it")}";
            case SlackCallbacks.AddToRecord:
                var record = SlackInteractiveRules.Record(Value("record")) ?? throw Field("record", "Choose a record.");
                var text = Value("text")?.Trim() is { Length: > 0 and <= SlackInteractiveRules.MaxCopiedText } words ? words
                    : throw Field("text", $"Keep 1 to {SlackInteractiveRules.MaxCopiedText} characters.");
                await threads.PostAsync(user, have, new ThreadPostRequest(record.Type, record.Id, MessageTypes.Comment, SlackInteractiveRules.CopiedPrefix + text, null, null, null, null), ct);
                return "Added to the record's conversation.";
            default:
                throw ApiException.NotFound();
        }
    }

    public async Task HomeOpenedAsync(string workspaceRef, string userRef, CancellationToken ct)
    {
        var person = await PersonAsync(workspaceRef, userRef, ct);
        var lines = person is { User: { } user }
            ? SlackInteractiveRules.Lanes(await LanesAsync(user, person.Permissions, ct), options.AppBaseUrl)
            : (IReadOnlyList<string>)["Connect your Slack account in Campus One to see your open items here."];
        await api.PublishHomeAsync(userRef, SlackInteractiveRules.Home(lines, options.AppBaseUrl, clock.UtcNow), ct);
    }

    public async Task LinkSharedAsync(SlackEventCall call, CancellationToken ct)
    {
        if (call is not { WorkspaceRef: { } workspace, ChannelRef: { } channel, MessageTs: { } ts, UserRef: { } userRef }) return;
        var links = (call.Links ?? []).Select(u => SlackInteractiveRules.Link(u, options.AppBaseUrl)).OfType<SlackRecordLink>().Take(SlackInteractiveRules.MaxLinks).ToList();
        if (links.Count == 0 || await connect.IsSharedChannelAsync(channel, ct)) return;
        // The same for everyone in the channel, whoever posted the link (strategy 5.5).
        await api.UnfurlAsync(channel, ts, SlackInteractiveRules.Unfurls(links, options.AppBaseUrl), ct);

        var person = await PersonAsync(workspace, userRef, ct);
        if (person is not { User: { } user }) return;
        var lines = new List<string>();
        foreach (var link in links)
        {
            var subject = await threadStore.SubjectAsync(user.Id, clock.UtcNow, link.SubjectType, link.SubjectId, ct);
            if (subject is null || !person.Permissions.Contains(subject.Permission)) continue;
            if (await store.SubjectLineAsync(link.SubjectType, link.SubjectId, ct) is not { } line) continue;
            var place = line.PropertyName is { } name ? $" · {SlackInteractiveRules.Escape(name)}" : "";
            var status = line.Status.Replace('_', ' ').ToLowerInvariant();
            lines.Add($"{SlackInteractiveRules.Label(link.SubjectType)} {SlackInteractiveRules.ReferenceOf(link.SubjectId)}{place} · {status}");
        }
        if (lines.Count > 0) await api.PostEphemeralAsync(Ephemeral(channel, ts, SlackInteractiveRules.Reply("Only you can see this", lines), ts), userRef, ct);
    }

    private Task<SlackPerson> PersonAsync(string workspaceRef, string userRef, CancellationToken ct)
        => SlackPeople.ResolveAsync(inbound, users, identity, clock, workspaceRef, userRef, ct);

    /// <summary>The same lanes as My work, cut to what Slack may list.</summary>
    private async Task<IReadOnlyList<(string Name, IReadOnlyList<SlackItem> Items)>> LanesAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
    {
        var access = new FixedAccess(have);
        var data = await new InboxService(inbox, new CollaborationService(collaboration, reviews, access, audit, clock), access, audit, clock).InboxAsync(user, ct);
        // A row's place is shown only when it is a property name: an approval's detail can carry an amount.
        var places = (await store.PlacesAsync(user.Id, clock.UtcNow, ct)).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        IReadOnlyList<SlackItem> Items(IReadOnlyList<InboxRow> rows) => rows.Select(r => new SlackItem(r.SubjectType, r.SubjectId,
            r.Place is { } p && places.Contains(p) ? p : null, r.DueDate ?? (r.DueAtUtc is { } at ? DateOnly.FromDateTime(at) : null), r.Route)).ToList();
        return [("Needs me", Items(data.NeedsMe)), ("Waiting on others", Items(data.Waiting)), ("Coming up", Items(data.ComingUp))];
    }

    /// <summary>The person's own open records that hold a conversation.</summary>
    private async Task<IReadOnlyList<SlackChoice>> RecordsAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct)
        => (await LanesAsync(user, have, ct)).SelectMany(l => l.Items)
            .Where(i => i.SubjectId is not null && ThreadSubjects.All.Contains(i.SubjectType))
            .DistinctBy(i => i.SubjectId)
            .Take(SlackInteractiveRules.MaxOptions)
            .Select(i => new SlackChoice($"{i.SubjectType}:{i.SubjectId:D}",
                string.Join(" · ", new[] { $"{SlackInteractiveRules.Label(i.SubjectType)} {SlackInteractiveRules.ReferenceOf(i.SubjectId!.Value)}", i.Place }.Where(x => x is not null))))
            .ToList();

    private async Task<string> FindAsync(UserRecord user, IReadOnlySet<string> have, string words, CancellationToken ct)
    {
        if (!have.Contains(PermissionCodes.PortfolioRead)) throw ApiException.Forbidden();
        var found = await MatchAsync(user, words, ct);
        if (found.Count == 0) return Say("No property you can see matches that. Give at least two characters of its name or code.");
        var lines = found.Take(SlackInteractiveRules.MaxMatches)
            .Select(p => $"• {SlackInteractiveRules.Escape(p.Name)} ({SlackInteractiveRules.Escape(p.Code)}) {SlackInteractiveRules.Link(options.AppBaseUrl, $"/work/places/property/{p.Id:D}", "Open")}").ToList();
        return SlackInteractiveRules.Reply("Properties", lines);
    }

    private async Task<string> WhoAsync(UserRecord user, IReadOnlySet<string> have, string words, CancellationToken ct)
    {
        if (!have.Contains(PermissionCodes.PortfolioRead)) throw ApiException.Forbidden();
        var found = await MatchAsync(user, words, ct);
        if (found.Count != 1) return Say(found.Count == 0 ? "No property you can see matches that." : "More than one property matches. Give its code, as in /campus who handles E-001.");
        var lines = (await responsibilities.WhoAsync(user, found[0].Id, ct)).Where(d => d.Primary is not null)
            .Select(d => $"*{d.Label}:* {SlackInteractiveRules.Escape(d.Primary!.DisplayName)}" + (d.Backup is { } b ? $" (backup {SlackInteractiveRules.Escape(b.DisplayName)})" : "")).ToList();
        if (lines.Count == 0) lines.Add("Nobody is named for any duty there.");
        return SlackInteractiveRules.Reply($"Who handles {found[0].Name}", lines);
    }

    /// <summary>A code matches exactly and wins; otherwise any part of the name or code.</summary>
    private async Task<IReadOnlyList<SlackPropertyPlace>> MatchAsync(UserRecord user, string words, CancellationToken ct)
    {
        if (words.Trim().Length < 2) return [];
        var places = await store.PlacesAsync(user.Id, clock.UtcNow, ct);
        var exact = places.Where(p => p.Code.Equals(words, StringComparison.OrdinalIgnoreCase)).ToList();
        return exact.Count > 0 ? exact : places.Where(p => p.Name.Contains(words, StringComparison.OrdinalIgnoreCase) || p.Code.Contains(words, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Opens a modal that needs a property. Null when it opened; otherwise what to tell the asker.</summary>
    private async Task<string?> OpenAsync(UserRecord user, IReadOnlySet<string> have, string permission, string triggerId, Func<IReadOnlyList<SlackChoice>, string> view, CancellationToken ct)
    {
        if (!have.Contains(permission)) return Say(SlackResults.Text(SlackResults.Forbidden));
        var places = (await store.PlacesAsync(user.Id, clock.UtcNow, ct)).Select(p => new SlackChoice(p.Id.ToString("D"), $"{p.Name} ({p.Code})")).ToList();
        if (places.Count == 0) return Say(NoPlaces);
        return await api.OpenViewAsync(triggerId, view(places), ct) ? null : Say(Slow);
    }

    private static string HeadsUp(IReadOnlyList<SlackChoice> places, string? text)
        => SlackInteractiveRules.HeadsUpModal(places, ResponsibilityRules.Duties.Select(d => new SlackChoice(d.Code, d.Label)).ToList(), text);

    private static string Say(string text) => SlackInteractiveRules.Reply(text, []);

    private static string Refused(SlackPerson person) => Say(SlackResults.Text(person.Refusal!));

    /// <summary>A command-style reply posted as a message only the asker sees.</summary>
    private static SlackPost Ephemeral(string channelRef, string id, string reply, string? threadTs = null)
    {
        using var doc = JsonDocument.Parse(reply);
        var text = doc.RootElement.GetProperty("text").GetString()!;
        return new SlackPost(channelRef, $"E-{id}", text, doc.RootElement.GetProperty("blocks").GetRawText(), threadTs);
    }

    private static ApiException Field(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });

    private Task AuditAsync(UserRecord user, string type, object metadata, string outcome, CancellationToken ct)
        => audit.WriteAsync(user.ExternalSubject, type, "SLACK", null, outcome, metadata, ct);
}
