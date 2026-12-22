# V0: review workbench, workflow records, 20 chart forms

Parent plan: `docs/industry-expansion-plan.md` (sections 3.1, 3.2, 5 and 9). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| V0a | Split `ReviewStore` by domain (no behaviour change) | built (C# not compiled) |
| V0b | 20 chart forms: point fields, pure geometry and text/table alternatives with tests, drawing, gallery samples, About counts | built; front end checked (test, lint, tsc, build, api, contrast tests); not seen in a browser; C# contract not compiled |
| V0c | Workflow records: `app.ReviewRecordLine`, `Event`, `Evidence`, stage lists, record detail endpoint | built (SQL and C# not run) |
| V0d | Workbench: real tables, select and act, row detail, chart to rows, queues, review mode | built; front end checked (test, lint, tsc, build); C# not compiled; not seen in a browser |

## To finish V0 (yours to run)

1. `db/01-schema.sql` again (three new tables; no seed). C0, C1 and SL1 steps still waiting run first, in `db/reset-manifest.json` order.
2. `cd server && dotnet build && dotnet test`
3. Look at `/about/charts` and two reviews (`/reviews/close`, `/reviews/capital`).

## Summary

The reviews get what a person needs to work through many rows, records get line items, history and evidence codes, and the chart library gets the 20 forms that V1 to V7 draw with.

## What the code does today

- Eight reviews: `Domain/ReviewCatalog.cs` (catalogue and actions), `Services/ReviewService.cs` (rebuilds the page, then accepts only what it offers), `Data/ReviewStore.cs` (one 815-line class), builders in `Metrics/*Reviews.cs`.
- `ReviewListCard.tsx` already uses `ManagedTable` (so sort, filter and columns exist) but cuts rows to `FIRST_ROWS` before the table sees them, so sort and filter act on six rows.
- `app.ReviewRecord` holds five numbers, one date, one choice, a note and six states.
- 25 chart kinds (`shared/widgets/logic/chart.ts`), 8 of them forms (`forms.ts`, `ui/FormChart.tsx`). `ChartPoint` has `x, y, label, target, route, low, high`.

## Proposals

Sections 3.1, 3.2 and 5 of the parent plan.

## Phases

The parts in the table, back to back; then stop for the database script, `dotnet` and a look at the screens.

## Risks

- C0, C1 and SL1 have not been run, and SL1 is uncommitted on this branch. V0's errors will surface together with theirs, and the two are mixed in the working tree (`db/01-schema.sql`, OpenAPI, API reference, code map).
- `METRICTREE` and `SCHEDULEBOARD` are only used by V6, so they are first seen in the gallery.

## Open decisions

None.

## Starting values (untuned)

Due this week is 7 days; bulk takes at most 60 rows; a record holds at most 50 lines and 20 evidence codes (`Domain/ReviewWorkflow.cs`).

## Changed from the plan

- `formsMore.ts`, `formsShared.ts`, `ui/FormChartMore.tsx` and `styles/forms.css` hold the new forms; none offers another view. The schedule board is read-only until a planner needs editing (V6).
- H1 was partly out of date: review lists already had sort, filter and column choice. They acted on the first six rows only; `ManagedTable` now takes `initialRows` and acts on all of them.
- Stage lists are worked out from the actions of each kind, not typed into `ReviewCatalog`.
- History is kept from now on; seeded records show who raised them and when.
- "No owner" became "Nothing open": records have no owner, so the queue is rows where something could be started and nothing has.
- Line items and evidence can be added to any live record; no review writes lines by itself yet (V3 deposit statements are the first).
- Chart to rows: a tap on a bar, cell, slice or point narrows the lists, and a "Rows about" choice does the same by keyboard. The special forms use the choice only.
- "Linked actions" in the row panel are the row's review actions; the small chart is the record's lines.
