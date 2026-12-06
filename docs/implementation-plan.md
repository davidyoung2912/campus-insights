# Campus Insights: implementation plan

Status: **Draft for review. No phase started.** Written 2026-12-06. Each phase ends with a commit (when asked) and a stop, so you can `/clear` and start the next one with "Start Phase N of docs/implementation-plan.md". Record what shipped, and what changed from the plan, in the Phase notes at the end of each phase as it lands.

| Phase | Name | Output | Status |
| --- | --- | --- | --- |
| 0 | Bootstrap and decisions | Repo scaffold, tooling, ADRs, CI gates | Not started |
| 1 | Database baseline | The shipped SQL run, verified and reorganised | Not started |
| 2 | API foundation | Auth, scope, envelopes, identity and reference endpoints | Not started |
| 3 | Semantic layer: leasing and occupancy | Certified KPIs behind the API, fixture tests | Not started |
| 4 | PWA shell and design system | Sign-in, shell, context bar, shared widgets, generated API client | Not started |
| 5 | Vertical slice: analyst, regional, property | First end to end journey (release R3) | Not started |
| 6 | PWA hardening and demo release | Offline policy, a11y, performance, demo reset (release v0.1) | Not started |
| 7 | Property manager cockpit, exceptions, actions | P06 mobile workspace, action lifecycle | Not started |
| 8 | Persona workspace framework: executive, COO | Server-driven workspaces, two cockpits | Not started |
| 9 | Finance | P&L, budget, NOI bridge, finance workspace | Not started |
| 10 | Operations and facilities | Work orders, turns, readiness, marketing | Not started |
| 11 | Reporting and exports | Saved views, CSV, print, report jobs | Not started |
| 12 | Asset, development, partnerships, investor | Restricted-scope workspaces | Not started |
| 13 | Forecasting and scenarios | Versioned forecasts, scenario workbench | Not started |
| 14 | Governed AI | Tool-mediated assistant, no model-to-SQL | Not started |
| 15 | Data operations and production hardening | Admin workspace, observability, resilience | Not started |

## 1. Summary

Campus Insights is a student-housing operating-intelligence PWA for 16 role-based personas, built over one certified set of KPIs. The documents already define what to build; this plan decides **how and in what order**, and where I disagree with them.

The shape I recommend, and why:

- **Vertical slice first, then widen.** Phases 0 to 6 produce one complete, secured, installable journey (analyst and regional manager over leasing and occupancy) before any other persona gets a screen. This is the backlog's own advice (`Engineering_Backlog...md` section 0 and WP-00 to WP-07) and I agree with it. It proves the riskiest cross-layer assumptions (BIGINT/GUID boundary, scope authorization, KPI correctness, PWA data caching) while they are cheap to fix.
- **Reuse, don't multiply.** The API guide's 12 dashboard routes are page templates (`API_Implementation...md` section 5.6), not 16 bespoke apps. The front end gets one set of widgets (KPI card, chart, table, exception list, action queue, trust badge) driven by the composite dashboard payloads. A persona workspace is configuration, not new UI code.
- **Mirror the peer `princess` project** wherever the docs leave a choice: Vite + React + TypeScript with plain CSS, Oxlint, Vitest, `vite-plugin-pwa`, `src/` layout (`app/`, `features/`, `shared/`, `domain/`, `gates/`), a C# API in `server/` with SQL scripts in `db/`, guard tests in `gates/` and `scripts/check-*`, one phase per commit.
- **Server owns every number.** The client formats and draws; it never computes a KPI. Missing, stale, partial or uncertified data is never shown as zero.

## 2. What the documents give us today

The repo has no code. `docs/` holds about 2 MB of specification, delivered earlier by ChatGPT, plus runnable SQL and a contract:

