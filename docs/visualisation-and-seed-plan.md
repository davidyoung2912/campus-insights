# Visualisation, tables and seed depth plan

| Part | Scope | Status |
|---|---|---|
| V0 | Decisions (below) | Proposed |
| V1 | Table upgrade: column order, show/hide, multi-sort, filter, per-table export | Built; table export goes through the server (`/exports/table`) per the decision on exports |
| V2 | Seed shape pass (realistic variance, finer grain) | Built, awaiting your SQL run (monthly grain kept; weekly needs a schema change) |
| V3 | Drill-down contract: breakdown endpoints and a `drill` link model | First slice built, awaiting your `dotnet` run: `ChartPoint.route` (in-app link by public id) and a regional "Leasing pace by property" bar chart (`DashboardBuilder.PaceByPropertyChart`). One breakdown below the property is built, awaiting your `dotnet` run: `GET /analytics/occupancy/inventory-mix` (beds by building and floor plan, `Metrics/InventoryMix.cs`; leased beds come from lease records, not the snapshot, and the response says so). Units and beds are not listed. |
| V4 | Interactive drill-down in `ChartWidget` | First slice built: an "Open detail" link list under any chart whose points carry a route (keyboard and screen reader friendly). Time-range zoom built (Last 12 / Last 6 chips on any time-axis plot; every series cut at the same place). Cross-filter built as "Filter page" buttons beside a chart's drill links (they set the context bar's property, so every widget and cache key follows; only property routes). Drag-brush built (mouse and pen drag across a plot zooms to that span; the chips are the keyboard and touch route). |
| V5 | New chart kinds | Partly built: horizontal bars, stacked area, donut, heat map, treemap (d3-hierarchy, lazy chunk), NOI bridge waterfall (`WaterfallChart`, drawn above the bridge table from its rows; no new API); Sankey (d3-sankey, lazy chunk; widget type `SANKEY`, built from series: categories are sources, series are outcomes) on Marketing as "Where each channel's prospects end up"; vendor spend and channel spend bar charts (treemap and donut views come free); KPI sparklines (`KpiCard.spark`, from the occupancy trend, on the physical and leased occupancy cards wherever the dashboard loads the trend); scatter (lazy chunk; widget type `SCATTER`, regional "Leasing pace against physical occupancy", each dot links to its property); sunburst (lazy chunk, d3-hierarchy and d3-shape) on the property page as "Beds by building and floor plan"; chord, bullet and combo not built (no entity-to-entity flow, per-card target or second-axis pair in the data) |
| V6 | Alternate views of one widget (chart / table / ranking toggle) | Partly built: chart kind switcher on every chart (`logic/chartViews.ts`, `compatibleKinds`); the ranking toggle is proposed |
| V8 | Make the data pop per persona: layered disclosure and a signature visual for each role | Proposed |
| V9 | Scenario switchers on every persona's screen | Built (`shared/scenarios/scenarios.ts`, `shared/ui/ScenarioSwitcher.tsx`; mounted on Performance, Finance, Facilities, Marketing, Procurement, Asset, Development, Partnerships and the context-bar Home cockpits) |
| V7 | Visual showcase: polish, motion, a charts gallery, marketing page, Home hero visuals | Proposed |

## Summary

Question: would more seed data open more demonstration paths or functionality?

Yes, but the useful change is **shape and grain, not row count**. Volume is not the limit: the seed already holds 12,000 prospects, 24,000 lead events and 16 properties over four years. What limits the demo is that many series are generated from modulo patterns (`n%4`, `n%7`, `n%12`, round-robin over 16 properties, `n%1050` days), so they come out cyclic and evenly spread. Charts built on them show flat or regular lines, drill-downs show near-identical children, and a ranking has few real outliers. That caps what drill-down, sorting and chart variety can show off.

Not verified: I read the generator, I did not run it, so the claim about flat results comes from the patterns, not from measured output. Step V2.0 measures first.

Data that unlocks something specific:

| Seed change | What it unlocks |
|---|---|
| Per-property, per-region variance (seasonality, a struggling property, a lease-up property, a stabilised one) | Meaningful rankings, outlier exceptions, heat-map, benchmarking, "why is this region down" drill paths |
| Daily or weekly grain for pace, inquiries and work orders (today mostly snapshots and monthly) | Smooth trend lines, brush/zoom, week-over-week comparison, sparklines |
| Building, floor plan and unit level occupancy and rent (inventory exists in `dw.DimBuilding|DimFloorPlan|DimUnit|DimBed`, but facts are property level) | Property → building → floor plan → unit drill, a unit-mix chart, treemap |
| Several academic years of pace per term (pace anchors exist) | Year-over-year overlay, pace curves per term, a real forecast backtest |
| Lead source × property × month with real conversion differences | Funnel by channel, Sankey (source → application → lease), channel mix over time |
| Expense accounts across more categories and vendors with price drift | Waterfall (budget to actual bridge), Pareto of spend, variance table |
| Scheduled exceptions placed deliberately (one stale feed, one failed quality rule, one late close) | Guided demo paths per persona that end somewhere interesting |

The chart and table work (V1, V3 to V6) is mostly client and API work and can start without new data; V2 makes it look good.

## Product goal: visuals as a selling point

Stated by the user: the visual presentation of data (charts and graphs) should be a strong selling point of the app. That raises the bar from "has charts" to "the charts are the reason someone is impressed". The plan therefore adds these standards and V7.

- **Every screen has a visual hero**, not only tables and KPI numbers: Home leads with a chart or heat-map per persona, each dashboard has one signature visual.
- **One visual language**: a single palette, axis, tooltip, legend and annotation style across all kinds, tuned for light, dark and high contrast. Read the `dataviz` skill before writing chart code, and put the result in `docs/design-language.md`.
- **Insight, not decoration**: annotate charts (target lines, forecast bands, the "why" callout on an outlier, comparison to last year or plan), because explained charts sell better than pretty ones.
- **Smooth and responsive**: charts redraw to the phone width (not a shrunk desktop plot), transitions are short and removed under reduced motion, and large series stay fast (downsample for display, never in the calculation).
- **Accessible as a differentiator**: keyboard exploration, text alternatives and data tables already exist; keep them, and say so, since few BI tools do this well.
- **Honest data labels stay visible**: illustrative, provisional and unavailable states are drawn, never hidden to look better.

### V7 Visual showcase
- A `Charts` gallery screen reachable from the app (the dev gallery at `features/gallery` is development only), grouped by question answered ("How full are we?", "Where is money going?", "What will happen?"), each with the chart, its table view and its drill path, on live scoped data.
- Per-persona Home hero visual in the workspace catalogue (a widget key plus a builder entry, per the Phase 8 pattern).
- Marketing site (`features/about`): a visuals page with real captures of built charts only (CLAUDE.md: describe only what is built). Screenshots are made by the user, since browser testing is off limits for Claude; use gallery fixtures to render them.
- Image export of a chart for decks: a chart image would be built in the browser, which the export decision rules out; do it through a server export or leave to print.
- Theme-aware chart palettes including a colour-blind-safe set, checked by `npm run contrast`.

## Scenario switchers for every persona (V9)

Built: one shared catalogue (`shared/scenarios/scenarios.ts`, thirteen scenarios, each tagged with the screens that list it) and one shared switcher (`shared/ui/ScenarioSwitcher.tsx`, given an `area`). Before this only the Performance (leasing) screen had one, with six scenarios. The text below is the design it followed. It picks a property in the context bar, so it needs a property context (`PORTFOLIO.READ`) and a property in the user's scope; a scenario whose property is out of scope shows as unavailable.

To give each persona one: make the scenario list a shared catalogue with an `areas` field (which screens show it), move the switcher to `shared/`, and mount it on each screen that has the context bar. With the richer seed every story below now exists in the data.

| Screen | Scenarios offered |
| --- | --- |
| Performance (leasing) | SCN-001, 003, 005, 009, 011, 015 (built) |
| Finance | SCN-002 Union Yard (NOI under budget at high occupancy), SCN-006 Lakeside Exchange (utility spike) |
| Facilities | SCN-004 Riverbend (slow turns and backlog), SCN-006 |
| Marketing | SCN-014 Parkline (spend up, little gain), SCN-005 |
| Procurement | SCN-002, SCN-006 (expense drivers) |
| Asset | SCN-002, SCN-012 Oak Terrace (stable now, market worsening; the market data is not in the schema, so watch-item only), SCN-015 |
| Development | SCN-008 Summit Commons (cost and schedule overrun) |
| Partnerships | SCN-007 Juniper Hall (obligation due, evidence incomplete) |
| Executive and Operations Home | a short cross-persona list (SCN-002, 004, 008) that opens the right screen |
| Investor and Legal | none: they are vehicle-scoped with no context bar |

