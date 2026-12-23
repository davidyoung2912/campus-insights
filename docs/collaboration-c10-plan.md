# C10: handover, knowledge, Winston as coordinator, collaboration health

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C10; requirements 4.11 MEM and KNW, 4.12 WIN, CAS-09, measures 8.4). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C10a | Schema (`app.HandoverPack`, `.KnowledgeNote`, `.CaseTemplateSaved`, `.RollOut`), pure rules and tests, events | built (C# not run); `db:check` passes |
| C10b | Handover: store, service, endpoints (MEM-01) | built (not compiled; SQL not run) |
| C10c | Knowledge: saved answers, earlier answers, search, seen before, saved case templates, playbook page (KNW-01..04, MEM-02, MEM-03) | built (not compiled; SQL not run) |
| C10d | Roll-out across properties with a progress grid (CAS-09, G10) | built (not compiled; SQL not run) |
| C10e | Winston: waiting on me, catch me up, who should know, drafts (WIN-01..08) | built (not compiled) |
| C10f | Collaboration health measures (plan 8.4) | built (not compiled; SQL not run) |
| C10g | Seed 111, OpenAPI, API reference, generated types | built; `db:check`, `api:check`, `api:gen:check` pass (seed 111 not run) |
| C10h | Screens, Winston pages, tips, About labels, data classification, code map | built; web tests, lint, build pass (screens not looked at in a browser) |

## Summary

A duty can be handed to someone else with what is open on it, and they accept it. An answer can be kept as "how we do this" and found again. A closed case shows up as "seen before" and can become a template. A roll-out is run by one person with one grid. Winston says what is waiting and drafts from records. One screen shows how work is moving, without ranking anyone.

## What the code does today

- Responsibility map and exception owners: `app.Responsibility` (`db/01-schema.sql:4618`), `Domain/ResponsibilityRules.cs`, `Data/ResponsibilityStore.cs`.
- Slack channels have an owner and backup: `comm.SlackChannelBinding` (`db/01-schema.sql:4749`).
- Cases: `Domain/CaseRules.cs` (templates are a fixed list), `Services/CaseService.cs`. No history search.
- A roll-out is a shared code put on separate actions by the browser (`src/features/work/logic/playbook.ts`, `ui/PlaybookDialog.tsx`); `app.ActionItem` carries the initiative code.
- `app.Playbook` (`db/01-schema.sql:3453`) is the recommendation step catalogue.
- `GET /search` (`Endpoints/AnnotationEndpoints.cs:35`) does not search conversations, decisions or announcements.
- Winston tools are a fixed list (`Services/Ai/AiToolbox.cs`, `Domain/AiPolicy.cs`); `work_queue` covers own actions and exceptions only, and no tool returns text people wrote.
- Measures: six in `Domain/CommMeasures.cs` (`/communications/measures`); Slack delivery health in `Services/Slack/SlackAdminService.cs`.

## Proposals

- **Handover**: the current primary or backup, or someone who manages responsibility, offers a property (all their duties there, or one) to a person who already has access. The pack is read live: duties, open exceptions, cases led, open actions, channels owned, saved answers owned. Accepting moves the duties, exception ownership, case lead, channel ownership and answer ownership in one transaction; actions are listed, not moved. Returning needs a reason.
- **Saved answers**: title, question, answer, property or company-wide, optional duty, owner, review date, optional playbook step. Read by staff with the property. Text never goes into a notice, Slack or the audit log. An overdue review is shown, not hidden.
- **Earlier answers while asking** and **search**: matching saved answers, conversations, decisions and announcements, each passed through the record's own access rule before it is returned.
- **Seen before**: closed cases at properties the reader has, same template or same linked record type, with cause and outcome.
- **Saved templates**: proposed from a closed case, approved by a second person who manages responsibility.
- **Roll-out**: one record with a lead, one action per property created in one server transaction under one initiative code; the grid is read from those actions. Replaces the browser-built playbook.
- **Winston**: read-only tools built from structured facts (inbox lanes, case stages and events, the responsibility map, knock-on catalogue) and drafts filled into the ordinary forms, which a person sends. **Winston is not given text people wrote** (parent decision 9, still open): WIN-02 reads stages, events and links; WIN-06 (summarise a thread) and WIN-07's thread half wait for that decision.
- **Health**: the 8.4 measures, each a ratio of sums or a count with a code, definition and fixture; UNAVAILABLE without a value; by property or kind, never by person.

## Phases

C10a to C10h, back to back, one commit each; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- Search is a new way to read text: every hit goes through the record's access rule, and audiences outside staff have no route to it.
- A handover moves ownership in bulk; it is one transaction with an audit row, and grants no access.
- Saved answers go stale; the review date is shown on every read.

## Open decisions

- Parent decision 9: may Winston read what people wrote? Built as "no". Changing it needs evaluation cases first.

## Starting values (untuned)

Answer title 120, question 300, answer 1500, review 180 days ahead by default; handover note 500; roll-out 2 to 20 properties; 25 search hits, 5 earlier answers, 5 seen-before cases.

## Changed from the plan

- **WIN-06 and the conversation half of WIN-07 are not built**: they need Winston to read what people wrote (decision 9). "Asked before" covers saved answers only.
- **WIN-08 has no tool of its own**: the existing Share to Slack preview covers it.
- **Playbook pages (KNW-04)** show on recommendation steps: a saved answer carries the step's code, typed by the person saving it.
- **Roll-outs** have no change of lead; the person who starts one leads it.
- **Health** is a card on the Responsibilities screen (`RESPONSIBILITY.MANAGE`), not a page of its own.
