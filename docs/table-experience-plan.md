# Table experience plan

| Phase | Scope | Status |
|---|---|---|
| P0 | Inventory, the three tiers, decisions below | Decided (see Decisions) |
| P1 | Winston on the existing `DataTable` (about 26 server table widgets): Ask Winston chip, Show me observations, row "Why?", column definitions; server validates the table reference and `page_snapshot` reads one widget | P1a built; P1b server built (awaiting your `dotnet` run); column-definition popover on the client outstanding |
| P2 | `DataTable` gaps: Sort by control on a phone, sticky header and first column, Copy as table, server-declared totals row, stable table ids | P2a built (front end, not checked in a browser); totals row built (server and client, awaiting your `dotnet` run); status emphasis outstanding |
| P3 | One table engine (`ManagedTable`) that hand-built tables adopt, a gate that stops new bare tables | P3 built (front end, not checked in a browser) |
| P4 | Migrate analytical tables (forecast, KPI by property, project comparison, inventory mix, pricing, commitments) with Winston | Built (front end, not checked in a browser) |
| P5 | Migrate worklist tables that hold row actions (collections accounts, maintenance triage, partner issues, notices, access) and fold in `ReviewListCard` | Built (front end, not checked in a browser) |
| P6 | Migrate reference and admin registers (governance, data health, rules, property structure, glossary); lighter Winston (explain, not analyse) | Built (front end, not checked in a browser) |
| P7 | Export for screen tables (server), named views and a default view, Reset all table views | Built (named views and reset: front end; export entries: server awaiting your `dotnet` run) |
| P8 | Winston sets up the view ("sort by cost, only late, show 10 rows, save as My late items"): display-only, validated, undoable | Built (front end: tests, lint, tsc, build, api:gen:check and api:check pass, not checked in a browser; server awaiting your `dotnet` run) |
| P9 | Close-out: column measure link, status emphasis, "Set up with Winston" chip, reports from screen tables | Built (front end only; tests, lint, tsc, build pass; not checked in a browser) |

Resume from this file (see Decisions and Progress log at the end; update the log at the end of every part so `/clear` is safe). P1 and P2 are mostly front end; P1 and P7 touch the API, so they end with a "run this" list (`dotnet build`, `dotnet test`, `npm run api:gen`, `npm run api:check`) and wait. Nothing is committed until the user asks.

## Summary

The app has three kinds of table and only one of them is good.

1. **`DataTable`** (about 26 table widgets from the server across 11 dashboard builders). Already has multi-sort, column order and hiding, a text filter, per-column filters, rows shown, a remembered view in `/me/preferences` and server-side CSV (with "Export this view"). It has **no Winston** at all and a few gaps (below).
2. **Hand-built `<table className="table">` in `TableWrap`** (about 40 tables in 22 feature files). They stack into labelled values on a phone and that is all: no sort, no column choice, no filter, no export, nothing remembered, no Winston.
3. **`ReviewListCard`** (the eight reviews). Its own table and card markup, row actions, "Show first N". No sort or filter, no Winston.

Charts get the full treatment (Show me, drill-down, Ask Winston with a validated context, remembered filters). Tables in group 1 got the filter half in Phase F3 of `docs/chart-filters-plan.md` but never the Winston half, and group 2 and 3 got neither.

The proposal is not "make every table fancy". It is:

- a **rule for which table gets what** (three tiers, below), so small fixed tables stay as they are;
- **Winston first on the tables that already have the engine** (P1), because that is the largest gain for the least work;
- **one engine** that hand-built tables adopt in batches (P3 to P6), so a fix or a feature lands once;
- the same honesty rules as charts: the client never builds a figure, Winston reads the server's rows under the person's own scope, not the browser's copy.

## What the code does today

Facts checked in the tree:

- `src/shared/widgets/ui/DataTable.tsx` (238 lines): takes a server `DataTableData`. Tools row = text filter, Columns, Filters, Export CSV, Export this view. Sort is in the `<th>` buttons (Shift adds a second and third sort); column move is by buttons and by drag. The phone layout is a list of cards shown below 32rem (`widgets.css` `.data-table__cards`), and the sort buttons exist only in the wide table, so **on a phone there appears to be no way to set a sort** (to confirm in a browser by the user; the code has no other sort control).
- `useTableView.ts`: view stored in `/me/preferences` under `ui.views`, key = page path + `table <title>` (`viewPrefs.ts viewKey`). Keyed on the **title**, so a renamed table loses its view and two tables with one title on one page share it. Limits: 60 entries (`MAX_VIEWS`), 16 KB of preferences in all (`IdentityEndpoints.cs`).
- Export: `GET /exports/table` takes a dashboard and widget key; `ExportRules.cs` holds the catalogue (leasing, regional, finance, facilities, marketing, procurement, development, partnerships, investor, legal, builder). **A table that does not come from one of those dashboards has no export.**
- `TableExportContext` (`DashboardBody.tsx`) is how a `DataTable` knows its page and filters; a table outside `DashboardBody` has no export at all.
- Winston entry points that exist: `AskWinstonButton` (`KpiCard`, `RankingList` "Why?", exceptions, actions), the chart handoff (`winstonHandoff.ts`: fixed question templates, Zod-validated router state, no storage), `AskWinstonContext` from `Shell.tsx`. None is in `DataTable`, `TableWrap` tables or `ReviewListCard`.
- Server: `AiChartRules.Check` (`AiPolicy.cs`) accepts a widget key (character set only), a registry metric code, two period strings and up to five labels. The widget key is **not checked against any catalogue**, so today it is decoration. `page_snapshot` reads a whole dashboard for the pages in `WinstonPageCatalogue` that name a `Snapshot`; it cannot ask for one widget. The pages with a snapshot are the analytical ones (performance, finance, facilities and so on); Access, Data health, Governance, Snapshots and the other registers have none.
- `src/gates/tables.test.ts`: a plain table must sit in `TableWrap`, apart from `DataTable`, `ReviewListCard` and `TableWrap` itself. It stops unwrapped tables but not new unmanaged ones.
- The chart side has what tables lack: `chartInsight` (fixed rules over drawn numbers), `chartNextSteps`, `InsightDetail`, `buildHandoff`, `chartContext`, `ChartMenu` (copy as table, image, full screen).

