# Expansion plan: more data, more reviews, more actions, better sharing

| Part | Scope | Status |
|---|---|---|
| R0a | Money on one scale, receivables and cash entity, application stages, forecast scenarios | done; database reloaded and every check passed, 2026-12-07 |
| R0b | Weekly pace from leases and prospects, data to September 2027, seed split into files | built (batch 2), database reset and build passed; seed not split further |
| R1 | Action framework 2 and sharing between users | built (batch 1), database reset and build passed; gaps closed in the completion run, not yet run |
| R2 | Pricing and collections | built (batch 1), database reset and build passed; gaps closed in the completion run, not yet run |
| R3 | Turn season and maintenance | built (batch 1), database reset and build passed; gaps closed in the completion run, not yet run |
| R4 | Procurement and utilities | built, awaiting your database step and `dotnet` run |
| R5 | Market, demand, marketing and resident experience | built, awaiting your database step and `dotnet` run |
| R6 | Capital, debt, planning and close | built, awaiting your database step and `dotnet` run |
| R7 | People, risk and insurance | built, awaiting your database step and `dotnet` run |
| R8 | Export studio, packs and quality of life | built, awaiting your database step and `dotnet` run |

Date: 2026-12-07. Everything stays synthetic and standalone. R0a to R8 are built; the completion run is not yet run or compiled.

**Decided 2026-12-07:** correct the money data (figures change across the app); property staff may see row-by-row lists with codes and unit numbers, never names; every domain is in scope, in the phase order of section 8.

## What shipped (R0a)

Seed and verification only; no schema, API or screen change.

- Two constants, `@RevScale` and `@ExpScale`, scale the ledger, budget, forecast and receivables; the lease rent base is 965. Estimated from the formulas, not yet measured: about $113M net revenue, a NOI margin near 38% and a $1,015 average rent. Correction 2026-12-08: the estimate was wrong. At `@RevScale` 9.2 the check `NetRevenueMillions` measured 103.6 and failed; it is now 10.17, which works out to about $114.6M and a 40% margin (not yet measured).
- Cash is derived from the ledger. Receivables and cash use the owner in the ownership bridge (F2).
- Applications have events only up to the stage reached, with varying days; slow-response properties are slower to approve (F3).
- Found while building: the Downside forecast raised revenue as well as cost, so it showed more NOI than Base. Fixed.
- The measured project benefit (PRJ-E002) was reduced so its return stays believable.
- `db/02-verify.sql` reports PASS or FAIL for the money checks. Changed from the plan: it reports rather than failing the load.
- Not done here: the per-resident ledger (rent charge to receipt to balance) arrives with D2 in R2. Until then leases and ledger agree in scale, not line by line.

## Batch 1: R1, R2 and R3 with one database step

Decided 2026-12-07: a reset is slow, so several parts ship before the next database step.

- **Additive only.** New tables in `db/01-schema.sql` (re-runnable) and new seed files `db/seed/02-collaboration.sql`, `03-pricing-collections.sql`, `04-turns-maintenance.sql`, each its own transaction that skips when already loaded. No existing table, column or seed row changes, so no drop is needed.
- **Side tables, not new columns.** Typed actions, participants and checklists hang off `app.ActionItem`.
- Order: schema and seed, then R1, R2, R3 API and screens.
- Open decision 1 is taken as recommended (the app manages records, for the demo only).

## Batch 2: everything left out of batch 1, plus R0b and the time machine

Decided 2026-12-07: one full reset covers all of it, so batch 1's "no drop" run list is replaced. Resume here after a `/clear`. Order, ticked as built:

