# Chart and table filters plan

| Phase | Scope | Status |
|---|---|---|
| F0 | Filter model (`shared/widgets/logic/viewFilters.ts`, pure): capabilities per data shape, apply, defaults, sanitise | Built (22 tests; front end only) |
| F1 | Filter bar on `ChartWidget` (sort, top N, group the rest, hide zeros, period, view) with Reset filters | Built (front end only) |
| F2 | Remembered choices per widget per page in `/me/preferences` (`ui.views`), Settings reset | Built (front end only) |
| F3 | `DataTable` joins the same model (column filters, sort, rows shown) and its layout moves from device storage to the same store | Built; Export this view awaits your `dotnet` run |
| F4 | Server-side period for data the client does not hold (maintenance repairs window, others) | Repairs window built, awaiting your `dotnet` run; other periods one endpoint at a time |

## Summary

Charts today draw whatever the screen or the server hands them. A chart such as *Repair cost by system* ("The last 24 months, largest first") has its period and order fixed in the builder, and the only things a person can change are the view kind (Columns, Bars, Pareto, Treemap), a time zoom on time axes, and legend hiding. None of that is remembered, and there is no Reset. Tables are better (column order, hidden columns, multi-sort, text filter) but only the column layout is remembered, and only on that device.

The proposal is one **view filter model** for every chart and table, built the way `compatibleKinds` already works: a pure function says which controls are **honest for this data shape**, the UI draws only those, and the person's choices are stored per widget per page in `/me/preferences` with a Reset.

## What the code does today

- `ChartWidget.tsx:66-86`: `full`, `range`, `hiddenRaw`, `view` and the Show Me step are `useState`; every one is lost on navigation or reload.
- `chartViews.ts`: `compatibleKinds` (which views suit the data), `zoomChoices` (Last 12 / Last 6, time axes only), `zoomRange`, `isAdditive`, `isTimeAxis`. This is the pattern to generalise.
- `turnModel.ts:38-50` (`repairPareto`): sorts largest first and states "last 24 months" in the description; `TurnService.cs:29` and `TurnStore.cs:225` fix the window (`@repairsFrom`) in SQL.
- `DataTable.tsx:27-36`, `tableLayout.ts`: sort (up to 3), text filter, column order and visibility. Sort and filter are not remembered; layout is in `deviceStorage` under `campus-insights:table:<title-slug>` (`useTableLayout.ts`), keyed on the title only, so two pages with the same title share it.
- `useSectionPrefs.ts`, `pins.ts`: the established way to keep a per-person choice (read preferences afresh, replace one entry, serialised saves). Limits in `IdentityEndpoints.cs:13-16, 98-104`: 50 top-level keys, names `^[A-Za-z][A-Za-z0-9_.-]{0,59}$`, 16 KB total.
- 25 `<ChartWidget>` call sites; some pass a stable `key={chart.title}`, none passes a widget identity.

## The key distinction: two kinds of filter

The product rule is a thin client: KPI and financial calculations live in SQL and C#. So filters fall in two classes, and the plan keeps them apart.

1. **Presentation filters (client, pure).** They reorder, cut or regroup values the chart already holds, and never create a figure. Sort, Top N, hide zeros/blanks, a time range within the loaded axis, series visibility, view kind. Safe to build now.
2. **Data filters (server).** They change which records are summed (the 24-month window, status, building). A ratio of sums cannot be rebuilt from a client's pre-summed bars, so these go back to the API as an allow-listed parameter, exactly like the context bar filters, and the response says what window it used. Offered only where the endpoint declares support.

Top N has one trap: "Other" is only honest for additive units (`isAdditive`: COUNT, BEDS, CURRENCY, DAYS, HOURS). For a percentage or ratio there is no "Other" bar, only cut-off. A group-the-rest bar is a sum of present values and is labelled "Other (n items)".

## Proposal

### Capabilities by data shape

`filterCapabilities(source, series)` returns what applies, using the same facts `compatibleKinds` reads (category axis vs time axis, single vs many series, unit, non-negative, category count):

