# DataScope: dig into the data

Plan for DataScope, the self-service exploration experience in Campus One, as a showcase feature for demonstrations. It starts from `CampusOne_DataScope_Analytical_Experience_Proposal.md` and builds on the built code and on `visual-pages-plan.md`. All data is fictional and synthetic.

Version 1, 22 December 2026. The decisions in section 7 are settled. DS0 and DS0D are built; the build and tests pass (23 December 2026).

**Resume here (23 December 2026):** DS13 is done except the About pages, which were left out on request. The web checks pass. Still to do: the schema run and `dotnet` build and tests for DS6 to DS12 (the DS12 run list below), a walk-through of `datascope-demo-script.md`, the manual checks listed under "DS13 as built", and the About pages. DS2 still awaits your review; the reads added in DS2 and DS4 to DS12, and the saved-set, saved-analysis and watch writes, have had no separate security review. DS11 opens data to outside accounts, so it is the first to review.

**DS10 run list** (also covers DS6 to DS9): `db\reset-db.ps1` (or `db/01-schema.sql`, seeds `126` to `129` if not yet run, then `db/02-verify.sql`); then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. The DS10 .NET code and SQL have not been compiled or run.

**DS9 as built.** Two columns on `ops.Automation` (`WatchJson`, `WatchAddress`), one on `app.ActionItem` (`AnalysisAddress`), and `WATCH` added to the trigger kinds.

| Item | As built |
| --- | --- |
| Create action | "Create action" on a result (needs `ACTIONS.WRITE`): title and details from what is on screen and its filters, no figures; at one property; owned by the person. A small DataScope dialog, not the Work one (features do not import each other) |
| The link | The screen's address is kept on the action, not a saved analysis, so deleting a saved one breaks nothing. "Open the analysis" on the action runs it under the reader's access |
| Watch this | Needs `AUTOMATION.MANAGE`, so an Analyst cannot make one. A chosen figure above or below a limit, for each property on its own, over the latest whole month; filters apply, except filters on time |
| Which figures | Those that compare over time, or any from a monthly-position dataset. A hidden small group or an empty ratio never fires |
| When it drafts | On the scheduled run, once per property per month. Unlike other automations it reads the latest whole month even if that ended before it was switched on. Dry run covers the last three months |
| Whose access | It reads as the person who made it; if they lose the property or the figure, it drafts nothing |
| Who sees it | The switcher must be another person who may read the figure. Drafts, history, notices and the link are limited to people who may read it. The draft says the limit, never the value found. An action created from a draft carries the limit in its description and is visible as any action is |

The reset failed at `sem.fnDsService` and would have at `sem.fnDsFeedback`: both read tables created later. Both moved, and `npm run db:check` now checks that views and inline functions come after what they read and name real columns. `Methods.cs` had a nullable build error from DS6, fixed. The DS9 .NET code has not been compiled and nothing was tried against SQL Server, a running API or a browser.

