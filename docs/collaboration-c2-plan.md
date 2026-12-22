# C2: one conversation system, chart comments, live updates

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C2; requirements 4.13 CNV, 4.14 CHT, LIV-04 and 05). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C2a | `comm` thread tables, pure rules and tests (CNV-02, 04, 06, 07), events in the catalogue, carry-over of staff-only comments (seed 63), data classification | built (SQL and C# not run) |
| C2b | Internal threads: store, service, endpoints, access by record, mentions (CNV-01, 03), questions, edit and withdraw, unread, old comment endpoints write into threads | built (not compiled) |
| C2c | One thread panel on exception, finding, action, note, review record and property; old panels replaced; CNV-05 (make an action) | built; test, lint and tsc pass; not seen in a browser |
| C2d | Shared side and adapters for resident request notes, crew job messages, Connect comments, application and tour messages (CNV-10, 11) | built (C# not compiled; not seen in a browser) |
| C2e | Chart comments (CHT-01): mark key, marker, list of commented points | built (C# not compiled; not seen in a browser) |
| C2f | Live thread hints, refuse a stale pinned line (LIV-04), "also here now" (LIV-05) | built (C# not compiled; not seen in a browser) |

## Summary

A thread hangs off a record or a chart mark and has one side, internal or shared, fixed when it is made. Staff comments that live in three separate tables move into threads. What residents, vendors, partners and applicants write stays where it is and is shown in the thread through an adapter.

## What the code does today

- Action comments: `app.ActionComment` (`db/01-schema.sql:793`), `Data/ActionStore.cs:350-388`, `GET/POST /actions/{id}/comments`. Text up to 2000.
- Note replies and resolve: `app.AnnotationReply` (`db/01-schema.sql:2845`), `Data/TeamworkStore.cs:80-112`, `shared/notes/ui/NoteThread.tsx` (in `src/shared`).
- Finding notes: `mycroft.FindingNote` (`db/01-schema.sql:3378`), `Data/MycroftFindingReadStore.cs:246-320`; access is finding audience membership. Kinds COMMENT and ASSIGNMENT.
- Audience stores: `app.CrewJobMessage` (2398), `app.LeasingApplicationMessage` (3673), `app.LeasingTourMessage` (3848), `app.ConnectComment` (4072), `app.ResidentRequestNote` (4342).
- Notices and live: `Data/CommHub.cs` (`PublishAsync`), `Domain/CommCatalog.cs`, `comm.ChangeFeed`, `Data/CommChangeStore.cs`, `/hubs/live`, client `src/shared/live/`.
- Chart points have no identity of their own (`shared/widgets/logic/chart.ts:12`, `ChartPointInput`).

## Proposals

- **One thread per record and side.** Key: subject type, subject public id, mark (`comm.Thread.MarkText`, empty except on charts), side. Created by the first message.
- **Mark key** (agreed here for every chart form): `widgetCode|seriesId|x`, with the property as the subject when the chart is about one property. It names no view, so the marker follows the series and period into every view.
- **Record access is asked in one place** (`ThreadAccess`), by subject type, using the rule the record already uses. A thread never grants access.
- **Carry-over, then one writer.** Seed 63 copies action comments, note replies and finding comments with author and date, once each (source code and key). The old endpoints keep their shape and read and write `comm.Message`; the old tables are left unread.
- **Text never leaves the app.** Thread events carry redaction `IN_APP_ONLY` and a fixed summary, never the message.
- **Shared side:** the audience's own limits are one policy per audience in `ThreadRules`. A message is never moved between sides.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- C0, C1, SL1 and V0 have not been compiled or run and are partly uncommitted on this branch; errors will surface together.
- Moving the comment writers can drop notices (`ACTION_COMMENT`, `NOTE_REPLY`): each keeps its event and recipients.
- The adapters are the place audiences could leak. Each gets a test that a shared reader sees nothing internal.

## Open decisions

None.

## Starting values (untuned)

A message is at most 2000 characters (1000 on the shared side, or less where the app already limits it); a thread shows the latest 200; a pinned "where this stands" is at most 500.

## Changed from the plan

- The shared-side limits (CNV-10) move to C2d, beside the adapters that need them.
- Old comment endpoints keep their shape; a withdrawn message reads "(withdrawn)" there. Actions and exceptions with neither a property nor a project have no thread.
- Project threads need `FINANCE.READ` and the project; review record threads need that review's read permission.
- Earlier wording is kept in `comm.MessageRevision` but no screen shows it yet.
- No project panel yet: there is no screen for one project. The API takes project threads.
- CNV-05 offers "Make an action" on exception and action threads only, where a new action has a clear property.
- The panel mentions one person at a time, as note replies did.
- The shared side is read only in the panel. Replies go through each audience's existing screen, so each app's limits stay where they are (CNV-10) and no rule moved.
- Staff threads on these records have their own domain: Living desk (`/living/team/threads`), leasing team (`/leasing/team/threads`), Insights for vendor jobs and packages.
- Leasing screens carry no application id, so application messages show on the lead's conversation, matched by email and property as the desk already does.
- Chart comments are on one property's charts only (the chosen property or the property page): a portfolio figure differs by who is looking. The mark names the chart by its id or title, so renaming a chart leaves its comments behind.
- A marker is drawn on line, area, bar and item-list views; the other chart forms show the commented points in the list under the chart only.
- CHT-02 is what sharing a page already does (C0 carries property, term and filters); telling the receiver what differs, frozen charts (CHT-03), footnotes (CHT-04) and side by side (CHT-05) are not built.
- LIV-04: only the pinned line needed a new check. Messages are changed by their author alone, and reviews, approvals and action moves already refuse a step the current state does not allow. Commentary and Slack actions do not exist yet (C7, SL2).
- LIV-05 is kept in the API's memory, so it shows one server's screens only. Team apps have no live hints; an open conversation is read again every 30 seconds.
- The mark column is `comm.Thread.MarkText`: a `*Key` name must be a BIGINT.
- CNV-09 (codes only on sensitive records) has no record type to apply to until E21 and E22 exist.
- C1f had added `app.DutyHandoff` after the schema script's `SET NOEXEC OFF`, outside the wrong-database guard; `SET NOEXEC OFF` is the last line again.
