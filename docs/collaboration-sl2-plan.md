# SL2: Slack account linking, signed buttons, actions into Campus One, thread updates

Parent plan: `docs/collaboration-requirements-plan.md` (section 6; section 9, row SL2). Builds on `docs/collaboration-sl1-plan.md`. Source: `docs/CampusOne_Slack_Communication_Integration_Strategy.md`. This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| SL2a | Schema (`comm.SlackUserLink`, `SlackLinkState`, `SlackInbox`, `SlackInteractionReceipt`, outbox method and thread columns), `db/slack-sim.sql` members and codes, seed, pure rules and tests: signature, payload, action replies, card buttons, state text | built (SQL and C# not run) |
| SL2b | Receiver, inbox and handlers, linking service, `ISlackApi` additions, thread replies and card updates in the worker | built (not compiled) |
| SL2c | Endpoints, OpenAPI, API reference, `check-api` for `/integrations/slack/*` | built (not compiled); OpenAPI and `api:check` pass |
| SL2d | Screens: connect and disconnect, consent, buttons in the simulated workspace, inbound faults; About, Winston entries, data classification, code map | built; test, lint, tsc and build pass; not seen in a browser |

## Summary

A person links their (pretend) Slack account from a signed-in session. Cards gain Acknowledge and Assign to me. A press is signed, received by the real receiver, queued, and run as that person with today's permissions. The card and its thread then follow the record, whoever changed it.

## What the code does today

- Cards: `Domain/SlackRules.cs` `Compose` (one Open button), planned by `Data/SlackPlanner.cs`, sent by `Services/Slack/SlackDelivery.cs` through `ISlackApi` (post and token check only).
- Bindings have an `AllowActions` column that nothing reads (`db/01-schema.sql:4747`).
- Acknowledge and assign: `Services/ResponsibilityService.cs:88-106` (exceptions), `Services/MycroftFindingService.cs` `AcknowledgeAsync` (findings). Each checks access itself.
- The workspace and health routes need `ADMIN.ACCESS` (`Endpoints/SlackEndpoints.cs`).

## Proposals

- **Linking.** Connect makes a one-time state (hashed, 10 minutes, bound to the signed-in person). The pretend consent screen returns a code; the app posts state and code back **signed in**, and the state's person must be the caller. No email matching.
- **Receiver.** `/integrations/slack/interactions` and `/events`: anonymous, rate limited, HMAC `v0` over the raw body, five-minute window, constant-time compare. Stored minimised in `comm.SlackInbox` (deduplicated), answered at once, run by the worker.
- **Simulator.** A press in the pretend workspace builds a Slack-shaped payload, signs it and hands it to the same receiver method, with no HTTP.
- **Actions.** Only on channels with `AllowActions`. The card's message must be one we sent for that record. Then: linked, active staff, permission, current state. The reply is an ephemeral message saying what happened or why not.
- **Assign to me.** Taking it from a named owner needs a manager and records the reason "Taken over from Slack".
- **Follow the record.** The worker compares each card's record with the last state told and queues a thread reply and a card update. This catches changes from every screen without touching each writer. Neither names a person.
- **Who sees the workspace.** Any staff account sees the channels for its own places; `ADMIN.ACCESS` sees all, and the faults. Pressing as someone else needs `COMMS.SIMULATE` and is audited as simulated.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- C0, C1, SL1 and C2 are uncompiled and uncommitted on this branch; errors will surface together.
- The receiver is anonymous: signature first, small body limit, nothing in it trusted.
- The simulator could be used to act as someone else: `COMMS.SIMULATE` only, simulated mode only.

## Open decisions

None.

## Changed from the plan

- `/integrations/slack/commands` arrives with `/campus` in SL4.
- No anonymous OAuth callback: the link is completed by a signed-in request.
- Snooze is not built (no policy allows it yet).
- `check-api` needed no change: the inbound routes are in the endpoint files and in the OpenAPI file with their own `servers` entry.
- The card and thread follow the record by comparison every delivery pass, not from hub events, so changes made on any screen are caught.
- The consent step is a panel on the Slack screen, not a page of its own.
- A simulation without `Slack:SigningSecret` makes its own for the life of the process. On more than one server, set it.
- The Winston page entry for the Slack screen now needs `PORTFOLIO.READ`, so the data administrator no longer gets it.
- Token rotation and the guided walk-through (SIM-08) are still not done.
- "Expected version" is the record's current state, re-read; buttons carry only the record's public id.