**DS9 run list** (also covers DS6 to DS8): `db\reset-db.ps1` (or `db/01-schema.sql`, seeds `126` to `128` if not yet run, then `db/02-verify.sql`); then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`.

**DS8 in four parts** (started 23 December 2026; stop after DS8d):

| Part | Build | You run | Status |
| --- | --- | --- | --- |
| DS8a | `app.Analysis`: save, open, share, publish as a starter, `/datascope/a/{publicId}` | `dotnet`, SQL | Built |
| DS8b | Stories from chosen Trail steps, and Presentation mode | `dotnet` | Built |
| DS8c | Export through the server, and add to a meeting pack | `dotnet` | Built |
| DS8d | Discuss in a thread, share to Slack as a card with no figures; docs | `dotnet` | Built |

**DS8 as built.** One new table, `app.Analysis`.

| Item | As built |
| --- | --- |
| What is saved | The screen's address (codes and member keys), not the spec object, so the view and method settings are kept too; never the as-of date or a figure. At most 2,000 characters |
| Who can open it | Only me, anyone with the link, or a starter (listed for everyone, needs `DATASCOPE.PUBLISH`). No list of named people, so no share table. Opening someone else's is refused unless the reader could run it |
| Stories | 1 to 12 chosen Trail steps with captions, kept in the same table; played in Presentation mode, each step run as the presenter. Present also shows the current analysis full screen |
| Export | `POST /datascope/export` (CSV, Excel, PDF) for the pivot, with scope and suppression applied again; its own endpoint, not an `ExportCatalog` source, because an analysis is a document. Methods are not exported |
| Meeting pack | A saved analysis is added as an agenda link; the server's agenda list now also allows `/datascope/a/{id}` |
| Thread | New subject `ANALYSIS` for shared and starter items, for anyone with `DATASCOPE.USE`. People can type figures into a message, as on any thread |
| Slack | The existing card with a reference and Open, no figures; it goes to triage and duty channels only, as it has no property |
| Property sets | Stay personal: applying one writes its properties into the filter, so a shared analysis needs no shared set |

No change to `03-roles.sql`: `ci_api` already reads and writes the `app` schema. At most 50 saved per person (untuned). Not tried against SQL Server, a running API or a browser, and the .NET code has not been compiled.

**DS8 run list** (also covers DS6 and DS7): `db/01-schema.sql`; `db/seed/126-datascope-stories.sql`, `127-datascope-access.sql` and `128-datascope-detail.sql` (each if not yet run); `db/02-verify.sql`; then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. A reset with `db/reset-db.ps1` does the SQL steps in order.

**DS7 as built.** No SQL change.

| Item | As built |
| --- | --- |
| Ask in words | `POST /datascope/draft`, the "Ask in words" card above the answer. The reading is applied at once and listed as chips; Back undoes it |
| Grammar | `Domain/DataScope/Ask.cs`: registry labels and synonyms, member names in the caller's scope, periods, comparisons, top and bottom N. Unknown words are listed. A question naming no figure refines the current analysis; a word two figures or datasets share is offered back as choices |
| Model | `draft_analysis` in its own call (`Services/Ai/AnalysisDrafter.cs`), not added to Winston's chat tools. Needs a key, `AI.USE`, Winston switched on and budget; an unusable draft falls back to the grammar. Recorded in `ops.AiUsage` as `AI-UC-07`, without the question text |
| Where to look | `POST /datascope/look`, under each result: the property furthest from the middle, the largest part of the change on the year before, the longest run. Properties only; minimum 5 records behind a rate, 3 peers, 3 moves (untuned) |
| Not built | Winston summarising a result (3.3, item 4; built later, `datascope-pivot-gaps-plan.md` P5); a DataScope home for the cards |

**DS7 run list** (after DS6's SQL): `dotnet build server/CampusInsights.sln`, `dotnet test server/CampusInsights.sln`. Not tried against SQL Server, a running API, a model key or a browser, and the .NET code has not been compiled.

**DS6 in four parts** (started 23 December 2026; stop after DS6d):

| Part | Build | You run | Status |
| --- | --- | --- | --- |
| DS6a | Distribution (histogram, box plot) and relationship (scatter) methods | `dotnet` | Built |
| DS6b | Cohort method: prospects by inquiry month (stage dates added to `sem.fnDsFunnel`), and a Renewals dataset with renewal cohorts | `dotnet`, SQL | Built |
| DS6c | Resident service and feedback datasets, with minimum group size and complementary suppression | `dotnet`, SQL | Built |
| DS6d | Saved property sets (`app.AnalysisSet`), saved from a relationship and applied as a property filter; docs | `dotnet`, SQL | Built |

**DS6 as built.** Registry 1.5.

| Item | As built |
| --- | --- |
| Spread | Histogram (12 bins) and box plot for the days figures of maintenance work and turns; members with fewer than 5 rows have no box |
| Moving together | One point per member (usually property), two figures of one dataset, up to 60 points; a correlation from 5 points, in words. No second dataset, so "turn days against leased" from 3.5 is not possible |
| Cohorts | Prospects by inquiry month or quarter: share toured, applied or leased within 1 to 6 months of 30 days, blank until the whole cohort has had that long. No survival chart, as shares reached only rise |
| Renewal cohorts | New `RENEWALS` dataset over `dw.FactRenewalEvent` (default 60 months), so the planted S-002 story can be found; added because the plan's "Renewals" had no dataset |
| Resident data | New `SERVICE` and `FEEDBACK` datasets. No new seed: DS0D's history is used |
| Small groups | Below 5, hidden, with enough others that subtraction in the same result cannot recover it. No comparison, lens, drill-through, Explain or spread on these. **Not protected:** comparing two queries, such as with and without a filter |
| Property sets | `app.AnalysisSet`, personal only (sharing is DS8), saved by ticking properties under "Moving together" rather than by selecting points on the chart; applied as a property filter |

Figures, bins, minimums and limits are untuned starting values. Not tried against SQL Server, a running API or a browser, and the .NET code has not been compiled.

**DS6 run list** (also covers DS2, DS4 and DS5): `db/01-schema.sql`, `db/seed/126-datascope-stories.sql` (if not yet run), `db/seed/127-datascope-access.sql` (if not yet run), `db/seed/128-datascope-detail.sql` (if not yet run), `db/02-verify.sql`; then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. A reset with `db/reset-db.ps1` does the SQL steps in order.

**DS5 in three parts** (started 23 December 2026; stop after DS5c; DS4's run list still stands):

| Part | Build | You run | Status |
| --- | --- | --- | --- |
| DS5a | `POST /datascope/method`: compare and peers, bridge, contribution and Pareto | `dotnet` | Built |
| DS5b | Funnel and flow, trend, leasing pace | `dotnet` | Built |
| DS5c | Screen: method picker and views, time machine, web tests, docs | None | Built |

A method takes the analysis's filters, period and comparison, and the server returns charts, a table and notes, so the client computes nothing. No SQL changes. Code: `Domain/DataScope/Methods.cs`.

**DS5 as built.** One method at a time in place of the pivot, chosen on the screen and kept in the address. No SQL change.

| Method | As built |
| --- | --- |
| Compare with peers | Each member against the median of the group (itself included), optionally of the same property type; fewer than 3 has no median. Dumbbell; no radar or compare tray |
| Bridge | From budget, forecast or an earlier period, by one field: 8 largest steps, "others", and "Not in any step" for any residual |
| What makes it up | Pareto with shares and running share, and Marimekko when split by a second field. No shares if any part is negative. Time cannot be the field |
| Funnel and flow | Each prospect once, at the furthest stage reached; "Toured or further" is therefore not the pivot's "Toured". Funnel and flow charts |
| Trend | By month, quarter or year beside the year before |
| Leasing pace | The leasing page's curve against target and the year before, fall term only; place filters only |
| Time machine | Slider over the last 12 month ends with Play (paused; 2 s a step, untuned), for occupancy, receivables, trend and pace |

Under a method there is no Ties out, X-ray or records. Five more starter questions.

**DS5 run list:** `dotnet build server/CampusInsights.sln`, `dotnet test server/CampusInsights.sln`. Not tried against SQL Server, a running API or a browser.

## Status

| Phase | Scope | You run | Status |
| --- | --- | --- | --- |
| DS0 | Engine: dataset registry, analysis spec, query compiler, first dataset end to end | `dotnet`, SQL | Done: builds and tests pass |
| DS0D | Extended seed: variety, history and planted stories | SQL | Built ahead of DS0, not yet run |
| DS1 | Workbench: field shelf, live pivot, views, phone layout | `dotnet` | Done: web checks pass; builds and tests pass |
| DS2 | Signature moves: Explain this number, Trail, X-ray, Ties out. **Stops for your review** | `dotnet`, SQL | Built; web checks pass; awaiting your SQL and `dotnet` run |
| DS3 | Dig in from anywhere, and the starter gallery | None | Built; web checks pass |
| DS4 | Datasets for the Insights showcase | `dotnet`, SQL | Built; web checks pass; awaiting your SQL and `dotnet` run |
| DS5 | Methods: compare, trend and pace, bridge, contribution, funnel | `dotnet` | Built; web checks pass; awaiting your `dotnet` run |
| DS6 | Methods: cohort, distribution, relationship and sets | `dotnet`, SQL | Built; web checks pass; awaiting your SQL and `dotnet` run |
| DS7 | Ask in words, and Where to look | `dotnet` | Built; web checks pass; awaiting your `dotnet` run |
| DS8 | Keep and tell: save, share, story, present, export | `dotnet`, SQL | Built, awaiting your run |
| DS9 | From finding to follow-up: actions and watches | `dotnet`, SQL | Built, awaiting your run |
| DS10 | Leasing team and Living team | `dotnet`, SQL | Built, awaiting your run |
| DS11 | Crew, Connect, and preview pages in the proposed apps | `dotnet`, SQL | Built |
| DS12 | What-if, outlook and capacity | `dotnet`, SQL | Built, awaiting your run |
| DS13 | Close-out, demonstration script, About pages | None | Done; About pages added later (`about-datascope-plan.md`) |

**DS0 run list:** `db/01-schema.sql`, `db/seed/126-datascope-stories.sql` (if not yet run), `db/seed/127-datascope-access.sql`, `db/02-verify.sql`; then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. A reset with `db/reset-db.ps1` does the SQL steps in order.

**Security review of the query path (23 December 2026).** Read by hand: endpoints, permissions and audience lock, spec validator, compiler, store, shaper, `sem.fnDsWork`, `app.fnAllowedProperty`, error handling and the screen. No injection, scope or internal-key exposure found. Fixed:

| Finding | Severity | Fix |
| --- | --- | --- |
| Cost and cost by vendor needed only `OPERATIONS.READ`, while vendor spend needs `FINANCE.READ` elsewhere | Medium | The two cost figures need `FINANCE.READ`. Executive, COO, Property Manager, Leasing Manager and Facilities no longer see them (a change to DS0, reversible if wanted) |
| A very early date gave a server error instead of a 400 | Low | No date before 2000 |
| Enough filter values could pass SQL Server's parameter limit (server error) | Low | 1,000 values in all |
| Expanded list parameters of one filter could collide with another filter's name | Low | Parameters named `f0_`, `f1_` |

Left as they are: refused requests are not written to the audit log (as elsewhere in the API); a query is bounded by the 30 second timeout and the general per-user rate limit, with no limit of its own. Not tested against SQL Server or a running API by the reviewer.

**DS4 in three parts** (started 23 December 2026; one commit each if asked, stop after DS4c):

| Part | Build | You run | Status |
| --- | --- | --- | --- |
| DS4a | Datasets on existing data: unit turns, occupancy, leases, receivables, marketing. Snapshot figures take the last date in each group, never a sum | `dotnet`, SQL (`01-schema.sql`, `02-verify.sql`) | Built |
| DS4b | Drill-through: `POST /datascope/drillthrough`, records behind a figure with record-page links, X-ray | `dotnet` | Built |
| DS4c | Added data: turn delay reasons and stages, repeat visits, tour format and outcome | `dotnet`, SQL | Built |

**DS4a as built.** Registry 1.2. Unit turns (`OPERATIONS.READ`), occupancy (`PORTFOLIO.READ`), leases and renewals (`LEASING.READ`; rent and concessions also `FINANCE.READ`), receivables (`FINANCE.READ`), marketing spend (`LEASING.READ`, as its page is). Dig in now covers turns (MNT-006 to 008), occupancy (OCC-002 to 005, 007), receivables (REV-007, 010) and marketing (MKT-001 to 005). Five more starter questions. Choices: leases exclude cancelled and offered ones and are not the pace-snapshot LEA-006; marketing is USD only; none of the five is tied out. No OpenAPI change (the catalogue's shape is the same). Run list: `db/01-schema.sql`, `db/02-verify.sql`, `dotnet build`, `dotnet test`. Not tried against SQL Server.

**DS4b as built.** `POST /datascope/drillthrough` (`{spec, measure, cell}`) returns the rows behind a figure, at most 200 (untuned) with the count of all. "Show the records" in X-ray opens them in a card under the answer. Each row links to its property record, or its unit (turns) or lease (leases) record, when the person may open that kind. Money columns follow the money figures' permission. Work orders and prospects have no record page, so they link to the property; prospects are shown by code, never by name. An "Other" cell offers no records. Under a comparison or lens the records are this period's, as plain values. Audited as `DATASCOPE_DRILL`.

**DS4c as built.** Registry 1.3. New columns: turn delay reason and inspected and repaired dates, repeat-of link on work orders, tour format and outcome on completed tours; filled by `db/seed/128-datascope-detail.sql` (no existing amount, date or status changes, so no reseed). New fields: Delay reason, Tour format, Tour outcome. New figures: repeat visits and rate; days to inspection, in repairs and to finish cleaning (they add up to days to turn). Three more starter questions. Repeat visit means the same property, trade and vendor within 30 days of a completed order, with a fixed share marked (untuned); none of these figures is a certified metric.

**DS4 run list** (also covers DS4a and DS2): `db/01-schema.sql`, `db/seed/126-datascope-stories.sql` (if not yet run), `db/seed/127-datascope-access.sql` (if not yet run), `db/seed/128-datascope-detail.sql`, `db/02-verify.sql`; then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. A reset with `db/reset-db.ps1` does the SQL steps in order. Not tried against SQL Server, a running API or a browser.

**DS3 as built.** `shared/datascope/` turns a metric code into a DataScope address using the dataset catalogue, so it offers only measures the person may see. "Dig in" is on KPI cards, the chart menu, a chart's property links, a kept month on a line or column chart, and the NOI margin ranking. "Questions" on the DataScope screen lists eight ready analyses; "Why did operating expense differ from budget?" also opens Explain. Gate `gates/dataScope.test.ts`. Changes from the plan:

| Item | As built |
| --- | --- |
| Server | No change, so no `dotnet` run |
| Figures covered | Only those tied to a registry metric code: work orders (MNT-001 to 004), revenue, expense, NOI and margin (FIN-001 to 004), prospects (LEA-001) |
| Period | A card carries its place but not its period: the analysis opens on the last 12 months (all open work for the two backlog figures), so its total can differ from the card's. A kept month on a chart does carry |
| Place | Property, else region, from the figure's link or the context bar. Market and campus are not in the context bar |
| Rankings | One (NOI margin by property); the others list figures no dataset holds yet |
| Gallery | A "Questions" dialog, not a separate DataScope home, so the screen still opens on an answer |

**DS2 run list:** `db/01-schema.sql` (adds `sem.fnDsResults`, `fnDsBeds`, `fnDsFunnel`), then `db/02-verify.sql` (three new `Ds…` checks); then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. No seed change.

**DS2 as built.** Two datasets (operating results, leasing funnel); one comparison or lens at a time (`compare`, `lens` in the spec); `POST /datascope/explain` and `/datascope/tieout`; Explain, X-ray, Trail and side by side on the screen. Choices made while building:

| Item | As built |
| --- | --- |
| Operating results | Complete months only, as Finance is. NOI margin is a figure here |
| Funnel | A prospect's progress by the as-of date, with no conversion window, so its rates are not the LEA-004 and 005 rates and only the prospect count ties out |
| Ties out | Computed by the Finance, Leasing and Facilities stores. Only for filters on one region, market, campus or property; maintenance work only when measured by date completed |
| Comparisons | Open work and its age cannot be compared (they are states today). "Period before" cannot be broken down by time |
| Explain | Ratios are split into mix and rate. A member with no budget line is left out of a budget ranking. Threshold 0.05, 5 members, 6 cuts: untuned |
| Lenses | Index, rank, share and running total are worked out in C#; per bed uses the month-end beds of the place and period |
| X-ray | No rows behind a figure yet (DS4) |
| Trail | Kept while the app is open; saving it is DS8 |

Not tried in a browser, against SQL Server or against a running API.

**DS1 as built.** `features/datascope/` at `/datascope`: field shelf (a "Change view" sheet below 1024px), chip menus with dragging as an extra, pivot with sticky headings, expand and collapse, sort, filter members, keep or step into a row, table or chart (`ChartWidget`), and the analysis in the address so Back undoes a step. Entry: a Home quick task (first for Analyst), a link on Facilities, the persona intros and a Winston page. Changes from the plan: one `dotnet` run is needed (the Winston page catalogue is server code); no launcher card (the launcher has one card per app) and no tool-drawer entry; no `DockPanel` detail until X-ray (DS2). Run list: `dotnet build server/CampusInsights.sln`, `dotnet test server/CampusInsights.sln`. Not tried in a browser.

**DS0 as built.** `sem.fnDsWork`; registry, spec validator, compiler and shaper in `Domain/DataScope/`; `GET /datascope/datasets` and `POST /datascope/query`; seed 127 (permissions, and `FINANCE.READ` for Analyst). Changes from the plan: compare, lens, view and method settings are not in spec v1 yet (DS1 and DS2 add them); subtotals are by row level, with columns as full combinations plus a total; the persona intros need no change until there is a screen to reach; `DATASCOPE.PUBLISH` goes to COO and Analyst (a starting choice); Data Administrator is not granted, having no dataset to open. The planned security review is still to do.

## Assumption: the seed data will be extended

This plan assumes the demonstration seed **grows** to support DataScope, with more rows, more variety in existing rows and, in places, new columns or tables. Exploration needs far more depth than a dashboard: any cut a person asks for should still have enough in it to read. Section 3.10 sets out what is added and when.

## 1. Summary

**The idea in one line:** start from any number in Campus One, keep asking "why?" and "show me that differently", and never lose your place or your trust in the figures.

Dashboards answer the questions we chose. DataScope answers the next one, chosen in the room. For a demonstration that means an audience member can name the cut ("by vendor, only HVAC, since June") and watch it happen.

Six things make it more than a pivot table:

| Signature move | What the audience sees |
| --- | --- |
| **Dig in** | A button on any chart or figure opens it in DataScope, already set up with the same measure and filters |
| **Explain this number** | Tap a gap. DataScope ranks which cuts of the data the change is concentrated in, then steps into the top one |
| **Shape-shift** | The same answer morphs between table, heat grid, bars, treemap, bridge and 2.5D skyline or terrain |
| **Trail** | Every step is a breadcrumb that can be rewound, branched, replayed and presented as a story |
| **X-ray** | Tap any value to see its formula with the actual parts: occupied beds over rentable beds, as of which date |
| **Ties out** | A badge showing that the total matches the dashboard for the same scope and date, or saying why it cannot |

### Who gets it

The short answer to "can every app use it, and should residents?" is: the engine can serve every app, but **residents should not get DataScope**.

| Audience | Recommendation | Why |
| --- | --- | --- |
| Insights staff | **Full workbench** | Broad data with real volume; this is the showcase |
| Leasing team: manager, marketing | **Focused workbench** (DS10) | Funnel, sources and tours are questions they really ask |
| Living team: community manager | **Focused workbench** (DS10) | Service requests, events and amenities, one property group |
| Crew: vendor admin, dispatcher | **Own jobs only** (DS11) | Useful, and organisation isolation is a good thing to show |
| Connect: director, facilities | **Approved measures only, small counts hidden** (DS11) | A partner explores what was published to them, nothing else |
| Living residents, roommates | **No** | A handful of their own rows. A pivot adds nothing; the pictures in `visual-pages-plan.md` serve them better. Community aggregates invite identifying neighbours |
| Family: guarantor, payer, supporter, delegate, emergency | **No** | Narrow, delegated access. Exploration is the wrong tool for it |
| Prospects, applicants, co-applicants | **No** | They need their own status, not funnel data |
| Leasing consultants, tour coordinators, front desk, crew technicians, community assistants | **Not at first** | Task roles. Their pictures and queues are enough |
| Investor and university partner accounts in Insights | **No** | They read approved publications |
| Capital, Projects, Talent, Marketplace, Safety | **Preview page only** (DS11) | No accounts and no API. Insights staff can explore the project, safety and workload data that exists |

### Where the proposal and the code differ

- The proposal treats all 11 apps as proposed. In the code Insights, Living, Family, Crew, Leasing and Connect have accounts and server pages; Capital, Projects, Talent, Marketplace and Safety are front end only.
- Its routes are `/api/analytics/...`; ours are under `/api/v1`. `/analysis` is already the Forecasts tab, so the screen is `/datascope`.
- It names fields the data does not have (turn delay reasons, work-order reopen links, availability at the time of a tour). Those are added as fictional data where a phase says so, and otherwise left out.
- Several of its 27 analyses have almost no rows behind them. Section 3.11 says which are live, which need data and which stay concepts.
- The technical architecture spec already uses the name `app.DataScope` for a security table. Our tables are `app.Analysis*`.

## 2. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| Closest explorer | Report builder: 6 measures, grouped by property, region or portfolio, optional prior year | `Domain/TeamworkRules.cs:41`, `Services/TeamworkService.cs:296` |
| Pivot, cohort or query UI | None found | |
| Charts | About 50 hand-built SVG forms; `compatibleKinds` offers only honest views; zoom, solo, export, table view | `shared/widgets/logic/chartViews.ts:27`, `ui/ChartWidget.tsx:80` |
| Tables | Reorder, hide, sort, filter, export; server-declared totals only | `shared/widgets/ui/ManagedTable.tsx:68` |
| Saved views | Flat string filters with a fixed key list, so they cannot hold an analysis | `Domain/ExportRules.cs:142`, `db/01-schema.sql:812` |
| Share links | Only property, region, year and term parameters | `shared/share/shareRoutes.ts` |
| Metrics | A registry in C#; ratios as ratio of sums; no value is UNAVAILABLE | `Metrics/MetricRegistry.cs`, `MetricValue.cs:15` |
| Scope | `app.fnAllowedProperty` joined into queries | `db/01-schema.sql:1146`, `Metrics/ScopeSql.cs:7` |
| Audiences | One endpoint serves one audience | `Domain/AccessRules.cs:33`, `Auth/Permissions.cs:126` |
| Small counts | Suppressed for Connect only | `Domain/ConnectSuppression.cs` |
| Winston | 14 read-only typed tools, offline planner when there is no key | `Services/Ai/AiToolbox.cs:38`, `AiModels.cs:172` |
| Mycroft | Monitor rules are read-only to users; automations are the only user-composed rules | `Endpoints/MycroftFindingEndpoints.cs:72`, `Domain/AutomationRules.cs` |
| Data with volume | ~30k prospects, ~70k lead events, ~20k leases, ~200k charge rows, 9k work orders, 3k turns, monthly finance 2024 onward | `db/seed/01-synthetic-seed.sql` |
| Data variety | Much of it is assigned by row number: work-order priority and prospect status are spread evenly, and vendor follows category | `db/seed/01-synthetic-seed.sql:636`, `:311` |

The last row matters most. Evenly spread data gives flat pivots, and a flat pivot is a dull demonstration. DS0D fixes it.

## 3. Proposals

### 3.1 The screen

```
DataScope · Maintenance work            Ties out ✓   As of 22 Dec   [Trail 4] [Present] [Save]
Ask: cost per work order by vendor since June___________________________________________ [Go]
Scope: All regions ▸ South ▸ S-003        Category: HVAC ✕        Compare: prior year ✕
┌ Fields ────────┐  Rows: Vendor ▸ Property     Columns: Month      Values: Cost, Orders
│ Where          │  ┌──────────────────────────────────────────────────────────────┐
│ When           │  │  View: ▦ Table  ▥ Bars  ▩ Heat  ▣ Skyline  ▤ Bridge         │
│ What           │  │  Lens: vs prior year · per bed · share · rank · running      │
│ Who does it    │  │                                                              │
│ Measures       │  │   result                                                     │
└────────────────┘  └──────────────────────────────────────────────────────────────┘
Where to look:  "Cost is concentrated in one vendor at S-003"  [Open]
```

- **Wide screen:** field shelf on the left, result in the middle, detail in the existing `DockPanel`.
- **Phone:** the answer first, then one "Change view" sheet (Rows, Columns, Values, Filters). No dragging needed.
- **Moving fields:** drag with a pointer, or use each chip's menu (Move to rows, columns, filters; up; down). The menu comes first; dragging is added on top. Changes animate unless Reduce motion is on.
- **Entry:** a Home tile, a launcher card and a tools button. Not a sixth tab.
- **Words:** fields are grouped as Where, When, What, Who does it and Measures. No table or column names.

### 3.2 Signature moves

**Dig in.** `ChartMenu`, `KpiCard` and `RankingList` gain "Dig in" where the metric code maps to a dataset measure. The mapping is one registry with a gate, so a figure never opens an analysis that computes something else. On a mark, Dig in also carries that property or period.

**Explain this number.** The centrepiece. Pick a value and what to compare it with (budget, prior year, another period, peers). The server tries every eligible dimension and ranks them by how concentrated the change is.

```
S-003 operating expense, Jun to Nov against budget            (illustrative)
  By account    ████████████████  Utilities holds most of the gap      [Step in]
  By month      █████████         builds from June                     [Step in]
  By vendor     ███               spread across several                [Step in]
