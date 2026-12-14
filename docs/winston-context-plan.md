# Winston context plan

## Status

| Phase | What | Status |
|---|---|---|
| W0 | Audit of what Winston receives today, and the proposals below | Done (this file) |
| W1 | View context: the context bar's term type and comparison and the trend window travel with each question, are validated, are told to the model, and are shown to the person ("Winston is answering for ...") | Built (front end checked: tests, lint, tsc, build; server awaiting your `dotnet` run; not checked in a browser) |
| W2 | Activity trail: the last five pages and sections visited, in memory only, used to rank destinations and next steps | Built (front end checked: tests, lint, tsc, build, api checks; server awaiting your `dotnet` run; not checked in a browser) |
| W3 | Table state: the table's widget key, sort, filters and rows shown (no selected row: no table has row selection) | Built (front end checked: tests, lint, tsc, build, api checks; server awaiting your `dotnet` run; not checked in a browser) |
| W4 | Concrete questions: starters built from the page's own exceptions and signals instead of fixed text | Built (front end checked: tests, lint, tsc, build, api checks; server awaiting your `dotnet` run; not checked in a browser) |
| W5 | Outcomes: a person's own confirmed and dismissed proposals, read back so the briefing stops pressing what has been done or declined | Done (database step and `dotnet` run passed; no client change) |

## Summary

Winston knows where the person is (page, section, property or region) and, from a chart or table handoff, the metric and labels they asked from. It does not know what the screen is set to (term, comparison, trend window), where they have just been, what is selected, or what they did with its last suggestion. So its answers can describe a different slice than the one on screen, its starters are the same for every visit to a page, and its next steps cannot take the person's journey into account.

The aim is not to give Winston the browser's data. The aim is to give it a few more **small, validated, non-sensitive facts** (codes, enums, public ids) that it can say back to the person, so guidance is concrete and checkable. Every fact is shown to the person, never used as a query, and ignored or refused (422) when it is not one the server knows.

## What the code does today

- Request: `AiAskContextRequest` (`Contracts/AiContracts.cs:16`) holds `PropertyId`, `RegionId`, `Chart`, `Page` (page code and section id) and `Previous` (last standalone question and its property).
- Server: `AiEndpoints.cs` validates the page (`WinstonPageRules.Check`), the chart (`AiChartRules.Check`) and the previous question, then builds `AiAskInput` and `AiContext` (`AiOrchestrator.cs:9,48`, `AiToolbox.cs:20`). `AiModels.UserTurn` turns them into notes: `PageNote`, `DestinationNote`, `PreviousNote`, `ChartNote`, plus the role voice.
- Client: `WinstonSheet.tsx:95-97` builds the context from the page key, the section in view (`useSectionSnapshot`), the property or region from the context bar, an optional chart and the previous subject (`followUp.ts`).
- Not sent: the context bar's term type and comparison (`ContextSelection`), the trend window (local state in `PerformanceScreen` and `PropertyScreen`), the academic year, any table sort or filter, any selected row, any history of pages, any open draft. Tools default their date to `clock.Today` and take no year or term argument.
- Outcomes are counted (`ops.WinstonProposalCount`, `ProposalReview.tsx`); until W5 they were never read back into suggestions.

## Proposals

### W1 View context

`context.view = { termType?, comparison?, trendMonths? }`:

- `termType`: FALL, SPRING, SUMMER or WINTER. `comparison`: PRIOR_YEAR or NONE. `trendMonths`: 12 or 24. Anything else is a 422 on `context.view`.
- `Domain/WinstonViewRules.cs` (pure): `Check` returns the view or a problem, `Describe` returns the sentence the model and the person both see ("Fall term, compared with the same point last year, trend charts show 24 months").
- `AiModels.ViewNote` adds that sentence to the turn as product text (it is built from enums, never from user text) and tells the model that its tools read the as-of date for the person's whole scope, so it must say so when the screen is set differently.
- Client: `shared/winston/viewContext.ts` (pure) builds the object and the sentence; the trend window is published by `TrendWindow` into a small in-memory store (`shared/widgets/trendWindowState.ts`), like `sectionContext`. The sheet shows "Winston is answering for: ..." under the question box.
- Not in W1: the academic year (it needs a server lookup to say it in words; the term type and comparison carry most of the value), and wiring tools to a year or term (the tools take dates, not terms; see Open decisions).