Limits: a narrow-scope user (a property manager, the East regional manager) sees most scenarios as unavailable, which is correct and should say so; SCN-010, 012 and 013 need data the schema does not hold, so they stay out or are labelled "not in the demo data". Each scenario stays a pointer to a property plus the catalogue's expected insight, never a different dataset.

## Making data pop without overwhelming (V8)

Stated by the user: the data should pop for all personas; present more data in more useful ways, without overwhelming anyone. More data and less clutter pull against each other, so the rule is **layers**: show the answer first, the explanation on request, the detail on demand.

**Principles**
1. **Three layers on every screen.** Glance (one headline number or visual and its verdict), Explain (the chart with comparison, target and the reason), Detail (the table, drill, export). Each layer is one tap from the last; nothing in Detail is on the page by default.
2. **A verdict beside every number**: better or worse than plan, last year or peers, in words and in a small marker (arrow plus sign, never colour alone). The existing `favourability` logic is the base.
3. **Sparklines and bullet bars in KPI cards** so a KPI carries its trend and its target in the same space (V5).
4. **Highlight exceptions, quiet the rest**: widgets sort by what changed or breached, and a "show all" control opens the rest. Reuse the Phase 16 B exception rules for what counts as notable.
5. **At most one signature visual and three to five supporting widgets above the fold**; anything beyond sits behind a "More" section or a tab. The Phase 16 E1 personal widget arrangement already lets a person reorder and hide.
6. **Narrative lines**: one generated sentence under a chart ("North region is 4 points below plan, driven by two properties"), built from the existing governed AI evidence code or a pure rule, never free text from a model without the existing labelling.
7. **Consistent small multiples** instead of dense multi-series charts: ten small property lines read faster than one ten-line chart.

**Signature visual per persona** (a workspace catalogue entry plus builder data; each needs the seed depth in V2)

| Persona | Signature visual | Supporting views |
|---|---|---|
| EXECUTIVE | Portfolio heat-map of properties by month (occupancy and NOI vs plan) | Region bullets, top movers ranking, exception strip |
| ASSET_MANAGER | Property scatter: occupancy vs rent growth, bubble by value | NOI waterfall to underwriting, debt coverage gauge-bullet, plan milestones |
| FINANCE | Budget to actual waterfall (NOI bridge) | Receivables ageing stacked bars, cash forecast band, close status |
| FACILITIES | Work order backlog calendar heat-map | Turn cycle funnel, backlog ageing, vendor Pareto |
| MARKETING | Channel Sankey (source to application to lease) | Cost per lease ranking, lead response small multiples |
| PROCUREMENT | Spend treemap (category, vendor) | Vendor performance scatter, price drift lines |
| DEVELOPMENT | Project timeline with baseline vs forecast bars (Gantt style) | Cost to complete stacked bar, milestone slippage |
| UNIVERSITY_PARTNERSHIP | Commitment delivery bullets per agreement | Obligation status donut, evidence gaps list |
| INVESTOR_REPORTING | Commitment, contributed and distributed layered bars per vehicle | Distribution timeline, as-of snapshot table |
| LEGAL_RISK | Obligation due-date calendar heat-map with status colouring | Status donut, owner workload bars |