| Control | Applies when | Notes |
|---|---|---|
| Order: largest first, smallest first, A to Z, original | category axis (not time axis), one series | A time axis is always chronological; never offered. Many series: order by the first series or by total, additive only |
| Show top N (5, 10, All) | category axis, at least 7 categories (untuned) | Cut-off for all units |
| Group the rest as Other | Top N on, additive unit, non-negative | Never for percent, ratio, score |
| Hide zero and blank | any category axis | Blank stays a gap in a line; this only removes empty categories |
| Time range: All, Last 12, Last 6, custom span | time axis longer than the span | Exists today as zoom; moves into the model and is remembered |
| Series: show or hide | more than one series | Exists today; remembered by series id |
| View (kind) | as `compatibleKinds` | Exists today; remembered |
| Period (data filter) | endpoint declares a window | F4 only; server applies it |
| Compare to last year | endpoint declares it | F4, server-side |
| Not offered: scatter, forms (waterfall, control, range, timeline, grid, status, stack), sankey, bullet, slope, radar, calendar | These read points their own way | Only view-kind and time-range where true. Sorting a bridge or a Pareto's running share would be false |

A Pareto is always largest first; choosing another order switches it off (the Pareto chip is hidden, not silently wrong).

### Model (pure, in `shared/widgets/logic/viewFilters.ts`)

```ts
interface ViewFilters { order?: 'desc'|'asc'|'label'|'source'; top?: number; rest?: boolean; hideEmpty?: boolean; range?: {from:number; to:number}|{last:number}; hidden?: string[]; view?: ChartKind }
filterCapabilities(source, series): Capabilities
applyFilters(series, filters, caps): { series; notes: string[] }   // notes feed the written summary and the table alternative
sanitise(raw: unknown, caps): ViewFilters                          // stored data is untrusted; unknown or inapplicable fields drop
isDefault(f): boolean
```

`applyFilters` runs before `compatibleKinds`, so the offered views reflect what is shown (a Pareto needs at least `PARETO_MIN` items). Range stores a `last: n` form where possible so a saved "Last 12" keeps rolling as new months arrive, instead of freezing indices.

### UI: one filter bar

A compact **Filters** chip row under the title, using the same `chip`/`btn__icon` pattern as the view chips (icon to the left, light blue when selected). On a phone it collapses into one Filters button that opens the sheet. It always shows the active choice in words ("Largest first · Top 5 · Last 12") so the default and a custom state are both readable, and **Reset filters** (disabled at default) sits at the end. A subtitle that states a fixed rule ("largest first") stays true because the description is the *default*; when a filter overrides it the bar says so and the written summary and data table use the filtered order.

Accessibility: controls are real buttons/radios with `aria-pressed`, a live region announces "Showing top 5 of 12, largest first", Escape closes the sheet, nothing relies on colour alone, reduced motion respected.

### Remembering

- Key: `ui.views` in `/me/preferences`, `{ "<page>[@scope]/<widgetId>": ViewFilters }`, the same shape and the same read-then-replace, serialised save as `ui.sections` (reuse `pageKey` for the property scope).
- **Widget identity**: a new `chartId` prop (default from the server widget `key`; the client-built charts pass a literal such as `repair-by-system`). Title is not used, because titles collide and change with wording.
- Budget: 16 KB total across all preferences. Store only non-default fields, cap at 60 widgets (untuned, oldest dropped, like `MAX_PAGES`), no labels or values, only ids and numbers. Series ids are business codes, not internal keys.
- Saved only when the person asks: a **Remember for this chart** toggle (off by default, so a quick look does not stick), plus a global **Remember my chart filters** switch in Settings. Without remembering, the choice lasts for the page visit.
- **Reset filters** on the chart clears that widget; Settings gets **Reset all chart filters** (beside Reset page sections). A saved choice that no longer applies (the data changed shape) is dropped by `sanitise` and the bar says "Your saved filter no longer applies".
- Sharing a page does not carry filters (they are personal); Present this page and exports show the filtered view as drawn and say so in the file's notes.

### Tables

`DataTable` already has sort, text filter and layout. F3 adds per-column filters from `ColumnType` (TEXT/STATUS: pick values; NUMBER/CURRENCY/PERCENT/RATIO: min and max; DATE: from and to; LINK: none), rows shown (10, 25, All), and moves layout, sorts and filters into `ui.views` keyed by page and table, replacing the device-only key. Existing device layouts are read once as a fallback and migrated on the next change. Server CSV export keeps the dashboard's own table (as today) unless the person chooses **Export this view**, which sends the allow-listed filters to `/exports/table` and the server applies them. The browser never builds the CSV.

