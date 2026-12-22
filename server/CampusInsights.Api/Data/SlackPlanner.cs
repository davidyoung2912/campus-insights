using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>
/// Puts the cards for one hub event in the outbox, in the writer's transaction. It reads only what a card may say: the property, the severity and the record's public id.
/// </summary>
internal static class SlackPlanner
{
    private sealed class PropertyRow
    {
        public long PropertyKey { get; set; }
        public long RegionKey { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
    }

    private sealed class BindingRow
    {
        public long Key { get; set; }
        public string PurposeCode { get; set; } = "";
        public long? RegionKey { get; set; }
        public long? PropertyKey { get; set; }
        public string CategoriesText { get; set; } = "";
        public string? MinSeverityCode { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public string StatusCode { get; set; } = "";
        public bool AllowActions { get; set; }
    }

    private sealed class PolicyRow
    {
        public bool IsEnabled { get; set; }
        public string? MinSeverityCode { get; set; }
    }

    public static async Task PlanAsync(DbConnection c, DbTransaction t, SlackOptions options, CommEventType type, CommMessage message, long eventKey, long? propertyKey, CancellationToken ct)
    {
        if (!options.Simulated || type.RedactionCode != Redaction.Reference || SlackRules.KindOf(type.Code) is not { } kind) return;
        var installation = await c.ExecuteScalarAsync<long?>(new CommandDefinition(
            "SELECT TOP(1) SlackInstallationKey FROM comm.SlackInstallation ORDER BY SlackInstallationKey", transaction: t, cancellationToken: ct));
        if (installation is null) return;

        var category = SlackRules.CategoryOf(kind);
        var found = await SlackStateSql.ReadAsync(c, t, category, message.SubjectId, ct);
        var stage = found?.Stage(category) ?? SlackStates.Open;
        var state = found is null ? null : SlackStates.Text(stage, found.OwnerMark);
        var severity = found?.SeverityCode ?? message.Severity;
        var key = found?.PropertyKey ?? propertyKey;

        var policy = await c.QuerySingleOrDefaultAsync<PolicyRow>(new CommandDefinition(
            "SELECT IsEnabled, MinSeverityCode FROM comm.NotificationPolicy WHERE EventCode = @Code", new { type.Code }, t, cancellationToken: ct));
        if (!SlackRules.Allowed(policy is null ? null : new SlackPolicy(policy.IsEnabled, policy.MinSeverityCode), severity)) return;

        var property = key is null ? null : await c.QuerySingleOrDefaultAsync<PropertyRow>(new CommandDefinition(
            "SELECT PropertyKey, RegionKey, PropertyCode, PropertyName FROM dw.DimProperty WHERE PropertyKey = @key", new { key }, t, cancellationToken: ct));
        var rows = (await c.QueryAsync<BindingRow>(new CommandDefinition("""
            SELECT SlackChannelBindingKey AS [Key], PurposeCode, RegionKey, PropertyKey, CategoriesText, MinSeverityCode, ExpiresAtUtc, StatusCode, AllowActions
            FROM comm.SlackChannelBinding WHERE SlackInstallationKey = @installation
            """, new { installation }, t, cancellationToken: ct))).ToList();
        var actions = rows.Where(b => b.AllowActions).Select(b => b.Key).ToHashSet();
        var bindings = rows.Select(b => new SlackBinding(b.Key, b.PurposeCode, b.RegionKey, b.PropertyKey,
                b.CategoriesText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal),
                b.MinSeverityCode, b.ExpiresAtUtc, b.StatusCode == "ACTIVE"))
            .ToList();

        var chosen = SlackRules.Choose(kind, severity, property?.PropertyKey, property?.RegionKey, bindings, message.Now);
        if (chosen.Count == 0) return;
        var facts = new SlackCardFacts(kind, property?.PropertyCode, property?.PropertyName, severity, message.SubjectId, message.Now);
        foreach (var binding in chosen)
        {
            var card = SlackRules.Compose(facts, options.AppBaseUrl, actions.Contains(binding.Key), stage);
            var dedup = SlackRules.DedupText(kind, message.SubjectId, binding.Key);
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT comm.SlackOutbox(SlackInstallationKey, SlackChannelBindingKey, EventKey, CardKindCode, SubjectPublicId, DedupText, FallbackText, BlocksJson, TemplateVersion, StateText, NextAttemptAtUtc, CreatedAtUtc)
                SELECT @installation, @BindingKey, @eventKey, @kind, @SubjectId, @dedup, @FallbackText, @BlocksJson, @Version, @state, @Now, @Now
                WHERE NOT EXISTS(SELECT 1 FROM comm.SlackOutbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
                """, new { installation, BindingKey = binding.Key, eventKey, kind, message.SubjectId, dedup, card.FallbackText, card.BlocksJson, Version = SlackRules.TemplateVersion, state, message.Now },
                t, cancellationToken: ct));
        }
    }
}