| Asset | What it is | How the plan uses it |
| --- | --- | --- |
| `CampusInsights_Provisioning_And_Seed.sql` (1,465 lines), plus the split `Provisioning.sql` (79 tables, 6 `sem` views) and `Synthetic_Seed.sql` | Seven-schema database (`ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit`), seeded with the 16-property portfolio | Baseline for Phase 1. **Never executed** (`Engineering_Package_README.md` section 10), so Phase 1 is a real verification, not a formality. |
| `CampusInsights_API_OpenAPI_3.1.yaml` | 81 paths, 92 operations, 169 schemas, composite dashboards plus domain analytics | Source of truth for routes and DTOs. Drives the generated TypeScript client and C# contract tests. |
| `CampusInsights_API_Implementation_and_Swagger_Reference.md` | Envelopes, widget contracts, permission codes, UX state vocabulary, C# module layout | Phase 2 and 4 spec. |
| `01_Business_Information_Model...`, `02_KPI_and_Financial_Calculation_Dictionary.md` | Entities, fact grains, and KPI definitions (LEA, OCC, REN, REV, FIN, ...) with formulas and aggregation rules | Phase 3 onward; every KPI gets a hand-calculated fixture before it ships. |
| `03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md` | Fictional "Northstar Student Living": 16 properties, 11,000 beds, 15 scenarios (SCN-001..015), 16 demo users, a 10-step demo storyline | Test fixtures, demo script and scenario switcher. |
| `Campus_Apartments_..._Technical_Architecture...md` | Architecture, stack baseline, security, AI, CI/CD | Phase 0 ADRs. |
| `..._Engineering_Backlog_Delivery_Roadmap...md` | 20 epics, work packages WP-00..07, release gates | Phase structure below follows it. |
| `CampusInsights_Persona_UX_Wireframes_and_Cadence.md`, `..._Phase2_Property_and_Regional_Manager_Wireframes.md`, `implementation/PNG/` (18 images) | Shell, 16 persona workspaces, P05 and P06 screen specs (P05-S01..06, P06-S01..07) | UI specs for Phases 4, 5, 7, 8. |
| `..._Master_Functional_Requirements_and_Traceability...md` (5,644 lines), `Full_Product_Vision`, `Functional_Requirements_and_POC`, `Research_and_Proposal`, `Executive_...` | Requirement IDs, persona narrative, positioning | Referenced for traceability only. I did not treat the 5,600-line master spec as build scope. |

### 2.1 Problems and inconsistencies I found in the documents

1. **Naming.** The earlier docs say "Campus Apartments Enterprise PWA" and use `Northstar.*` project names; the newer API and SQL docs say "Campus Insights" and `CampusInsights.*`. **Decision: the product, solution, database and UI are "Campus Insights".** "Northstar Student Living" survives only as the name of the fictional company inside the synthetic data. Every doc that says "Campus Apartments" is describing the real-world context and carries the disclaimer; the UI never uses that name or implies real data.
2. **SQL has never run.** Expect fixes in Phase 1.
3. **Stack versions are stated as December 2026 facts** (React 19.3, TypeScript 6.0, .NET 10, SQL Server 2025) with a note to reconfirm. Phase 0 reconfirms against the registries before pinning; I will not trust them from memory.
4. **Authentication conflicts with the peer project.** The docs require an external OIDC provider with Authorization Code + PKCE and forbid a homemade JWT issuer. `princess` rolled its own email/password JWT. See decision D2.
5. **Data access.** The architecture says EF Core for app writes and Dapper for reads; `princess` is Dapper only with hand-written SQL. See D3.
6. **Tooling gap.** `dotnet` is not installed here, and `sqlcmd` is not on the path. Docker exists on the Windows side. See D1 and D4.
7. **`CLAUDE.md` conflict.** I copied "never run a full `dotnet test`; verify with npm only" from `princess`. This project needs backend tests as a release gate, so that rule needs relaxing. See open decision O1.
8. **`README.md` is UTF-16.** Convert it to UTF-8 in Phase 0 (it only contains the title).
9. **Scope drift risk.** The documents describe 16 personas, 79 endpoints and 19 epics. This plan deliberately defers most of it behind a demonstrable first release; the later phases are sketched, not committed.