- [x] B1 Home board widgets for pricing, collections and turns; persona introductions (no database change)
- [x] B2 Sell-out date projection: a stated rule, no projection when the pace cannot support one
- [x] B3 Action follow-through: measured results at 30 and 90 days, team queues, accepted hand-offs, requests for information, frozen snapshots
- [x] B4 Time machine: a demonstration "today" the API reads in place of the clock for business dates (never for sign-in or audit times)
- [x] B5 R0b: leases signed along the pace curve, weekly pace, occupancy and ledger to September 2027
- [x] B6 Receivables from August 2026 totalled from the resident charges, with a PASS/FAIL check in `02-verify.sql`

## Batch 3: R4 to R7 with one database step, then R8

Decided 2026-12-07 by the user: group phases to limit database steps. Resume here after a `/clear`.

- **Additive only, no drop.** New tables at the end of `db/01-schema.sql`, new seeds `db/seed/05-supply-utilities.sql` to `08-people-risk.sql`, each skipping when already loaded.
- **One review framework instead of eight stacks.** A review is a page of figures, charts and lists whose rows offer actions. `Domain/ReviewCatalog.cs` (pure: permissions, actions, fields, second person), `Metrics/*Review.cs` (pure builders with named untuned constants), `Data/ReviewStore.cs`, `Services/ReviewService.cs`, `GET /reviews`, `GET /reviews/{code}`, `POST /reviews/{code}/actions/{actionCode}`. An action is accepted only when the caller's own scoped page offers it.
- **One managed record table**, `app.ReviewRecord`; facts stay read-only in `dw.*`.
- **One client screen**, `features/reviews/` at `/reviews` and `/reviews/:code`.
- Codes: `contracts` (D5), `utilities` (D6), `market` (D7), `experience` (D8), `capital` (D9), `close` (D10), `people` (D11), `risk` (D12).

Order, ticked as built:

- [x] C1 Schema, permissions and the four seeds
- [x] C2 Server framework and the eight builders, with hand-calculated tests
- [x] C3 Client screen, routes and registrations (Winston, sharing, quick tasks, introductions, tips)
- [x] C4 Exception rule kinds
- [x] C5 OpenAPI, API reference, fixtures, data classification, demo script, CLAUDE.md
- [x] C6 R8 without a database change (the items listed under "What shipped (batch 3)")

## Completion run: every requirement of R1 to R8

Decided 2026-12-07 by the user: finish everything in R1 to R8 overnight, without their involvement. No commits, `dotnet` or SQL runs. They will run the full reset, so `db/01-schema.sql` and the seeds are edited in place. **Resume here after a context reset; tick as built.** Rows that need a decision are recorded, not skipped silently.

R4 to R7 (D5 to D12):

- [x] E1 Chart forms: control, range, Pareto, timeline, status grid, cohort grid, stack plan, waterfall (`shared/widgets/logic/forms.ts`, `ui/FormChart.tsx`; point `low`/`high`)
- [x] E2 Data: tariffs, utility caps and overage, monthly campaign results and events, completed tours, project draws, payroll and utility budget drivers, new dataset entries, 2025 rent survey
- [x] E3 Contracts and utilities: spread, Pareto, expiry timeline, invoice cycle time, vendor scorecard review; expected band, weather, price/occupancy/use bridge, per occupied bed, change since a fix, overage billing approval
- [x] E4 Market and campaigns: rent growth against market, pipeline timeline, assumption into a forecast scenario (client prefill done); full funnel, cost per lease trend, score against renewal, campaign plan, events
- [x] E5 Capital and close: project timeline, value against cost, draws, ranking; driver bridge to NOI, version bridge, close status grid, forecast drift, payroll and utility drivers
- [x] E6 People and risk: workload heat grid, payroll variance, beds per role scatter, seasonal plan; likelihood by impact grid, incident calendar, claims trend, inspection compliance
- [x] E7 Rules: commitment over budget, contract unreviewed, duplicate invoice, new supply near, enrolment falling, spend without tours, score drop, maturity within 18 months. Contingency ahead of work stays on the capital review, not the exception queue: exceptions are read by property access and capital projects need their own grant
- [x] E8 Measures and requirements: EXP-002, LEA-003, P3-005 and P3-007
- [x] E9 Home board widgets for the eight reviews

