# Tool drawer: persona and page aware tools on the right edge

| Part | Scope | Status |
|---|---|---|
| T0 | Drawer frame, shared right-panel slot, tool registry, page subject, calculator | built, not yet checked in a browser |
| T1 | Page instruments for everyone (client only) | built, not yet checked in a browser |
| T2 | Server tool framework, then the leasing tools | built, `dotnet build` passes; not checked in a browser |
| T3 | Finance and asset tools | built, `dotnet build` passes; not checked in a browser |
| T4 | Operations, procurement and development tools | built, `dotnet build` passes; not checked in a browser |
| T5 | Partnerships, legal, ownership and data tools | built, `dotnet build` passes; not checked in a browser |
| T6 | Pins, handoffs, introductions, accessibility pass, docs | built, front end and the API spec; keyboard and screen reader check still yours |
| T7 | Tools for the expansion data | built; web checks pass; awaiting your `dotnet build` and `dotnet test`, not checked in a browser |

Phase 24. T0 to T7 are built. Resume from this file.

## Shipped

**T0.** `shared/tools/` (registry, context, memory, page subject), `shared/hooks/usePageSubject.ts`, `shared/pages/pageFor.ts` (moved from the assistant feature), `app/routes/rightPanel.ts` (the shared slot and Alt+T), `features/tools/` (drawer and calculator), pull tab and top-bar button in `Shell.tsx`. The open decisions follow the recommendations below. Changes from the plan:

- Container queries sit on the widget wrappers (chart, table, sunburst), not on the page, so presentation mode and dialogs keep their layout. The KPI strip already reflows by itself and is unchanged.
- The calculator's "Use a figure from this page" moves to T1, with the other tools that read the figures on screen.
- On a phone the top-bar button is its icon alone.
- `usePageSubject` exists but no screen calls it until T5.
- T1's row says five browser tools; with `calc` there are six.

**T1.** `dates`, `working`, `quote`, `brief`, `notes`, and "Use a figure from this page" in the calculator. Changes from the plan:

- Figures come from what is drawn (`shared/tools/pageFigures.ts`, reported by `KpiStrip` and `DashboardBody`), not from the query cache, which also holds pages the person has left.
- `notes` is on the property in view only (a metric or month is typed in the note form), and needs `PORTFOLIO.READ` because without it there is no property to pick.
- Fixed on the way: the "About" note on a card wrote a ratio's two sums in the ratio's unit.

**T2.** `GET /tools`, `POST /tools/{code}/run`, one form and result view, and `pace-target`, `net-rent`, `funnel-back`, `whatif`, `compare`. Changes from the plan:

- Inputs run on **Update figures** (or **Compare**), not as they are typed. The tool still runs with the page's values as soon as it opens.
- `whatif` runs through the tool endpoint over the same scenario service, not the `evaluate` endpoint, so it shares the form.
- `pace-target` and `whatif` count down to the next term to start, as the baseline does. A warning says so when another year is selected.
- `net-rent` also asks for the months in the lease and the beds given the concession.
- The run request has no subject id yet; T5 adds it with the first tool that needs one.
- The comparison and the property table are stacked lists, to fit the drawer's width.
- Copying a result is left to T6 with the other handoffs.

Also fixed while T2 was in hand, from the user's screenshots: the dashboard status line and export bar (now one labelled disclosure), the calculator (an = key in place of "Work it out"), and the spacing of "Why?" on ranking rows.

**T3.** `noi-sense`, `dscr`, `value`, `variance-note`, `close-check`, `collect`. Changes from the plan:

- Finance tools use the year to the last complete month; `dscr` and `value` the twelve months to it.
- `value` takes the NOI change as a percent, so it means the same at any scope.
- `dscr` shows the scope's totals and, with more than one property, the room by property, since a covenant is per loan.
- The result gained a one-line summary and an editable draft.

Also from the user's screenshots: buttons and chips are smaller with a mouse, the page sub-navigation links look and roll over like buttons, the ranking tile map is named tiles instead of hexagons (and compact negative money reads `-$247K`), a chart's Ask Winston step opens the Winston drawer, and the tool drawer uses tinted cards.

**T4.** `backlog`, `turns`, `vendor-sheet`, `headroom`, `gate-check`, `visit`, `channel-shift`. Changes from the plan:

- A tool can offer pickers (`choices` in the request, `choosers` in the result), so the vendor, project, property and channels are chosen in the drawer. This replaces the subject id; `usePageSubject` still comes in T5.
- The tool service reads actions and gates through read-only interfaces (`IWorkReader`, `IProjectGateReader`).
- `turns` counts what fits in the 14-day exposure window, since the data holds counts, not each turn's date. Crews are typed.
- `visit` is a text sheet to edit and copy rather than a print layout.

**T5.** `deadlines`, `capital`, `blast`. Changes from the plan:

- `deadlines` needs one of three permission sets (`anyOf` in the catalogue) and reads only the registers whose set is held.
- `blast` lists screens from the documented lineage, not exceptions: the data administrator has no property access.
- `usePageSubject` is used by the development screen only (the chosen project starts `headroom` and `gate-check`). No tool takes an agreement yet.

Drawer styling, after the user asked for an opinion: cards inside a tool have a resting shadow and a firmer edge on hover without moving; tools in the list lift like buttons. The drawer's header is one row (no subtext) and the list is tighter, with the filter's label inside the box.

**T6.** Pins (`shared/tools/pins.ts`, `/me/preferences`, at most 8, a starting value), result handoffs (`features/tools/ui/Handoffs.tsx`: copy, create an action, add a note, ask Winston, save a what-if), a Tools card in each persona introduction, an About capability, demo script and accessibility notes. Changes from the plan:

- Pin from the open tool's header, not from the list, which stays compact.
- **Add a note** opens the `notes` tool on the property in view.
- **Ask Winston** appears only for tools whose subject it can answer about (occupancy and NOI), with a fixed question.
- Copy and the next steps are on calculating tools; the everyday tools keep their own.
- The accessibility pass was a read of the code, not a browser or screen reader check.
- The API spec described `/me/preferences` as returning the workspace; it now describes the preferences.

**T7 (the drawer catches up with the data expansion).** The drawer had no tool for anything added after T6 and listed none on the new pages. Catalogue version 5.

| Tool | Reads | Permission | Page |
| --- | --- | --- | --- |
| Rate change check (`rate-check`) | pricing sheet | `LEASING.READ` | Pricing |
| Payment plan (`payment-plan`) | collections worklist | `COLLECTIONS.WORK` | Collections |
| Move-in readiness (`move-in`) | turn board | `OPERATIONS.READ` | Turn board |
| Repair or replace (`repair-replace`) | equipment register | `OPERATIONS.READ` | Maintenance |
| Contract renewal (`renewal-price`) | vendor contracts | `FINANCE.READ` | Contracts review, Procurement |
| Utility saving (`utility-saving`) | meter readings | `OPERATIONS.READ` | Utilities review |
| Beds per student (`demand-check`) | enrolment and supply | `PORTFOLIO.READ` | Market review |
| Refinance check (`refinance`) | loans and covenant tests | `FINANCE.READ` | Capital review, Asset |
| Overtime or hire (`overtime-hire`) | staffing weeks | `OPERATIONS.READ` | Staffing review |

Existing tools now use real records where they used stand-ins: **Covenant headroom** starts at the strictest loan minimum in view; **Close check** counts open close tasks (with `PLAN.WORK`); **Vendor review sheet** adds contracts and lapsed certificates; **Budget headroom** adds contingency and approved change orders; **Deadline radar** adds contract ends, certificates, policies and inspections; **What does this dataset touch?** knows the four new datasets and the procurement one.

- Each review is its own page to the drawer (`review-<code>`), so its tools show under "On this page".
- The readers are narrow read-only interfaces (`IReviewFactsReader`, `IPricingReader`, `ICollectionsReader`, `ITurnReader`), so the test that keeps tools from writing still holds.
- Review, pricing, collections, turn and maintenance pages now report their headline numbers and freshness, so **Can I quote this** and **Copy a briefing** work there. **Show the working** stays for registry metrics only.
- Pay rates and the cost of a hire are not in the data, and neither is crew speed: those inputs are untuned stand-ins and say so (`docs/kpi-fixtures.md` section 39).
- Choosing another property in a tool starts its other lists again.

## Summary

A **Tools** drawer on the right of the app frame. It lists the tools that fit the person's role, puts the ones that fit the current page first, and starts each tool with the page's scope already filled in. From 1024 px it docks beside the page (the page stays usable); below that it is a dialog.

Four ideas shape the design:

1. **Tools are instruments, Winston is a conversation.** A tool has named inputs, visible arithmetic, a stated basis and a repeatable answer. It needs no model and no `AI.USE`, so the roles Winston cannot answer (partnerships, legal, investor, data admin) get the same value.
2. **One catalogue, two kinds of tool.** *Page instruments* only rearrange what is already on screen and run in the browser. *Calculating tools* apply a business rule and run on the server, as the project requires (React does presentation only).
3. **A new server tool is a catalogue entry plus a pure calculator.** The client has one form and one result renderer driven by the tool's declared inputs and outputs, so tool number 20 costs far less than tool number 1.
4. **Nothing new can be seen.** Every tool reads through the existing scoped services as the signed-in person. A tool changes nothing; where a result leads to a change, it hands off to the existing form for the person to save.

## What the code does today

| Area | Today | Where |
|---|---|---|
| Right-hand panel | `DockPanel` is a non-modal `aside`; Escape and Close, focus returns to the opener. The shell makes room with `padding-right: 24rem` | `src/shared/ui/DockPanel.tsx:10`, `src/styles/components.css:171-176` |
| Who uses it | Only Winston. Its open state is tied to `location.key`, so it closes on every navigation | `src/app/shell/Shell.tsx:37-38,127` |
| Top bar | Persona picker, Winston, Search, Help, Me. Little room left on a phone | `src/app/shell/Shell.tsx:84` |
| Responsive layout | Widget breakpoints are viewport media queries, so they do not notice a docked panel taking width | `src/styles/widgets.css:8,44,67,98` |
| Page registry | 29 pages with route pattern and required permissions; a gate keeps it in step with the route table | `server/.../Domain/WinstonPageCatalogue.cs:25`, `src/gates/winston.test.ts` |
| Persona configuration | Versioned, server-side, per persona | `server/.../Domain/WorkspaceCatalog.cs:13,98` |
| Scope | Context bar holds region, property, academic year, term type, comparison. Investor and legal have no context bar | `src/shared/context/contextModel.ts` |
| What a card knows | `KpiMetric` carries value, numerator, denominator, target, prior, certification, definition version and unavailable reason | `server/.../Contracts/DashboardContracts.cs:7` |
| What-if arithmetic | Pace shift, rent change and offline beds over the pace baseline, writes nothing | `Metrics/ScenarioCalculator.cs:42`, `Endpoints/ScenarioEndpoints.cs:20` |
| Notes | The notes panel appears on two screens only (property structure, report sharing), though notes can anchor to a property, metric and month | `PropertyStructureScreen.tsx:104`, `ReportSharing.tsx:25` |
| Selection inside a page | The chosen project or agreement is local component state, invisible to the shell | `ProjectWork.tsx:19`, `PartnerWork.tsx:20` |
| Per-person preferences | `GET`/`PUT /me/preferences`; `PUT` replaces the whole set | `Endpoints/IdentityEndpoints.cs:36,42` |
| Metric definitions | Need `PORTFOLIO.READ`, so investor, legal and data admin cannot read them | `Endpoints/ReferenceEndpoints.cs:22` |

## Proposals

### 1. The drawer

- **Entry points:** a Tools button in the top bar at every size, plus a slim labelled pull tab on the right edge from 1024 px. A keyboard shortcut (`Alt+T`) that is ignored while typing in a field.
- **One right-hand slot.** Replace Winston's private open state with `panel: 'tools' | 'winston' | null`. Opening one replaces the other.
- **Stays open as you move** (from 1024 px). The drawer keeps the open tool and its typed inputs, and shows the new page's context. A tool the new page or persona cannot offer returns to the list. Below 1024 px it is a modal dialog and closes on navigation.
- **Layout:** a header line "For: Harborstone · Fall 2027" (the scope in words), then **On this page**, **Pinned**, **For your role**, **Everyday**, and a filter box. One tool open at a time, with Back to the list.
- **Width:** 24 rem from 1280 px, 20 rem from 1024 to 1279 px. At 1024 px the current 24 rem panel plus the 14 rem rail leaves about 416 px of page. Widget breakpoints move to container queries so charts and tables reflow when docked.
- **State:** inputs and calculator tape live in memory only and are cleared on sign-out and persona change (`docs/data-classification.md`). Only pinned tool codes are saved.
- Lazy loaded, one chunk per tool.

### 2. Context

A tool receives a `ToolContext`:

| Part | Source |
|---|---|
| Page code | the existing route-to-catalogue match (`features/assistant/logic/winstonPages.ts`, moved to `shared/pages/`) |
| Property | route parameter, else the context bar |
| Region, academic year, term type | context bar |
| Subject (project, agreement, vehicle, vendor, exception) | route parameter, or a new `usePageSubject()` call from the two or three screens that hold a selection |
| Figures on screen | the current dashboard envelope from the query cache (page instruments only) |

Each tool declares what it **needs**. A missing need is asked for inside the tool ("Pick a property"), never guessed. A **Use page values** button resets typed inputs to the page's figures, and a figure the person has overridden is marked "your value".

### 3. Registry and targeting

Server: `Domain/ToolCatalog.cs` (pure, versioned like `WorkspaceCatalog`). `GET /api/v1/tools` returns only what the person may use.

```
Tool(code, title, summary, kind: PAGE | CALC, permissions[], personas[] | any, pages[], needs[], inputs[])
```

- **Permissions decide access** and are enforced again when a tool runs.
- **Personas decide relevance** (what appears under "For your role"). They are not a security control.
- **Pages decide ordering** ("On this page").
- Gate: every `pages` code exists in the page catalogue; every persona is a seeded role; every persona that lists a tool holds its permissions (checked against the seed, as the persona introductions already are).

Calculating tools share one endpoint: `POST /api/v1/tools/{code}/run` with the allow-listed filters (`FilterRules`), an optional public subject id, and numeric inputs inside declared limits. The answer is one shape: headline lines (label, unit, base, scenario, change), an optional table, the **working** in sentences, the basis, warnings and data status. A missing value is Unavailable with a reason, never 0. Currencies are never added together.

### 4. Tool catalogue

"Data" says what already exists. **New** means new C# arithmetic over existing services; no tool below needs a schema change.

**Everyday (page instruments, everyone)**

| Code | Tool | What it does | Data |
|---|---|---|---|
| `calc` | Calculator | Arithmetic, percent of, percent change, points versus percent, memory and a tape. "Use a figure from this page" drops a card's value in. Own parser, no `eval` | none |
| `dates` | Term clock | Days and weeks to term start and move-in for the campus in scope; date arithmetic | academic terms (plain date arithmetic without `PORTFOLIO.READ`) |
| `working` | Show the working | For any headline figure: numerator over denominator, target, prior, definition version, certification, as-of | `KpiMetric` on screen; definition text where permitted |
| `quote` | Can I quote this? | One list of the page's freshness, warnings, uncertified and unavailable figures | envelope `meta` and cards |
| `brief` | Copy a briefing | The page's headline figures as plain text with scope, as-of and basis, for a message or an agenda | cards on screen; no computing |
| `notes` | Notes here | Read and add notes on the property or metric in view | existing annotations |

**Leasing and property**

| Code | Tool | What it does | Personas | Permissions | Data |
|---|---|---|---|---|---|
| `pace-target` | Beds to target | Beds still to lease, weeks left, net leases needed per week against the recent weekly rate and last year's rate for the same weeks. Shows the existing baseline projection; no second forecast | Leasing, Property, Regional, Executive, COO | `LEASING.READ` | pace curve, forecast baseline; **new** rate arithmetic |
| `funnel-back` | Funnel back-solver | Applications and leads needed for N more leases at current conversion, editable | Leasing, Marketing, Property | `LEASING.READ` | funnel; **new** |
| `net-rent` | Rent and concession | Net effective monthly rent for an offer, against the scope's average and concession rate; extra beds needed to pay for the concession | Leasing, Property, Asset | `LEASING.READ` | rent realisation; **new** |
| `whatif` | Quick what-if | Pace, rent and offline beds sliders, labelled Hypothetical | roles with `FORECAST.MANAGE` | as the endpoint | **existing** `evaluate` |
| `compare` | Compare properties | Two to four properties side by side on the same measures | Regional, COO, Analyst, Executive | `PORTFOLIO.READ`, `LEASING.READ` | existing summaries |
| `visit` | Property visit sheet | One property: pace, occupancy, readiness, open exceptions and actions, printable | Regional, Property, Asset | `LEASING.READ`, `OPERATIONS.READ` | existing; composition only |
| `channel-shift` | Move marketing budget | Move an amount between channels at their past cost per lease. States it assumes straight-line results and first-source attribution | Marketing | `LEASING.READ` | channels; **new** |

**Finance and asset** (all need `FINANCE.READ`)