## Phases

- **F0** model plus tests (every capability rule, apply, sanitise, Top N with and without Other, order on time axes refused, Pareto interaction, rolling Last N).
- **F1** filter bar in `ChartWidget` (also inside the full-screen dialog and Present mode), a gate test that no `ChartKind` form gets an order control, Winston handoff unchanged.
- **F2** `ui.views` store, `useViewPrefs`, Settings switch and reset, `chartId` on all 25 call sites (`src/gates/chartIds.test.ts` checks ids are unique per page).
- **F3** table filters and migration; `Export this view` server parameter (OpenAPI, API reference, `npm run api:check` updated together).
- **F4** period for data filters, one endpoint at a time. Repair cost first: `TurnService`/`TurnStore` take a `repairsMonths` of 12, 24 or 36 (allow-list), the response and basis sentence state the window. Needs a `dotnet` run and a fixture in `docs/kpi-fixtures.md`.

F0 to F3 are front end only (checks: `npm run test`, `lint`, `tsc -b`, `build`). F4 ends with a "run this" list.

## Risks

- A filter that changes what a headline means. Mitigation: presentation filters never touch KPI cards or Pareto cumulative shares; the bar and written summary always state what is shown ("top 5 of 12").
- "Other" hiding a large tail: it is a bar with its count, drillable into the table of everything.
- Preferences size and write races: reuse the serialised read-then-replace save; cap entries; non-default fields only.
- Stale saved filters after a data change: `sanitise` plus a visible notice.
- Interaction with existing state (Show Me step context, linked highlight, legend solo): the `ctx` string already clears the step when range, view or hidden series change; order, top and group must join it.
- Per-chart controls adding noise on dense pages: controls only appear when applicable, and collapse to one button on phones.

## Decisions (made 2026-12-13)

1. **Remember per chart, opt in.** A "Remember for this chart" toggle, off by default. No global switch; Settings only gets **Reset all chart filters**.
2. **Stored per person in `/me/preferences`** (`ui.views`), so choices follow them across devices.
3. **F4 starts with the repair window only** (12, 24, 36 months). Other periods follow one endpoint at a time, and only where the endpoint already works from a window; a marketing or finance period needs its own fixture first.
4. **No workspace default filter in this work.** The builder's own default stays the default and Reset returns to it. A persona default can be added later as a catalogue entry that the person's choice overrides.
5. **Presets stay Top 5 / 10 / All and ranges Last 12 / 6** (`TOP_CHOICES`, `ZOOM_STEPS`, untuned). Top N is offered only with at least 7 categories (`TOP_MIN_CATEGORIES`, untuned).

## Shipped in F0, and what changed

- `viewFilters.ts`: `filterCapabilities`, `applyFilters`, `sanitise`, `describeFilters`, `isDefaultFilters`, `hasDataFilters`. Capabilities are computed from the chart's source kind and series (not the view chosen), so switching view never removes the controls.
- A remembered time range is a count (`last`), not indices, so it keeps rolling. A dragged zoom stays temporary.
- Top N with no order chosen takes the largest; "Other" is added only for additive, non-negative units and is labelled with its item count.
- Funnels are not reorderable (stage order is the meaning), nor are forms, scatter, sankey or radar.
- Not yet wired to any component. Resume at F1: draw the filter bar in `ChartWidget`, run `applyFilters` before `compatibleKinds`, add the filter state to the Show Me `ctx` string, add the notes to the written summary.

## Shipped in F1, and what changed

- `ui/ChartFilterBar.tsx`: a Filters chip (shows the active choice in words) that opens order, Top N, Rest as Other, Hide empty and Reset filters; only what `filterCapabilities` offers. Choosing the active order or Top N again clears it. Notes from `applyFilters` show under the bar (live region) and are appended to the written summary.
- `ChartWidget` runs `applyFilters` on the series before zoom and `compatibleKinds`; the filter state is part of the Show Me `ctx`.
- Time range stays the existing chips and drag zoom for now (index based); moving it to the `last` count, remembering it and `chartId` come in F2. The full-screen copy has its own filter state until F2.
- Not browser-checked (no browser testing here); `tsc`, lint, tests and build pass.