```

- Amounts and counts: each member's change. The parts add to the total, and anything unassigned is shown as its own block.
- Ratios: split into **mix** and **rate**. With weight w (the denominator share) and ratio r per member, and R0 the old total ratio: mix = Σ(w1 − w0)(r0 − R0), rate = Σ w1(r1 − r0). The two add to the change exactly. A member present in only one period counts as mix.
- Wording says where a change is **concentrated**, never what caused it.
- Pure C# with fixtures. The scoring threshold and the number of members shown are named, untuned constants.

**Shape-shift.** One result, many views, limited by `compatibleKinds`. Where the data suits them, the visual plan's Skyline, Building and Terrain forms are offered, with its Flat switch and reading rules. Items keep their identity between views, so bars become towers rather than redrawing from nothing.

**Trail.** Each change to the analysis is a step with a plain label ("Stepped into Utilities"). Back, forward, branch from any step, and compare two steps side by side. It doubles as undo. Saved, it becomes a **story**: chosen steps with a caption each, played in Presentation mode.

**X-ray.** A panel for any cell: measure definition, numerator and denominator with their values, filters in force, source view, as-of date, registry version, and the rows behind it where permitted.

**Ties out.** A dataset names the measures that also appear on a dashboard. The server computes both for the same scope and date and returns match, difference or "not comparable" with the reason. A test holds them equal. No badge is shown rather than a false one.

**Lenses.** One tap: against prior year, budget or forecast; per bed or per occupied bed; share of total; rank; running total; index to 100. All computed on the server, offered only where the measure's metadata allows.

**Time machine.** A slider over the as-of date for snapshot datasets, with Play. Paused by default. Dates stay within the demonstration window and never pass `clock.Today`.

**Your scope, visibly.** A banner reads "4 of 16 properties, your access". A shared analysis opened by a regional manager recomputes for them. In a demonstration, open the same link as two accounts. There is no "view as" switch: it would be impersonation.

### 3.3 Ask in words

A question bar turns words into an analysis spec, and shows the spec as chips so the person can see and correct what was understood.

1. **Without a model key:** a small grammar parser over the registry's names and synonyms: measure, "by" dimensions, filters, period, compare, top N. It is the fallback and the demonstration safety net.
2. **With a key:** Winston gets one more tool, `draft_analysis`, whose arguments are registry codes only. It returns a spec; the query service computes. No free-text SQL, ever.
3. Ambiguity is asked back ("Cost per completed order, or total cost?").
4. Winston can also summarise a result, quoting the figures the server sent, its filters and freshness.

### 3.4 Where to look

On the DataScope home and under each result, up to three cards: the largest peer gap, the largest change and the longest run, found by fixed rules with the same scoring as Explain. Each opens as a Trail step. A minimum size applies, so tiny groups never headline. This answers "I do not know what to ask".

### 3.5 Methods

| Method | Question | First use | Reuses |
| --- | --- | --- | --- |
| Pivot | How does it vary? | All datasets | `ManagedTable` patterns |
| Compare and peers | Ahead or behind? | Properties, vendors | Compare tray, dumbbell, radar |
| Trend and pace | On track? | Leasing pace against curve and last year | `fnLeasingPaceCurve` |
| Variance bridge | What moved it? | NOI, expense | Waterfall form |
| Contribution and Pareto | What makes up the total? | Expense, work mix | Pareto, treemap, Marimekko |
| Funnel and flow | Where do they drop? | Inquiry to lease | `fnLeasingFunnel`, Sankey |
| Cohort | What happens to a group over time? | Renewals, lead month | `fnRenewalCohorts`, survival, heatmap |
| Distribution | Is the average hiding a tail? | Turn days, days to complete | Histogram, box plot |
| Relationship | Do these move together? | Properties: turn days against leased | Scatter, bubble |
| What-if and outlook | What if? | Forecast scenarios | Existing forecast scenarios, tornado |

Each method has its own small set of settings; only Pivot uses rows and columns. Cohorts mark periods not yet observed as blank, not zero. Relationship views state the number of points and "moving together is not cause". In a scatter, selecting points saves a **set** of properties that can filter any other analysis. Sets are never made of people.

### 3.6 Keeping and using a result

- **Saved analysis:** the spec, never the data. Personal, shared or published as a starter by someone with the publish permission.
- **Link:** `/datascope/a/{publicId}`, added to both share allow lists. No spec in the URL beyond the id.
- **Export:** through the server, a new `ExportCatalog` source, same scope and suppression.
- **Elsewhere:** add to a meeting pack, discuss in a thread, share to Slack as a link card with no figures.
- **Follow-up:** "Create action" carries the scope and the spec link. "Watch this" drafts an automation (threshold on a registry measure) that a second person switches on, following `AutomationRules`. It does not create or edit Mycroft rules.

### 3.7 The engine

```
AnalysisSpec (typed, registry codes) → validate → compile → scoped SQL view → shape → result
```

- **Spec v1:** dataset, method, rows, columns, measures, filters, period and grain, compare, lens, sort, top, method settings, view. The same object drives the URL state, Trail, saved analyses and Winston.
- **Registry in C#** (`Domain/DataScope/`): dimensions (label, synonyms, hierarchy, size, sensitivity) and measures (summed parts, formula, unit, better direction, how it adds up, linked metric code). Drift test against `MetricRegistry`, as metrics have today.
- **One SQL function per dataset** (`sem.fnDs*(@userKey,@utc,@asOf)`), inline, fixed columns, already joined to `app.fnAllowedProperty` and clipped to the as-of date.
- **Compiler:** assembles hand-written fragments chosen by registry code; every value is a parameter; `GROUPING SETS` gives correct subtotals. Nothing from the client is concatenated. This is a new pattern beside the fixed queries, recorded as **ADR-020**.
- **Ratios** are computed in C# from summed parts at every level, subtotals included. Snapshot measures take the last date in each group, never a sum of months. Medians and percentiles use a separate query.
- **Limits** (named, untuned): 3 row and 2 column dimensions, 500 rows, 24 columns, 8 measures, the rest folded into "Other", and a query timeout.
- **The client computes nothing.** Every rearrangement is a request; TanStack Query makes Back instant.

Routes: `GET /datascope/datasets`, `POST /datascope/query`, `/explain`, `/drillthrough`, `/draft`, and `/datascope/analyses` for saved ones. The constituent apps get their own prefixes over the same service with their own dataset lists, because an endpoint serves one audience.

### 3.8 Safety

- New permissions `DATASCOPE.USE` and `DATASCOPE.PUBLISH`, plus each dataset's existing permission. Each needs a domain ceiling row and role grants.
- Scope is applied inside the SQL function, and again on drill-through, export and saved analyses.
- Datasets about people hide groups under a minimum size, with complementary suppression, and allow no person-level dimension. Drill-through there needs the owning permission.
- Internal keys never leave the server; members are identified by public id or code.
- Each run, drill-through, share and export is audited with the spec, not the results.
- No dimension for any sensitive personal attribute, and no ranking of individual employees or residents.

### 3.9 Working with the visual pages plan

| Visual plan item | How DataScope uses it |
| --- | --- |
| Depth engine, Skyline, Building, Terrain, River (VP0) | Views in Shape-shift; no second renderer |
| Detail card, Show in list, linked highlighting, Compare two (§3.3) | The same interactions on results |
| Show me and Ask about this (§3.4) | Every result can be walked through; Ask carries the spec's labels |
| Filter the page through `ChartPickContext` | Becomes "filter this analysis" |
| VP0D seed (`125-`) | DataScope stories are `126-`, after it |
| ADR-019 | DataScope is ADR-020 |

**Order:** VP0, VP0D and VP1 with your review first, so depth and interaction are settled; then DS0 to DS2 with its review; then both plans continue. DS0 and DS0D touch no front end and can run beside VI phases. DS3 and VI1 both edit `ChartMenu` and the KPI cards, so they should not run at once.

### 3.10 Extending the seed

Three kinds of change, all fictional, deterministic and re-runnable:

| Change | What | Effect on existing figures |
| --- | --- | --- |
| **Vary** | Reassign attributes of existing rows within the same property and month (priority, status, category, vendor, source) | Property and month totals stay put; breakdowns change |
| **Add rows** | More history and volume where a dataset is thin | Row counts, and possibly some measures, move |
| **Add fields** | Turn delay reason and stage dates, repeat-visit link, tour format and outcome, and others a dataset needs | Needs additive, re-runnable changes to `01-schema.sql` |

| Delivered in | Seed work |
| --- | --- |
| DS0D | Variety in work orders, prospects and lead events; the planted stories below |
| DS4 | Receivable snapshot history and aging, turn delay reasons and stages, repeat visits, tour format and outcome, renewal offer history where thin |
| DS6 | Resident service requests, feedback and response counts at a volume that survives the minimum group size |
| DS10, DS11 | Amenity and event activity, more crew organisations and jobs, partner commitments over several periods |
| DS12 | Projects, cost and milestones; staffing weeks by role; safety incidents and inspections |

**Targets** (untuned): at least 18 months of history for a trended dataset; most cells of a property by month cut filled; most cells of a two-dimension cut at or above the minimum group size; every dimension offered has at least three members with visibly different values.

**Where it goes:** new files from `db/seed/126-datascope-stories.sql`, after the visual plan's `125-` (VP0D), each listed in `reset-manifest.json` and `run-all.sql`. Changes to how the base generators assign attributes are made in `01-synthetic-seed.sql` and `#Prof` where that is cleaner than rewriting rows afterwards; that needs a full reset.

