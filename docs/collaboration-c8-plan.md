# C8: meetings that carry themselves, decisions and committee votes

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C8; requirements 4.10 MTG-01 to MTG-06 and DEC-01 to DEC-07). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C8a | Schema (`app.MeetingAttendee`, `.MeetingTopic`, `.DecisionRequest`, `.DecisionView`, `Decision.PublicId`), pure rules and tests, events | built (not compiled, SQL not run) |
| C8b | Decision requests and votes: store, service, endpoints, sweep; approvals show age, due date and what waits (DEC-01 to 07) | built (not compiled, SQL not run) |
| C8c | Meetings: attendees, facilitator, topics, suggestions, carry-over, minutes to inbox (MTG-01 to 06) | built (not compiled, SQL not run) |
| C8d | Seed 107, OpenAPI, API reference, generated types | built (not compiled, SQL not run) |
| C8e | Screens, Winston entries, tips, About labels, data classification, code map | built (not compiled, SQL not run) |

## Summary

A meeting has people, a facilitator and a list of topics that survives it: what is not finished is on the next one. A decision is asked for by name, with options, a recommendation, a date and the people to consult; it is made, returned with a question or voted on, and the record keeps the views, the choice and the reason.

## What the code does today

- Meeting packs belong to one person: `app.MeetingPack`, `.MeetingAgendaItem`, `.MeetingHeld` (`db/01-schema.sql:873`), `Services/ReportCollabService.cs:84`, `Data/ReportCollaborationStore.cs:208`. No attendees.
- Meeting mode ticks standing items and captures decisions and actions with owner and date (`features/meetings/ui/MeetingMode.tsx`; C0 fixed G8).
- `app.Decision` (`db/01-schema.sql:2865`) has no public ID, options or views; minutes are the pack owner's download (`Data/TeamworkStore.cs:260`).
- The approvals inbox (`Services/CollaborationService.cs:96`, `Data/CollaborationStore.cs:269`) lists title, who and when. No due date, no "what waits".
- Absence and cover: `app.Absence` (`db/01-schema.sql:4721`). Operating cycle step `MEETING_HELD` reads `app.MeetingHeld`.

## Proposals

- **Attendees** are current staff the pack owner adds; one is the facilitator (the owner unless named). Attendees read the pack and its topics and add topics. Every view an item opens still applies each person's own access.
- **Topics**: added by anyone invited; the facilitator accepts, drops, reorders and marks done. Accepted topics not done when the meeting is recorded held are carried over and counted. Open actions captured at earlier meetings are listed.
- **Suggestions** are computed, not stored: open cases, escalated and overdue actions, open decision requests needed by the next meeting, exceptions raised since the last meeting held. Each is limited to what the facilitator can see. Accepting or dropping one stores it, so it does not return.
- **Minutes**: recording a meeting held tells each attendee; people marked absent are told how many decisions and actions touch their properties or name them. Minutes lines are limited to the reader's properties.
- **Decision request**: question, two to five options, recommendation, decider, consulted, needed by, optional property, case and review date. Consulted people answer by a date; silence is shown as no view and never blocks. The requester is never the decider.
- **Committee**: at least three voters; each votes for an option or abstains; the decider (chair) records the decision once more than half have voted.
- **Cover**: during an absence the decider's cover may decide, if they can see the property and did not ask. The record says for whom.
- **No approval from Slack** (DEC-07): decision events carry a link only.

## Phases

C8a to C8e, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- A decision request and an approval can look alike. A request changes no record; approvals stay on their own screens.
- Suggestions can be noisy; capped at ten.
- Nothing before C8 has all been run against a database.

## Open decisions

None blocking. "Return with a question" (DEC-04) is built for decision requests only; adding it to each existing approval kind is a later choice.

## Starting values (untuned)

Consulted answer two days before the needed-by date; committee of at least three; approval due after 3 days (rate change), 5 (write-off), 5 (report), 7 (stage gate), 3 (snapshot); ten suggestions; twelve attendees.

## Changed from the plan

- A fifth table, `app.DecisionEvent`, keeps the history of returns, answers and outcomes.
- The seed is 107, not 100.
- Requests are read only by the people named on them; the outcome is in the decision register for people who can see the property.
- Suggestions are accepted or dropped by whoever runs the meeting; a manual topic from an attendee waits as proposed.
- There is no separate About page for this; the Architecture page lists the tables.

## Run list

1. `db/reset-db.ps1` (or, on a kept database: `01-schema.sql`, then `seed/107-c8-meetings.sql`, `02-verify.sql`, `03-roles.sql`).
2. In `server/`: `dotnet build`, then `dotnet test`.
3. Look at: Work, Decisions; My stuff, Meeting packs (People and topics); Work, Waiting for my approval.
