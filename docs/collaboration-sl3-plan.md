# SL3: events from every app, Share to Slack, preferences, direct messages, digests

Parent plan: `docs/collaboration-requirements-plan.md` (sections 6.4, 6.5, 6.8; section 9, row SL3). Builds on `docs/collaboration-sl2-plan.md`. This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| SL3a | Events from Living, Crew, Connect, Leasing, Family and Turns: catalogue, pure rules and tests, sweep, cards, duty channels, seed 79 | built (not compiled, SQL not run) |
| SL3b | Direct messages and daily digest: schema, routing, outbox, `ISlackApi.OpenDirectAsync`, simulated DMs | built (not compiled, SQL not run) |
| SL3c | Share to Slack and conversation references: rules, service, endpoints | built (not compiled, SQL not run) |
| SL3d | Screens: Share to Slack on records, Slack choice in notice settings, own DMs in the workspace; OpenAPI, API reference, data classification, About, Winston entries, code map | built; test, lint, tsc and build pass; not seen in a browser |

## Summary

Every app's events reach the duty holder and, where a channel takes them, the simulated Slack. A person can share a record to an approved channel after a preview. Assignments and questions reach a linked person as a direct message, at once or in a daily summary, as they choose.

## What the code does today

- One hub writes events and bell rows: `server/CampusInsights.Api/Data/CommHub.cs`; catalogue `Domain/CommCatalog.cs`; routing `Domain/CommRouting.cs` (outward channel: email only).
- Cards: `Domain/SlackRules.cs` (five event families), planned by `Data/SlackPlanner.cs`, sent by `Services/Slack/SlackDelivery.cs`, followed by `Data/SlackFollowStore.cs`.
- `comm.SlackOutbox` needs a channel binding and an event (`db/01-schema.sql`), so it can hold neither a direct message nor a share.
- Living, Crew, Connect, Leasing, Family and Turns publish nothing: desk hand-offs, crew visits, partner comments and recovery cases are only rows.
- Preferences offer email only (`Domain/CommSettingsRules.cs`).

## Proposals

- **A sweep, not a call in every writer.** `AppEventRunner` reads the records and publishes through the hub with a deduplication key (the SL2 follow-the-record approach). Things that happened are looked for over the last day only, so a first run does not flood.
- **Counts for standing conditions.** Overdue requests, turns at risk, lead follow-ups, renewal milestones, expiring vendor documents and guarantor tasks are one count per property per week. No person, unit or amount.
- **The duty holder is told.** The responsibility map names who; the card goes to the duty channel where one takes it, else the property, region or triage channel.
- **Direct messages** carry a headline, a reference and a link, never text. Default on for linked people; as it happens, daily summary or off.
- **Share to Slack** needs the record's own read rule, offers only channels the person can see and that match the record's place, shows the exact card first, and adds only the person's note (at most 200 characters).

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- The sweep tells of a change up to 30 seconds late (untuned) and misses one older than a day if the server was down.
- A share note is free text typed by a person: the preview and the length limit are the only guards.

## Open decisions

None.

## Starting values (untuned)

Sweep every 30 seconds; look back 24 hours; resident request overdue after 3 days; turn at risk 7 days before move-in; vendor document expiring within 30 days; daily summary after 13:00 UTC; share note 200 characters.

## Changed from the plan

- Events with no one on the responsibility map for the duty are not told and make no card.
- "Resident request overdue" is open for more than 3 days; there is no due date on a request.
- Vendor documents and partnership items have no property, so they go to triage; a partner comment goes to the organization-wide partner keeper.
- Direct messages also cover a duty hand-off, a case lead offer and owning an exception. A cover person gets the app item only.
- A share does not carry buttons and its card is not followed when the record changes.
- Sharing is offered on exceptions, findings, actions and cases; not on property, turn or service-recovery pages.
- SLK-050: a record lists the cards and shares posted about it, in channels the reader can see, without a link into the pretend workspace.
- The daily summary is sent after 13:00 UTC, or at once with "Send daily summaries" on the Slack screen (administrator). There is no separate Monday summary.
- No temporary turn-season or partner channels yet (channel lifecycle is SL4).
- Fixed on the way: notices and place dates linked actions to `/actions/{id}`, which is not an app page (`ActionStore`, `ThreadStore`, `PlaceStore`); they now use `/work/actions/{id}`. Rows already written keep the old link.