| Code | Tool | What it does | Personas | Data |
|---|---|---|---|---|
| `noi-sense` | NOI sensitivity | Move revenue and controllable expense by percent: NOI, margin and variance to budget | Finance, Asset, Regional | finance summary; **new** |
| `dscr` | Covenant headroom | How far trailing NOI can fall before DSCR reaches the covenant (1.25, starting value) | Asset, Finance | debt service, NOI; **new** |
| `value` | Value at a cap rate | Value change for an NOI change at a typed cap rate, with the rate implied by the last valuation | Asset | valuations; **new** |
| `variance-note` | Variance commentary | Largest accounts behind the variance as an editable draft in fixed sentences (what moved, never why) | Finance | account detail |
| `close-check` | Close check | Open months and unmapped accounts that make results provisional | Finance | finance basis |
| `collect` | Collections what-if | Collect a typed share of each ageing bucket: effect on the open and delinquent balance | Finance | receivables ageing; **new** |

**Operations, procurement, development**

| Code | Tool | What it does | Personas | Permissions | Data |
|---|---|---|---|---|---|
| `backlog` | Backlog burn-down | Weeks to clear open and overdue work at a typed completion rate (starts at the recent rate). Ignores new work and says so | Facilities, COO, Property | `OPERATIONS.READ` | work orders; **new** |
| `turns` | Turn capacity | Open turns, crews and days per turn: how many finish by the required dates | Facilities, Property, COO | `OPERATIONS.READ` | turns, exposure; **new** |
| `vendor-sheet` | Vendor review sheet | One vendor's spend, share, completed work and SLA, for the meeting with them | Procurement | `FINANCE.READ` | vendor performance |
| `headroom` | Budget headroom | A project's budget less spent, committed and pending change; effect of a typed change order | Development, Asset | `FINANCE.READ`, `OPERATIONS.READ` and a project grant | projects; **new** |
| `gate-check` | Gate readiness | What the next stage gate still needs | Development | as the gates endpoint | existing |

**Partnerships, legal, ownership, data**

| Code | Tool | What it does | Personas | Permissions | Data |
|---|---|---|---|---|---|
| `deadlines` | Deadline radar | What falls due in 30, 60 or 90 days and what lacks evidence, from the sources the person can read: partnership obligations, legal obligations, project milestones | Partnerships, Legal, Development | any of `PARTNER.READ`, `LEGAL.READ`, project grant | existing registers |
| `capital` | Capital position | Unfunded commitment and distributions to paid-in per vehicle, with a typed next call or distribution | Investor, Legal | `INVESTOR.READ` and a vehicle grant | positions; **new** |
| `blast` | What does this dataset touch? | The dashboards and exceptions that read a stale or failed dataset | Data admin | `ADMIN.DATA` | lineage |

### 5. What each persona sees first

Everyone also has the Everyday group. These are the default "For your role" tools, all within the role's seeded permissions.

| Persona | Defaults |
|---|---|
| Executive | `compare`, `pace-target`, `whatif` |
| COO | `compare`, `backlog`, `turns`, `pace-target` |
| Finance | `noi-sense`, `variance-note`, `close-check`, `collect` |
| Asset manager | `dscr`, `value`, `noi-sense`, `headroom` |
| Regional manager | `visit`, `compare`, `pace-target`, `noi-sense` |
| Property manager | `pace-target`, `net-rent`, `turns`, `visit` |
| Leasing manager | `pace-target`, `funnel-back`, `net-rent`, `whatif` |
| Analyst | `compare`, `whatif`, `funnel-back` |
| Marketing | `channel-shift`, `funnel-back` |
| University partnership | `deadlines` |
| Facilities | `backlog`, `turns` |
| Procurement | `vendor-sheet`, `variance-note` |
| Development | `headroom`, `gate-check`, `deadlines` |
| Investor reporting | `capital` |
| Data administrator | `blast` |
| Legal and risk | `deadlines`, `capital` |

The asset manager holds `INVESTOR.READ` but no ownership-vehicle grant in the seed, so `capital` would be empty for them and is not offered.

Thin spots: marketing, investor, partnerships and data admin have one or two role tools. That reflects what their data supports; more would mean inventing figures.

### 6. Handoffs