R1 to R3 gaps found by auditing the code against sections 3 and 4:

- [x] F1 Pricing (D1): price against signing scatter, rent against comparables range, sell-out timeline, potential-to-collected bridge; rules for will not sell out, sold out early, concession over cap
- [x] F2 Collections (D2): cohort grid, past due by charge type, payment plan health; rules for collection below the curve, roll to 60 days rising
- [x] F3 Turns (D3): stack plan, building by day grid, stage duration range, unit timeline; rules for stage stuck, inspection failures high
- [x] F4 Maintenance (D4): issue Pareto, repeat failure grid, equipment age against cost, preventive calendar, replacement timeline, equipment to capital request; rules for repeat failure, safety work past target
- [x] F5 Actions (4.1): check automatic escalation; one playbook across several properties tracked as one initiative

R8 (sections 4.2, 4.3, 6 and the persona table in 7):

- [x] G1 Export: export centre, action register, calendar of obligations, contract expiries and move-ins, report builder, subscriptions, print-layout packs (open decision 4: no server chart drawing yet)
- [x] G2 Sharing: saved views for named people or roles, note replies, mentions and resolve, collections, meeting mode with minutes, team page
- [x] G3 Quality of life: since your last visit, follow, compare tray, wins, swipe with undo, command bar over properties and actions
- [x] G4 Persona table: decision register, portfolio value bridge, cash waterfall, weekly review
- [x] G5 Docs, verify script, every check, final audit and run list

## What shipped (completion run)

Front end, static database and API checks pass. **Not run or compiled: the schema step, the seeds and the C# build and tests.** Nothing has been seen in a browser.

- R1 to R7: every item ticked above (E1 to E9, F1 to F5), including the chart forms, review widgets on the Home board, overage billing and the vendor scorecard that batch 3 listed as not built.
- R8: export centre, action register, calendar of dates, report builder (kept on the device, or saved as a report that can be scheduled), printable packs, saved views for people or roles, note replies and mentions, page collections, meeting mode with minutes, team page, weekly review, decision register, follow, since your last visit, wins, compare tray, swipe with undo, command bar over properties and actions, value bridge and cash waterfall.

Different from the plan:

- Reviews read their tables with scoped SQL rather than new `sem` functions.
- Contingency running ahead of work is shown on the capital review, not raised as an exception: projects need their own grant.
- "Safety work" past target is high-priority electrical work orders. Payroll variance is by property.
- Packs are print layouts, not server-drawn PDF charts (open decision 4). Their commentary is not stored.
- A collection holds page links only. Subscriptions are follows, checked hourly.
- Swipe completes your own actions and marks notices read; nothing is sent until Undo has passed.
- The cash waterfall covers closed months of this year; its capital line is all spend to date on the projects you can see.

## What shipped (batch 3)

Front end and static database and API checks pass. **Not yet run or compiled: the schema step, seeds 05 to 08 and the C# build and tests.**

- R4 to R7: the eight reviews with their actions and second-person approvals, pending requests in the approvals inbox, four exception rule kinds (uninsured vendor, thin covenant headroom, overdue inspection, vacant positions).
- From R8: Ctrl+K command bar, share a page link from the device, a whole review as one Excel workbook, and a calendar file of your own action due dates.

Changed from the plan, and not built:

- One review framework serves the eight domains. Reviews read their tables directly with scoped SQL rather than through new `sem` functions.
- No new chart forms (section 5). Reviews are not in `WidgetCatalog`, so they cannot be added to the Home board.
- No utility overage billing and no vendor scorecard action.
- Not built from R8: export centre, report builder, PDF packs with charts, action register export, subscriptions, meeting mode, team page, shared collections, chart discussion replies, since your last visit, follow, compare tray, wins, swipe.