**Knock-on effects, handled in the same phase:** exact counts in `db/02-verify.sql`, hand calculations in `docs/kpi-fixtures.md`, Mycroft findings and exceptions that read the changed rows, and the scenario catalogue's property stories. The phase report names any dashboard figure that moves.

**Planted stories** (DS0D):

| Story | What you find by digging |
| --- | --- |
| Utilities at S-003 from June (already seeded) | Expense gap, then account, then month |
| A vendor that is slow only on one trade at two properties | Invisible by vendor or by trade alone, plain in the two together |
| A lead source with good volume and poor conversion at one property type | Funnel by source, then property type |
| Turns late mainly on one floor plan | Turn days: average is fine, the tail is not |
| A region whose occupancy rose while its rate fell | A mix effect, to show off the mix and rate split |
| A renewal cohort weaker than the ones before | Cohort grid |

Each story gets a check in `db/02-verify.sql` and a test that Explain ranks the intended dimension first. It reads `#Prof` stories where they exist rather than inventing conflicting ones.

#### DS0D as built (22 December 2026)

`db/seed/126-datascope-stories.sql`, with its checks at the end of `02-verify.sql`. It plants five stories and adds history for the later datasets (receivable snapshots, surveys, service requests, staff weeks, safety, early-2024 work orders, 2024 turns, events, crew jobs, projects, partner commitments). Differences from the plan: the region with rising occupancy and falling rate is **not planted** (it moves revenue; it needs a rent-year factor in `#Prof` and new fixtures); fields needing schema changes (turn delay reasons and stage dates, repeat-visit link, tour format and outcome) wait for DS4; renewal offer history was already full; Explain ranking tests wait for DS2. **Not run against SQL Server.**

