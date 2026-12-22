# C4: place pages, announcements, the site team's day

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C4; requirements 4.15 ROM, 4.18 BRD, 4.19 DAY; section 7 proposed apps). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C4a | Schema, pure rules and tests, events in the catalogue, data classification | built; tests pass |
| C4b | Places: store, service, endpoints, titled threads (ROM-01..05) | built; .NET build and tests pass |
| C4c | Announcements: composer, approval, confirm, questions (BRD-01..04, 06) | built; .NET build and tests pass |
| C4d | Day board, day book, promises, hand-over, checklists (DAY-01..05) | built; .NET build and tests pass |
| C4e | OpenAPI, API reference, generated types | built; api:check and api:gen:check pass |
| C4f | Screens: places, announcements, the day (Insights and Living team) | built; test, lint, tsc and build; not seen in a browser |
| C4g | Seed 78, Winston pages, About labels, proposed-app pages, code map | built (seed 78 not run) |

## Summary

A property, region, duty or project has one standing page with who answers for it, what is open and titled conversations. Head office says something once and sees who has confirmed it. A site team opens the day to a board built from records and keeps a day book that can be passed on and acknowledged.

## What the code does today

- Responsibility by duty and place: `app.Responsibility` (`db/01-schema.sql:4616`), `Domain/ResponsibilityRules.cs`, `app.fnDutyCandidates`.
- Conversations: `comm.Thread` (`db/01-schema.sql:4843`), `Domain/ThreadRules.cs` (`ThreadSubjects`), `Data/ThreadStore.cs` (who may see a record).
- Broadcast stores stay separate: resident broadcast (`:2882`), property announcement (`:3071`), staff announcement (`:4550`), family property notice (`:2270`), Connect emergency notice (`:4055`), service notice (`:1075`), board posts (`:3081`).
- Living desk hand-off `app.DeskHandoff` (`:4470`); cross-app hand-off `app.DutyHandoff` (`:4827`).
- Slack channel bindings, including purpose ANNOUNCE: `comm.SlackChannelBinding` (`:4747`).
- Events: `Domain/CommCatalog.cs`, `Data/CommHub.cs`. Cases: `collaboration-c3-plan.md`.

## Proposals

- **Places** are for Campus Insights staff. Membership is never stored: a property page needs the property, a region page any property in it, a duty page is open to staff (it spans properties), a project page follows the project's own rule. A titled thread is a row of its own (`app.RoomThread`) and uses the existing conversation (subject `ROOM_THREAD`, internal only).
- **Place kinds** are property, region, duty and project. Only a project page can be archived (read only). Deals have no records yet, so no deal pages.
- **Announcements** are one composer (`app.Announcement`) for staff, residents or families at one property, one region or the company. Residents and families receive it through the store they already read, written on approval. Company-wide and outward ones need a second person. Staff ones can ask "read and confirm" with coverage by property and a reminder to the outstanding, carry questions answered once for everyone, and name a source record. Only staff ones may post to a bound Slack channel.
- **The day** belongs to the Living staff first (community manager and front desk, Campus Living team app); Insights property managers see and use the same board and book. The board is read from records and nothing is typed to make it.
- **Day book** entries are a note, a promise or an end-of-day hand-over, with a unit code, a duty or person, and a date. No resident names. Passing one on needs the receiver to acknowledge it.
- **Checklists** are a short list per property that repeats daily or weekly; an unticked one past its day shows on the board.
- **Proposed apps** (Capital, Projects, Talent, Marketplace, Safety) get one static "how this would coordinate" page each, labelled Planned. Their event names are reserved in a list that nothing raises.
- No new permissions.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- C0 to V2 have not all been run against a database; errors may surface together.
- Seven broadcast stores remain; the composer writes to three of them (staff is its own). The others keep their own screens.

## Open decisions

None.

## Starting values (untuned)

Announcement title 80, body 400 (the resident store's limits); question 300, answer 600; thread title 80; day book entry 300; checklist item 120, at most 20 per property.

## Changed from the plan

- BRD-05 (check question) is not built (priority C).
- ROM pages for deals are not built.
- Proposed apps got a "How this would coordinate" section on the first About page of each, not a page of its own (a page needs a menu entry and badge art).
- Insights screens sit under Work (`/work/places`, `/work/announcements`, `/work/day`); Living staff get the day and announcements from their Home inbox, Leasing staff the announcements.
- Announcements have no inbox row of their own; confirming is asked for by notice and on the list.
- A resident announcement has no end date in the store residents read, so it stays after the composer's end date; only waiting and staff announcements can be withdrawn.
- A day book entry is passed to the keeper of a duty from the responsibility map or to a named person; with neither, anyone at the property can acknowledge it.
- ROM-04's "answer can become knowledge" waits for C10.