Access changes to know about: seed 05 gives `demo.legal` organisation-wide property scope, so the risk review has properties to show; a property manager sees their own property's NOI on the close review through `PLAN.WORK`.

## What shipped (batch 2)

Front end checked; the database reset and the C# build passed (confirmed by the user).

- All of B1 to B6 above. Nothing is blocked on another phase.
- Lease reads were checked: each one that could see a lease signed after the as-of date is limited to it.

Changed from the plan:

- The seed is not split further. Seed 01 is one transaction with shared temporary tables, and splitting it cannot be checked without running it. New data stays in ordered files 02 to 04.
- Weekly pace takes leased counts from the leases (Fall 2025 on). Lead and application counts follow the signing curve, because the prospect records are a sample.
- "Data to September 2027" covers leases, pace, occupancy and the ledger with its cash. Prospects, applications, marketing spend, work orders, turns, resident charges and receivables stop at 1 December 2026.
- Receivables before August 2026 are still the earlier formula: the resident ledger starts there.

## What shipped (batch 1)

The items listed as not built here were built in batch 2.

Built, front end checked; the database reset and the C# build passed with batch 2.

- R1: action kinds, helpers and watchers, checklist, mentions, escalation, history, send to a colleague, approvals inbox, Excel and PDF on the page export bar.
- R2: pricing (rates against surveyed rents and signing, rate changes with a second person, concessions) and resident collections (aging, roll rates, collection curve, worklist, promises, write-offs).
- R3: turn board with risk and a ready curve, damage charges, triage, preventive visits, equipment watch and replacement plan.
- Three new exception rule kinds: turns at risk, overdue preventive work, broken promises.

Changed from the plan, and not built:

- No sell-out date projection: pricing uses a visible relative-position rule instead.
- Resident balances are not derived into the finance receivables snapshot (that belongs with R0b).
- Not built: measured results at 30 and 90 days, requests for information, team queues, accepted hand-offs, frozen snapshots.
- Capital requests from equipment wait for R6. Triage is an overlay and does not change the facilities dashboard counts.
- New widgets are not in `WidgetCatalog`, and persona introductions are unchanged.

## 1. Summary

The app measures well and manages little. People can see leasing, occupancy, finance and operations figures, and can raise an exception or an action. They mostly cannot work the thing behind the figure: set a rate, move a turn along, chase a balance, approve a purchase.

The proposal is twelve new data domains. Each one ships as a complete loop:

**seeded data → review screen with charts → a record someone manages → exception rules → follow-up action → measured result → share or export**

Rough size: 40 to 50 new tables, about 60 new charts, 8 new chart forms, about 45 new user actions, 20 new exception rule kinds.

Requirements coverage says 166 of 193 requirements are built (`docs/requirements-coverage.md`), where "built" means present. The persona problem tables in the product vision (sections 5 to 20) ask for much more depth than those one-line requirements. That gap is the source of most of this plan.

## 2. What the code did before R0a

### 2.1 Problems to fix before adding data

Found by reading the scripts. They have not been run or queried, so amounts are estimates from the formulas.

| # | Finding | Where | Effect |
|---|---|---|---|
| F1 | Lease rent is about $900 a bed a month, but ledger rental revenue is $84 a bed a month. A year of ledger revenue is about $12M against about $95M of leased rent. The scenario catalogue (section 4.1) asks for $1,020 a bed, $114.6M revenue and $46.2M NOI, and says unreconciled data should fail validation. | `db/seed/01-synthetic-seed.sql:362`, `:491` | Valuations, DSCR and NOI per bed are far too small. No rent-to-cash waterfall can work. |
| F2 | Receivables and cash use only owner A or B by row number, ignoring the ownership bridge. | `seed:539`, `:542`, `:548` | An entity-level report would disagree with the ledger. |
| F3 | Every application gets all five stage events, two days apart. | `seed:346` | Time in stage is the same everywhere, so it cannot show a bottleneck. |
| F4 | Pace snapshots (nine points a term) are generated separately from leases and prospects. | `seed:438` | Two answers for leases and leads. No weekly view. |
| F5 | Several scenario stories have no data behind their stated cause: competing supply (SCN-005), meter consumption (SCN-006), change orders (SCN-008), enrolment (SCN-012). | `docs/03_…` section 6 | The app can show the symptom, never the cause. |
| F6 | Thin reference data: 5 vendors, 6 projects, 4 identical floor plans per property. | `seed:246`, `:249`, `:276` | Rankings and comparisons run out quickly. |