### 3.11 Datasets and the 27 analyses

| Dataset | Analyses | State | Phase |
| --- | --- | --- | --- |
| Maintenance work | CI-05, LV-01, CR-01 | Live data; repeat visits need added data | DS0, DS4 |
| Operating results (actual, budget, forecast) | CI-01, CI-04, CI-08 | Live data | DS2 |
| Leasing funnel | CI-02, CL-01, CL-02 | Live data; tour availability left out | DS2, DS4 |
| Occupancy and pace | CI-06 | Live data (monthly and weekly snapshots) | DS4 |
| Unit turns | CI-07, CR-02 | Live data; delay reasons and inspections need added data | DS4 |
| Leases and renewals | New | Live data | DS4, DS6 |
| Rent, payments and receivables | CI-03 | Charges are rich, receivable snapshots thin; added data | DS4 |
| Marketing spend | CL-01 | Live data | DS4 |
| Resident service and feedback | CI-09 | Thin; added data | DS6 |
| Projects and milestones | PJ-01, PJ-02 | Thin; added data, Insights only | DS12 |
| Staffing workload | CI-10, TA-02 | Weekly property and role totals only | DS12 |
| Safety incidents and inspections | SA-01 | Coded aggregates; small counts hidden | DS12 |
| Partner commitments | CN-01 | Thin; added data | DS11 |
| Amenity and events | LV-02 | Thin; added data | DS10 |
| Training coverage | TA-01 | Thin | Concept |
| Investment and obligations | CA-01, CA-02 | Thin; approval workflow matters more than exploration | Concept |
| Family support status | FM-01 | Not an exploration case | Not planned |
| Marketplace | MP-01, MP-02 | No tables | Concept |