- **Create an action** from a result: opens the New action dialog prefilled, through the existing `draftState` path.
- **Add a note**: the existing annotation endpoint.
- **Ask Winston about this**: switches the slot to Winston with a fixed question. Tool inputs and results are not sent to the model.
- **Save as scenario** (`whatif`): the existing endpoint.
- **Copy**: result and working as text. File downloads stay on the server (`/exports`), so tools offer none.

## Phases

Each part is one commit.

| Part | Delivers | Verify |
|---|---|---|
| T0 | `shared/tools/` (registry types, context model, selectors), `ToolDrawer`, one right-panel slot, pull tab and top-bar button, container queries, `calc`. Registry is client-only for the five browser tools | `npm run test`, `lint`, `tsc`, `build` |
| T1 | `dates`, `working`, `quote`, `brief`, `notes` | same |
| T2 | `ToolCatalog`, `GET /tools`, `POST /tools/{code}/run`, generic form and result, OpenAPI and API reference, fixtures; `pace-target`, `net-rent`, `funnel-back`, `whatif`, `compare` | web checks, then your `dotnet build` and `dotnet test` |
| T3 | `noi-sense`, `dscr`, `value`, `variance-note`, `close-check`, `collect` | same |
| T4 | `backlog`, `turns`, `vendor-sheet`, `headroom`, `gate-check`, `visit`, `channel-shift` | same |
| T5 | `deadlines`, `capital`, `blast`, `usePageSubject` on restricted-scope screens | same |
| T6 | Pins (in `/me/preferences`, merged before `PUT`), handoffs, persona introductions and About content, demo script, accessibility pass | same, plus your keyboard and screen reader check |

T0 and T1 are front end only, so the drawer is usable before any back-end work. Every calculating tool gets a hand-calculated fixture in a new section of `docs/kpi-fixtures.md`, and every starting value is a named constant flagged untuned. No SQL script changes are expected.

Tests to add: calculator parser; context derivation per route; selectors never offering a tool outside permissions; catalogue gates; per-calculator unit tests including missing data, zero denominators and mixed currency; a scope test that `run` rejects a property, project or vehicle outside the person's grants; a test that no tool service takes a write dependency.

## Risks

| Risk | Answer |
|---|---|
| A tool's number disagrees with the dashboard | Tools call the same services as the page and show the base figure beside the result |
| A what-if is read as a forecast | Every changed figure is labelled Hypothetical with its basis; straight-line assumptions are written out |
| A generic form feels clumsy for some tools | The result shape allows a table; a tool may supply its own component. Decide per tool, default to generic |
| The docked page gets cramped | Narrower width below 1280 px, container queries, drawer closed by default |
| Too many tools to scan | Page and role groups first, filter box, pins; the full list is only what permissions allow |
| Two right-hand features confuse | One slot, distinct icons, Tools say "no questions, just instruments" in the subtext |
| Focus hidden behind the panel (WCAG 2.2, 2.4.11) | Docked panel reflows the page and does not overlay; the pull tab sits in a reserved gutter |
| Catalogue drifts from permissions | Gates in section 3 |

## Open decisions

| # | Question | Recommendation |
|---|---|---|
| 1 | Separate Tools drawer, or one assistant drawer with Winston as a tab? | Separate buttons, one shared slot. Roles without `AI.USE` should not see tools as an AI feature |
| 2 | Right-edge pull tab as well as the top-bar button? | Both from 1024 px; button only below |
| 3 | Stay open across pages? | Yes when docked |
| 4 | Pins stored per person (server) or per device? | Per person, `/me/preferences`; no schema change |
| 5 | First release | T0 to T2: the drawer, everyday tools and leasing tools |
| 6 | Should Facilities get `vendor-sheet` (needs a finance grant) and Analyst `blast` (needs `ADMIN.DATA`)? | No. Do not widen permissions for a tool |
| 7 | Count tool use, like Winston proposals? | Not at first; it needs a new table |
| 8 | Deadline calendar file (`.ics`) | Later, and built on the server if wanted |

## Research notes

- WCAG 2.2 [Focus Not Obscured](https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum.html) names non-modal panels as a way focus gets covered, and treats content that reflows beside a panel as safe. Hence docking, not overlaying.
- ServiceNow's [contextual side bar guidance](https://horizon.servicenow.com/workspace/patterns/contextual-side-bar/contextual-side-bar-recommendations) also reflows the page around the panel and keeps a fixed icon to open it.
- The tool ideas come from this product's data and personas. A search for student-housing calculators found market reports rather than tools, so the catalogue is a proposal, not an industry standard.