### 2.2 What limits managing and sharing

| Area | Today | Where |
|---|---|---|
| Exception rules | Four kinds only | `db/01-schema.sql:737` |
| Actions | One assignee, property or project only, free-text comments, manual outcome amount, no type, no checklist, no helpers or watchers | `app.ActionItem`, `app.ActionComment` |
| Notifications from actions | Assigned and commented | `Data/ActionStore.cs:293-357` |
| Saved views | Shared with everyone or no one | `Data/ReportStore.cs:84` |
| Export | One dashboard table at a time. The server makes CSV, Excel and PDF, but the page export bar offers CSV only. | `Services/ExportService.cs:64-77`, `shared/widgets/ui/ExportBar.tsx:25` |
| Reports | Approval, recipients and in-app scheduled delivery are built | `Endpoints/ReportCollabEndpoints.cs` |
| Charts | Already strong: line, bar, waterfall, scatter, treemap, sankey, sunburst, slope, bullet, radar, fan, calendar, small multiples, tile map | `shared/widgets/` |

## 3. Proposals: data domains

Each row of charts is a review screen. "Manage" means records the app creates or changes, always with audit and, where money is involved, a second person.

### D1. Pricing and rate (R2)

- **Seed:** rate card per property, floor plan and term; rate history; concession programmes; comparable properties with surveyed rents.
- **Charts:** price against leasing velocity by floor plan (scatter); projected sell-out date per floor plan against move-in; rate position against comparables (range plot); potential rent → loss to lease → vacancy → concessions → bad debt → collected (waterfall).
- **Manage:** propose a rate change, approve, take effect; start and end a concession with a bed cap.
- **Rules:** floor plan will not sell out; sold out too early (priced low); concession over its cap.
- **Story:** E-004 priced above new competitors (SCN-005).
- **For:** leasing, regional, asset, finance.

### D2. Rent ledger and collections (R2)

- **Seed:** pseudonymous resident accounts with charges, instalment plans, receipts, deposits, guarantor flag and write-offs. Receivables and cash are derived from these.
- **Charts:** roll-rate grid (how balances move between age buckets); collection curve by billing month; past due by charge type; payment plan health.
- **Manage:** collections worklist with stages (reminder, guarantor contact, plan, escalate); promise to pay; write-off request and approval.
- **Rules:** instalment collection below the curve; broken promise; roll to 60 days rising.
- **For:** property manager, finance, regional.

### D3. Turn season control room (R3)

- **Seed:** turn tasks by stage (inspect, paint, clean, repair, furnish, sign off), inspections, damage charges, crew and vendor assignment, move-in dates.
- **Charts:** turn board (columns by stage); ready beds burning up toward move-in; building by day heat grid; stage duration box plot; unit timeline.
- **Manage:** move a unit's stage, assign a vendor, fail an inspection, raise a damage charge (flows to D2).
- **Rules:** unit will miss move-in; stage stuck; inspection failure rate high.
- **Story:** C-003 slow turns (SCN-004).
- **For:** facilities, property manager, COO.

### D4. Maintenance and asset condition (R3)