## 3. Decisions (proposed; tell me which to change)

| ID | Topic | Proposal | Reason |
| --- | --- | --- | --- |
| D1 | Runtime | .NET 10 LTS (docs' baseline), installed in WSL before Phase 2 | Peer used 9; docs say 10 LTS. Check the latest LTS when installing. |
| D2 | Identity | **Local OIDC provider in Docker (Keycloak realm with the 16 demo users imported from a JSON file in git), Authorization Code + PKCE in the SPA, JWT validation in the API.** The API's validation code is identical to production's; only the issuer URL changes. | Follows the docs (no homemade issuer) and keeps the BIGINT/GUID, scope and token tests honest. Fallback if Docker on Windows is awkward: a dev-only "DemoIdp" project that speaks standard OIDC discovery and JWKS; still a separate process, never part of the API. |
| D3 | Data access | **Dapper with hand-written parameterized SQL**, plus SQL scripts as the schema source of truth, like `princess`. No EF Core. | One mechanism. The docs' EF suggestion is for write-heavy app tables; those (actions, comments, saved views) are small and Dapper handles them. Revisit if app writes grow. |
| D4 | SQL Server | SQL Server 2022 Developer in Docker for local and CI, compatibility level set explicitly; no cloud dependency | Reproducible; matches docs' 2022-compatible floor. |
| D5 | Front end | Vite + React 19 + TypeScript, plain CSS with design tokens, React Router, TanStack Query, `openapi-typescript` for generated types, ECharts or Recharts for charts (spike in Phase 4, decide on bundle size and accessibility), React Hook Form + Zod for the few forms | Docs' baseline, adjusted to the plain-CSS peer convention. |
| D6 | Repo layout | Single repo: `src/` (PWA), `server/CampusInsights.sln` with `Api`, `Application`, `Domain`, `Infrastructure`, `Semantics` and tests, `db/`, `docs/`, `scripts/` | Matches `princess` with the docs' module boundaries. Worker project added only in Phase 11. |
| D7 | Modularity | One ASP.NET Core API, modular monolith, controllers or minimal endpoints chosen once in Phase 2 (I recommend minimal endpoints grouped per module, as in `princess`) | Docs and peer agree on a monolith. |
| D8 | Offline | App shell only. No business data in the service worker, IndexedDB or localStorage (`TA` section 10.7). Online/offline indicator and "data as of" always visible. | Financial and partner data. |
| D9 | Real-time | None. Refetch on focus and on demand | Not required by any doc. |
| D10 | AI | Last (Phase 14); curated tools only, no model-to-SQL, server-side keys | `E17-S04` is P0 as a prohibition even though the feature is late. |
| D11 | Language | English only | Same as `princess`. |
| D12 | Money | Decimal in SQL and C# (`DECIMAL(18,2)`-style per the docs' precision rules), formatted in the client; never floats for authoritative values | `TA` section 4.7. |

## 4. Principles that apply to every phase

Taken from the documents and from `CLAUDE.md`; each phase's exit gate re-checks them.

1. **BIGINT inside, GUID outside.** Gate: `scripts/check-schema` fails on any PK/FK that is not `BIGINT`, or any API-addressable table with no `PublicId`; an API contract test fails on any numeric surrogate ID in a response schema; a `gates/` test scans the front end for internal-key patterns.
2. **Scope is enforced in the query.** Every list, detail, aggregate, export and (later) AI call resolves GUIDs through the authenticated user's grants and puts the scope in the SQL `WHERE`; the API never fetches broadly and filters in C#. Out-of-scope returns 404 (existence concealed) or 403 as the docs specify.
3. **One definition per KPI.** SQL semantic layer plus C# orchestration; ratio-of-sums aggregation; no zero-for-missing; every KPI has a hand-calculated expected value in a fixture.
4. **Every analytic response carries metadata:** `asOf`, `dataStatus` (`CURRENT`, `STALE`, `PARTIAL`, `UNCERTIFIED`, `UNAVAILABLE`, `ILLUSTRATIVE`), `lastSuccessfulRefreshAt`, `metricDefinitionVersion`, scope, warnings. The UI shows a persistent "Illustrative demo data" label.
5. **Thin client.** No local data store, no in-browser mock API; only display settings, the session and caches stay local. Query cache keys include scope, filters and role; cleared on sign-out.
6. **Accessibility from the first screen:** WCAG 2.2 AA, keyboard use, focus-trapped dialogs that close on Escape, reduced motion, non-colour status, contrast report script.
7. **Docs travel with code.** A change to an endpoint, table or KPI updates the OpenAPI file, the API guide, the SQL, the KPI dictionary and the tests in the same commit.
8. **Verification per phase** is listed in each phase. Backend phases add scoped `dotnet build` and `dotnet test --filter` runs (see O1). No browser or Playwright testing.

## 5. Phases

Sizes are rough: S is one sitting, M is a long one, L may be split into a/b parts (as `princess` did). A phase that turns out too big gets split rather than rushed.

### Phase 0: Bootstrap and decisions (S)

- Convert `README.md` to UTF-8 and write a real one (what it is, the synthetic-data disclaimer, how to run, doc map).
- Reconfirm and pin versions (Node, React, TypeScript, Vite, vite-plugin-pwa, Oxlint, Vitest, .NET, SQL Server image) from the registries; record in ADR-001.
- Scaffold the Vite app to the `princess` layout: `src/app`, `features`, `shared`, `domain`, `gates`, `testing`, `assets`, `styles`; `viewport-fit=cover`; `.editorconfig`, `.nvmrc`, `.oxlintrc.json`, `.env.example`, `run_ui.bat`.
- `docs/adr/` with a template and ADRs for: BIGINT/GUID, OIDC + JWT (D2), Dapper (D3), modular monolith, semantic-layer ownership, synthetic data only, offline policy, English only.
- Scripts: `npm run lint`, `test`, `build`, plus empty homes for `db:check`, `api:check`, `bundle:check`, `contrast`.
- GitHub Actions `ci.yml` running lint, `tsc -b`, test, build (copy the shape of `princess/.github/workflows/ci.yml`). Add secret scanning.
- Update `CLAUDE.md` if any decision above changes it.

Exit: a clean clone runs `npm ci && npm run lint && npx tsc -b && npm run test && npm run build`; CI is green; no secret is needed.

### Phase 1: Database baseline (M)

- Install or start SQL Server 2022 (Docker compose file in `db/`), with `db/README.md` and a `reset-db` script (PowerShell and bash).
- Reorganise the shipped SQL into the peer layout without changing behaviour: `db/00-drop-all.sql`, `01-schema.sql`, `seed/reference/`, `seed/demo/`. Keep the all-in-one script working as a convenience, but make the split files the source.
- **Run it for the first time.** Fix compatibility and ordering errors. Record every fix in the phase notes.
- Add `scripts/check-schema` (parse the SQL: every PK/FK is `BIGINT`, every API entity has a unique `PublicId`) and `scripts/check-seed` (16 properties, 11,000 beds, region totals 2,760 / 2,820 / 2,460 / 2,960, academic years 2023-24 to 2027-28).
- Compare seeded data to `03_...Catalogue` sections 2 to 5; list gaps (for example the three historical leasing cycles the slice needs).
- Decide the migration mechanism for changes after the baseline (numbered scripts as in the peer, or DbUp); write it in an ADR. Production-style SQL principals (app, ETL, migration) created here, least privilege.

Exit: an empty database becomes the full demo database with two commands, twice in a row; the post-flight checks in the script return the expected counts and zero rows for type violations.

### Phase 2: API foundation (L, likely 2a and 2b)

2a, platform:
- `server/CampusInsights.sln`: `Api`, `Application`, `Domain`, `Infrastructure`, `Semantics`, and test projects. Warnings as errors on the domain projects.
- Config: connection string and any secrets only via user-secrets or environment variables. The API refuses to start with missing required config.
- JWT bearer validation against the OIDC provider (issuer, audience, lifetime, signature, scope claims); Keycloak realm import for the 16 demo users with the roles from catalogue section 7.
- Response envelopes (`data` + `meta`), RFC 9457 Problem Details with stable error codes and correlation ID, health probes (`/health/live`, `/health/ready`, unauthenticated, no secrets), Swagger from the contract, rate limits, CORS.
- Correlation ID and structured logging that never writes secrets, tokens or full parameter values.

2b, identity and reference:
- Server-side scope service: `app.UserScopeGrant` to an allowed set of regions, properties, vehicles, partners and projects; GUID to internal key resolution only here; scope applied in SQL.
- Endpoints: `/me`, `/workspace`, `/navigation`, `/filters/context`, `/me/preferences`, `/me/dashboard-layouts/{personaCode}`, `/regions`, `/markets`, `/universities`, `/campuses`, `/properties` (+ detail and `/inventory`), `/academic-years`, `/academic-terms`, `/metric-definitions` (+ detail).
- DTO mapping explicit (no entities returned). Contract tests: OpenAPI validates, `operationId`s are unique, every path ID is `format: uuid`, no numeric surrogate IDs, every protected route declares bearer security and a permission.
- Authorization tests per demo user: allowed and denied for properties, regions, exports (later) and direct-by-GUID lookup. Invalid, expired, wrong-audience and wrong-issuer tokens are rejected.

Exit (matches WP-05 exit): invalid JWT rejected; an out-of-scope GUID reveals nothing; no BIGINT in any response or error; all of that proven by tests that run without a browser.

### Phase 3: Semantic layer, leasing and occupancy (L)

- Metric registry in code and in `ops.MetricDefinition`; status model (`CURRENT`, `PROVISIONAL`, `PARTIAL`, `STALE`, `FAILED`, `SYNTHETIC`) and certification flag per `02_KPI` section 1.
- Implement and certify: OCC-001..007 (rentable, offline, leased and physical occupancy, preleasing, available beds), LEA-006..012 and LEA-015 (executed leases, gross and net leased beds, pace, target attainment, prior-year delta at matched academic milestone, cancellation rate), plus the funnel metrics needed by the analyst view (LEA-001..005, LEA-013).
- Query objects over `sem` views and parameterized SQL; matched pace-day alignment (`03_...` section 3.3); ratio-of-sums at every aggregation level.
- Endpoints: `/analytics/leasing/summary|pace|funnel|stage-aging|cancellations`, `/analytics/occupancy/summary|trend|availability`.
- **Fixtures first:** a small fixed-seed dataset with one strong, one weak and one average property whose expected values are hand-calculated in a markdown table in `docs/kpi-fixtures.md`. Tests assert SQL results, API results and the fixture agree. Gross leases versus bed counts, and leased versus physical occupancy, are tested as separate quantities. Missing data returns `UNAVAILABLE`, never 0.
- Update the KPI dictionary where implementation forces a clarification (a change request, not a silent edit).

Exit (matches WP-03 and WP-04): every slice KPI equals its independently calculated value; portfolio percentages are weighted correctly.

### Phase 4: PWA shell and design system (L, likely 4a and 4b)

4a, foundation:
- Generated API types from the OpenAPI file (`npm run api:gen`; CI fails if the generated file is stale). `httpClient` with bearer token, Problem Details mapping and correlation ID. TanStack Query provider; query keys include scope, term, filters and role; cache cleared on sign-out.
- OIDC sign-in with Authorization Code + PKCE through a supported client library; token kept in memory or session handling per the library's SPA guidance, never long-lived in `localStorage`.
- App shell from `Persona_UX` and `Phase2_Wireframes` sections 2: top bar (persona switcher, search, notifications, profile), context bar (region/property, academic year and term, period, comparison, freshness), left navigation on desktop, bottom navigation on phone, route guards as UX only, error boundary, lazy `screen()` loading.
- Design tokens (colour, type, spacing, status colours with non-colour cues), light and dark, `contrast` script wired in.

4b, shared widgets (each with Loading, Empty, Error, Stale, Partial, Unauthorized and Illustrative states, per API guide section 5.7):
- `KpiCard`, `KpiStrip`, `ChartWidget` (line, area, bar, stacked bar, funnel; null renders as a gap, not zero; text alternative), `DataTable` (cards on phone), `RankingList`, `TrustBadge`, `MetricDefinitionPopover`, `ExceptionList`, `ActionQueue`, `DemoBanner`, `WidgetRenderer` that maps a `DashboardData` payload to widgets.
- Chart library spike with a bundle-size and accessibility comparison; decision recorded as an ADR.
- Pure logic (formatting, favourability display, filter model, query-key builders) as framework-free modules with node-environment tests.

Exit: a signed-in user sees the shell with a real `/me` and `/workspace`, the context bar driven by `/filters/context`, and a widget gallery route (dev only) that renders every state from fixtures.

### Phase 5: Vertical slice, analyst, regional manager, property detail (L)

Release R3. Implements Epic E10 (`E10-S02..S09`).

- `/dashboards/leasing` and `/dashboards/regional` composite endpoints (analyst, regional manager) and `/dashboards/property` read-only detail.
- Screens: Leasing analyst workspace (portfolio pace, trend, property ranking, term selector, prior-cycle comparison, funnel, drill-down), Regional manager briefing and property comparison (P05-S01..S03), property detail (inventory, leasing pace, cancellation, availability; lease execution versus physical occupancy visibly distinct; metric definitions one tap away).
- Direct-URL and direct-API checks for an out-of-scope property for every demo user in the slice.
- Scenario switcher for the demo (SCN-001, SCN-005, SCN-009, SCN-015 are the leasing ones), each labelled synthetic with its expected result.

Exit (the backlog's 15.3 gate): clean environment provisions from documented scripts; KPIs match fixtures; JWT and scope tests pass; no BIGINT in any client-visible artifact; works at phone, tablet and desktop widths; every state demonstrated; P95 measured under a defined demo load and any miss documented; the journey runs without manual database edits.

### Phase 6: PWA hardening and demo release (M)

Release v0.1. Epic E18 and WP-07.

- Manifest, icons, theme, `vite-plugin-pwa` with a versioned app-shell cache; **no API response in any cache** (a `gates/` test enforces the Workbox config); update prompt; offline page; online/offline and "data as of" indicators.
- Data classification table (`docs/data-classification.md`) and the offline policy written down (E18-S03 is P0).
- Accessibility pass (keyboard, focus, Escape, reduced motion, screen-reader names for charts) and the contrast report; bundle budget check script; lazy-loaded charts; widgets fail independently.
- Demo reset command, scenario selector, demo script (`docs/demo-script.md`) from catalogue section 12 steps 1 to 3, fictional-data disclaimer, limitations list.
- Observability baseline: request metrics, SQL timing, correlation across API and SQL, a liveness view for the demo.

Exit: the demo journey completes from a reset database; install works on phone and desktop; offline shows the shell with a clear "live data unavailable" state.

### Phase 7: Property manager cockpit, exceptions, actions (L)

Epics E13 and E11-S06; screens `P06-S01..S07`.

- Exception rules (versioned thresholds), exception lifecycle (new to resolved/dismissed/reopened), action assignment, comments, links to the metric, property and period evidence by GUID, overdue queue. `/exceptions`, `/actions`, `/actions/{id}/comments`, `/notifications` (in-app only).
- Mobile-first property briefing, leasing and applications, occupancy and readiness, actions and follow-ups, weekly and monthly review. Quick acknowledgement and note from a phone; **no offline write queue**.
- Audit events (`audit.AuditEvent`) for every state change; permission tests for who may assign and close.
- Cross-persona flow from regional manager exception to property manager action to resolution (Phase2 wireframes section 9).

Exit: SCN-004 style story works end to end across two users; audit rows exist; actions cannot be touched out of scope.

### Phase 8: Persona workspace framework: executive and COO (M)

- Server-controlled, versioned workspace configuration (home route, widget set, default filters, permitted actions; users with several personas pick one). `E11-S01`.
- Executive cockpit (portfolio scorecard, material movements, exception queue, briefing) and COO operations cockpit; shared widgets only, no new components except where a doc requires them.
- Persona-by-persona navigation and the all-users allowed/denied matrix extended to the new routes.

Exit: adding a persona dashboard is a configuration change plus any new widget payloads, demonstrated by P01 and P02.

### Phase 9: Finance (L)

Epic E12, and the CFO workspace.

- Certify FIN-001..013 and REV metrics needed: operating revenue, expenses, NOI and margin, budget and forecast variances (category-aware favourability, zero-budget case), per-bed rates, receivable aging aggregates (no resident PII).
- Account-to-category mapping with effective dating; unmapped accounts block certification. Provisional/closed/restated period status.
- Endpoints: `/analytics/finance/*`, `/analytics/receivables/aging`, `/dashboards/finance`. NOI variance bridge whose parts reconcile to the total (SCN-002, SCN-006, SCN-013).
- Finance workspace: actual vs budget vs forecast, P&L, bridge, drill to account detail (restricted by `FINANCE.READ` and scope).

Exit: totals reconcile to transaction facts; bridge has no double counting; every finance number shows basis, period, currency and certification state.

### Phase 10: Operations, facilities, marketing (M)

- Work-order backlog and SLA (distinct work orders, not event rows), unit-turn readiness and days to ready, future availability exposure; marketing channel spend and cost-per-lead/application/lease with attribution caveats.
- `/analytics/facilities/*`, `/analytics/marketing/channels`, `/dashboards/facilities`, `/dashboards/marketing`; regional manager screens that were deferred (P05-S04 to S06).
- Scenarios SCN-004, SCN-014.

### Phase 11: Reporting and exports (M)

Epic E14. Saved views (owner and scope controlled), filtered CSV export (formula-injection safe, metadata with as-of and the fictional notice, scope re-checked at run and at download), print-friendly report, report definitions and a durable job record with `/jobs/{id}`. Add the `Worker` project here for asynchronous jobs and schedules (internal audiences only; external send needs the approval work in Phase 12).

### Phase 12: Asset, development, partnerships, investor, legal (L, likely split)

Epics E11-S05, S09, S10, S11 and E15. Restricted scopes (ownership vehicle, partner agreement, project) that are **separate grants, not inherited portfolio access**. Asset watchlist and NOI drivers; capital projects (budget, change orders, commitments, forecast at completion); P3 obligation tracker (SCN-007); investor report centre with approval before distribution (E14-S06); legal obligation metadata. The schema gaps listed in the API guide section 15.1 (POs and invoices, investor structures, utility meters) are scoped here, not assumed.

### Phase 13: Forecasting and scenarios (M)

Epic E16. Forecast version lifecycle (draft, reviewed, published, immutable), leasing-pace and occupancy baselines with backtests and confidence bands, scenario workbench clearly labelled hypothetical, forecast accuracy report. Forecast numbers are certified like any KPI.

### Phase 14: Governed AI (M)

Epic E17. Use case catalogue and risk ratings, server-side orchestration with the user's own scope, curated tools only (metric lookup, variance contributors, property comparison, exception summary), grounded answers that cite period, scope, as-of and metric, token and cost budgets, a fixed evaluation set over the synthetic scenarios. **A test asserts no SQL-generation or unrestricted data tool exists.** Use `claude-api` skill guidance and the current Claude model IDs; keys only in user-secrets or environment.

### Phase 15: Data operations and production hardening (M)

Admin and data workspace (`/ops/data-health`, refresh history, data-quality results, metric certification, SCN-010 stale/partial feed and recovery), dependency and secret scanning, load testing against the query budgets, backup and restore drill, runbooks, accessibility audit of every workspace, and a written production-readiness review against `TA` section 23. Production hosting, real identity provider and real source integration remain **out of scope** until authorized discovery (documents' own boundary).

## 6. Test and verification strategy

| Layer | What | Where |
| --- | --- | --- |
| Pure logic | Formatting, filters, query keys, state mapping | Vitest, node environment, next to the module |
| Components | Widgets in each state, keyboard and focus behaviour | Vitest + Testing Library |
| Guards | No internal keys in the front end, no cached API responses in the service worker config, no direct storage access outside `deviceStorage.ts`, bundle and contrast budgets | `src/gates/`, `scripts/check-*` |
| Contract | OpenAPI validity, UUID path IDs, no numeric surrogate IDs, bearer security declared, generated client up to date | CI script plus .NET tests |
| API | Full HTTP pipeline against a test database (or in-memory stores as `princess` does for pipeline tests), per-user allow and deny matrix, token rejection cases | xUnit |
| Data | Schema conventions, seed counts, reconciliation (leases versus beds, snapshots versus events) | `scripts/check-*`, SQL post-flight checks |
| KPI | Hand-calculated fixtures, SQL = API = fixture | `docs/kpi-fixtures.md` + xUnit |

No Playwright or other browser testing, matching the peer convention. Responsive and keyboard behaviour is covered by component tests plus the manual checks written into each phase's exit gate; the user does visual review.

## 7. Risks

| Risk | Impact | Mitigation |
| --- | --- | --- |
| The shipped SQL has never been run | Phase 1 expands | It is Phase 1's whole job; keep the all-in-one script working; fix in small commits. |
| Seed data does not reproduce catalogue scenarios | Demo stories fail | `check-seed` against the catalogue; fixtures are separate, small and hand-calculated, so tests do not depend on the large seed. |
| OIDC provider setup eats time | Phase 2 stalls | Keycloak realm as one importable JSON; fallback is the DemoIdp project (D2). |
| KPI definitions are ambiguous | Wrong numbers look right | Change-request rule: a clarification updates `02_KPI` in the same commit; every KPI has a fixture. |
| Scope creep from 16 personas and 79 endpoints | The vertical slice never ships | Phases 7 onward are sketches; each is re-planned (in its own `docs/*-plan.md`) when reached. |
| Offline cache leaks business data | Security finding | Gate test on the Workbox config; classification doc; D8. |
| Chart library cost or accessibility | Bundle size, a11y | Phase 4b spike with budgets before committing. |
| Version assumptions in the docs are wrong | Build breakage | Phase 0 reconfirms versions from registries before pinning. |
| The `CLAUDE.md` rules block backend verification | Cannot meet gates | Resolve O1 before Phase 2. |

## 8. Open decisions for you

- **O1. `dotnet test` rule.** Allow scoped backend verification (`dotnet build`, and `dotnet test --filter` or per-project) from Phase 2? I recommend yes, and I would update `CLAUDE.md`. Without it the API gates in this plan cannot be proven.
- **O2. Identity (D2).** Keycloak in Docker, or the lighter dev-only DemoIdp? Is Docker Desktop usable from WSL for you?
- **O3. SQL Server.** Docker container (recommended), an instance you already run, or Azure SQL?
- **O4. Data access (D3).** Dapper only (recommended, like `princess`), or EF Core for app tables as the docs suggest?
- **O5. Phase size.** Several phases (2, 4, 5, 9, 12) are marked L. Do you want them pre-split into a/b/c as in `princess`, or split when I get there?
- **O6. First release scope.** Is "analyst plus regional manager plus property detail" the right v0.1, or would you rather lead with the executive cockpit for visual impact (it is faster to show but depends on more of the data and exception work)?
- **O7. Branding and look.** Any colour, logo or visual direction? I will otherwise design tokens from the persona PNGs and the shell wireframes, and write `docs/design-language.md` in Phase 4a.
- **O8. Real-company boundary.** Confirm the UI and docs should never say "Campus Apartments" except in the disclaimer, and that the fictional operator stays "Northstar Student Living".
