# C3: cases, blockers, ask about a number

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C3; requirements 4.4 CAS, 4.5 BLK, 4.6 ASK). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C3a | Schema, pure rules and tests, events in the catalogue, data classification | built (.NET build and tests pass; SQL not confirmed run) |
| C3b | Cases: store, service, endpoints, case conversation (CAS-01..08) | built (.NET build and tests pass; SQL not confirmed run) |
| C3c | Blockers on actions and cases (BLK-01..04) | built (.NET build and tests pass; SQL not confirmed run) |
| C3d | Ask about a figure (ASK-01..03, 06); inbox rows for all three | built (.NET build and tests pass; SQL not confirmed run) |
| C3e | OpenAPI, API reference, generated types | built; api:check and api:gen:check pass |
| C3f | Screens: cases list and case page, "Open a case", blockers, ask; notes on KPI, finance and review pages (ASK-07) | built; test, lint and tsc pass; not seen in a browser |
| C3g | Seed 64 story, Winston pages, About labels, code map | built (seed 64 not run; screens not seen in a browser) |

## Summary

A case gathers the records about one problem at one property, with one lead, a stage and a line saying where it stands. A blocker says what an action or a case is waiting on and tells the person who can unstick it. A question on a figure stays on that figure with its answer.

## What the code does today

- Actions have a `BLOCKED` status with no reason (`server/CampusInsights.Api/Domain/Lifecycle.cs:10`); the move is in `Services/ActionService.cs` (`UpdateActionAsync`).
- Conversations: `Domain/ThreadRules.cs` (`ThreadSubjects`), `Data/ThreadStore.cs` (`Lookup`, `Sees`): who may see a record, which a case link reuses.
- Questions must belong to an action (`app.ActionRequest`).
- Notices: `Data/CommHub.cs`, `Domain/CommCatalog.cs`; inbox rows `Data/InboxStore.cs`, `Domain/InboxRules.cs`.
- Duty people: `app.fnDutyCandidates`.

## Proposals

- **Cases are for Campus Insights staff** and belong to one property. Seeing a case needs `PORTFOLIO.READ` and the property; changing it needs `ACTIONS.WRITE`. A case grants no access: each link is checked by the record's own rule and hidden ones are only counted (CAS-06).
- **Stages** spotted, diagnosing, deciding, doing, checking, closed. From deciding on, a cause or "cause unknown" is needed; closing needs an outcome. A closed case can be reopened.
- **Lead** is offered and accepted or returned.
- **Money at stake** is one amount in the property's currency with its basis; lists never add it up.
- **Blockers** sit on an action or a case. Recording one on an open action marks it blocked; marking blocked without one is refused. Clearing tells the blocked owner and changes no status.
- **Ask about a figure** stores the metric or review code, property, year and term, and an optional row. It is offered only where one property is in view, because a portfolio figure differs by who is looking (the same rule as chart comments).
- No new permissions.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- C0 to V1 have not all been compiled or run; errors will surface together.
- Refusing a bare move to blocked changes an existing endpoint.

## Open decisions

None.

## Starting values (untuned)

Title 160, where this stands 500, cause and outcome 500, basis 200, blocker note 300, question 500, answer 1000; at most 40 links and 20 participants on a case, 10 people on a question.

## Changed from the plan

- The table is `app.CaseFile` (`Case` is a reserved word); the question table is `app.FigureQuestion`.
- Opening a case from a resident request or a heads-up is not built: employees cannot see resident requests, and heads-ups arrive in C5.
- CAS-09 (roll-out) stays in C10.
- Cases show as a "Cases" tab on Work; a case can be opened from an exception or an action screen. There is no "Open a case" button on finding, review or figure screens yet (the API takes those sources).
- "Ask" sits on KPI cards, the measure page and review rows when one property is in view, not on other table rows. A review row's question is listed with the review's other questions, its own first.
- Money at stake is shown in the property's currency code; no list adds it up.
- Blocked work has no reminder or snooze on its inbox row.