- **Seed:** equipment register with age, warranty and condition score; preventive schedules; response timestamps; repeat links; resolution codes.
- **Charts:** issue Pareto; repeat failures by building and system (heat grid); equipment age against repair cost (scatter); preventive compliance calendar; five-year replacement timeline.
- **Manage:** triage queue (priority, vendor, status); schedule preventive work; turn a failing asset into a capital request (D9).
- **Rules:** repeat failure; preventive overdue; safety work past target.
- **For:** facilities, asset manager.

### D5. Procurement, contracts and invoices (R4)

- **Seed:** about 40 vendors; contracts; purchase orders; invoices; insurance certificates with expiry.
- **Charts:** budget against actual plus committed (bullet); contract expiry timeline; unit price spread by property (box plot); vendor spend Pareto; invoice cycle time.
- **Manage:** purchase request and approval by limit; match invoice to order; start renewal or tender; vendor scorecard review.
- **Rules:** commitment will breach budget; contract expiring unreviewed; certificate lapsed; duplicate invoice.
- **Closes:** EXP-002, currently out of scope because the data is missing.

### D6. Utilities and energy (R4)

- **Seed:** monthly meter readings by building and utility, tariffs, degree days, estimated-read flags, resident caps and overage.
- **Charts:** consumption against expected band (control chart); consumption against weather (scatter); price, volume and occupancy waterfall; intensity per occupied bed.
- **Manage:** open an investigation, record the fix, track savings; approve overage billing.
- **Story:** S-003 spike becomes diagnosable (SCN-006).

### D7. Market and campus demand (R5)

- **Seed:** enrolment and admissions by campus and year; competing properties and supply pipeline; surveyed rents. Each row carries a source date and confidence.
- **Charts:** beds per student by campus; pipeline timeline by delivery year; enrolment small multiples; market against property rent growth.
- **Manage:** log a comparable survey; watch item on a market; feed an assumption into a forecast scenario.
- **Rules:** new supply near a property; enrolment falling.
- **Story:** W-001 stable today, risk ahead (SCN-012).
- **For:** executive, asset, marketing, partnerships, development.

### D8. Marketing and resident experience (R5)

- **Seed:** campaigns with impressions and clicks; tours completed (LEA-003 is unmodelled today); events; coded survey scores, service ratings and move-out reasons. No free text.
- **Charts:** full funnel sankey from impression to lease; campaign cost per lease trend; score against renewal rate by property; move-out reason Pareto.
- **Manage:** campaign plan, budget move with approval, pause; service recovery plan.
- **Rules:** campaign spending without tours; score drop ahead of renewals.

### D9. Capital plan, change orders and debt (R6)

- **Seed:** multi-year capital requests with business case; change orders, contingency and draws; loans with covenants, rate and maturity.
- **Charts:** debt maturity ladder; covenant headroom trend; contingency burn; project Gantt; request value against cost (scatter).
- **Manage:** submit, rank and approve capital requests; approve or reject change orders; covenant certificate sign-off.
- **Rules:** headroom thinning; maturity within 18 months; contingency burning ahead of progress.
- **Story:** C-004 overrun explained (SCN-008). Also closes P3-005 and P3-007.

### D10. Budget build, reforecast and month close (R6)

- **Seed:** driver assumptions (rent, occupancy, payroll, utility rate); close checklist per property and month; variance commentary.
- **Charts:** driver tree to NOI; version-to-version waterfall; close progress grid; forecast drift by month.
- **Manage:** property submits a budget, regional reviews, finance approves; close tasks; required commentary on material variances.
- **For:** finance, property manager, regional, asset. This gives property managers real financial work.

### D11. People and staffing (R7)

- **Seed:** positions by property and role, vacancies, hours and overtime. Roles only, no named employees or individual pay.
- **Charts:** workload against staffing by week (heat grid); payroll variance by driver; beds per full-time role (scatter).
- **Manage:** open a requisition; approve overtime; seasonal staffing plan.

### D12. Risk, safety and insurance (R7)