"Concept" analyses appear only as preview text, never with figures.

## 4. Phases

Every server phase keeps the OpenAPI file, API reference, generated types, KPI dictionary and SQL in one commit, and ends with your run list. Every front-end phase passes `test`, `lint`, `tsc -b`, `build` and `contrast`, within the bundle budgets (DataScope is its own lazy screen; each method a lazy chunk).

| Phase | Build | Done when |
| --- | --- | --- |
| **DS0** | ADR-020; registry; spec and validation; compiler; `sem.fnDsWork`; permissions (including `FINANCE.READ` for Analyst, with persona intros and tests in step); datasets and query endpoints; OpenAPI | Tests: unknown codes rejected, scope holds for two accounts, subtotals and ratios correct, limits enforced |
| **DS0D** | Extended seed (section 3.10), seed 126 and verify checks (manifest, `run-all.sql`) | Each story's check passes; density targets met; dashboard totals unchanged or named |
| **DS1** | `features/datascope/` (`logic/` for spec edits and history, `ui/`); shelf, chips with menus, pivot with sticky headers, expand and collapse, sort, views through `ChartWidget`, phone sheet; route, Winston page, tools, intros, gates | Keyboard can build any pivot; a phone can change every part |
| **DS2** | Operating results and funnel datasets; Explain; Trail; X-ray; Ties out; lenses | The S-003 walk-through (section 5) works end to end. **Your review** |
| **DS3** | Dig in on charts, KPI cards and rankings; starter gallery of ready analyses, question-led ("Why did expense rise?") | A gate: every Dig in target exists and its measure matches the figure's metric code |
| **DS4** | Remaining live datasets; drill-through to records with record-page links; added data where the table says | Each dataset has fixtures and a scope test |
| **DS5** | Compare and peer groups, trend and pace with the time machine, bridge, contribution and Pareto, funnel and flow | Bridges reconcile with any residual shown; funnels count unique prospects |
| **DS6** | Cohort, distribution, relationship, saved property sets; resident service data with suppression | Cohort blanks for unobserved periods; suppression cannot be undone by subtraction in the tested cases |
| **DS7** | Grammar parser, `draft_analysis` tool, ask bar, explanation, Where to look | A written list of demonstration questions parses without a model key |
| **DS8** | `app.Analysis`, shares, published starters, stories, Presentation mode, export, meeting pack, thread, Slack card, `03-roles.sql` grants | A share gives no access; a second account sees its own scope |
| **DS9** | Create action from a result; Watch this as a drafted automation | The second-person switch-on still applies |
| **DS10** | Leasing team and Living team surfaces, audience routes, amenity and event data | No staff dataset is reachable with a team account |
| **DS11** | Crew own-jobs and Connect approved measures, suppression; preview pages for the five proposed apps ("questions DataScope would answer", labelled Preview, no figures) | Cross-organisation tests fail closed |
| **DS12** | What-if on the existing forecast scenarios, outlook bands from stored forecasts, capacity from staff weeks, projects and safety datasets | Scenario output is labelled and never written back |
| **DS13** | All themes, 150% text, narrow phone, screen reader pass, demonstration script, persona intros, About pages, code map | About gates pass with only built things described as Built |