### What the hand-built tables are

| Group | Examples (file) | Rows | Row actions | Winston value |
|---|---|---|---|---|
| Analytical, read-only | Forecast accuracy, versions, baselines (`features/forecast/ui`), Underwriting against actual (`development/ui/ProjectWork.tsx`), By property, worst first (`kpi/ui/KpiScreen.tsx`), Beds by building (`performance/ui/InventoryMixCard.tsx`), Cash collections forecast, Commitments and delivery (`partnerships/ui/PartnerWork.tsx`), Floor plan pricing (`pricing/ui/PricingScreen.tsx`) | 5 to 60 | none | **High**: "why", "compare", "what is behind this" |
| Worklists | Accounts to chase (`collections`), Triage queue and Equipment to watch (`turns/ui/MaintenanceScreen.tsx`), Issue log and KPI packs (`PartnerWork`), Service notices (`governance/ui/GovernanceScreen.tsx`), Access grants and requests (`access/ui/AccessScreen.tsx`), Targets (`portfolio/ui/PropertyStructureScreen.tsx`) | 5 to 100+ | **yes** (buttons in cells) | Medium: "what should I do first" (Winston already has `work_queue` and the briefing) |
| Reference and admin | Glossary and assumptions (`governance/ui`), Lineage, Freshness, Ownership, Data quality rules, Refresh history, Exception rules, Winston use (`dataops/ui`), Lifecycle, Parties, Sites, Documents (`PropertyStructureScreen`) | 5 to 40 | few | Low: explain what a column means, not analyse |
| Tiny or fixed shape | Scenario result (4 columns), month-by-month forecast grids, chart data grids (`ChartWidget` DataGrid, FormGrid, `InsightDetail`) | under 8 | none | Chart's own Winston already covers the chart ones |

## Proposals

### The three tiers (decide once, apply everywhere)

| Tier | Gets | Which tables |
|---|---|---|
| 0 Static | `TableWrap` as today | Fewer than about 8 rows and a fixed shape, or a key-value panel; chart data grids; the About site |
| 1 Managed | Sort, columns, filters, rows shown, remembered view, Copy, Export where a catalogue entry exists | Any table a person scans, compares or returns to |
| 2 Managed plus Winston | Tier 1 plus the Winston controls | A table whose figures are registry metrics or reachable by a Winston tool (the analytical group and the dashboard widgets) |

The threshold numbers are untuned starting values; they go in one constant when built.

### Winston on tables (P1, then reused by every migration)

What a person gets, in order of effort:

1. **Ask Winston about this table** (a chip in the tools row, Compass icon, like `AskWinstonButton`). Fixed question: "What stands out in {table title}?" with the scope from the context bar. The title and the table's widget key are the context.
2. **Show me** for tables: a pure `tableInsight.ts` (the table twin of `chartInsight.ts`), fixed rules over the rows as drawn: largest and smallest by the sorted column, concentration (top three's share, only for an additive column), values missing, a gap to a target or yardstick column when the table has one, and "rows shown are n of N" when filtered. Each observation highlights its rows (the `spot` pattern) and offers up to three suggested next steps (`chartNextSteps` pattern), labelled as suggestions and never a claim about cause.
3. **Row "Why?"** where a row is one property (first cell links to a property route, as `RankingList` already does with `rowQuestion` and `propertyIdFromRoute`). Sends the property public id the way the ranking does.
4. **Column help**: a small definition popover on a header whose column has a registry `metricCode` (reuse `MetricDefinitionPopover`), with "Explain" going to Winston's glossary tool. Needs an optional `metricCode` on `TableColumn` set by the server builders, which already know it.
5. **Handoff**: extend `handoffSchema` with `source: 'CHART' | 'TABLE'`, `widgetKey` and `columns` (display labels, at most 5). Templates for tables are fixed text: Explain ("Why is {row} {high or low} on {column}?"), Locate ("Which rows drive {column}?"), Compare ("How does {row} compare with the others?"), Check ("Is {row} an outlier or part of a pattern?"). No question is model-written, no cell value travels, no id travels beyond the public ids already used.

Server side (P1, "run this" list):

- `AiChartRules.Check` resolves `widgetKey` against the widget catalogue (`WidgetCatalog`, the dashboard builders' keys) and rejects an unknown key with a 422, so the key becomes meaningful instead of decoration. Row labels stay display text, at most five.
- `page_snapshot` takes an optional `widget` argument, an **enum** drawn from the page's own widget keys (no free text, kept so by the existing `AiTests.cs` rule). It returns that table's rows, capped, from the same dashboard service as the screen, **under the person's scope**. So Winston answers from the server's rows, never from what the browser holds, and a person who filtered the table in the browser is not given a different truth.
- The person's own view (a filter, a sort) goes as display words only ("filtered to Late; sorted by Days overdue"), and Winston says it read the full table.
- Per-table starters in `WinstonPageCatalogue` and cases in `AiEvaluationTests.cs` and `docs/ai-evaluation.md` (one per table family, including a "no value is not zero" case).
- Audit and counts: the existing `ops.AiUsage` counts gain the source (CHART or TABLE) so the Winston use panel shows where questions come from. Counts only, as today.
- The offline assistant answers the four templates from the same tools, so the feature works without a key.

Admin and register tables (P6) get **explain, not analyse**: the chip opens Winston with the page's guide text (`how_do_i`, `glossary_lookup`), not figures. This is honest because no tool reads those registers, and it stops Winston implying it has looked at something it has not.

### Table gaps (P2, front end unless noted)

| Gap | Fix | Notes |
|---|---|---|
| No sort control on a phone | A "Sort by" select and direction button in the tools row, shown at the same container width where the cards appear | Also helps keyboard and switch users; the headers keep their buttons |
| Header scrolls away in a long table | Sticky header, and optionally a sticky first column when the table scrolls sideways | Offset by the measured `--sticky-top` (the top bar), as the section jump bar does |
| No way to take the rows into another tool without a server export | **Copy as table** (what is on screen, tab separated), as `ChartMenu` already does for charts | A copy of figures already on the screen, not an export; needs the user's decision (see open decisions) |
| No totals | A totals row **declared by the server**: `DataTableWidget.Totals` and a per-column `Aggregation` (`SUM` or `NONE`), so a ratio column never gets a sum and the portfolio rate stays a ratio of sums computed in C# | Client may show "Shown rows total" only for `SUM` columns, labelled, and never for a percentage, ratio or average. This follows the KPI rule in CLAUDE.md |
| View keyed on the title | A stable `tableId` prop (the widget key for dashboards); the title remains the fallback, and an existing view is read under the old key once and moved | Same migration pattern `useTableView` already uses for the old device layout |
| Row has no drill | First cell becomes a link when the row carries a route (validated by `safeRoute`) | Check each builder; many property rows already carry a route for the ranking |
| Status cells are plain text | Status badge and yardstick emphasis (Phase 25 yardsticks) in a status or standing column | Never colour alone: text and icon too, per the accessibility audit |
| Density | Compact / comfortable per person (`compact-ui-plan.md`) | Low priority; later |

### One engine (P3)

`DataTable` is already built from pure modules (`table.ts`, `tableLayout.ts`, `tableFilters.ts`, `useTableView`). The proposal is to pull the shell out as `ManagedTable<Row>`:

```
ManagedTable({
  id,                       // stable key for the saved view
  title, headingLevel,
  columns: ColumnInput[],   // key, label, dataType, align, sortable, aggregation?, metricCode?
  rows: Row[], rowKey,
  renderCell?,              // for badges, links, and the action buttons that some rows hold
  rowActions?,              // a trailing cell; stays out of sort, filter and copy
  winston?: { widgetKey?, rowRoute?, guideOnly? },
  exportKey?,
})
```

`DataTable` becomes a thin adapter from `DataTableData`. A hand-built table migrates by describing its columns and rows once; its custom cells keep their JSX through `renderCell`. `ReviewListCard` folds in through `rowActions` and `rowKey = rowRef`, losing its duplicate card markup.

A new gate extends `tables.test.ts`: a `<table className="table">` outside `ManagedTable`, `TableWrap` and an allow-list needs a one-line reason in the list (tier 0). A new table then defaults to the engine instead of the bare table.

The a11y points that must carry over: `aria-sort` on headers, the focusable scroll region, `scope` on headers, the phone card list, and live-region messages for sort, filter and column moves. `TableWrap` rewrites roles with a MutationObserver, which must not run on a table the engine already draws.

### Migration order (P4 to P6)

Each batch is one commit named "Phase N: ...", with the screen tests updated and the screen checked for the roles its tests query.

- **P4, analytical, with Winston (tier 2)**: Forecast accuracy and versions, Underwriting against actual, KPI by property (worst first stays the default sort), Beds by building, Cash collections forecast, Commitments and delivery, Floor plan pricing. Winston reads these through `page_snapshot` widget keys where a dashboard builder exists and through a fixed guide where it does not; each needs an entry in `WinstonPageCatalogue` or is marked guide-only.
- **P5, worklists (tier 1, Winston where a tool exists)**: Accounts to chase, Triage queue, Equipment to watch, Issue log, KPI packs, Service notices, Access requests and grants, Targets, plus `ReviewListCard`. Row actions stay in the last cell; sorting never moves an action to the wrong row because the key is the row reference. Access, Governance notices and Data health lists are sensitive (people, access, operations): no Copy or export until decided (open decisions), and no row labels sent to Winston.
- **P6, reference and admin (tier 1, explain only)**: Governance (freshness, ownership, lineage, assumptions, contracts, calendar), Data health, Exception rules, Winston use, Property structure (lifecycle, parties, sites, documents), Glossary and assumptions. Tiny ones stay tier 0.

### Export, named views and reset (P7)

- **Export for screen tables**: add export catalogue entries (`ExportRules.cs`) only where a screen's table has a server query that already applies the person's scope, with `REPORTS.EXPORT` plus the page's own permission, as dashboards do. The browser still never builds a download. Likely first: forecast versions and accuracy, underwriting comparison, KPI by property, commitments, exception rules. Not exported by default: Access grants and requests, notices (people and operations data).
- **Named views**: up to five per table ("My late items"), one marked default, stored beside the single remembered view in `ui.views`. Each entry is capped in size, and the whole is still bounded by `MAX_VIEWS` and the 16 KB preference limit. Sharing a view with a colleague reuses the Share-a-page route (`shared/share/shareRoutes.ts`) later, not here.
- **Reset all table views** beside the existing chart reset in Settings.

### Winston sets up the view (P8, optional)

"Show me the late ones, worst first" returns a typed proposal that changes only the table's **display** state: column keys from the table's own column list (an enum sent with the request, never free text), a sort, filters and rows shown, validated by the same `sanitiseView` the stored view goes through, then previewed and applied with one tap and undone with one. Nothing is written to the server except the person's own remembered view when they keep it. This fits the existing proposals framework (`WinstonProposals.cs`, tier 1) but needs a new proposal kind and is the part most worth cutting if scope must shrink.

## Phases

Each phase ends with `npm run test`, `npm run lint`, `npx tsc -b` and `npm run build` for the client; the API parts end with a run list for the user.

- **P0 (this file)**: agree the tiers and open decisions.
- **P1 Winston on `DataTable`**
  - 1a front end: `tableInsight.ts` (pure, tested), `buildTableHandoff`, handoff schema extension, chip, observations strip, row Why, column help; AssistantScreen shows "Asked from: {table}".
  - 1b server: widget-key resolution, `page_snapshot` `widget` enum, starters, evaluation cases, usage source count, OpenAPI and `npm run api:gen`. Run list: `dotnet build`, `dotnet test`, `npm run api:gen`, `npm run api:check`.
  - Done when each of the 26 widgets either asks Winston and gets an answer from the server's rows, or says plainly that it has no Winston reading.
- **P2 `DataTable` gaps**: phone sort, sticky header, Copy, stable id, row link, status emphasis. Totals (`Totals`, `Aggregation`) are a server change with a fixture line in `docs/kpi-fixtures.md` and a run list.
- **P3 Engine**: extract `ManagedTable`, `DataTable` as adapter, tier gate, tests unchanged in behaviour (snapshot the DOM roles first), accessibility audit entry.
- **P4, P5, P6**: migrations as above, one commit each batch.
- **P7**: export entries, named views, reset; server run list.
- **P8**: optional.

## Risks

- **KPI honesty**: a client-computed total or share can contradict the server's ratio of sums. Mitigation: totals come from the server; the client shows a sum only for a column the server declares additive, labels it "shown rows", and never for a ratio. A guard test over `Aggregation` values.
- **Winston answering from a table it cannot see**: registers have no tool. Mitigation: guide-only chip text that says so; no analytical question templates on those tables.
- **Sensitive tables** (access, notices, data operations, residents): no row labels in the Winston context, no Copy or export until decided. Resident accounts are codes and units already; people's names stay out of the handoff.
- **Identifier exposure**: `rowRef` and public ids only; `src/gates/identifiers.test.ts` and `IdentifierExposureTests.cs` must pass over the new context.
- **Migration regressions**: screens with action buttons in cells, focus return after an action, tests that query by table role. Mitigation: migrate by batch, keep the DOM roles stable, add a per-table render test.
- **Preferences budget**: 40 more tables each storing a view approach the 60-entry and 16 KB limits. Mitigation: store only non-default fields (as today), cap filter value lists, measure the largest realistic person's blob before P7, and raise the limit server side if needed.
- **AI budget**: more entry points means more questions. Existing per-person budgets and the offline fallback apply; the usage panel will show the table share.
- **Sticky header against the shell**: the app already has two sticky layers (top bar, section jump bar); the header offset uses the measured `--sticky-top`. Needs a check at phone, tablet and desktop widths by the user, since no browser testing is done by Claude.
- **Over-reach**: making small tables managed adds controls with no value. The tier rule and the allow-list reasons guard against it.

## Open decisions (all answered; see Decisions)

1. **Which tables get Winston analysis** versus explain-only: this plan says dashboard widgets and the analytical group get analysis, registers get explain-only. Confirm or move any table.
2. **Copy as table**: allowed for any table on screen (matching charts), or only where export is permitted? Recommend: allowed except on the sensitive tables listed above.
3. **Export for screen tables**: which first (recommended list in P7), and whether Access and notices are never exportable.
4. **Totals row**: server-declared only (recommended), or also a client "shown rows" sum for additive columns.
5. **Named views** in P7, or keep the single remembered view and skip named views for now.
6. **Winston sets up the view (P8)**: build, or leave out.
7. **Tier threshold** (about 8 rows) and whether tiny tables ever migrate.
8. **Order**: this plan puts Winston on the existing `DataTable` before the engine work because it covers the most tables for the least change. If you would rather have the engine first so every table gets everything at once, swap P1 and P3; the cost is a longer wait for any Winston on tables.

## Decisions (answered by the user)

1. Winston split as proposed: analysis for dashboard widgets and the analytical group, explain-only for registers.
2. **Copy as table is allowed on every table**, sensitive ones included (the earlier restriction is dropped). Server export is still never offered for access grants and requests or service notices.
3. Server export first (P7): forecast versions and accuracy, underwriting comparison, KPI by property, commitments, exception rules.
4. **Named views and Winston-sets-up-the-view (P8) are in scope, and Winston should be as useful as possible on tables.** P8 is no longer optional: sort, filters, column choice, rows shown and "save this as a named view", all validated by `sanitiseView`, previewed, display-only, undoable.
5. Order: Winston on the existing `DataTable` first (P1), then the gaps (P2), then the engine (P3). A short wait for Winston on hand-built tables is accepted.
6. Run points: work back to back through the phases and stop only where the user must act. Two API run lists: after P2 (P1b server work and the totals row, with `dotnet build`, `dotnet test`, `npm run api:gen`, `npm run api:check`) and after P8 (export entries and the Winston view proposal kind). P3 to P7 front end do not stop.

## Progress log

Update this at the end of every part: what was built, what changed from the plan, what is next, and any run list outstanding.

- P0: plan written and decisions recorded.
- P1a built (front end only; tests, lint, tsc and build pass; not checked in a browser):
  - `shared/widgets/logic/tableInsight.ts` (pure, tested): observations over the rows as drawn (highest and lowest of the sorted column first, a value standing apart with the median, blanks "not zero", a status count) and up to three next steps (Ask Winston, Sort by the column, Open the page of a single row). It never sums or averages a column and never says good or bad, so **no concentration or share observation yet**: that needs the server's per-column `Aggregation` (P2).
  - `winstonHandoff.ts`: `source: 'TABLE'`, `widgetKey`, template `OVERVIEW`, `buildTableHandoff`, table question wording; `chartContext` now also sends `widgetKey` (the table's `exportKey`). Nothing but the key, the column label and up to five row names travels.
  - `DataTable.tsx`: **Show me** chip (observations, highlight of the rows behind the chosen one, steps, "Why?" for property rows that have a route Winston knows), **Ask Winston** chip (only where `AskWinstonContext` is set), `InsightSteps`. `AssistantScreen` says "table" and offers Back to the table.
  - Changed from the plan: "Why?" per row sits inside the Show me detail rather than on every row, to keep the rows uncluttered. Column definitions move to P1b because they need `metricCode` on `TableColumn` from the server.
  - Next: P1b (server): `TableColumn.MetricCode`, `AiChartRules` resolves `widgetKey` against the widget catalogue, `page_snapshot` `widget` enum, starters, evaluation cases, usage source count, OpenAPI. Run list at the end of P2.
- P2a built (front end only; tests, lint, tsc and build pass; not checked in a browser):
  - **Sort by** select and direction chip (`data-table__sortby`), shown only where the card list shows (container under 32rem); `tableCopy.ts` `sortChoices`.
  - **Copy as table** chip on every table (`tableCopyText`: the rows as drawn, tab separated, "Not available" for a missing value, per decision 2).
  - **Stable id**: `DataTable` takes `tableId` (default: `exportKey`); `useTableView` reads a view saved under the title once and moves it to the id on the next change.
  - **Row link**: the first cell links to the row's `route` when `safeRoute` accepts it (table and card).
  - **Sticky header and first column**: changed from the plan. A table of more than 12 rows scrolls inside its own region (max 70vh) with a sticky header, because `overflow-x` on the wrapper stops a page-level sticky header working; the first column is sticky whenever the table scrolls sideways. This avoids depending on `--sticky-top`. Check at phone, tablet and desktop widths.
  - Not built yet: **totals row** (server `Totals` and per-column `Aggregation`, with a fixture line and run list) and **status emphasis** (needs the server to say which column is a status). Both go with P1b in the server step.
  - Next: P1b and the totals row together (server), then the run list (`dotnet build`, `dotnet test`, `npm run api:gen`, `npm run api:check`); P3 front end can proceed meanwhile.
- P1b and the totals row built (server awaiting your `dotnet` run; client tests, lint, tsc, build, api:gen:check and api:check pass; not checked in a browser):
  - **Totals**: `TableColumn.Aggregation` (`SUM` only) and `DataTableWidget.Totals` (`Domain/TableTotals.cs`, pure, tested in `TableTotalsTests.cs`). The builder names the additive columns; a table cut short (`TotalRows` above the rows sent) gets none, and a column with any blank row has a null total ("Not available", never zero). Declared on Open work orders by age, Backlog and SLA by priority, Property facilities, Marketing channels, Vendors by work-order spend (when not truncated), Receivables by age and Funnel by property. Not declared on investor, partnership or development tables (amounts in more than one currency) or on any rate, average or target. Client: `tableTotals.ts` (framework-free), a `tfoot` row and a Total card; with a filter on it reads "Total of all N rows" because the totals are the server's.
  - **`MetricCode` on columns**: field added and set on Marketing channels and Vendor SLA only; the other builders can add theirs as they are touched. The definition popover on the header is **not built yet**.
  - **Widget key resolution**: `AiChartContext.Source` (`CHART` or `TABLE`, sent by `chartContext`). For TABLE the key must be one of `AiTableWidgets` (the snapshot-readable tables plus any key in `WidgetCatalog`), else 422. Chart keys stay charset-checked only, so existing chart questions are unchanged (changed from the plan: resolving every chart key would have needed a catalogue of all chart keys, which does not exist).
  - **`page_snapshot` `widget`**: an enum of `AiTableWidgets.ReadableKeys`; returns that table's first rows (ListLimit), up to eight columns, totals and the page status, built by the same dashboard service under the person's scope, never the browser's sorted or filtered copy. The offline assistant reads the table when the question comes from one; the online prompt names the page and widget.
  - Gate: `src/gates/winston.test.ts` checks every `AiTableWidgets` key against the builders. OpenAPI: `aggregation`, `metricCode`, `totals`, chart `source`.
  - Not done: starters per table and evaluation cases (`AiEvaluationTests.cs`, `docs/ai-evaluation.md`), usage count by source, fixture line in `docs/kpi-fixtures.md` for the totals.
  - **Run this**: `cd server && dotnet build`, `dotnet test` (new: `TableTotalsTests`, two `AiChartRulesTests`; `AiTests` tool-spec rules still apply to the new `widget` enum), then `npm run api:gen:check` and `npm run api:check` (both already pass here). No SQL change.
- P3 built (front end only; tests, lint, tsc and build pass; not checked in a browser):
  - `shared/widgets/ui/ManagedTable.tsx` is the engine, lifted unchanged in behaviour from `DataTable` (filter, columns, filters, Show me, Ask Winston, Copy, export, sort by, totals, sticky header, phone cards). Props: `tableId`, `title`, `columns`, `rows`, `rowKey`, `renderCell` (custom cell content; text still drives sort, filter, copy and the phone card), `rowActions` (a trailing cell and card footer, outside sort, filter, copy and totals), `totals` + `additive`, `totalRows`, `seeAllRoute`, `exportKey`. `DataTable` is now a thin adapter from `DataTableData`.
  - Gate: `src/gates/tables.test.ts` now keeps a ratcheted list of hand-built tables (file, count, reason: P4, P5, P6 batch or tier 0). A new bare table fails; an entry that no longer matches fails, so a migrating batch must edit the list.
  - Changed from the plan: no DOM-role snapshot test (the test environment is node, there is no render library), so DOM is unchanged by construction (same markup) and needs a check in a browser. `TableWrap`'s observer never runs on the engine's table because the engine does not use it. The accessibility audit entry waits for P4, when a hand-built table first moves.
  - Next: P4 (analytical tables), starting with Forecast versions and accuracy.
- P4 built (front end only; tests, lint, tsc and build pass; not checked in a browser):
  - Moved to `ManagedTable`: Forecast versions (row actions in the last cell), Forecast accuracy, KPI by property (worst first is the server order, so it stays the default with no sort set), Underwriting against actual, Beds by building, Floor plan pricing, Financial commitments. Each has a stable `tableId`; custom cells keep their JSX through `renderCell`.
  - Changed from the plan: the cash collections forecast, the occupancy forecast by month and the scenario result stay tier 0 (under 13 fixed rows, listed in `src/gates/tables.test.ts` with that reason), as the tier rule says. Money columns with a per-row currency carry a Currency column so a copied table is never ambiguous, and amounts are never totalled.
  - Winston: these tables have no server widget key (`exportKey` unset, since `AiTableWidgets` would reject it), so Show me and Ask Winston work from the title, column and up to five row names; `page_snapshot` cannot read them (guide-only). Reading one needs a dashboard builder, which does not exist for these.
  - Copy as table gives the plain figure for a column drawn with extra words (a signed percent, "(yours)", a slip with its date).
  - Next: P5 (worklists with row actions, plus `ReviewListCard`). No run list outstanding beyond the P1b and totals one.
- P5 built (front end only; tests, lint, tsc and build pass; not checked in a browser):
  - Moved to `ManagedTable`: Accounts to chase, Triage queue, Equipment to watch, Snapshot figures, Report builder result, Temporary access requests, Grants in force (access review), Waiting report recipients, and every list in the eight reviews (`ReviewListCard` now draws its lists through the engine; its own table and card markup is gone, and the "Show first N" button stays). Row actions are in `rowActions` and found by the row reference (`id`, `rowRef`), so sorting never moves a button to another row.
  - New engine prop `sensitive`: no Copy as table, no export and no Ask Winston (so no row labels leave the page). Set on the three access tables (people and access). Show me still works because it only reads the rows on screen.
  - Stay tier 0 (listed in `src/gates/tables.test.ts` with reasons): the collections roll-rate heat grid and the four access domains (fixed small reference tables).
  - Changed from the plan: Targets and KPI packs were not found as hand-built tables (no entry in the gate list), so nothing moved for them; Service notices and partner issues were already out of the list (notices sit with P6 governance; partner issues moved earlier). The snapshot and builder tables hold values the server already formatted, so they sort as text and their columns use the unit's own formatter; no totals are drawn.
  - Winston: these tables have no server widget key, so Show me and Ask Winston read the title, column and up to five row names (guide-only), except where `sensitive`.
  - Next: P6 (reference and admin registers). No run list outstanding beyond the P1b and totals one.
- P6 built (front end only; tests, lint, tsc and build pass; not checked in a browser):
  - Moved to `ManagedTable` (19 tables): Service notices, Dataset ownership and freshness, Metric review calendar, Assumptions (admin and read-only), Metric lineage, Mappings, the four quality scorecard tables, Refresh history, Data quality rules, Datasets with the demonstration controls, Exception rules, and on Property structure the lifecycle, parties, sites, document records and annual targets. Row buttons and cell editors (resolve, record review, class and status selects, end a mapping, start a problem, turn a rule on or off, approve a target) keep working through `renderCell` and `rowActions`, found by the row's code, so sorting never moves a button to another row.
  - New engine prop `guideOnly`: Ask Winston still opens but only the table's title travels (no row names, no observation, no "Why?" step), so Winston explains and does not analyse. Set on every P6 table; Copy as table stays on (decision 2). None of these tables has a widget key, so `page_snapshot` cannot read them.
  - Changed from the plan: the freshness classes table stays tier 0 (a handful of rows, each with its own hours field), recorded in `src/gates/tables.test.ts`. An open end date shows "Open" on screen, but Copy as table gives "Not available" for it. Blank notes and shares show blank. Data-ops row text was not marked `sensitive` because `guideOnly` keeps labels from Winston while leaving Copy available.
  - Hand-built table list is now: tier 0 only. Every other table is on the engine.
  - Next: P7 (server export entries, named views, reset all table views; ends with a run list), then P8. No run list outstanding beyond the P1b and totals one.
- P7 built (front end: tests, lint, tsc, build, api:gen:check and api:check pass, not checked in a browser; server awaiting your `dotnet` run):
  - **Named views** (`tableFilters.ts` `NamedView`, `tableNamed.ts`, pure and tested): up to five per table (`MAX_NAMED`, untuned), names at most 30 characters, stored beside the table's own entry in `ui.views` (`named`, `opening`), read back through `sanitiseView` so a column the table no longer has drops out. A **Views** chip (signed-in only) opens a panel to Use, mark **Opens first**, Delete and save the present columns, sort, filters and rows under a name.
  - **Opening view**: used each visit when the table's own view is not kept (Remember this view wins when it is on). Changed from the plan: "one marked default" is called Opens first, and it fills sorts, filters, rows and (only if the person has no layout of their own) columns.
  - **Reset**: the existing Settings reset already clears `ui.views`, which holds charts and tables, so it is renamed **Reset all chart and table views** and says it also forgets saved table views.
  - **Export entries** (`ScreenTableCatalog`, `ScreenTables.cs`, `ExportService`): `forecast/versions`, `forecast/accuracy`, `development/comparison`, `partnerships/commitments` (`agreementId` filter), `kpi/<measure code>` and `ops/exception-rules`. Each reads through the service its screen uses, with the caller's id, then goes through the same view rules as a dashboard table. Client: `ManagedTable` takes `exportSpec`, separate from `exportKey` so Winston's table-key check is unchanged. Access grants and requests and service notices stay out, and a test says so. OpenAPI: `dashboard` enum widened to the whole catalogue, `agreementId` parameter.
  - Not done: sharing a named view (waits for share-a-page), exporting these tables as a saved report from the Reports screen (the catalogue accepts them; no picker lists them yet).
  - **Run this**: `cd server && dotnet build`, `dotnet test` (new: `ScreenTableTests`; existing export and report tests must still pass), then `npm run api:gen:check` and `npm run api:check` (both pass here). No SQL change. Then check in a browser: Views chip on a table, an exported KPI by-property file, the commitments file for one agreement.
  - Next: P8 (Winston sets up the view), which ends with the second run list. No other run list outstanding beyond the P1b and totals one.
- P8 built (front end checked as above; server awaiting your `dotnet` run):
  - **Proposal kind `TABLE_VIEW`** ("Set up this table"): tier 0, new effect `DISPLAY` (only how the table is drawn changes), no permission of its own, offered on every page and switched off like any kind through `Winston:DisabledKinds`. `ProposalParams.View` (`TableViewParams`) carries the table's own column keys (with label and type), a sort (at most 3), per-column filters of the kind that column allows (values, range, dates), rows 0, 10 or 25, columns to hide or show, clear filters and an optional name. `Domain/TableViewProposal.cs` (pure) checks every key against the columns sent, refuses a filter of the wrong kind, hiding every column, bad dates and over-long lists, and describes the arrangement in words for `POST /winston/proposals/preview`. Counts use the existing outcome route.
  - **The words never leave the browser.** `shared/widgets/logic/tableIntent.ts` (pure, tested) reads the request against the table's columns and the values its rows hold: sorts ("highest first", "low to high"), keep only a value or "everything except" one, number ranges ("over 500", "between 300 and 900", "$1,000"), dates (ISO), rows shown (10, 25, all), hide or show columns, clear filters, and ", save as <name>". A clause it cannot use is listed back ("I could not use: …") rather than guessed at. `applyChange` reads the result through the same sanitiser a stored view goes through (`sanitiseChoices`), so nothing can name a column the table lacks, and a table never loses its last column. `toWireView` is what the server gets: keys, kinds and the chosen values only.
  - **Bridge**: `tableBridge.ts` (module state read with `useSyncExternalStore`). `ManagedTable` registers itself unless it is `sensitive` or `guideOnly`, so no value from an access, notice or register table reaches Winston. `TableViewStep.tsx` (in the Winston sheet) picks the table (the one the words name, else the first), shows what was understood, Review asks the server to check and describe, Apply sets the table's view (and, with "save as", keeps a named view through `saveNamed`, signed in only), then shows "N of M rows match" and one **Undo**. Typed commands (`sort…`, `only…`, `show 10 rows`, `hide…`, `filter…`, `clear the filters`) open it from the question box; "What I can prepare here" offers "Set up this table" whenever a table is on view.
  - Changed from the plan: no "only this property" (the table knows its rows, not the page's selection; "only Oak Hall" works if Oak Hall is a value in the table); "late first" is not a sort, so it is reported back with "try only late" instead of being guessed. The words are read in the browser, not by the model, so it works offline and the model never sees row values. Tables with `guideOnly` stay explain-only, as decided in P6.
  - Not done: starters per table and evaluation cases (as in P1b), a "Set up with Winston" chip on the table itself (the sheet is the entry point), sharing a view.
  - **Run this**: `cd server && dotnet build`, `dotnet test` (new: `TableViewProposalTests`; `WinstonProposalTests` changed: the permission rule now covers form and write kinds only and a page also offers `TABLE_VIEW`), then `npm run api:gen:check` and `npm run api:check` (both pass here). No SQL change. Then check in a browser: type "sort by <column>, only <a value>, show 10 rows" in Winston on a dashboard table, Review, Apply, Undo; add ", save as Test" and look under Views.
- P9 close-out built (front end only, no server or SQL change, so no run list; tests, lint, tsc, build and contrast pass; not checked in a browser):
  - **Column measure link**: `ColumnInput.metricCode` (kept by `ManagedTable`) puts a small "About the measure behind <column>" link in the header, to `/kpi/<code>`. Changed from the plan: a link to the existing measure page, not a popover (the page already holds the definition, version and certification). Only Marketing channels and Vendor SLA carry a code today; other builders add theirs as they are touched.
  - **Status emphasis**: `logic/statusTone.ts` (pure, tested, untuned word lists) draws a STATUS cell with a tinted word chip (late, overdue, critical, blocked / high, at risk, pending / complete, resolved, on track). The words stay, so colour is never the only signal; "not" or "no" in a status, and unknown words, are drawn plainly; a custom cell keeps its own content. Phone cards use it too.
  - **Set up with Winston chip** on each table Winston may arrange: it asks "Arrange <title>", which opens the set-up step on that table with the text box empty.
  - **Reports from screen tables**: Reports and views, My reports, "New report from a table" (`features/reports/logic/screenTables.ts`: forecast versions, forecast accuracy, underwriting against actual, exception rules; each needs REPORTS.EXPORT plus its own permission; a test keeps the list equal to the server's export entries and free of access and notice tables). KPI by property and partner commitments are not listed because they need a measure or an agreement chosen first.
  - **Totals fixture**: already in `docs/kpi-fixtures.md` (section 40, "Table totals"); nothing to add.
  - **Decided not to build**: sharing a named view (a view lives only in the person's own preferences, and Share a page carries a route and no data by design; sharing one would need new shared storage and a review of who may read it); usage counts by source (needs a new column on `ops.WinstonProposalCount`, a SQL change for a figure nobody asked for); per-table starter questions (the Show me, Ask Winston and Set up chips cover them). Evaluation of table set-up is by hand: see "Tables, by hand" in `docs/ai-evaluation.md`.