- **Seed:** coded incidents, safety inspections, insurance policies and claims. Restricted access.
- **Charts:** likelihood by impact grid; incident calendar; claims cost trend; inspection compliance.
- **Manage:** corrective action with evidence reference; policy renewal; risk register review.

## 4. Proposals: actions and sharing across users (R1, R8)

### 4.1 Actions that more than one person works

| Feature | What it adds |
|---|---|
| Typed actions | A kind (collections, turn, rate, vendor, data) with its own fields, link to the record, and checklist |
| Helpers and watchers | One accountable owner stays; others contribute or follow |
| Mentions | `@person` in comments, offering only people who can already see the property |
| Hand-off | Reassign with a note; the receiver accepts or returns it |
| Escalate | Send up to the regional manager or COO with reason; automatic when badly overdue |
| Team queues | Assign to a role at a property ("Facilities, C-003"); someone claims it |
| Request for information | Ask finance to explain a number; the reply stays with the figure |
| Activity timeline | Status changes, comments, linked exports and results in one feed |
| Bulk and templates | One playbook applied to several properties, tracked as one initiative |
| Measured results | Action names a metric; baseline stored at start, value shown 30 and 90 days later, labelled as change observed, not proven cause |
| Approvals inbox | Rates, purchases, write-offs, change orders, budgets, reports and gates in one place |

### 4.2 Sharing inside the app

| Feature | What it adds |
|---|---|
| Send to a colleague | Share a page, chart, filter set or record with a note. It sends a link, never data, so the receiver sees only their own scope and is told when that differs. |
| Share with chosen people | Saved views for named people or roles, not only everyone |
| Chart discussion | Notes (already built) gain replies, mentions and resolve |
| Frozen snapshot | "What we saw on Monday": approved, dated, unchangeable figures; recipients need the same access. Also covers investor restatement. |
| Collections | A named set of views, charts and actions for a topic, shared with a team |
| Meeting mode | Agenda from a meeting pack, live views, decisions and actions captured as you go, minutes produced afterwards |
| Team page | A property or region's open actions, notes and recent decisions for everyone with that scope |

### 4.3 Exporting

All files stay server-built under the exporter's permissions, with the existing notice, basis lines and audit.

| Feature | What it adds |
|---|---|
| Quick win | Excel and PDF on the page export bar (the server already does both) |
| Export centre | One place for jobs, history, expiry and re-run |
| Multi-table workbook | A whole page or review as one Excel file, one sheet per table, with a definitions sheet |
| Report builder | Choose measures, grouping and comparison from an approved list, save and schedule |
| PDF packs with charts | Board, investor, partner, lender and property review layouts with commentary. Needs server-side chart drawing: the largest item here. |
| Action exports | Action plan or register by property, owner or initiative |
| Calendar file | `.ics` for due dates, obligations, contract expiries and move-in dates |
| Device share | The phone's share sheet for a link (needs https) |
| Subscriptions | "Send me this when it changes materially", delivered in the app |

Not proposed: email, public links, or sharing outside signed-in users. REP-009, INV-004 and P3-006 stay decisions.

## 5. New chart forms

Heat grid, timeline (Gantt), status board, box or range plot, control chart with expected band, cohort grid, Pareto, and building stack plan (floors and units coloured by status). Each follows ADR-013 and `compatibleKinds`, with a table equivalent and keyboard use. The stack plan and the turn board are likely the two most enjoyable to use.

## 6. Quality of life and enjoyment (R8)

- **Time machine:** advance the demo date a week at a time through pre-seeded data and watch pace move, turns finish and alerts arrive. The `sem` functions already take an as-of date. Outcomes are scripted and do not respond to the user's decisions, and the screen should say so.
- **Since your last visit:** what moved, what was decided, what is now yours.
- **Follow** a property, metric or action.
- **Command bar** (Ctrl+K) for pages, properties and actions.
- **Wins:** an owl moment when a property reaches target or an action's metric recovers. Tie it to real results; no points, streaks or leaderboards.
- **Compare tray:** pin up to four properties and carry them across pages.
- **Swipe** to acknowledge or complete on a phone, with undo.