Not planned: maps (no coordinates), theme analysis of free text, new forecasting models, statistical anomaly detection, and joining two datasets in one query. Cross-dataset questions move along the Trail, and DataScope says which filters carried over.

### DS10 design (started 23 December 2026)

Owner personas: **leasing manager** and **marketing manager** (Campus Leasing), **community manager** (Campus Living). Built in their own apps, not in Insights.

| Decision | Detail |
| --- | --- |
| Separate catalogue | `Domain/DataScope/TeamDatasets.cs`. Team datasets are never in `DataScopeRegistry.Datasets`, so the staff routes cannot name them and the team routes cannot name a staff one |
| Audience routes | `GET datasets` and `POST query` under `/leasing/team/datascope` (`LEASINGTEAM.MANAGE` or `LEASINGTEAM.MARKETING`) and `/living/team/datascope` (`LIVINGMANAGE.USE`). No new permission or grant |
| Datasets | Leasing: funnel (both roles), marketing spend (marketing only). Living: service requests (minimum group), community events, amenity use (both new, aggregate rows with no resident) |
| Scope | The same `app.fnAllowedProperty` inside each `sem.fnDs*` function |
| Focused screen | Shelf, filters, pivot, chart views and starters. No drill-through, export, saving, sharing, ask, methods, actions or watches |
| New data | `dw.FactCommunityActivity`, `dw.FactAmenityUse`, `sem.fnDsEvents`, `sem.fnDsAmenityUse`, seed `129-datascope-community.sql`, checks in `02-verify.sql`. Resident pages are unaffected |

| Part | Build | Status |
| --- | --- | --- |
| DS10a | SQL, seed, team catalogue, routes, tests, OpenAPI | Built |
| DS10b | Team screen in both apps, docs | Built |

As built: the screen is "Explore" at `/leasing/team/explore` and `/living/team/explore`, linked from the Home inbox for the leasing manager, marketing manager and community manager. Ready questions are buttons on the screen. Comparisons and lenses the datasets offer are there; records behind a figure, X-ray, explain, methods, saving and export are not. Also fixed: in a DataScope method result, the chart no longer sits against the figures above it.

### DS11 as built (23 December 2026)

Owner personas: **vendor administrator** and **dispatcher** (Campus Crew), **housing director** (Campus Connect).

| Item | As built |
| --- | --- |
| Crew | "Your company's jobs": jobs offered, accepted and completed, decline rate, rework rate, by property, trade, job state, decline reason, review and time window. Administrator, dispatcher or supervisor only; `sem.fnDsCrewJobs` checks the company and the role again |
| Connect packages | Rentable, leased, vacant and leased occupancy from **approved** packages only, latest per property. A package with any figure not shown is left out whole, so suppression is never undone and nothing reads as 0 |
| Connect obligations | Obligations that have fallen due: complete and overdue, by agreement, status and evidence. Committed and delivered amounts are **not** offered: Connect shows no partner amounts |
| Connect access | A dataset is offered only where an agreement is in force, permits viewing that data product and the role may see it; every query is narrowed to those agreements (`PartnerDataScopeService`) |
| Routes | `GET datasets` and `POST query` under `/crew/datascope` (`CREW.USE`) and `/connect/datascope` (`CONNECT.USE`). No new permission |
| Screens | "Explore your data" on Home, at `/crew/explore` and `/connect/explore` |
| Preview pages | "DataScope preview" in Capital, Projects, Talent, Marketplace and Safety, in a staff tab: two questions each, no figures |

