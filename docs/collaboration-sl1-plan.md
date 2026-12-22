# SL1: simulated Slack workspace, channel bindings, outbound cards

Parent plan: `docs/collaboration-requirements-plan.md` (section 6; section 9, row SL1). Source: `docs/CampusOne_Slack_Communication_Integration_Strategy.md`. This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| SL1a | `comm` Slack tables, `db/slack-sim.sql`, seed 62, grants; pure rules and tests: card composer (SLK-022, 027), channel selection (SLK-020, 021), deduplication (SLK-024), retry (SLK-025, 026); data classification | built (SQL and C# not run) |
| SL1b | `ISlackApi`, `SimulatedSlackApi`, planning inside `CommHub`, delivery worker, `Slack:Mode`, no-outbound-HTTP gate (SIM-01, 02, 05) | built (not compiled) |
| SL1c | Admin and demo endpoints: installation, bindings, policies, health, replay, switch off, simulated workspace, faults; OpenAPI and API reference | built (not compiled) |
| SL1d | Screens: "Slack (simulated)" and channel health; About labels, Winston page entries | built (not checked in a browser) |

## Summary

Findings, exceptions and data-feed problems appear as cards in a pretend Slack. Everything but Slack itself is real: the events, the channel rules, the redaction, the outbox, the retries. Nothing is sent anywhere. Buttons only open the record; acting from Slack is SL2.

## What the code does today

- Every notice goes through `Data/CommHub.cs` (`PublishAsync`, one `comm.Event` per change, in the writer's transaction). `comm.Delivery` already allows channel `SLACK`.
- `Domain/CommCatalog.cs` lists the events with a redaction class. The ones SL1 posts: `EXCEPTION_OWNER`, `EXCEPTION`, `EXCEPTION_OVERDUE`, `MYCROFT_FINDING`, `DATA_FEED`. No new event codes.
- `comm.Switch` (scopes EVENT, CHANNEL, APP) is the kill switch.
- C0 and C1 C# has not been compiled or run, and their SQL has not been run.

## Proposals

- **Planned in the hub.** After `comm.Event` is written, `CommHub` adds one `comm.SlackOutbox` row per chosen channel, in the same transaction. One card per change and channel, however many people were told.
- **Redaction by construction.** The composer takes only: card kind, property code and name, severity, reference, as-of time and the in-app route. It is never given a title, a summary or a name, so free text and amounts cannot leave.
- **Channel choice.** The property's channel, else its region's, else `#ops-triage`. A critical finding also goes to `#mycroft-critical`. Data problems go to `#integrations-alerts`. A binding's minimum severity, allowed categories and expiry apply.
- **Retry.** `429` waits `Retry-After`; an outage backs off (30 s, 2 min, 10 min, 30 min, then failed; untuned). A timeout with no answer is marked `UNCONFIRMED` and is not resent by itself, because Slack has no way to say whether it arrived; an administrator can replay it. A revoked token holds everything.
- **Mode.** `Slack:Mode=Simulated` turns it on (`appsettings.Development.json`); anything else is off.
- **Who sees it.** The administration and simulated-workspace screens need `ADMIN.ACCESS`.

## Phases

The parts in the table above, built back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- Errors in the uncompiled C0 and C1 work will surface together with SL1's.
- A change with nobody to tell writes no `comm.Event` today, so it also makes no card. Unowned items therefore do not reach `#ops-triage` yet.

## Open decisions

None.

## Changed from the plan

- `ISlackApi` has only post and token check; update, views, permalinks, channels and install exchange arrive with the phases that use them.
- Token rotation (SLK-005) is not exercised: there is no token, only the name of where one would be. Revoke and reinstall change the state.
- Policies hold on or off and a minimum severity; no delivery mode, quiet hours or deduplication window yet.
- Cards are not backfilled by the seed; "Post current items" on the screen queues them.
- The demonstration walk-through (SIM-08) is not written yet.
- A hosted demonstration needs `Slack__Mode=Simulated` set on the server; `appsettings.json` leaves it off.

- `IntegrationRefreshFailed` and `IntegrationDataStale` are the one existing event `DATA_FEED`.
- Faults for inbound calls (duplicate delivery, bad signature, old timestamp) move to SL2, where the receiver is built.