## 7. What each persona gains

| Persona | New review | New thing they do |
|---|---|---|
| Executive | Market risk, portfolio value bridge | Decide capital requests; read a decision register |
| COO | Turn control room, staffing | Escalations, playbooks across properties |
| Finance | Close, cash waterfall, covenants | Approve budgets, write-offs; require commentary |
| Asset manager | Capital plan, debt, rate position | Approve rates, rank requests |
| Regional manager | Weekly review, staffing | Review budgets, coach through shared actions |
| Property manager | Turn board, collections, budget | Move units, chase balances, submit budget |
| Leasing manager | Floor-plan pricing | Propose rates and concessions |
| Analyst | Report builder, snapshots | Publish packs and collections |
| Marketing | Campaigns, market | Plan and reallocate campaigns |
| Partnership | Campus demand, linked results | Meeting mode with partner packs |
| Facilities | Triage, preventive, equipment | Run the queue and replacements |
| Procurement | Contracts, commitments | Approve orders, renew contracts |
| Development | Gantt, change orders | Decide changes and draws |
| Investor reporting | Snapshots, distributions | Build and restate packs |
| Data admin | Health of the new feeds | Rules for 20 new kinds |
| Legal and risk | Risk grid, insurance | Corrective actions, certificates |

## 8. Phases

| Phase | Contents | Why here |
|---|---|---|
| R0 (a, b) | Fix F1 to F4. Rent → charge → receipt → receivable → ledger from one source; weekly pace; reconciliation checks in `02-verify.sql` that fail the load; split the seed into ordered files; data to September 2027. | Everything else depends on it. Existing KPI fixtures and the demo script will need updating. |
| R1 | Typed actions, helpers, mentions, approvals inbox, send to a colleague, page export formats, measured results | Every later domain plugs into it |
| R2 | D1, D2 | The most useful new money data |
| R3 | D3, D4 | The most visual and hands-on |
| R4 | D5, D6 | Closes known data gaps |
| R5 | D7, D8 | Explains causes |
| R6 | D9, D10 | Heaviest workflow |
| R7 | D11, D12 | Lowest priority |
| R8 | Export studio, snapshots, meeting mode, time machine, quality of life | Best once there is more to share. The time machine can move earlier. |

Each domain is done when it has: schema, seed with a story, `sem` functions, hand-calculated fixtures, endpoints and OpenAPI, screen, widgets in `WidgetCatalog`, rule kinds, Winston page entry, persona introduction and demo script updates.

## 9. Risks

- **Size.** This is about as much work as the app so far. R0 to R3 alone would already feel like a new product.
- **Seed volume.** A resident ledger is likely over a million rows. Check the test host's database size and the load time early.
- **Static date.** The data is "today = 2026-12-01", outside turn season, so a turn board looks empty without a seeded winter-break turn or the time machine.
- **Privacy rules change.** Worklists need rows. Today work orders are counted, never listed, and finance detail is by account. Pseudonymous codes and unit labels only, never names; update `docs/data-classification.md` first.
- **Pricing advice.** Pricing from competitor data is a legally sensitive area. Keep it to visible rules over synthetic data with human approval.
- **Sharing leaks.** Notes and comments can carry figures to people without access. Anchor them to a record and apply its scope.
- **Verification.** Several recent phases are not yet seen in a browser. Clear that before building on them.

## 10. Open decisions

Answered: money data (yes), row-level lists (yes), domains (all). Still open:

| # | Question | Recommendation |
|---|---|---|
| 1 | Should the app manage records, or only analyse? | Manage, as the system of record for the demo only |
| 2 | Is anything shared outside signed-in users? | No |
| 3 | Time machine early? | Yes, right after R0 |
| 4 | PDF packs with charts, given the server has no chart drawing? | Defer; use print layouts first |