Changes from the plan:

- **Connect facilities managers get no dataset.** Their role sees neither reporting packages nor obligations (`ConnectRules.RoleCanSee`).
- **No new seed.** Seeds 125 and 126 already give the demonstration vendor and partner jobs, packages and obligations. The demonstration vendor's jobs are all recent, so a by-month view of them is short.

**DS11 run list** (also covers DS6 to DS10): `db\reset-db.ps1` (or `db/01-schema.sql`, seeds `126` to `129` if not yet run, then `db/02-verify.sql`); then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. The DS11 .NET code and SQL have not been compiled or run.

### DS12 design (started 23 December 2026)

Owner personas: **developer** (capital projects), **property and regional managers** (staffing), **legal and risk** (safety), **leasing manager and analyst** (what-if), **asset manager** (outlook). Insights only; no team or partner dataset changes.

| Item | Decision |
| --- | --- |
| Capital projects, milestones | Datasets `PROJECTS` and `MILESTONES`. Need `FINANCE.READ` and `OPERATIONS.READ`, as the development pages do, and reach a project only through `app.fnAllowedProject`. Projects by baseline start; milestones by baseline date, so only those fallen due |
| Capacity | Dataset `STAFFING` (`OPERATIONS.READ`): scheduled and overtime hours and work items by property, role and week. No individual is in the data. There is no separate capacity method |
| Safety | `INCIDENTS` and `INSPECTIONS` (`RISK.READ`). Incidents hide groups under the minimum, with no comparison, lens or records |
| What-if | Method `WHATIF` on the funnel and leases: the existing scenario calculation and its permissions (`PORTFOLIO.READ`, `LEASING.READ`, `FORECAST.MANAGE`). Three inputs, kept in the address. Labelled HYPOTHETICAL; nothing is saved or written back |
| Outlook | Method `OUTLOOK` on occupancy: the latest published occupancy forecast covering exactly the same properties; where there is none, the live baseline, labelled BASELINE. The seed publishes none |
| Data | No new seed: seeds 01, 08 and 126 already hold it |

| Part | Build | Status |
| --- | --- | --- |
| DS12a | SQL, five datasets, records, checks, tests | Built |
| DS12b | What-if and outlook methods, screen, docs | Built |

As built: no change from the design above. Also fixed: the "Measured by" list now names every date in words.

**DS12 run list** (also covers DS6 to DS11): `db\reset-db.ps1`; then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. The DS12 .NET code has not been compiled. A first reset on 23 December overlapped the edits and failed in `02-verify.sql` with `sem.fnDsProjects` not found; run it again. None of the DS12 SQL has run yet.

### DS13 as built (23 December 2026)

About pages were left out on request.

| Area | Change |
| --- | --- |
| Large text and phones | The shelf takes at most about a third of the width; stacked pivot headings wrap; Explain's "Step in" moves under its bar in a narrow panel; X-ray and the as-of slider no longer force width |
| Themes | DataScope styles use tokens only. The current Trail step has a heavier border, and Explain's bars stay visible in forced colours |
| Screen reader and keyboard | Focus follows a field after it is moved and returns from the filter dialog; side by side takes focus; closing records or side by side returns to the answer's heading; row toggles are named "Rows under …"; the table caption matches what it can do |
| Persona intros | Every role with `DATASCOPE.USE` has a DataScope entry naming its datasets (Finance, Marketing and Legal were missing); the team, Crew and Connect profiles list "Explore your data" |
| Entry | The Home quick task needs only `DATASCOPE.USE`, so Finance, Marketing and Legal can add it |
| Demonstration | `datascope-demo-script.md` |

Not done: no browser or screen reader was used (the pass was by reading the code), so the 150% text, narrow phone, theme and screen reader checks still need a person. In the phone's "Change view" sheet, focus after closing a filter dialog opened from the sheet is not restored.

## 5. The demonstration (about eight minutes)

1. Insights Home, portfolio skyline. One tower looks wrong. **Dig in.**
2. Operating results for S-003. **Ties out** shows the figures match Finance.
3. **Explain this number** against budget. Utilities leads. Step in, then step into months.
4. **Shape-shift** to terrain: accounts by month, the June step stands out.
5. Ask the room for a cut. Type it, or drag it.
6. Jump to work orders with the property carried over. By vendor, then by trade: the planted pattern appears.
7. **X-ray** a cell, then open the work orders behind it.
8. Turn the **Trail** into a three-step story and present it.
9. Open the same link as a regional manager: same analysis, their scope.

## 6. Risks

| Risk | Handling |
| --- | --- |
| Flat synthetic data makes exploration dull | DS0D comes before the workbench |
| A DataScope total disagrees with a dashboard | Shared metric codes, Ties out, reconciliation tests; fix before showing |
| A general compiler becomes an injection or scope hole | Registry codes only, parameters only, scope inside the SQL function, hostile-input tests, a security review after DS0 |
| Explain reads as a cause | Wording rules and a gate; "concentrated in" |
| Small groups identify people | Suppression, no person dimensions, fewer datasets for outside audiences |
| Too many controls, looks like a spreadsheet | Opens on a question and an answer; shelf is secondary |
| Slow queries in a live demonstration | Indexes with each dataset, limits, previous result stays on screen while loading |
| Pivot on a phone is cramped | Summary cards and one row level at a time; authoring through the sheet |
| Extending the seed moves figures people already know | Vary within property and month first; name every change; update verify and KPI fixtures with it |
| Scope is very large | DS0 to DS3 are a complete showcase; everything after can be reordered or dropped |
| Both plans edit the same chart files | Order in section 3.9 |
| Many `dotnet` and SQL runs for you | Batched per phase; DS1 needs none |

## 7. Decisions

All nine recommendations were accepted on 22 December 2026.

| # | Question | Decision |
| --- | --- | --- |
| 1 | Residents, family and prospects get DataScope? | **No** |
| 2 | Allow a compiler that assembles hand-written SQL fragments from a registry (ADR-020)? | **Yes.** Without it there is no free rearranging, only a fixed menu |
| 3 | When to start, relative to the visual pages plan? | **After the VP1 review**, DS0 to DS2 as one block |
| 4 | May the Analyst role see financial measures? It had no `FINANCE.READ` | **Grant it** (in DS0) |
| 5 | Which Insights roles get DataScope? | All staff roles except Investor Reporting and University Partnership at first; datasets still follow each role's permissions |
| 6 | How should the seed be extended? | **Vary within property and month where possible**, add rows and fields where a dataset is thin |
| 7 | "Watch this": drafted automation, or a new user-made Mycroft rule? | **Automation.** Mycroft rules stay governed |
| 8 | Drag and drop, or menus only? | Menus first, drag as an extra, no library |
| 9 | Minimum group size for people data | 5, an untuned starting value matching the "Fewer than 5" wording |