### W2 Activity trail

An in-memory ring of the last five `{ pageCode, sectionId }` the person visited (`shared/winston/trail.ts`, filled from the route and `sectionContext`). Sent as `context.trail` (at most 5 entries, each checked against the page catalogue and destination registry; unknown entries are dropped). Never stored, never sent when Winston is closed, cleared on sign-out. The server uses it to (a) say "you came from X" in the turn, (b) rank `[[go:...]]` destinations and typed next steps so a place just visited is not offered first, and (c) pick follow-on starters ("You looked at Receivables; next: Collections accounts").

### W3 Selection and table state

`context.selection = { widgetKey, rowId? }` where `rowId` is a public GUID the table already uses for property rows, and `context.table = { widgetKey, sort[], filters[] }` with column keys and filter operators from the table's own catalogue (`AiTableWidgets`), values only for pick-list columns. `ChartNote` already says that `page_snapshot` returns the whole table, not the person's view; this tells Winston which rows they are looking at.

### W4 Concrete questions

`/winston/pages` starters are fixed text. W4 adds `/winston/starters?pageCode=`: up to three questions built by rules over the person's own exceptions, actions and briefing signals for that page ("Why is Cedar Hall 4 points under target?" only when it is). Each carries a property public id and goes through the normal question rules. A fixed starter remains when no rule fires.

### W5 Outcomes

Read the existing proposal counts per person and kind (an `app` table keyed by person, so the server can read it as that person; the current `ops` table holds counts only). A suggestion of a kind the person has dismissed three times in a row is not offered first; one they just confirmed is not repeated that day. The untuned numbers go in one constant.

## Rules for every phase

- Codes, enums and public ids only. No free text, no cell values, no internal ids, no figures, no URLs (`src/gates/identifiers.test.ts` still applies).
- Everything sent is shown to the person in the sheet, and Winston says what slice it answered for.
- Server checks everything against its own lists; context never widens scope or permission. Scope is still the signed-in person's.
- No storage in the browser beyond memory (trail, trend window, view); nothing new in `deviceStorage`.
- A new context field is an OpenAPI change, an API reference change and `npm run api:gen` in the same commit.

## Phases

- **W1**: server contract, rules, prompt note, tests; client store, builder, sheet line; OpenAPI and reference; end with a "run this" list.
- **W2** after W1 is confirmed; **W3** after W2; **W4** and **W5** are independent of W2 and W3 and can follow W1.

## Risks

- A longer context makes the prompt longer and the cached part of it must stay stable: the new notes go in the per-turn text, not the system text.
- A person may read "answering for Fall" as proof every figure is filtered by term. Tools do not filter by term today. The note and the sheet line say what the screen is set to, and the model is told to state the as-of date and scope its tools actually used.
- The trail could feel like tracking. It stays in memory, is visible ("Recent pages: ..."), is cleared on sign-out and is never stored or logged.

## Open decisions

Decided: 2 (the full trail of five, not only the previous page); 3 (by person, in `app`).

1. Should tools take a term or academic year argument so that the answer matches the screen, or is saying so enough for now? (Recommended: say so now; add the argument only to the tools whose dashboards already take a term.)
2. Is the activity trail wanted at all, or only the previous page?
3. Should W5 count by person (new table) or stay per page and kind in `ops`? (Recommended: by person, in `app`.)

## Progress log