**Where more data comes from**: most of these use facts already in the warehouse (the API computes them); some need breakdown endpoints (V3) or finer seed grain (V2). Each new measure still follows the KPI rules (a ratio of sums computed in C#, UNAVAILABLE rather than 0, a fixture in `docs/kpi-fixtures.md`).

**Guard against overload**: a test that counts widgets per workspace above the fold (a cap in the catalogue, for example one signature visual plus five more), and the gallery shows each persona's Home with its three layers.

## What the code does today

- `src/shared/widgets/ui/ChartWidget.tsx` draws LINE, AREA, BAR, STACKED_BAR and FUNNEL as plain SVG with no chart library (`docs/adr/012-charts-hand-built-svg.md`, amended by ADR-013). Note: the engineering backlog document numbers its own ADRs separately, and its ADR-012 is about server-side exports. It already has keyboard exploration, legend toggling, pinned readout, a text alternative and a data table (`logic/chart.ts`, `logic/chartInteraction.ts`). `known()` at line 17 is the allow-list of kinds.
- `src/shared/widgets/ui/DataTable.tsx` already sorts by column (`logic/table.ts`: `sortRows`, `nextSort`, `ariaSort`) and has a card layout for phones. It has no column reorder, no show/hide, no per-table export.
- `ExportBar.tsx` and `Endpoints/ReportEndpoints.cs` give CSV export through the dashboard services (formula-safe, allow-listed filters, access re-checked). Exports are dashboard-level, not "this table as I arranged it".
- There is no drill-down in widgets. Finance screens have property pages (`FinanceScreen.tsx` to `FinancePropertyScreen.tsx`), which is navigation, not in-chart drill.
- The seed is `db/seed/01-synthetic-seed.sql` (999 lines, deterministic).

## Proposals

### V1 Table upgrade (no new data)
- Column **reorder** (drag with pointer, plus Move left / Move right buttons and keyboard for WCAG 2.5.7 dragging alternative) and **show/hide** in a "Columns" popover. Order and visibility are a per-device display setting stored through `shared/data/deviceStorage.ts`, keyed by table id. Logic in a new framework-free `logic/tableLayout.ts` with tests.
- Multi-column sort (shift-click or "then by" in the popover); keep the `aria-sort` rules.
- **Export this table**: decided (user) to go through the server export path for consistency with the backlog's ADR on exports. The table's Export button calls `GET /exports/table` with the dashboard page, widget key and filters from `TableExportContext`; the server rebuilds the table, re-checks permission and scope, writes formula-safe CSV and audits it. A client-built CSV was built first and removed. The file holds the table as the dashboard defines it, not the person's column arrangement. A table outside a dashboard page has no export button.
- Density toggle (comfortable/compact), sticky header and first column, row filter box, optional totals row where the API supplies it (never summed in the client: KPI maths stays in C# and SQL, so a ratio column shows the server's value).
- Save arrangement into `app.SavedView` as an optional later step.

### V2 Seed shape pass
- V2.0 Measure: a read-only SQL query (the user runs it) listing per-property standard deviation of occupancy, rent, pace, so we know which series are flat.
- Replace modulo cycles with seeded pseudo-random draws (`CHECKSUM(NEWID())` is not repeatable; use a hash of the key, for example `ABS(CHECKSUM(n, 'salt'))`) so a re-run produces the same data.
- Give properties archetypes (the archetype column exists on `dw.DimProperty`) that drive level, trend and seasonality.
- Add finer-grain facts where drill and trend need them; keep size reasonable (SQL Server Developer can hold it, but keep the seed run under a few minutes and tell the user the expected row counts).
- Keep every KPI fixture valid: fixtures in `docs/kpi-fixtures.md` and `db/fixtures/*.sql` roll back and use their own rows where possible; any that read seed rows need their hand-calculated values refreshed. This is the main cost and risk of V2.
- After editing the seed: `npm run db:gen`, `npm run db:check`, then give the user the run list. Do not run the scripts.
- All data stays fictional and synthetic.

### V3 Drill-down contract
- A widget declares where it can drill: `drill: { dimension, label, route | breakdownEndpoint }` per datum. Public GUIDs only, never internal keys, in links and responses.
- New breakdown endpoints return the same widget contract one level down (region → property → building → floor plan), computed in C# and `sem` functions with ratios of sums, scope applied in SQL. Start with occupancy and leasing, then finance by account class → account → month.
- OpenAPI, API reference and `npm run api:check` updated in the same commit.

### V4 Interactive drill-down in `ChartWidget`
- Click or Enter on a bar, segment or point to open a drill panel (breadcrumb trail: Portfolio › Region › Property), and "Back one level". Pointer: click; keyboard: Enter on the focused datum (the explorer already has a focused index); screen reader: the live readout says "Press Enter to drill into Region North".
- Brush/zoom on time axes (drag or +/- buttons; keyboard alternative), reset zoom button.
- Cross-filter: selecting a bar sets a context-bar filter other widgets on the page respect (reuse `shared/context`).
- Reduced motion respected; no animation required.

### V5 New chart kinds (add to the `ChartKind` union and `known()`, each with a `textAlternative` and data table)
Cheap with the current SVG helpers: horizontal bar, stacked area, combo (bars plus a line on a second axis), sparkline in KPI cards, bullet chart (actual vs target band), dot/lollipop ranking.
Medium: donut with centre total (few categories only), heat-map (property × month, ideal for occupancy and delinquency), waterfall (budget to actual, NOI bridge: the finance bridge already reconciles per category), Pareto, box/range plot, scatter with quadrant (occupancy vs rent growth), small multiples (one tiny line per property).
Harder, needs seed depth: treemap (portfolio → region → property), Sankey (lead source → application → lease), calendar heat-map (daily work orders), gauge (use sparingly; a bullet chart is clearer).
Rules: every colour pair passes `npm run contrast`; series differ by more than colour (dash or marker, as today); a missing value is a gap, never zero; use layout-only libraries (see Library decision) and keep our own SVG rendering, so the accessibility work already done is kept.

### V6 Alternate views of one widget
- A segmented control on a widget frame: Chart | Table | Ranking, plus chart-kind choice where the data supports it (a time series offers line, area and bar; a part-to-whole offers stacked bar, donut and treemap). A `compatibleKinds(shape)` pure function decides what is offered; the choice is a device setting.
- This gives "different table and graph options as much as possible" without a new endpoint per view.

## Library decision (proposed: layout modules, our own rendering)

Would a library open up more visual functionality? Yes, for specific kinds, and it is worth it in a limited form.

| Option | Adds | Cost |
|---|---|---|
| **d3 layout modules** (`d3-hierarchy`, `d3-sankey`, `d3-shape`, `d3-scale`, `d3-array`), lazy-loaded per chart, drawn by our own SVG | Treemap, sunburst, icicle, Sankey, chord, packed circles, smooth curves, stacked offsets (streamgraph), brushing maths | Tens of KB, loaded only when a chart needs it. We keep our theming, contrast gate, keyboard explorer, text alternative and data table. Recommended. |
| A full charting library (ECharts, Nivo, Visx) | Also gauge, radar, candlestick, maps, built-in zoom and animation | Hundreds of KB (ECharts tree-shaken is still large) in a PWA that precaches the shell; mostly canvas, so keyboard and screen reader support and our theme tokens need re-doing per chart; every kind must be re-checked against `npm run contrast`. |

Recommendation: d3 layout modules. They cover treemap and Sankey, which is the stated reason, plus sunburst and chord, without giving up accessibility. Reconsider a full library only if maps or 3D become a goal. Open item: record this as a new ADR (the number to be chosen from `docs/`).

## Phases

1. V1 (client only, test with `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`).
2. V5 cheap kinds, V6 toggle and the V7 visual language and palette (client only). V8 principles (verdicts, sparklines, bullets) start here too.
3. V2.0 measurement, then V2 seed pass; the user runs the SQL and the fixture checks.
4. V3 then V4 (backend: the user runs `dotnet build` and `dotnet test`).
5. V5 medium and harder kinds, once V2 data exists.
6. V7 showcase screen, Home hero visuals and marketing page once real data and drill exist.
7. Docs: gallery fixtures for each new kind (`features/gallery`), design language, user help, CLAUDE.md layout note.

## Risks

- Re-seeding changes numbers the KPI fixtures and demo script quote; budget time to refresh `docs/kpi-fixtures.md` and `docs/demo-script.md`.
- Drag-reorder needs a non-drag alternative and focus handling; keep it in a tested logic module.
- Client-side export must never become a way to see more than the API allowed; it only serialises what is already on screen.
- Drill endpoints multiply the scope surface: each needs the same scoped SQL path and an identifier-exposure test (`IdentifierExposureTests.cs`).
- Chart count growth raises the accessibility burden; each new kind ships with its text alternative and keyboard path or does not ship.

## Open decisions

1. Seed first or UI first? Recommendation: V1 and V6 first (no new data needed), then V2, so V4 and V5 are built against realistic data.
2. (Decided: d3 layout modules, our own rendering; ADR-013.)
5. (Decided: server path.) Client-side export versus the backlog's ADR-012 ("exports are generated server-side and reauthorize scope; no client-generated sensitive export"): V1's table CSV and V7's chart image are generated in the browser from rows already on screen. Keep them (nothing beyond what the person can already see), restrict them to non-confidential widgets, or send them through the server export path?
3. Is saved table arrangement per device (recommended start) or per user via `app.SavedView`?
4. Seed size ceiling: how long may the seed take to run, and should the finer-grain facts cover all four years or the last 18 months?
