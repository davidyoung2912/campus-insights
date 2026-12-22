# SL4: /campus commands, shortcuts, modals, App Home, link previews, temporary channels

Parent plan: `docs/collaboration-requirements-plan.md` (sections 6.4, 6.7; section 9, row SL4). Builds on `docs/collaboration-sl3-plan.md`. This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| SL4a | Pure rules and tests: command text, payloads, modal, App Home and preview builders, safe record lines | built (C# not run) |
| SL4b | Schema (`slacksim.Screen`, `.OpenTrigger`, typed messages and previews, inbox kinds, `TURN` channels), `ISlackApi` views and unfurl, seed 93 | built (SQL and C# not run); `db:check` passes |
| SL4c | Receiver, handlers, worker, turn channels and expiry; endpoints, OpenAPI, API reference | built (not compiled); `api:check` passes |
| SL4d | Screens: composer, message shortcuts, modal dialog, App Home, previews, turn channel form; About, Winston, tips, data classification, code map | built; test, lint, tsc and build pass; not seen in a browser |

## Summary

A linked person can ask Campus One things from the pretend Slack (`/campus`), start a heads-up, follow-up or incident in a modal, copy one message into a record's conversation, see their open items on App Home, and paste a link that previews without giving anything away. Turn channels expire and are archived.

## What the code does today

- Inbound: `Services/Slack/SlackReceiver.cs` accepts block_actions and events only, queues them in `comm.SlackInbox`, run by `SlackInbound.cs` in the delivery worker (every 2 s).
- The only press handler is `SlackActionHandler.cs`: linked, active staff, permission, then the screen's own service.
- `ISlackApi` has post, update, ephemeral, code exchange, open DM, create, archive, auth test. No views, no unfurl.
- Temporary channels exist for incidents only (`Data/SlackIncidentStore.cs`). Bindings have `ExpiresAtUtc`, which routing honours; nothing archives an expired channel.
- The pretend workspace holds only the app's own messages: a person cannot type one (`SlackScreen.tsx`).

## Slack's rules this follows (docs.slack.dev, read 2026-12-22)

- Commands and interactivity are form-encoded and must be answered within 3 s. A command's 200 may carry the reply.
- A `trigger_id` lasts 3 s. `view_submission` errors go back as `{"response_action":"errors","errors":{block_id: message}}`.
- App Home is `views.publish` after `app_home_opened`. Previews are `chat.unfurl` after `link_shared`. Scopes added: `commands`, `links:read`, `links:write`, `channels:manage`.
- Modal title at most 24 characters; 100 blocks a view.

## Proposals

- **Answer at once.** Commands, shortcuts and view submissions are checked and run inside the request. `app_home_opened` and `link_shared` are queued for the worker, as before.
- **One identity check** for presses, commands, shortcuts and modals: linked, active, staff; then the same service the screen calls, so permission and scope are the app's.
- **Commands:** `help`, `my work`, `find property <words>`, `who handles <property>`, `heads-up`, `follow-up`, `incident`. Replies are only visible to the asker.
- **Lists carry no free text:** kind, reference, due date and a link. No record titles. Staff names appear only in `who handles`.
- **Message shortcuts:** *Add to conversation* (one message, chosen by a person, posted on a record they pick as a staff message labelled "Copied from Slack"), *Make a follow-up*, *Raise a heads-up*.
- **Previews** are the same for everyone: record type, reference, Open. A linked person who can open it also gets an only-you line with property and status.
- **Turn channels:** an administrator opens `#turn-<property>-<year>` with an end date; turn events for that property go there; the worker archives any expired channel.
- **Nothing typed is kept** in the inbox or the audit log, only that the command ran and how it ended.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- Everything from C0 on is SQL and C# the user has been checking in batches; an inline handler that is slow would miss Slack's 3 s. None calls more than one service.
- A copied message is free text from Slack going into a record's conversation: one message, shown in the modal before sending, at most 1000 characters.
- Declaring an incident from a modal is as real as from the screen: same permission, same checks.

## Open decisions

None.

## Changed from the plan

- A command, shortcut or modal is claimed once in `comm.SlackInbox` as already done, not queued; a refused form gives its claim back so it can be sent again.
- The pretend workspace gained a message box, so shortcuts and link previews have something to act on. A typed message is shown in the channel to everyone who can see the channel.
- *Add to conversation* offers the person's own open records from My work, not any record.
- A follow-up made from Slack is assigned to the person who made it.
- A turn channel is opened by the administrator from "Channels and health"; one for C-003 is seeded (seed 93).
- Snooze is still not built.
- The scope list of the simulated installation is updated by seed 62; no new consent step is shown.