## Shipped in F2, and what changed

- `logic/viewPrefs.ts` (pure, tested): `ui.views` as `{ "<path>#<chart id>": ViewFilters }`, non-default fields only, 60 charts (`MAX_VIEWS`, untuned, oldest dropped), read through `sanitise`. `ui/useViewPrefs.ts` saves like `useSectionPrefs` (read afresh, replace one entry, one at a time).
- `ChartWidget` takes an optional `chartId`; **changed from the plan:** the default is the chart title, not a required id on all 25 call sites (about and gallery samples are not remembered anyway). Pass `chartId` where a title is likely to change. The `chartIds` gate test is not written.
- The filter bar shows **Remember for this chart** (off by default, signed-in only) once a filter is set; Reset filters on a remembered chart also forgets it. Settings has **Reset all chart filters**.
- Still local to the chart, not remembered: the time range and view kind (they keep their existing controls).

## Shipped in F3, and what changed

- `logic/tableFilters.ts` (pure, tested): per-column filters (pick-list for text and status with 2 to 30 values, `VALUES_MAX` untuned; from/to for numbers; from/to dates; none for links), rows shown 10/25/All, `sanitiseView`, `storedView`. A row with no value never passes an active filter. `hooks/useTableView.ts` replaces `useTableLayout`.
- Stored in `ui.views` under `<path>#table-<title>` (`withViewEntry`). **Changed from the plan:** the column layout is always remembered (as it was on the device), while sorts, filters and rows shown are remembered only with **Remember this view** (opt in, like charts). A layout left in device storage is read as a fallback and removed on the next change; signed out, layout stays on the device.
- The Filters chip and panel are in `DataTable`; a status line says which filters are active and "Showing n of m rows". Reset filters keeps the column layout.
- **Export this view (built, awaiting your `dotnet` run):** `GET /exports/table?view=<json>` (`Domain/TableViewRules.cs`, pure: parse, validate against the table's columns, filter, stable sort with missing last, rows 10/25, chosen columns; `ExportService.TableAsync|RenderAsync` take an optional `TableViewSpec`). The client shows **Export this view** beside Export CSV only when the view differs from the dashboard table (`exportViewJson`). **Changed from the plan:** the text search is not sent (the server cannot match formatted cell text), and the download says so; report and job exports take no view. Plain Export CSV is unchanged. Tests: `TableViewTests.cs`.

## Shipped in F4 (repairs window), and what changed

- `GET /maintenance?repairMonths=12|24|36` (default 24; anything else is a 400 before any read). `TurnParameters.RepairMonths|RepairMonthChoices` (untuned), `MaintenanceData.repairMonths` and the basis sentence say which window was used. Triage and mark-done take the same parameter so the refreshed page keeps the window. Fixture: `docs/kpi-fixtures.md` section 40; tests `RepairWindowTests`.
- Client: three "Last N months" chips above *Repair cost by system* (`MaintenanceScreen`); the chart description follows the response. **Changed from the plan:** the choice is page state, not remembered (it is a data filter, so it is not in `ui.views`). The tools drawer (repair-or-replace) and Winston stay on 24 months.
- **Trend window (built after the search for other fixed windows, awaiting your `dotnet` run):** `trendMonths=12|24` on `/dashboards/leasing|regional|property|executive|operations` (`DashboardParameters.TrendMonths|TrendMonthChoices`, `DashboardRequest.TrendMonths`, fixture section 41); `TrendWindow` chips on the Performance and Property pages. Home cockpits keep 12 months (they share cached dashboards). The other fixed windows found (plan NOI, pricing concessions, utilities, 90-day repeats) are definitions or rule thresholds, so they stay fixed.
- Not built: other periods (marketing, finance), which need their own fixture first (decision 3).

## Open decisions

None outstanding for F0 to F3.

1. Remember by default, or only when the person opts in per chart (recommended: opt in, plus a global switch)?
2. Store in `/me/preferences` (follows the person across devices, recommended) or device storage like table layout today?
3. Which data filters first in F4: repair window only, or also marketing/finance periods?
4. Should a persona or admin be able to set a default filter for a widget (a workspace default), with the person's own choice overriding it?