- W0: plan written.
- W1: built. Server: `Domain/WinstonViewRules.cs`, `AiViewContextRequest` on `AiAskContextRequest`, `WinstonView` carried by `AiAskInput` and `AiContext`, `AiModels.ViewNote`, 422 on `context.view`; test `WinstonViewTests.cs`. Client: `shared/winston/viewContext.ts`, `shared/widgets/trendWindowState.ts` (published by `TrendWindow`), a line under the question box. OpenAPI `AiAskRequest.context.view` added. Changed from the plan: the sheet line says "Winston is told the screen is set to" because the context bar's term and comparison are sent on every page, including pages that do not show the bar; the trend window is sent only while a page with one is open.
- W2: built. Server: `Domain/WinstonTrailRules.cs` (`Check` keeps the last five entries whose page is in the catalogue and permitted, clears an unknown section, drops repeats, 422 over ten; `Describe`; `Prefer` puts a place just visited after the others), `AiTrailEntryRequest` on `context.trail`, `WinstonTrailEntry` carried by `AiAskInput` and `AiContext`, `AiModels.TrailNote`, ranking applied to the links the model names (a place the person typed "take me to" is never demoted); test `WinstonTrailTests.cs`. Client: `shared/winston/trail.ts` (pure ring, six entries so five earlier pages plus the current one; in-memory store), `useRecordTrail.ts` (called by `Shell`; the page and the section in view; cleared on sign-out and on leaving the shell), a "Recent pages Winston is told about" line in the sheet. OpenAPI `context.trail` added. Changed from the plan: (c) follow-on starters from the trail moved to W4 (they need the rule-built starters); the trail is recorded while Winston is closed but sent only with a question.
- W4: built. Server: `Domain/WinstonStarters.cs` (pure `WinstonStarterRules.Build`: from the briefing items, an open exception becomes "What is behind the exception "<title>"?" with its property's public id, pace and NOI behind, a measure behind its yardstick and data needing attention become fixed questions, each only on the pages that show that situation; a one-property page shows only that property's exceptions; at most three, at most two from exceptions; the title is stripped of control characters and quotes; no figures are copied), `Services/WinstonStarterService.cs` (reads the person's own briefing, so scope and permission are the briefing's), `GET /winston/starters?pageCode=&propertyId=&personaCode=` (a page the person may not use is a 422; empty when no rule fires), test `WinstonStarterTests.cs`. The measure-behind briefing item now carries the measure's title as `Subject`. Client: `shared/winston/starters.ts` (built questions first with their property and reason, the page's fixed text fills up to three, fixed text unchanged when nothing is built), `useWinstonStarters`, chips in the sheet carry the rule as a tooltip and send the property with the question. OpenAPI and reference updated. Changed from the plan: follow-on starters from the trail (the W2 item c) are not built; the trail would need to go to the starters call, and the rules above already cover the common case. Starters ignore what the person dismissed in the briefing (that is W5's job).

- W3: built. Server: `Domain/WinstonTableRules.cs` (`Check`: a key that is malformed, over three sorts, over eight filters, over 30 values, a bad date or row counts that disagree is a 422; a widget key the library does not offer is ignored; a sort or filter with an unusable column key is dropped; `Describe` words it), `AiTableContextRequest` on `context.table`, `WinstonTableState` carried by `AiAskInput` and `AiContext`, `AiModels.TableNote` (quoted display text; says that `page_snapshot` still returns the whole table); test `WinstonTableTests.cs`. Client: `TableHandle.widgetKey` and `touchTables` in `tableBridge.ts` (a table tells readers when its sort or filters change), `shared/winston/tableContext.ts` (pure: the arrangement, the rows that pass the filters, the one table to tell about: the handoff's own, else the only keyed one, never a guess between two; nothing is sent for a table as it opens), a "Winston is told how your table is arranged" line in the sheet. OpenAPI `context.table` added. Changed from the plan: no `rowId` selection (no table has a selected row today; a row is named only through the existing chart handoff labels), and column keys are checked by shape only because the server has no column catalogue (the values travel only for pick-list filters the person set, are cleaned and capped, and are quoted to the model as text).
- W5: built. Server: `app.WinstonOutcome` (person, kind, CONFIRMED or DISMISSED, day; no content; rows over 30 days deleted on write; OFFERED is not kept), `Data/WinstonOutcomeStore.cs`, `Domain/WinstonOutcomes.cs` (pure `WinstonOutcomeRules.Apply`; `WinstonOutcomeParameters` UNTUNED: three dismissals in a row, 30 days), recorded by `POST /winston/proposals/outcome` next to the existing count, read by `WinstonBriefingService` (a failed read leaves the briefing as it was); test `WinstonOutcomeTests.cs`. Changed from the plan: a declined kind is moved after the other items, not hidden, and a kind confirmed today loses only its prepared step, because the exception or action behind the item is still open; starters (questions, not proposals) are unchanged. No OpenAPI change (the request and response are the same). Grants: `app` is already writable by the API role.
