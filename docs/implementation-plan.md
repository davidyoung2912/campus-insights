# Campus Insights: implementation plan

Status: **Revised 2026-12-06 after review; decisions in section 8 answered. Phases 0 to 3b done; 4a to 7b built.** Each phase (and each lettered part of a phase) ends with a commit (when asked) and a stop, so you can `/clear` and start the next one with "Start Phase 2a of docs/implementation-plan.md". Record what shipped, and what changed from the plan, in the Phase notes at the end of each phase as it lands.

| Phase | Name | Output | Status |
| --- | --- | --- | --- |
| 0 | Bootstrap, decisions, document scrub | Repo scaffold, tooling, ADRs, CI gates, standalone docs | Done |
| 1 | Database baseline | The shipped SQL reorganised, with check scripts and a hand-run guide | Done (scripts run clean twice on SQL Server 2022; verify checks pass) |
| 2a | API platform and sign-in | Solution, config, `princess`-style auth, envelopes, health | Done (user built and tested) |
| 2b | Identity, scope and reference endpoints | `/me`, `/workspace`, scope service, reference reads, contract tests | Done (user built and tested) |
| 3a | Metric registry and occupancy KPIs | Registry, status model, inventory and occupancy metrics, fixtures | Done (user built, tested and ran the SQL fixture) |
| 3b | Leasing KPIs and endpoints | Pace, funnel, cancellations, prior-year delta, endpoints | Done (`dotnet test` and `db/fixtures/leasing-fixture.sql` passed for the product owner, 2026-12-06) |
| 4a | Front-end foundation | Scaffold styling, generated client, sign-in, shell, context bar | Built (npm checks pass; needs your look in the browser with the API running) |
| 4b | Shared widgets | KPI, chart, table, trust badge, state components, widget gallery | Built (npm checks pass; needs your look at `/dev/widgets` in the browser) |
| 5a | Slice APIs | Composite leasing, regional and property dashboards | Built (front-end checks pass; needs your `dotnet build` and `dotnet test`) |
| 5b | Analyst workspace | Leasing analyst screens, interactive charts | Built (npm checks pass; needs your look at `/performance` with the API running) |
| 5c | Regional manager and property detail | Regional and property screens, scenario switcher, release gate R3 | Built (npm checks pass; gate R3 needs your run, see the 5c notes) |
| 6a | PWA and offline policy | Manifest, service worker, data classification, online/stale UI | Built (npm checks pass; needs your look at install and offline in the browser) |
| 6b | Accessibility, performance, demo release | A11y pass, budgets, reset, demo script (v0.1) | Built (npm checks pass; `dotnet build` and `dotnet test` passed for the product owner; browser look pending) |
| 7a | Exceptions and actions API | Rules, lifecycle, assignment, audit, notifications | Built (front-end checks pass; needs your `dotnet build` and `dotnet test`) |
| 7b | Property manager cockpit | P06 mobile workspace over the action APIs | Built (npm checks pass; needs your look at `/work` with the API running, after the 7a `dotnet` checks) |
| 8 | Persona workspace framework: executive, COO | Server-driven workspaces, two cockpits | Built (npm checks pass; `dotnet build` and `dotnet test` passed for the product owner; browser look pending) |
| 9a | Finance KPIs and API | Mapping, P&L, budget, NOI bridge | Not started |
| 9b | Finance workspace | CFO workspace and drill-down | Not started |
| 10a | Operations and facilities | Work orders, turns, readiness | Not started |
| 10b | Marketing and regional completion | Channels, cost funnel, remaining P05 screens | Not started |
| 11a | Saved views and exports | Saved views, CSV, print | Not started |
| 11b | Report jobs and schedules | Worker, jobs, schedules | Not started |
| 12a | Asset and development | Asset watchlist, capital projects | Not started |
| 12b | Partnerships, investor, legal | Restricted scopes, approvals | Not started |
| 13a | Forecast versions and baselines | Lifecycle, leasing and occupancy forecasts | Not started |
| 13b | Scenarios and accuracy | Scenario workbench, accuracy report | Not started |
| 14a | AI tools and guardrails | Tool catalogue, orchestration, budgets, prohibitions | Not started |
| 14b | AI experience and evaluation | Assistant UI, grounding, evaluation set | Not started |
| 15a | Data operations workspace | Data health, refresh, quality, certification | Not started |
| 15b | Production hardening | Load, recovery, runbooks, readiness review | Not started |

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
| The shipped SQL (now `db/01-schema.sql` with 79 tables and 6 `sem` views, and `db/seed/01-synthetic-seed.sql`; originally one all-in-one script plus the same split into two) | Seven-schema database (`ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit`), seeded with the 16-property portfolio | Baseline for Phase 1. **Never executed** (`Engineering_Package_README.md` section 10), so Phase 1 is a real verification, not a formality. |
| `CampusInsights_API_OpenAPI_3.1.yaml` | 81 paths, 92 operations, 169 schemas, composite dashboards plus domain analytics | Source of truth for routes and DTOs. Drives the generated TypeScript client and C# contract tests. |
| `CampusInsights_API_Implementation_and_Swagger_Reference.md` | Envelopes, widget contracts, permission codes, UX state vocabulary, C# module layout | Phase 2 and 4 spec. |
| `01_Business_Information_Model...`, `02_KPI_and_Financial_Calculation_Dictionary.md` | Entities, fact grains, and KPI definitions (LEA, OCC, REN, REV, FIN, ...) with formulas and aggregation rules | Phase 3 onward; every KPI gets a hand-calculated fixture before it ships. |
| `03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md` | Fictional "Northstar Student Living": 16 properties, 11,000 beds, 15 scenarios (SCN-001..015), 16 demo users, a 10-step demo storyline | Test fixtures, demo script and scenario switcher. |
| `CampusInsights_Technical_Architecture...md` | Architecture, stack baseline, security, AI, CI/CD | Phase 0 ADRs. |
| `..._Engineering_Backlog_Delivery_Roadmap...md` | 20 epics, work packages WP-00..07, release gates | Phase structure below follows it. |
| `CampusInsights_Persona_UX_Wireframes_and_Cadence.md`, `..._Phase2_Property_and_Regional_Manager_Wireframes.md`, `implementation/PNG/` (18 images) | Shell, 16 persona workspaces, P05 and P06 screen specs (P05-S01..06, P06-S01..07) | UI specs for Phases 4, 5, 7, 8. |
| `..._Master_Functional_Requirements_and_Traceability...md` (5,644 lines), `Full_Product_Vision`, `Functional_Requirements_and_POC`, `Research_and_Proposal`, `Executive_...` | Requirement IDs, persona narrative, positioning | Referenced for traceability only. I did not treat the 5,600-line master spec as build scope. |

### 2.1 Problems and inconsistencies I found in the documents

1. **Naming.** Earlier docs name a real operator in their titles and disclaimers and use `Northstar.*` project names; the newer API and SQL docs say "Campus Insights" and `CampusInsights.*`. **Decision: the product, solution, database and UI are "Campus Insights", standalone.** Nothing in the repo or UI refers to any real company. "Northstar Student Living" survives only as the name of the fictional company inside the synthetic data. Phase 0 scrubs the existing docs.
2. **SQL has never run.** Expect fixes in Phase 1.
3. **Stack versions are stated as December 2026 facts** (React 19.3, TypeScript 6.0, .NET 10, SQL Server 2025) with a note to reconfirm. Phase 0 reconfirms against the registries before pinning; I will not trust them from memory.
4. **Authentication.** The docs require an external OIDC provider with Authorization Code + PKCE. You chose to follow `princess` instead (D2), so the docs' auth sections are superseded by an ADR and the OpenAPI security scheme stays bearer JWT.
5. **Data access.** The architecture says EF Core for app writes and Dapper for reads; `princess` is Dapper only with hand-written SQL. See D3.
6. **Tooling.** `dotnet` is not installed in this WSL environment and I will not run it: you run all .NET builds and tests, and you deploy and test the SQL scripts by hand (see O1). Everything I write for the backend therefore needs to be small enough for you to build and run per part.
7. **Duplicate files.** `docs/implementation/` holds byte-identical copies of the SQL, OpenAPI, API guide and wireframe files that also sit in `docs/`. Phase 0 keeps one copy of each (SQL moves to `db/`, the contract stays in `docs/`).
8. **`README.md` is UTF-16.** Convert it to UTF-8 in Phase 0 (it only contains the title).
9. **Scope drift risk.** The documents describe 16 personas, 79 endpoints and 19 epics. This plan deliberately defers most of it behind a demonstrable first release; the later phases are sketched, not committed.

## 3. Decisions (proposed; tell me which to change)

| ID | Topic | Proposal | Reason |
| --- | --- | --- | --- |
| D1 | Runtime | **.NET 9 (SDK 9.0.308 installed), same as `princess`.** The docs' .NET 10 LTS baseline is not used; `TargetFramework` is `net9.0` and an ADR notes that moving to the next LTS later is a version bump. | Your installed SDK. |
| D2 | Identity | **Follow `princess` exactly:** an in-repo sign-in inside the API (`Auth/`: `AuthService`, `TokenService`, `PasswordHasher`, `ConfigureJwtBearer`, `CurrentUser`), email and password, PBKDF2-HMAC-SHA512 hashes, 15-minute JWT access token, rotating refresh token stored hashed with a family id and sent as an httpOnly cookie, lockout and rate limit, 16 seeded demo users sharing a demo password. The API still validates tokens through the standard JWT bearer path (issuer, audience, lifetime, signature) and takes only `sub` and role claims from the token; scope grants are always read from the database. | Your decision. This supersedes the docs' external OIDC + PKCE requirement (ADR in Phase 0). Keeping validation behind `ConfigureJwtBearer` means a real identity provider later changes configuration, not code. It is a demonstration sign-in, and the UI says so. |
| D3 | Data access | **Dapper with hand-written parameterized SQL only. No EF Core.** SQL scripts are the schema source of truth. | Your decision, same as `princess`. |
| D4 | SQL Server | Your existing instance: **SQL Server 2022 Developer Edition, 16.0.1000.6 (RTM), on Windows**. Database name `CampusInsights`; compatibility level 160. Connection string in user-secrets or `ConnectionStrings__Default`, never in git. You run the provisioning and seed scripts by hand. | Your decision. Developer edition is non-production only, which suits a demonstration. |
| D5 | Front end | Vite + React 19 + TypeScript, plain CSS with design tokens, React Router, TanStack Query, `openapi-typescript` for generated types, a chart library chosen by a Phase 4b spike, React Hook Form + Zod for the few forms. **Look and feel follows `princess`:** Figtree via `@fontsource`, `tokens.css` and `themes.css` (light, dark, high contrast), pill buttons, calm surfaces, text-size setting, `useDialog` focus handling, `applySettings()` on `<html>`, inline boot splash, error boundary, build-only CSP. | Your decision. For colour and tone I will look once at the public student-housing site you pointed me to and record only the derived palette in `docs/design-language.md`; no logos, imagery, copy or names are taken from it. |
| D6 | Repo layout | Single repo: `src/` (PWA), `server/CampusInsights.sln` with `Api`, `Application`, `Domain`, `Infrastructure`, `Semantics` and tests, `db/`, `docs/`, `scripts/` | Matches `princess` with the docs' module boundaries. Worker project added only in Phase 11. |
| D7 | Modularity | One ASP.NET Core API, modular monolith, controllers or minimal endpoints chosen once in Phase 2 (I recommend minimal endpoints grouped per module, as in `princess`) | Docs and peer agree on a monolith. |
| D8 | Offline | App shell only. No business data in the service worker, IndexedDB or localStorage (`TA` section 10.7). Online/offline indicator and "data as of" always visible. | Financial and partner data. |
| D9 | Real-time | None. Refetch on focus and on demand | Not required by any doc. |
| D10 | AI | Last (Phase 14); curated tools only, no model-to-SQL, server-side keys | `E17-S04` is P0 as a prohibition even though the feature is late. |
| D11 | Language | English only | Same as `princess`. |
| D12 | Money | Decimal in SQL and C# (`DECIMAL(18,2)`-style per the docs' precision rules), formatted in the client; never floats for authoritative values | `TA` section 4.7. |

### 3.1 UX foundation: the `princess` experience (decided 2026-12-06)

You like the `princess` UX and want the same overall design for sign-in, app structure and the phone, tablet and desktop approach, with Campus Insights' own content. I read `princess/docs/design-language.md`, `src/shared/ui/Shell.tsx`, `SignInScreen.tsx`, `PageHeader.tsx`, `src/app/routes/stageNav.ts` and the layout, token and theme stylesheets. This is what carries over and what changes. Phase 4a writes it up as `docs/design-language.md` and ports the pieces.

| `princess` pattern | In Campus Insights |
| --- | --- |
| **Sign-in page:** centred logo, one `h1`, a short intro, a `Card` holding the form (labelled `Field`s, password reveal, "remember me", a full-width primary button), an `ErrorSummary` above the form, a session-ended `Banner`, secondary-button links beneath | Same page and same components. Wordmark placeholder in place of the logo (one `Logo` component to swap). The links beneath become a **demo accounts** list: pick any of the 16 personas (the catalogue's `demo.*` users) to sign in with one tap, plus the shared demo password hint, and a persistent "demonstration sign-in, fictional data" banner. Sign-up, forgot-password and emailed-code flows are **not built** (nothing in the docs needs them); say so if you want them. |
| **App frame:** skip link, sticky top bar (brand, search, always-visible Help), labelled tab bar, `main` that takes focus on each route change, announcement to screen readers, page title per route | Same `Shell`. Top bar: brand, search, notifications, Help, profile. Help opens a sheet (definitions, trust-state legend, who to contact; later the AI assistant takes the slot `princess` gives Stanley). |
| **Phone: bottom tab bar. Desktop (from 1024px): the same tabs as a left rail** with a coloured active state and attention dots | Same. Default tabs for an analyst or manager: **Home** (the briefing), **Performance** (dashboards and drill-down), **Work** (exceptions and actions), **Analysis** (explore, compare, saved views, reports), **Me** (profile, settings and display, metric definitions, data health, help). The set comes from the persona's server-driven workspace configuration (Phase 8), the way `princess` shows a different tab set per journey stage: a tab a persona does not have does not exist for them. The docs' extra items (Reports, Data/Definitions) live under Analysis and Me so the phone bar stays at five. |
| **Coloured area per tab** (`data-area`): the page header and active tab take the area's colour | Same mechanism, one colour per tab from the `princess` palette. |
| **`PageHeader`:** coloured bar with the tab's icon, the page's single `h1`, a one-line subtext, a Back button on every non-landing screen | Same on every screen. |
| **Cards, pill and rounded buttons, large rounded top-left hero corner, 8px cards, one soft shadow, 4px spacing unit, 44px+ targets** | Same tokens (`tokens.css`). |
| **Themes:** light, dark, high contrast; three text sizes; reduced motion; settings applied on `<html>` before first paint; Settings screen with display options | Same, with the contrast test over every declared colour pair. |
| **Boot splash, update banner, offline note, `ServiceNotice`, error boundary, skeleton/empty/error states, tour and welcome overlays** | Boot splash, update banner, offline note, service notice, error boundary and skeletons ported. The first-run **welcome and tour** are ported in Phase 6b (they suit a demo). |
| **Top-task rule: the common tasks are one or two taps; "last updated" shown everywhere; plain-language copy, errors say what happened, what is safe, what next, who to ask** | Same rules. "Last updated" becomes the trust badge (`asOf`, `dataStatus`) on every KPI, chart and table. |
| **Desktop uses extra width** (planner timeline beside a detail pane, right-hand "Today" panel) | Context bar below the top bar on desktop and tablet (region or property, academic term, period, comparison, freshness); on phone it collapses into one tappable chip that opens a sheet. Analytical screens use the width for a ranking list beside its detail pane; on phone the table becomes a list of cards and detail opens as its own page. Nothing is desktop-only or phone-only, except that heavy portfolio analysis is optimised for tablet and desktop (as the wireframes say). |

What deliberately differs: no Stanley mascot or games; no journey stages (workspaces and personas instead); data-dense screens (charts, ranking tables) that `princess` does not have, built from the shared widgets in Phase 4b and held to the same accessibility rules.

## 4. Principles that apply to every phase

Taken from the documents and from `CLAUDE.md`; each phase's exit gate re-checks them.

1. **BIGINT inside, GUID outside.** Gate: `scripts/check-schema` fails on any PK/FK that is not `BIGINT`, or any API-addressable table with no `PublicId`; an API contract test fails on any numeric surrogate ID in a response schema; a `gates/` test scans the front end for internal-key patterns.
2. **Scope is enforced in the query.** Every list, detail, aggregate, export and (later) AI call resolves GUIDs through the authenticated user's grants and puts the scope in the SQL `WHERE`; the API never fetches broadly and filters in C#. Out-of-scope returns 404 (existence concealed) or 403 as the docs specify.
3. **One definition per KPI.** SQL semantic layer plus C# orchestration; ratio-of-sums aggregation; no zero-for-missing; every KPI has a hand-calculated expected value in a fixture.
4. **Every analytic response carries metadata:** `asOf`, `dataStatus` (`CURRENT`, `STALE`, `PARTIAL`, `UNCERTIFIED`, `UNAVAILABLE`, `ILLUSTRATIVE`), `lastSuccessfulRefreshAt`, `metricDefinitionVersion`, scope, warnings. The UI shows a persistent "Illustrative demo data" label.
5. **Thin client.** No local data store, no in-browser mock API; only display settings, the session and caches stay local. Query cache keys include scope, filters and role; cleared on sign-out.
6. **Accessibility from the first screen:** WCAG 2.2 AA, keyboard use, focus-trapped dialogs that close on Escape, reduced motion, non-colour status, contrast report script.
7. **Docs travel with code.** A change to an endpoint, table or KPI updates the OpenAPI file, the API guide, the SQL, the KPI dictionary and the tests in the same commit.
8. **Verification split.** I do not run `dotnet` or the SQL scripts. For each backend part I deliver the code, tests and a short "run this" list (the exact `dotnet build` and `dotnet test` commands, and the SQL scripts in order); you run them and tell me the result before the part is marked done. I do run the npm checks (`test`, `lint`, `npx tsc -b`, `build`) and the repo's `scripts/check-*` that need no database. No browser or Playwright testing.

## 5. Phases

Sizes are rough: S is one sitting, M is a long one, L may be split into a/b parts (as `princess` did). A phase that turns out too big gets split rather than rushed.

### Phase 0: Bootstrap, decisions and document scrub (S)

- Convert `README.md` to UTF-8 and write a real one (what it is, the synthetic-data disclaimer, how to run, doc map).
- Reconfirm and pin versions (Node, React, TypeScript, Vite, vite-plugin-pwa, Oxlint, Vitest, .NET, SQL Server image) from the registries; record in ADR-001.
- Scaffold the Vite app to the `princess` layout: `src/app`, `features`, `shared`, `domain`, `gates`, `testing`, `assets`, `styles`; `viewport-fit=cover`; `.editorconfig`, `.nvmrc`, `.oxlintrc.json`, `.env.example`, `run_ui.bat`.
- `docs/adr/` with a template and ADRs for: BIGINT/GUID, `princess`-style sign-in with JWT bearer validation (D2, supersedes the docs' external OIDC requirement), Dapper only (D3), modular monolith, semantic-layer ownership, synthetic data only, offline policy, English only, standalone product (no real-company references).
- Scripts: `npm run lint`, `test`, `build`, plus empty homes for `db:check`, `api:check`, `bundle:check`, `contrast`.
- GitHub Actions `ci.yml` running lint, `tsc -b`, test, build (copy the shape of `princess/.github/workflows/ci.yml`). Add secret scanning.
- **Document scrub.** Remove every reference to the real operator from the repo, including file names (the `*_Enterprise_PWA_*` files become `CampusInsights_*`) and the "not authorized by ..." disclaimers, which become one standalone "fictional demonstration data" statement; rename `Northstar.*` project names to `CampusInsights.*`. Do it with a reviewed script and a mechanical diff, then check with a case-insensitive grep for the operator name (it must return nothing, including in the SQL seed text). Remove the duplicate copies in `docs/implementation/` (SQL moves to `db/` in Phase 1).
- Update `CLAUDE.md`: no real-company wording, the verification split in principle 8, Dapper only, `princess`-style auth.

Exit: a clean clone runs `npm ci && npm run lint && npx tsc -b && npm run test && npm run build`; CI is green; no secret is needed.

**Phase 0 notes (built 2026-12-06).**

- Scaffold matches `princess` (`src/app`, `features`, `shared`, `domain`, `gates`, `testing`, `assets`, `styles`), with `strict` TypeScript added. Placeholder `App`, `ErrorBoundary` and CSS only; the real visual foundation is Phase 4a. `vite-plugin-pwa` is deliberately not installed yet (Phase 6a); the build-only CSP plugin is.
- Versions pinned in ADR-001 after checking the npm registry. TypeScript stays at 6.0.3 although 7.0.2 is the registry's latest.
- ADR-001 to ADR-008 written in `docs/adr/`.
- CI (`.github/workflows/ci.yml`): standalone check, lint, `tsc -b`, coverage tests, build, bundle check, `npm audit`, and a gitleaks job. The API job is a commented stub until Phase 2a. `db:check`, `api:check` and `contrast` are named placeholders (`scripts/not-yet.mjs`).
- Document scrub: removed the executive proposal, the research-and-proposal document, the executive presentation and its montage image (all about a real company; recoverable from git history at commit `958f513`); removed the seven duplicate files in `docs/implementation/` (the PNG folder stays); renamed `*_Enterprise_PWA_*` files to `CampusInsights_*`; replaced the operator's name in the remaining docs and SQL comments with generic wording; document ids `CA-EIP-*` became `CI-*`; `Northstar.*` project names became `CampusInsights.*`. `npm run standalone:check` enforces it.
- Known leftovers: the Full Product Vision and Master Functional Requirements still contain anonymised passages summarising that company's public profile ("a real company publicly describes itself ..."), and the Yardi market citations. They are harmless but worth trimming.
- `README.md` converted from UTF-16 to a real UTF-8 README.
- Checks run and passing: `standalone:check`, `lint`, `tsc -b`, `test`, `build`, `bundle:check`, `npm audit`. Not run (no CI here): gitleaks.

### Phase 1: Database baseline (M)

- `db/README.md` with the run order and `reset-db.ps1` (as in `princess`), written for your SQL Server 2022 Developer instance. No Docker.
- **Idempotent reset, as in `princess`.** You have already created an empty `CampusInsights` database; the scripts never create or drop the database. `db/00-drop-all.sql` drops every object the schema creates (tables, views and the `ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit` schemas), listed by name so anything else in the database is untouched, and is for test databases only. `db/01-schema.sql` is re-runnable (an existing table is left alone), then the seeds load. `db/reset-db.ps1` runs drop, schema and seeds in order with `sqlcmd -b`, using Windows authentication unless a user and password are given. The script headers and `db/README.md` say plainly that the reset destroys all data in `CampusInsights`. This replaces the docs' `CREATE DATABASE` step and the all-in-one script's database creation. The seed's "run only when empty" guard can stay as a harmless check. A schema change after the baseline is a new numbered script.
- Reorganise the shipped SQL into the peer layout without changing behaviour: `db/00-drop-all.sql`, `01-schema.sql`, `seed/reference/`, `seed/demo/`. Keep the all-in-one script working as a convenience, but make the split files the source.
- **You run it for the first time, by hand.** I make my best static review first (ordering, `QUOTED_IDENTIFIER`, batch separators, compatibility level), then hand you the run order; you report errors and I fix them in small commits recorded in the phase notes.
- Add `scripts/check-schema` (parse the SQL: every PK/FK is `BIGINT`, every API entity has a unique `PublicId`) and `scripts/check-seed` (16 properties, 11,000 beds, region totals 2,760 / 2,820 / 2,460 / 2,960, academic years 2023-24 to 2027-28).
- Compare seeded data to `03_...Catalogue` sections 2 to 5; list gaps (for example the three historical leasing cycles the slice needs).
- Decide the migration mechanism for changes after the baseline (numbered scripts as in the peer, or DbUp); write it in an ADR. Production-style SQL principals (app, ETL, migration) created here, least privilege.

Exit (confirmed by you): an empty database becomes the full demo database by running the scripts in order, twice in a row; the post-flight checks in the script return the expected counts and zero rows for type violations.

**Phase 1 notes (built 2026-12-06; run clean by the product owner the same day).**

- Layout in `db/`: `00-drop-all.sql` (generated from the schema by `npm run db:gen`), `01-schema.sql`, `seed/01-synthetic-seed.sql`, `02-verify.sql`, `03-roles.sql`, `run-all.sql`, `reset-db.ps1`, `README.md`.
- **Changes from the plan:** (1) the seed stays one file, not `seed/reference` plus `seed/demo`: it is one atomic transaction that shares variables and a temp table across its steps, and splitting it would lose that. (2) The all-in-one script was dropped, not kept: two copies of the same SQL would drift. `reset-db.ps1` and `run-all.sql` replace it. (3) The scripts no longer contain `CREATE DATABASE` or `USE`; each one checks `DB_NAME()` and, in the wrong database, prints an error and skips the rest (`SET NOEXEC ON`). (4) `PublicId` now defaults to `NEWID()` instead of `NEWSEQUENTIALID()`: clients see the value, and a sequential GUID leaks creation order (`princess` uses `NEWID()` for the same reason). (5) `SET QUOTED_IDENTIFIER ON` was added, and `reset-db.ps1` passes `-I`, because `sqlcmd` turns it off by default. (6) The verification queries moved to `02-verify.sql`, and `03-roles.sql` adds the `ci_api`, `ci_etl` and `ci_migrator` roles (roles only; no logins or users).
- Static checks (`npm run db:check`, also in CI): ID contract (every PK and FK `BIGINT`, FK type equals the referenced column), creation order against foreign keys, unique `PublicId` on every identity table except six listed bridge and link tables, unique constraint and index names per schema, the drop script is current, every one of the 89 seed `INSERT` statements names real columns and supplies every `NOT NULL` column that has no default, and the seed's 16 properties, names, regions and beds match the catalogue (11,000 beds; 2,760 / 2,820 / 2,460 / 2,960; 9 campuses; 5 academic years). All pass. A negative test (a column changed to `INT`, and a seed column removed) made the checks fail as intended.
- Proven by the product owner's runs: the scripts run twice in a row on SQL Server 2022 and `02-verify.sql` passes. The first runs found three seed errors (a CTE column, an alias, `DATEADD` hours on a `DATE`) and one verify error; all fixed.
- Seed gaps against the catalogue are listed in `db/README.md` (no historical leases, identical pace curves each year so the prior-year delta is zero, no engineered scenarios, thin tours, orders and invoices, no failed feeds). They become Phase 3 inputs.
- **Schema revision 1 (ADR-011), after your first run:** `PublicId` kept on 16 API-named tables only; `DimDate.DateKey` is `YYYYMMDD`; `app.UserScopeGrant` has typed FKs per scope type; `CHECK` constraints on KPI-critical codes; no clock-dependent view columns. The first run found two seed binding errors (a CTE missing `PropertyName`, a wrong alias `n.n`); both fixed, and `db:check` now lints alias and column binding in the seed so that class of error is caught before you run it. The DimDate seed also now covers through 2031-12-31 (it stopped a day short).
- ADR-010 records the database-change approach (plain numbered scripts). ADR-001 now notes the TypeScript 7 trial.

### Phase 2: API foundation (two parts)

**Part 2a, platform and sign-in:**
- `server/CampusInsights.sln`: `Api`, `Application`, `Domain`, `Infrastructure`, `Semantics`, and test projects. Warnings as errors on the domain projects.
- Config: connection string and any secrets only via user-secrets or environment variables. The API refuses to start with missing required config.
- Sign-in and tokens as in D2, ported from `princess/server/Princess.Api/Auth/` (`AuthService`, `TokenService`, `PasswordHasher`, `RefreshCookie`, `ConfigureJwtBearer`, `CurrentUser`): login, refresh with rotation and family revocation, logout, lockout. Validation checks signature, issuer, audience and lifetime; the 16 demo users from catalogue section 7 are seeded with a shared demo password and their roles. Tokens carry `sub` and role only, never a BIGINT.
- Response envelopes (`data` + `meta`), RFC 9457 Problem Details with stable error codes and correlation ID, health probes (`/health/live`, `/health/ready`, unauthenticated, no secrets), Swagger from the contract, rate limits, CORS.
- Correlation ID and structured logging that never writes secrets, tokens or full parameter values.

**Part 2b, identity, scope and reference:**
- Server-side scope service: `app.UserScopeGrant` to an allowed set of regions, properties, vehicles, partners and projects; GUID to internal key resolution only here; scope applied in SQL.
- Endpoints: `/me`, `/workspace`, `/navigation`, `/filters/context`, `/me/preferences`, `/me/dashboard-layouts/{personaCode}`, `/regions`, `/markets`, `/universities`, `/campuses`, `/properties` (+ detail and `/inventory`), `/academic-years`, `/academic-terms`, `/metric-definitions` (+ detail).
- DTO mapping explicit (no entities returned). Contract tests: OpenAPI validates, `operationId`s are unique, every path ID is `format: uuid`, no numeric surrogate IDs, every protected route declares bearer security and a permission.
- Authorization tests per demo user: allowed and denied for properties, regions, exports (later) and direct-by-GUID lookup. Invalid, expired, wrong-audience and wrong-issuer tokens are rejected.

Exit (matches WP-05 exit): invalid JWT rejected; an out-of-scope GUID reveals nothing; no BIGINT in any response or error; all of that proven by tests that run without a browser.

### Phase 3: Semantic layer, leasing and occupancy (two parts)

**Part 3a:** registry, status model and the OCC metrics, with their fixtures. **Part 3b:** the LEA metrics and all leasing and occupancy endpoints. The bullets below are divided accordingly; the fixture and hand-calculation rule applies to both.

- Metric registry in code and in `ops.MetricDefinition`; status model (`CURRENT`, `PROVISIONAL`, `PARTIAL`, `STALE`, `FAILED`, `SYNTHETIC`) and certification flag per `02_KPI` section 1.
- Implement and certify: OCC-001..007 (rentable, offline, leased and physical occupancy, preleasing, available beds), LEA-006..012 and LEA-015 (executed leases, gross and net leased beds, pace, target attainment, prior-year delta at matched academic milestone, cancellation rate), plus the funnel metrics needed by the analyst view (LEA-001..005, LEA-013).
- Query objects over `sem` views and parameterized SQL; matched pace-day alignment (`03_...` section 3.3); ratio-of-sums at every aggregation level.
- Endpoints: `/analytics/leasing/summary|pace|funnel|stage-aging|cancellations`, `/analytics/occupancy/summary|trend|availability`.
- **Fixtures first:** a small fixed-seed dataset with one strong, one weak and one average property whose expected values are hand-calculated in a markdown table in `docs/kpi-fixtures.md`. Tests assert SQL results, API results and the fixture agree. Gross leases versus bed counts, and leased versus physical occupancy, are tested as separate quantities. Missing data returns `UNAVAILABLE`, never 0.
- Update the KPI dictionary where implementation forces a clarification (a change request, not a silent edit).

Exit (matches WP-03 and WP-04): every slice KPI equals its independently calculated value; portfolio percentages are weighted correctly.

### Phase 4: PWA shell and design system (two parts)

**Logo (supplied 2026-12-06):** `src/assets/campus-insights.png` (1254 px square, owl mascot in a navy and silver roundel). Phase 4a: the one `Logo` component renders it on the sign-in screen and the top bar; `src/assets/campus-insights.webp` (512 px, 70 kB) is what the page loads, because the PNG master is 2.3 MB; the PWA icons (192, 512 and a maskable 512) are derived from it in Phase 6a. The navy, blue and amber in the logo may suggest adjusting the `princess` palette tokens; decide in Phase 4a with the user's say.

**Part 4a, foundation:**
- Generated API types from the OpenAPI file (`npm run api:gen`; CI fails if the generated file is stale). `httpClient` with bearer token, Problem Details mapping and correlation ID. TanStack Query provider; query keys include scope, term, filters and role; cache cleared on sign-out.
- Sign-in screen, session handling and gate modelled on `princess/src/shared/ui/SignInScreen.tsx` and `princess/src/shared/auth` (`provider.ts`, `httpProvider.ts`), as set out in section 3.1: the same page structure and components, a demo-accounts list for the 16 personas instead of sign-up and reset flows, access token kept in memory, refresh through the httpOnly cookie, nothing long-lived in `localStorage`, silent refresh on expiry, a "session ended" banner, sign-out clears the query cache.
- App frame ported from `princess/src/shared/ui/Shell.tsx`, `PageHeader.tsx`, `PhoneMenu.tsx`, `HelpSheet.tsx` and the route-nav helpers (`stageNav.ts`, `screens.ts`, `scrollMemory.ts`, `pageTitle.ts`): skip link, sticky top bar, bottom tab bar on phone and left rail from 1024px, tab areas with colours, `main` focus and screen-reader announcement on each route change, Back button, scroll memory. Tabs come from the workspace configuration (stub list until Phase 8). Add the context bar from `Persona_UX` and `Phase2_Wireframes` section 2 (region or property, academic year and term, period, comparison, freshness; a chip plus sheet on phone). The persona switcher sits in the top bar for users with more than one persona.
- Visual foundation ported from `princess`: `@fontsource/figtree` (400, 500, 600, 700), `tokens.css`, `themes.css` (light, dark, high contrast), `base.css`, `layout.css`, `components.css`, `motion.css`, `print.css`; `useDialog`, `applySettings()`, text-size setting, boot splash, error boundary, build-only CSP. Write `docs/design-language.md` (palette derived from a one-time look at the external site you named, plus the shell wireframes), using the **same colouring as `princess`** (its palette in `tokens.css` and `themes.css`, copied across), with status colours that carry a non-colour cue, and wire the `contrast` script in.

**Part 4b, shared widgets** (each with Loading, Empty, Error, Stale, Partial, Unauthorized and Illustrative states, per API guide section 5.7):
- `KpiCard`, `KpiStrip`, `ChartWidget` (line, area, bar, stacked bar, funnel; null renders as a gap, not zero; text alternative), `DataTable` (cards on phone), `RankingList`, `TrustBadge`, `MetricDefinitionPopover`, `ExceptionList`, `ActionQueue`, `WidgetRenderer` that maps a `DashboardData` payload to widgets.
- Chart library spike with a bundle-size and accessibility comparison; decision recorded as an ADR.
- Pure logic (formatting, favourability display, filter model, query-key builders) as framework-free modules with node-environment tests.

Exit: a signed-in user sees the shell with a real `/me` and `/workspace`, the context bar driven by `/filters/context`, and a widget gallery route (dev only) that renders every state from fixtures.

**Phase 4a notes (built 2026-12-07; `npm run test`, `lint`, `npx tsc -b`, `build`, `bundle:check`, `contrast`, `api:gen:check` and `standalone:check` pass; no browser testing, per `CLAUDE.md`).**

- **Shipped.**
  - *Visual foundation* (`src/styles/`): `tokens.css` (adds the three elevation steps), `themes.css` (light, dark and the two high-contrast variants, with the `princess` palette copied across and five area colours: blue, teal, pink, gold, plum), `base.css`, `layout.css`, `components.css`, `motion.css`, `print.css`. They are written lean from the `princess` structure, without its cruise-specific rules. `docs/design-language.md` records the palette, the shell and the rules.
  - *Design modules* (`src/shared/design/`): `contrast.ts` (WCAG maths and the 77 token pairs), `palettes.ts`, `textSize.ts`. `contrast.test.ts` reads `themes.css` and fails if any pair drops below 4.5:1 text, 3:1 control, or 7:1 text in the high-contrast themes. `npm run contrast` now runs it.
  - *Settings* (`src/shared/settings/`): text size, theme (light, dark, auto), contrast and reduce-motion, per device through `deviceStorage`; `applySettings()` writes them on `<html>` before the first render; `useSettings`, `useDialog` (focus trap, Escape, focus return) and `useOnline` ported.
  - *API client* (`src/shared/api/`): `schema.d.ts` generated from the OpenAPI file (`npm run api:gen`; `npm run api:gen:check` fails when stale), `http.ts` (bearer token, one silent refresh on 401, timeout, offline), `errors.ts` (Problem Details to `ApiError`, with the correlation id as the reference), `types.ts` (named schema types), `endpoints.ts` (`/me`, `/workspace`, `/filters/context`), `queryKeys.ts` (every key starts with user and persona, analytics keys add scope, term and filters), `queryClient.ts` (retry only what can succeed).
  - *Sign-in and session* (`src/shared/auth/`, `shared/ui/SignInScreen.tsx`): access token in memory, refresh through the httpOnly cookie (`X-CI-Cookie: session|persist`), a marker (never a token) in session or device storage so the app knows to try restoring, a "session ended" banner, sign-out clears the query cache (also when the session ends any other way). React Hook Form and Zod on the form; a **demo accounts** list for the 16 personas (checked against `docs/demo-accounts.md` by a test) signs in with one tap; 
  - *App frame* (`src/app/shell/Shell.tsx`, `src/app/routes/`): skip link, sticky top bar, context bar, bottom tab bar on phones and left rail from 1024px, area colours, `main` focus plus a screen-reader announcement and document title on each route change, `PageHeader` with Back, scroll memory, offline note, Help sheet (data-label legend, definitions note, who to ask), lazy screens, error boundary. Tabs come from the server's `/workspace` navigation (already permission-filtered); `FALLBACK_TABS` (Home, Me) show if it cannot load. A persona switcher appears in the top bar for users with more than one role.
  - *Context bar* (`src/shared/context/contextModel.ts`, `shared/ui/ContextBar.tsx`): scope (region or property), academic year and term type, comparison, and the response's own freshness. A row of values with a **Change view** button from 600px; one chip on a phone; both open the same sheet. The model is framework-free and tested (reconcile keeps the selection possible: a property outside the region, an unknown year or a term type the year lacks is replaced).
  - *Screens*: Home (reads `/me` and `/workspace`), Performance, Work and Analysis (honest "coming in Phase N" pages), Me (profile, display settings, sign-out), Display settings, Not found.
  - *Guards*: `src/gates/architecture.test.ts` (browser storage only through `deviceStorage`; `shared` imports neither `features` nor `app`; features do not import `app` or each other; framework-free modules do not import React; no in-browser mock API).
- **Changes from the plan.** (1) **Search and notifications are not in the top bar yet.** They have no destination until their features exist, and a dead control is worse than none; each joins the bar with its feature. (2) **The top bar shows on phones too** (brand, persona switcher, Help, Me), where `princess` hides it behind a menu button: Campus Insights has few top-bar actions and a persistent Help is a stated requirement. (3) **Palette:** the `princess` palette is kept for now, as agreed; adjusting it toward the logo's navy, blue and amber is still an open decision for you. (4) **Not ported:** the welcome and tour (Phase 6b, as planned), the update banner (Phase 6a, with the service worker) and `ServiceNotice` (nothing to announce yet). (5) **`openapi-typescript` needs `legacy-peer-deps=true` (set in `.npmrc`, so `npm ci` in CI agrees)**: it declares a TypeScript 5 peer, and works against our TypeScript 6.0.3 (generation and `api:gen:check` pass). (6) The `contrast` script runs the Vitest suite rather than a separate script, so CI and `npm run test` agree. (7) Comparison options are display state for now (`PRIOR_YEAR`, `NONE`); the analytics endpoints take it in Phase 5a.
- **Needs you (not browser-tested by me).** Start the API and `npm run dev`, sign in as a demo user and look at: the sign-in page, the shell at phone, tablet and desktop widths, the three themes and the text sizes, and the context sheet. Tell me anything that looks off and I will fix it before 4b. Run list: API `dotnet run` (or your usual launch profile), then `npm run dev` and open the Vite address.
- **Carried to 4b:** the `Skeleton`, `Banner`, `Card`, `Button` and `Field` primitives exist; 4b adds the widget set, the chart spike and the widget gallery. The exit condition for Phase 4 (a real `/me` and `/workspace` in the shell, the context bar from `/filters/context`) is met by 4a; the gallery route is 4b's.

**Phase 4b notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `bundle:check`, `contrast` and `standalone:check` pass; no browser testing, per `CLAUDE.md`).**

- **Shipped.**
  - *Logic* (`src/shared/widgets/logic/`, framework-free, 60+ node tests): `format.ts` (units from both `MetricValue` and `MetricResult`; a missing value is "Not available", never 0; signed variances), `favourability.ts` (direction and good-or-bad kept separate, in words and a symbol), `trust.ts` (data status and certification labels matching the Help legend; unknown values count as Not certified), `widgetState.ts` (one state contract: loading, ready, empty, error, unauthorized, stale, partial, illustrative, with copy and when retry is offered), `chart.ts` (ticks, scales, line segments with gaps, grouped and stacked bars, funnel steps, text alternative), `table.ts` (sort with missing last, cell text, phone cards), `widgetModel.ts` (priority order, unknown types dropped, internal routes only), `adapt.ts`.
  - *Components* (`src/shared/widgets/ui/`): `KpiCard`, `KpiStrip`, `ChartWidget` (SVG; summary text plus a "View as a table" disclosure), `DataTable` (table from 600px, cards below), `RankingList`, `ExceptionList`, `ActionQueue`, `TrustBadge`, `MetricDefinitionPopover`, `WidgetFrame` (the state wrapper), `WidgetRenderer` (maps `DashboardData` to widgets). Styles in `src/styles/widgets.css`.
  - *Chart decision:* spike measured Recharts at about 121 kB gzip over the React baseline against a 60 kB screen budget, so charts are hand-built SVG. See `docs/adr/012-charts-hand-built-svg.md`.
  - *Gallery:* `/dev/widgets` (`src/features/gallery`), registered only when `import.meta.env.DEV`; the production build emits no gallery chunk. Pick any state to wrap every widget in it. Fixtures are in `features/gallery/fixtures.ts`.
- **Changes from the plan.** (1) Requested during this phase and added outside the plan: an **About page** (`/about`, an executive summary) opened from the logo in the sign-in page, top bar and desktop rail, with Back returning to where you came from (the sign-in page when signed out; the router now wraps the signed-out screens too). The "shares one public demo password" sentence was removed from the sign-in page, and the logo has a hover grow and shadow. (2) The password reveal button now sits inside the field border, and the Me page buttons stack on separate lines. (3) **Charts are not interactive yet: this is a requirement, scheduled for Phase 5b** (see the 5b note below). Today they have a written summary and a "View as a table" disclosure only, no tooltips or zoom; `SCATTER` is in the API enum and is not drawn (it falls back to a line). (4) `ExceptionList` and `ActionQueue` take the typed `ExceptionSummary` and `ActionSummary` shapes; `RANKING` items are read from the widget's free-form `items` by `label` or `name`, `value`, `unit`, `note` and `route`, which the API contract does not yet fix (decide in Phase 5a). (5) `PERCENT` on `MetricValue` is assumed to be a ratio as a decimal, as for `MetricResult`; the server's `displayValue` wins when present.
- **Needs you (not browser-tested by me).** `npm run dev`, sign in, open `/dev/widgets` and check each state at phone, tablet and desktop widths in all three themes; click the logo on the sign-in page and in the shell.

**Phase 5a notes (built 2026-12-06; `api:gen`, `api:gen:check`, `npm run test`, `lint`, `npx tsc -b` and `standalone:check` pass; the .NET build and tests are yours to run, per `CLAUDE.md`).**

- **Shipped.** `GET /dashboards/leasing`, `/dashboards/regional`, `/dashboards/property` (`Endpoints/DashboardEndpoints.cs`), one call per page. `DashboardService` composes `ILeasingService` and `IOccupancyService` (it has no store and no calculation, so scope is enforced exactly where the services enforce it) and merges their quality: the weakest status and freshness win, each warning appears once. `DashboardBuilder` is pure and turns results into `DashboardData`: KPI cards with prior-year variance, trend and favourability (pace only), a pace-curve line chart, an occupancy-trend line chart, a stage-aging bar chart, a pace ranking, a property comparison table and a funnel table. Lease execution (pace, net leased, leased occupancy) and physical occupancy are separate cards on the property page. Contracts are in `Contracts/DashboardContracts.cs`; OpenAPI, the generated `schema.d.ts`, the API reference (5.2.1) and `docs/kpi-fixtures.md` section 12 are updated. Tests: `DashboardTests.cs` (builder, merge, permissions, values from the fixtures, scope and 404s, no internal keys).
- **Decisions.** (1) The RANKING item shape the 4b note left open is fixed: `{ label, value, unit, note, route, propertyId }`, documented on `Widget.items`. (2) Property route for ranking and table links is `/performance/properties/{propertyId}`, which Phase 5c implements. (3) All three need `PORTFOLIO.READ` and `LEASING.READ` (the plan table said `PORTFOLIO.READ` only; the pages contain leasing metrics, and the analytics endpoints already require `LEASING.READ`). (4) `property` requires `propertyId` (400 without it); an out-of-scope or unknown one is 404. (5) The OpenAPI parameters for these three changed from `academicTermId` and `comparison` (never implemented) to the analytics query. (6) `MetricValue` gained `PERCENT_POINTS` and `unavailableReason`. (7) `priorityExceptions` and `actionQueue` are absent until Phase 7. (8) No funnel chart: the funnel stages have different eligible cohorts, so a nested-bar funnel would mislead; it is a table plus the two conversion rates. Presentation constants (`DashboardParameters`) are untuned.

**Phase 5b notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build` and `standalone:check` pass; no browser testing, per `CLAUDE.md`).**

- **Shipped.** (1) The leasing analyst workspace is the **Performance** tab (`features/performance/ui/PerformanceScreen.tsx`): one `GET /dashboards/leasing` call through `useDashboard` (`hooks/`), keyed by user, persona and filters, rendered by `WidgetRenderer` under a trust badge and as-of line, with loading, error (retry) and unauthorized states. The term selector, scope and comparison are the context bar's. (2) **Chart interactivity**: pointer hover, tap or click to pin (tap the pinned point again to clear), arrow keys, Home and End to move, Enter to pin, Escape to clear, a crosshair or band highlight and ringed points, a readout (period, one row per visible series, "No value" for a gap, as-of date), legend buttons that hide and show a series (the last visible series cannot be hidden), and a polite live region that announces keyboard and pinned reads. The maths is in `shared/widgets/logic/chartInteraction.ts` with node tests; the funnel is a list and has no plot. (3) `logic/dashboardQuery.ts` builds the request from the selection and applies "No comparison" by removing variance, prior value and trend from the cards.
- **Changes from the plan.** (1) The analyst workspace has no separate route: Performance is the landing for every persona with `PORTFOLIO.READ`, and Phase 5c will point the regional manager at `/dashboards/regional`. (2) The comparison choice is not sent to the API (the server always returns prior-year variance); the client hides it. (3) The plot uses `role="application"` with two `jsx-a11y` rules switched off for the file, with the reason in a comment. (4) No zoom or brushing: the leasing screens did not need it, so ADR-012 stands. (5) Drill-down links from the ranking and comparison table go to `/performance/properties/{propertyId}`, which shows "not found" until Phase 5c.
- **Untuned.** None added.

**Phase 5c notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build` and `standalone:check` pass; no browser testing).**

- **Shipped.** (1) **Regional briefing** and **leasing** are two views of the Performance tab (`?view=regional|leasing`, a sub-navigation under the header); a regional manager opens the regional view first (`logic/pages.ts`). (2) **Property detail** at `/performance/properties/:propertyId` (`ui/PropertyScreen.tsx`): a non-GUID in the address is "not found" before any call, and an out-of-scope or unknown property comes back 404 from the API and is shown as "not available to you", the same text for both. The sources of the cards are the server's (lease execution and physical occupancy are separate cards; each card's definition is one tap away). (3) **Scenario switcher** (`ui/ScenarioSwitcher.tsx`, `logic/scenarios.ts`): SCN-001, 005, 009 and 015 mapped to W-004, E-004, E-002 and W-003; picking one sets the context bar's region and property, shows the catalogue's expected result and a "Synthetic" label; a scenario whose property is outside the user's scope is listed but disabled with the reason. (4) `DashboardBody` is the shared loading, failure and content block; `useDashboard` takes an override for the property id.
- **Changes from the plan.** (1) Scenario results are described, not asserted: the screen cannot check them against the data, so the fixtures and the database seed remain the proof. (2) The switcher shows only when the user can see at least one scenario property. (3) The Home page text still says dashboards are coming; Phase 8 replaces Home.
- **Release gate R3 (the backlog's 15.3).** Covered by tests or built: KPIs equal the fixtures (`DashboardTests.cs`, your earlier `dotnet test`), scope and 404 tests (5a), no internal keys in dashboard JSON (5a test), phone, tablet and desktop layouts use the shared shell, every widget state exists in the gallery. **Yours to run:** provision from scripts and sign in as `demo.regional.east`, `demo.analyst` and `demo.pm.e001`, open each scenario, and paste a direct `/performance/properties/<id>` URL for a property outside each user's scope (expect "not available to you"); P95 under a demo load is **not measured yet** and is carried to Phase 6b with the performance budgets; the 5a `dotnet build` and `dotnet test` result is still to be recorded.
- **Untuned.** None added.

- **Needs you.** Run list below.

```
cd server
dotnet build
dotnet test
```

No SQL script changes in this part. Optional smoke test: sign in as an analyst and open `/api/v1/dashboards/leasing`, `/regional`, and `/property?propertyId=<a property id from /properties>` in the API's Swagger UI.

### Phase 5: Vertical slice, analyst, regional manager, property detail (three parts)

**Part 5a:** the composite dashboard endpoints and their tests. **Part 5b:** the leasing analyst workspace, **including chart interactivity**: every chart must be interactive (product owner requirement, 2026-12-06), so before 5b exits `ChartWidget` gains a hover, touch and keyboard-focus readout (value, series, period and as-of for the point under the pointer or focus; missing points say "No value"), a crosshair or highlighted point, legend toggles to show or hide a series, and tap-to-pin on phones. The pointer maths (nearest point, band hit-testing, toggle state) goes in `shared/widgets/logic/` with node tests; the readout is also announced to screen readers (`aria-live`, polite) and respects reduced motion. Zoom or brushing is optional and only if the analyst screens need it (revisit ADR-012 if so). **Part 5c:** regional manager and property detail screens, the scenario switcher and the release gate below.

Release R3. Implements Epic E10 (`E10-S02..S09`).

- `/dashboards/leasing` and `/dashboards/regional` composite endpoints (analyst, regional manager) and `/dashboards/property` read-only detail.
- Screens: Leasing analyst workspace (portfolio pace, trend, property ranking, term selector, prior-cycle comparison, funnel, drill-down), Regional manager briefing and property comparison (P05-S01..S03), property detail (inventory, leasing pace, cancellation, availability; lease execution versus physical occupancy visibly distinct; metric definitions one tap away).
- Direct-URL and direct-API checks for an out-of-scope property for every demo user in the slice.
- Scenario switcher for the demo (SCN-001, SCN-005, SCN-009, SCN-015 are the leasing ones), each labelled synthetic with its expected result.

Exit (the backlog's 15.3 gate): clean environment provisions from documented scripts; KPIs match fixtures; JWT and scope tests pass; no BIGINT in any client-visible artifact; works at phone, tablet and desktop widths; every state demonstrated; P95 measured under a defined demo load and any miss documented; the journey runs without manual database edits.

### Phase 6: PWA hardening and demo release (two parts)

**Part 6a:** manifest, service worker, data classification, offline and stale UI. **Part 6b:** accessibility pass, budgets, observability baseline, demo reset and script.

Release v0.1. Epic E18 and WP-07.

- Manifest, icons, theme, `vite-plugin-pwa` with a versioned app-shell cache; **no API response in any cache** (a `gates/` test enforces the Workbox config); update prompt; offline page; online/offline and "data as of" indicators.
- Data classification table (`docs/data-classification.md`) and the offline policy written down (E18-S03 is P0).
- Accessibility pass (keyboard, focus, Escape, reduced motion, screen-reader names for charts) and the contrast report; bundle budget check script; lazy-loaded charts; widgets fail independently.
- Demo reset command, scenario selector, demo script (`docs/demo-script.md`) from catalogue section 12 steps 1 to 3, fictional-data disclaimer, limitations list.
- Observability baseline: request metrics, SQL timing, correlation across API and SQL, a liveness view for the demo.

**Phase 6a notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `bundle:check` and `standalone:check` pass; no browser testing).**

- **Shipped.** (1) `vite-plugin-pwa` with `registerType: 'prompt'`, configured only in `pwa.config.ts` (manifest, icons, precache of static asset types, `index.html` navigation fallback with `/api/` denied, no `runtimeCaching`, no imported worker scripts). (2) Icons derived from the logo with `sharp` (192, 512, maskable 512 on the brand navy, 180 Apple touch icon) in `public/`. (3) `shared/runtime/update.ts` plus `UpdateBanner` in the shell notes ("A new version is ready", Update now); registration in `main.tsx` in production builds only. (4) `docs/data-classification.md`, the data classes and the offline policy. (5) `src/gates/pwa.test.ts` enforces the worker policy; `update.test.ts` covers the update state. The online/offline note and "data as of" already existed (4a, 4b).
- **Changes from the plan.** (1) No separate offline page: the app shell itself opens offline and says so, which keeps one code path. (2) The update module lives in `shared/` (not `app/`) because the banner is a shared primitive and `shared/` may not import `app/`. (3) `pwa.config.ts` sits at the repo root so the gate test can import it; `tsconfig.node.json` includes it. (4) No manifest shortcuts yet: there are no stable deep links worth pinning before Phase 7.
- **Untuned.** None added.
- **Needs you.** `npm run build && npm run preview`, open in Chrome, check DevTools Application: manifest valid, service worker active, install offered; go offline and reload (shell opens, offline note shows, no figures); confirm Cache Storage holds no `/api` entries.

**Phase 6b notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `bundle:check`, `api:gen:check` and `standalone:check` pass; no browser testing; .NET not built by me).**

- **Shipped.** (1) **Observability baseline:** `Services/RequestMetrics.cs` (per-route count, 5xx count, mean, max and a 95th percentile over the last 200 requests; keys are route patterns, never paths) and `RequestTimingMiddleware` (after the correlation middleware, so each log line carries the correlation id; a request over 1000 ms logs a warning; health probes excluded). `GET /api/v1/ops/request-metrics` (`ADMIN.DATA`, `getRequestMetrics`) is the demo's liveness view, with the OpenAPI path and schemas, the API reference row and regenerated types. (2) **Widgets fail independently:** `WidgetBoundary` wraps each widget in `WidgetRenderer`. (3) **First-run welcome** (`WelcomeDialog`, `shared/welcome/welcome.ts`, once per device through `deviceStorage`). (4) **`docs/demo-script.md`** with the reset step, the steps that exist, and the limitations list. (5) Tests: `RequestMetricsTests.cs`, `welcome.test.ts`.
- **Already in place and re-checked.** Lazy screens and chart code in separate chunks and the bundle budget (`bundle:check`: first load 139 kB gzip of 250, largest screen chunk 10 kB of 60); reduced-motion in `motion.css` and `base.css`; the chart's accessible name, description and keyboard explorer; focus-trapped dialogs that close on Escape; the contrast test over every declared pair; the demo reset (`db/reset-db.ps1`) and scenario switcher (5c).
- **Changes from the plan.** (1) **SQL timing and API-to-SQL correlation are not built.** Dapper calls are not intercepted anywhere today, and wrapping every connection to time commands is a larger change than a baseline needs; request time is dominated by SQL here, so the per-route figures stand in. Carried to Phase 15b. (2) **No separate accessibility audit tool run:** the project forbids browser testing, so the screen-reader and keyboard walk-through is yours (list below). (3) **P95 under a defined demo load is still not measured**, which gate R3 asked for; the new endpoint is how to read it after a scripted run. (4) Demo script covers the steps that exist; steps 1 to 3 are reduced as noted in it.
- **Untuned.** `RequestMetrics.WindowSize` (200) and `SlowRequestMs` (1000).
- **Needs you.** Run list below, then a keyboard and screen-reader pass of sign-in, Performance and a property page, and the demo script once end to end.

```
cd server
dotnet build
dotnet test
```

Then sign in as `demo.dataadmin`, use the app for a minute, and open `GET /api/v1/ops/request-metrics` (Swagger, if enabled, with the access token): routes should list with counts and timings, and no identifiers in any route.

Exit: the demo journey completes from a reset database; install works on phone and desktop; offline shows the shell with a clear "live data unavailable" state.

### Phase 7: Property manager cockpit, exceptions, actions (two parts)

**Part 7a:** rules, lifecycle, assignment, audit, notifications API and tests. **Part 7b:** the mobile-first property manager workspace.

Epics E13 and E11-S06; screens `P06-S01..S07`.

- Exception rules (versioned thresholds), exception lifecycle (new to resolved/dismissed/reopened), action assignment, comments, links to the metric, property and period evidence by GUID, overdue queue. `/exceptions`, `/actions`, `/actions/{id}/comments`, `/notifications` (in-app only).
- Mobile-first property briefing, leasing and applications, occupancy and readiness, actions and follow-ups, weekly and monthly review. Quick acknowledgement and note from a phone; **no offline write queue**.
- Audit events (`audit.AuditEvent`) for every state change; permission tests for who may assign and close.
- Cross-persona flow from regional manager exception to property manager action to resolution (Phase2 wireframes section 9).


**Phase 7a notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `api:gen:check` and `standalone:check` pass; .NET not built by me).**

- **Shipped.** `Contracts/ActionContracts.cs`; `Domain/Lifecycle.cs` (pure rules: exception OPEN, IN_PROGRESS, RESOLVED, DISMISSED with reopen as a move back to OPEN; action OPEN, IN_PROGRESS, BLOCKED, COMPLETED, CANCELLED; overdue); `Data/ActionStore.cs` (Dapper, every read joins `app.fnAllowedProperty`, every write re-checks scope in its own SQL, assignee resolved inside a transaction); `Services/ActionService.cs` (validation, lifecycle, audit); `Endpoints/ActionEndpoints.cs`. Endpoints: `GET/POST /exceptions`, `GET/PATCH /exceptions/{id}`, `GET/POST /actions`, `GET/PATCH /actions/{id}`, `POST /actions/{id}/comments`, `GET /notifications`, `POST /notifications/{id}/read`. Reads need `PORTFOLIO.READ`, writes `ACTIONS.WRITE`. No schema change and no seed change.
- **Who may do what.** Anyone with `ACTIONS.WRITE` who can see the property may create, assign, update, comment and close; an exception or action outside scope is a 404. An assignee must be an active user who can themselves see the property (otherwise 400 on `assignedToUserId`). Notifications (in-app) are created on assignment and on a comment for the assignee and creator, never for the author, and belong to their recipient alone.
- **Audit.** `EXCEPTION_CREATED`, `EXCEPTION_STATUS_CHANGED`, `EXCEPTION_REOPENED`, `ACTION_CREATED`, `ACTION_STATUS_CHANGED`, `ACTION_REOPENED`, `ACTION_ASSIGNED`, `ACTION_UPDATED`, `ACTION_COMMENTED` (the comment text is not copied into the audit row). Metadata holds codes, statuses and public GUIDs only.
- **Changes from the plan and the contract.** (1) **No versioned exception rules or rule evaluation.** The schema has no rule tables and the exceptions are seeded or raised manually; a rules engine needs its own tables and a scheduler, so it moves to Phase 15a with data operations. (2) **Severity and priority are LOW, MEDIUM, HIGH, CRITICAL** (the schema's CHECK values): the contract's `INFO` and `URGENT` are removed. (3) **New operation `updateException`** (`PATCH /exceptions/{id}`): the contract had no way to move an exception through its lifecycle. (4) **Creates return 201**, not 200. (5) **No idempotency-key support** (`x-idempotency-key-supported` stays in the contract but is not honoured; a retried create makes a second record), carried to Phase 11a. (6) A due date or assignee cannot be cleared by PATCH (null means no change). (7) Exceptions and actions need a property (no project-only records yet). (8) `GET /actions` takes `assignedToMe` and treats the contract's `severity` query as the priority filter. (9) The regional manager to property manager flow (SCN-004 style) is possible through the API, but the seeded exceptions sit on West, South and Central properties, so the demo will create its own exception on an East property; the screens are Phase 7b.
- **Untuned.** `ActionService.DefaultPageSize` (25) and `MaxPageSize` (100), the same as the reference lists.
- **Needs you.** Run list below.

```
cd server
dotnet build
dotnet test
```

Then, as `demo.regional.east`, `POST /api/v1/exceptions` for an East property from `GET /api/v1/properties`, `POST /api/v1/actions` for it assigned to the `demo.pm.e001` user id (from `GET /api/v1/me` as that user), and `PATCH` the action to `COMPLETED` and the exception to `RESOLVED`. Sign in as `demo.pm.e001`: `GET /api/v1/notifications` shows the assignment; `GET /api/v1/exceptions/{id}` of a West exception is 404. Check `audit.AuditEvent` has the rows (`SELECT TOP 20 * FROM audit.AuditEvent ORDER BY AuditEventKey DESC`).

Exit: SCN-004 style story works end to end across two users; audit rows exist; actions cannot be touched out of scope.

**Phase 7b notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build` and `standalone:check` pass; not yet seen in a browser).**

- **Shipped.** The Work tab, `src/features/work/`: `WorkScreen` (Actions, Exceptions, Notifications sections; action views Assigned to me, All in my scope, Overdue, Blocked, Recently completed), `ActionScreen` (`/work/actions/:id`: facts, the moves the lifecycle allows, add a note), `ExceptionScreen` (`/work/exceptions/:id`: facts, moves with an optional note, its actions, new action linked to it), `NewActionDialog` (title, property, priority, due date, details, "Assign to me"). Pure rules in `logic/workRules.ts` (moves mirror `Lifecycle.cs`, view filtering and ordering, due-date check, GUID check) and `logic/problemText.ts` (plain wording for failures), both unit tested. Shared additions: `http.patch`, the work endpoint calls in `shared/api/endpoints.ts`, `queryKeys.work` (one prefix, invalidated after any write), a `Plus` icon. The old placeholder under `features/performance/ui` is gone.
- **Changes from the plan.** (1) Of the seven P06 screens, 7b delivers P06-S05 (actions and follow-ups) plus exceptions and notifications; the briefing, leasing, occupancy and review screens already exist as the Home and Performance dashboards, and **work orders (P06-S04) wait for Phase 10a** (no work-order data yet). The weekly and monthly review screens (S06, S07) are not built. (2) **No note history:** `GET /actions/{id}` does not return comments, so notes you add show only for the current visit. (3) **Assignment is "Assign to me" only**: there is no user directory endpoint, so reassigning to someone else needs a later endpoint. (4) Overdue, blocked and completed views are filtered in the client from the scope list (page size 100); a "showing the first N" note appears when the server says there is more. (5) Notification links go to `/work/actions/<relatedEntityId>`; the server's `targetRoute` is ignored. (6) Buttons are hidden for moves the lifecycle forbids, but permission is the server's: a refused write shows a plain message and changes nothing. No offline write queue (writes say "you are offline, nothing was saved").
- **Needs you.** After the 7a `dotnet build` and `dotnet test`: start the API and `npm run dev`, sign in as `demo.regional.east`, create an exception through Swagger for an East property (the UI has no exception-create form), open Work, then raise an action from the exception and assign it to yourself. Sign in as `demo.pm.e001` and check the notification, the action under Assigned to me, a note and Complete.

### Phase 8: Persona workspace framework: executive and COO (M)

- Server-controlled, versioned workspace configuration (home route, widget set, default filters, permitted actions; users with several personas pick one). `E11-S01`.
- Executive cockpit (portfolio scorecard, material movements, exception queue, briefing) and COO operations cockpit; shared widgets only, no new components except where a doc requires them.
- Persona-by-persona navigation and the all-users allowed/denied matrix extended to the new routes.

Exit: adding a persona dashboard is a configuration change plus any new widget payloads, demonstrated by P01 and P02.

**Phase 8 notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `api:gen:check`, `standalone:check` and `bundle:check` pass; .NET not built by me; not yet seen in a browser).**

- **Shipped.** *Server:* `Domain/WorkspaceCatalog.cs` (pure, versioned per-persona configuration: home dashboard, widget keys, tabs, default filters, permitted actions; EXECUTIVE and COO entries, everyone else gets `Default`), `NavigationRules.For(config, permissions)`, `WorkspaceData` extended (`configVersion`, `homeDashboard`, `homeWidgets`, `defaultFilters`, `permittedActions`; OpenAPI and `schema.d.ts` regenerated), `DashboardBuilder.Executive` and `.Operations`, `DashboardService.ExecutiveAsync` and `.OperationsAsync`, and `GET /dashboards/executive|operations` (`PORTFOLIO.READ` and `LEASING.READ`). The exception and action queues come from `IActionService`, so scope stays in the store. *Client:* Home draws `CockpitHome` when the workspace names a cockpit, keeps only the configured widgets in the configured order (`features/home/logic/home.ts`), and applies the configured default comparison (`withDefaults` in `contextModel.ts`). *Tests:* `WorkspaceCatalogTests`, `CockpitApiTests` (content, scope, no internal keys, workspace payload, and an allow/deny matrix of four users plus anonymous over the old and new routes), `home.test.ts`, `withDefaults` tests.
- **Changes from the plan.** (1) The cockpits reuse the shared widgets only: KPI strip, narrative, table, ranking, line chart, exception list and action queue already existed, so no new component was built. (2) `useDashboard`, `DashboardBody` and `dashboardQuery` moved from `features/performance` to `shared/widgets` because Home (another feature) needs them and features may not import each other; `DashboardBody` gained an optional `arrange` prop. (3) The endpoints need `LEASING.READ` as well as `PORTFOLIO.READ` (the OpenAPI file said `PORTFOLIO.READ` only; it now matches), because every number on them is a leasing or occupancy metric. (4) The scorecard is per property: a per-region roll-up would need a ratio of sums the builder must not compute. (5) Executive and operations lists are capped at `CockpitListLimit` (8) and say how many exist; the action count comes from one read of the scope list (page size 100), the same limit as the Work tab. (6) The COO cockpit has no work orders or SLA yet (Phase 10a). (7) Persona switching already existed from Phase 4a; a user with several personas gets each persona's own home from the workspace call.
- **Starting values (untuned).** `MaterialMovementPoints` = 3 and `CockpitListLimit` = 8, listed in `docs/kpi-fixtures.md` section 12.
- **Noticed, not changed.** The top-level `kpis` of the leasing, regional and property dashboards are not drawn by `WidgetRenderer` (it draws `widgets` only; only the property page's `inventory` strip is a widget). The cockpits put their cards in a KPI strip widget, so they are unaffected. Worth a look before Phase 9.
- **Needs you.** `dotnet build`, then `dotnet test`. Then start the API and `npm run dev`, sign in as `demo.ceo` and `demo.coo` (Home should be each cockpit), then `demo.analyst` (plain Home) and `demo.dataadmin` (Home and Me only). Create an exception through Swagger for an East property first to see the exception queue filled.

### Phase 9: Finance (two parts)

**Part 9a:** mapping, KPIs, endpoints, reconciliation tests. **Part 9b:** the finance workspace and drill-down.

Epic E12, and the CFO workspace.

- Certify FIN-001..013 and REV metrics needed: operating revenue, expenses, NOI and margin, budget and forecast variances (category-aware favourability, zero-budget case), per-bed rates, receivable aging aggregates (no resident PII).
- Account-to-category mapping with effective dating; unmapped accounts block certification. Provisional/closed/restated period status.
- Endpoints: `/analytics/finance/*`, `/analytics/receivables/aging`, `/dashboards/finance`. NOI variance bridge whose parts reconcile to the total (SCN-002, SCN-006, SCN-013).
- Finance workspace: actual vs budget vs forecast, P&L, bridge, drill to account detail (restricted by `FINANCE.READ` and scope).

Exit: totals reconcile to transaction facts; bridge has no double counting; every finance number shows basis, period, currency and certification state.

**Phase 9 notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `db:check`, `api:gen:check`, `standalone:check` and `bundle:check` pass; .NET and SQL not run by me; not yet seen in a browser).**

- **Shipped.** `dw.AccountMapping` (effective-dated, approved rows only), `dw.FinancialPeriodStatus`, and the `sem.fnFinanceActuals|Budget|Forecast` and `sem.fnReceivablesAsOf` functions; 16 registry rows (FIN-001..013, REV-007, REV-008, REV-010); `FinanceCalculator`, `FinanceStore`, `FinanceService`; `/analytics/finance/summary|profit-and-loss|variance-bridge|account-detail`, `/analytics/receivables/aging` and `/dashboards/finance`, all `FINANCE.READ`; the `FINANCE` persona (home, Finance tab, Work, Me); client `features/finance/` (`/finance`, `/finance/properties/:propertyId`).
- **Rules.** Ratios are ratios of sums. The bridge is computed per (class, category), so its parts equal the NOI variance exactly. A result is PROVISIONAL when an account is unmapped or a month is not CLOSED/RESTATED. Every finance response carries a basis: period, currency, budget and forecast versions, period statuses, unmapped accounts, certification.
- **Changes from the plan.** (1) Account detail is account-by-month aggregates, not transaction rows: transactions have no public id, and an internal key must not be serialised. The old OpenAPI stub's `transactionId` is gone. (2) The finance persona has no leasing permissions, so it has no Performance or Analysis tab. (3) FIN-009 is actual minus forecast; forecast against budget is not built. (4) Added a seeded FY2026 forecast V2 so actual-versus-forecast overlaps. (5) FIN-008's definition now reads as a share of any absolute budget line, not NOI only.
- **Not built.** FIN-014..018, `/analytics/finance/noi|forecast|cash-applications`, a finance tab for other personas.
- **Starting values (untuned).** Listed in `docs/kpi-fixtures.md` section 13.
- **Noticed, not changed.** KpiCard prints "vs {comparisonLabel}" and the leasing label already starts with "vs", giving "vs vs".
- **Needs you.** `cd server; dotnet build; dotnet test`. Reset the database (`./db/reset-db.ps1`, which destroys all data; every `02-verify.sql` row must PASS), then run `db/fixtures/finance-fixture.sql` (every row PASS, nothing left behind). Start the API and `npm run dev`, sign in as `demo.cfo`: Home is the finance briefing, the Finance tab shows the bridge, and a property in the ranking opens its drill-down. `demo.analyst` must get 403 on `/api/v1/dashboards/finance` (Swagger: https://localhost:7143/swagger).

### Phase 10: Operations, facilities, marketing (two parts)

**Part 10a:** work orders, turns and readiness (facilities API and screens). **Part 10b:** marketing channels and the remaining regional manager screens.

- Work-order backlog and SLA (distinct work orders, not event rows), unit-turn readiness and days to ready, future availability exposure; marketing channel spend and cost-per-lead/application/lease with attribution caveats.
- `/analytics/facilities/*`, `/analytics/marketing/channels`, `/dashboards/facilities`, `/dashboards/marketing`; regional manager screens that were deferred (P05-S04 to S06).
- Scenarios SCN-004, SCN-014.

**Phase 10 notes (built 2026-12-06; `npm run test`, `lint`, `npx tsc -b`, `build`, `db:check`, `api:gen:check`, `standalone:check` and `bundle:check` pass; .NET and SQL not run by me; not yet seen in a browser).**

- **Shipped.** *10a facilities:* `sem.fnWorkOrderBacklog|WorkOrderCompletions|UnitTurns|TurnCycleDays`; registry rows MNT-001..004, 006..008 and OCC-012; `FacilitiesCalculator` (pure), `FacilitiesStore`, `FacilitiesService`; `/analytics/facilities/work-orders|turns|availability-exposure` and `/dashboards/facilities` (`OPERATIONS.READ`); the `FACILITIES` persona (home, Facilities tab, Work, Me) and a Facilities tab for the COO. *10b marketing:* `sem.fnMarketingChannels`; MKT-001..005; `MarketingCalculator`, `MarketingStore`, `MarketingService`; `/analytics/marketing/channels` and `/dashboards/marketing` (`LEASING.READ`); the `MARKETING` persona. `Services/FacilitiesDashboardBuilder.cs` builds both dashboards. Client: `features/facilities/` (`/facilities`, `/marketing`), two tab icons, Home for both personas. Card hover (thicker ring in the section colour, lift, deeper shadow) for every card-like surface in `widgets.css`. Fixtures: `docs/kpi-fixtures.md` section 14, `db/fixtures/facilities-fixture.sql`, `FacilitiesFixtures`.
- **Rules.** Work orders are counted, never listed (a work order has no public id in any response, no vendor or resident is named). An open work order is one opened on or before the as-of date, not cancelled, with no completion on or before it. SLA compliance covers completed work only; open work past its target is a separate count and stays in the backlog. Marketing uses first-source attribution and says so in every answer; a cost with no spend has no value, never 0.
- **Changes from the plan.** (1) The old OpenAPI stubs (`getWorkOrders` listing work orders with ids, `getMaintenanceSla`, the turn and channel row shapes) are replaced: the maintenance-SLA path became `availability-exposure`, and the work-order list schemas that carried `workOrderId` are gone. (2) **Not built:** the regional manager screens P05-S04 to S06 (no wireframe detail beyond the persona list; the regional manager already has the regional dashboard and Facilities tab through the dashboards' scope), a work-order drill-down list, MNT-005, 009, 010, MKT-006..008, scenarios SCN-004 and SCN-014 as scripted demos. (3) The COO cockpit gets a Facilities tab, not work-order widgets inside the operations dashboard. (4) A `MARKETING` dataset refresh row was added to the seed (the freshness lookup needs one). (5) Turn cost is per unit only; a per-bed cost is not built.
- **Untuned.** SLA target days, exposure horizon, default period: `docs/kpi-fixtures.md` section 14.
- **Needs you.** `cd server; dotnet build; dotnet test`. Reset the database (`./db/reset-db.ps1`, which destroys all data; every `02-verify.sql` row must PASS), then run `db/fixtures/facilities-fixture.sql` (every row PASS, nothing left behind). Start the API and `npm run dev`; sign in as `demo.facilities` (Home is the facilities briefing; only four properties) and `demo.marketing` (Home is the channel scorecard). `demo.cfo` must get 403 on `/api/v1/dashboards/facilities` and `/dashboards/marketing`.

### Phase 11: Reporting and exports (two parts)

**Part 11a:** saved views, CSV export, print report. **Part 11b:** the Worker project, report jobs and internal schedules.

Epic E14. Saved views (owner and scope controlled), filtered CSV export (formula-injection safe, metadata with as-of and the fictional notice, scope re-checked at run and at download), print-friendly report, report definitions and a durable job record with `/jobs/{id}`. Add the `Worker` project here for asynchronous jobs and schedules (internal audiences only; external send needs the approval work in Phase 12).

**Phase 11 notes (built 2026-12-07; front end `npm run test`, `lint`, `npx tsc -b`, `build`, `api:gen:check`, `standalone:check` pass; .NET not run by me; not seen in a browser).**

- **Shipped.** *11a:* `/saved-views` (list, create, get, patch, delete; owner changes, a shared view is readable by others), `GET /exports/table` (one dashboard table widget as CSV), `Domain/CsvWriter.cs` (cells starting `=`, `+`, `-`, `@`, tab or CR are apostrophe-prefixed; real numbers keep their sign; comment lines carry the fictional notice, as-of, scope, filters, status, units), `Domain/ExportRules.cs` (`FilterRules` allow-list of public ids, dates and codes; `ExportCatalog`; `ExportSpec`), `Services/ExportService.cs` (reuses the dashboard services, so scope and permissions are those of the dashboard plus `REPORTS.EXPORT`). Client: `ExportBar` (Print, table picker, Download CSV) on Finance, Facilities and Marketing. *11b:* `/reports` (list, create, get), `POST /reports/{id}/exports` (202), `/jobs/{id}`, `/jobs/{id}/download`, `Services/ExportJobRunner.cs`, `Data/ReportStore.cs`. Every state change writes an audit event.
- **Rules.** A job stores the request, never the data. The runner and the download both re-load the owner's permissions and run the export again, so a person whose access ended gets a FAILED job (code `FORBIDDEN` or `NOT_FOUND`) or a 403/404, never a file. A finished job expires after 24 hours (`ReportMapper.JobLifetime`, untuned) and then reads EXPIRED (410 on download). Reports are INTERNAL only and owner only. CSV is the only format.
- **Changes from the plan.** (1) No separate Worker project: the runner is a hosted service in the API (`Jobs:RunnerEnabled`, default true; polls every 5 s, 5 jobs a pass, both untuned). A Worker waits for external delivery. (2) **Not built:** report schedules (`/reports/{id}/schedule` stays a contract stub), XLSX and PDF, applying a saved view from the context bar and a saved-views screen on the client (the API and typed client calls exist), partner and investor audiences (Phase 12b approval work). (3) The print report is the browser's print of the page with the shell hidden.
- **Needs you.** `cd server; dotnet build; dotnet test` (new: `ReportTests.cs`). No schema change, so no database reset: start the API, sign in as `demo.marketing`, open Marketing, Download CSV; open it in a spreadsheet and check the notice lines and the Website row.

**Phase 11/12 follow-up, part 1 (built 2026-12-07; front end checks pass; .NET and SQL not run by me).** Closes most of what the first pass left out.

- **Shipped.** XLSX (`Domain/XlsxWriter.cs`, no library; text is always a string cell) and PDF (`Domain/PdfWriter.cs`, no library; monospaced text table, paginated, repeated header) for `/exports/table?format=` and report exports; `ExportService.RenderAsync` replaces `CsvAsync`. Report schedules: `PUT|GET /reports/{id}/schedule`, `Domain/ScheduleRules.cs` (06:00 local, daily/weekly/monthly/quarterly, no backlog after a pause), `ExportJobRunner.QueueDueSchedulesAsync` (a due schedule queues a CSV job for the owner; the claim is optimistic so two runners cannot double-fire), an in-app notice when any export is ready, `GET /jobs`. Unique index `UX_ReportSchedule_Report` (one schedule per report). Client: `features/reports` (Me, Reports and views: saved views with Apply, my reports with format, run, submit and schedule, recent exports with download, the approver's queue) and Save as report on the Download bar. `ASSET_MANAGER` now holds `INVESTOR.READ` and `PARTNER.READ`, so `demo.asset.east` can author outside reports (**product decision for you to confirm**).
- **Still open.** Scheduled exports are CSV only. EMAIL_LINK delivery is refused (external send needs the approval work plus a delivery channel). The separate Worker project is still not built.
- **Needs you.** `cd server; dotnet build; dotnet test`; reset the database (`./db/reset-db.ps1`, destroys all data) for the new index and the role grant.

### Phase 12: Asset, development, partnerships, investor, legal (two parts)

**Part 12a:** asset watchlist and capital projects. **Part 12b:** partnerships, investor and legal restricted scopes with report approval.

Epics E11-S05, S09, S10, S11 and E15. Restricted scopes (ownership vehicle, partner agreement, project) that are **separate grants, not inherited portfolio access**. Asset watchlist and NOI drivers; capital projects (budget, change orders, commitments, forecast at completion); P3 obligation tracker (SCN-007); investor report centre with approval before distribution (E14-S06); legal obligation metadata. The schema gaps listed in the API guide section 15.1 (POs and invoices, investor structures, utility meters) are scoped here, not assumed.

**Phase 12 notes (built 2026-12-07; front end `npm run test`, `lint`, `npx tsc -b`, `build`, `db:check`, `api:gen:check`, `standalone:check` pass; .NET and SQL not run by me).** This phase is **partly built**: what the existing schema supports is done, the rest needs new tables and is listed below.

- **Shipped.** *12a:* `GET /analytics/asset/watchlist` (`FINANCE.READ`; `Metrics/AssetWatchlist.cs`, pure rule over the finance results: NOI more than 5% below budget, or negative; `docs/kpi-fixtures.md` section 15). *12b:* report approval before distribution. `Domain/ReportApproval.cs` (pure); `POST /reports/{id}/submit`, `GET /reports/approvals`, `POST /reports/{id}/approve|reject`; a new permission `REPORTS.APPROVE` (seed: `LEGAL_RISK`). PARTNER and INVESTOR reports can be authored only by someone holding `PARTNER.READ` or `INVESTOR.READ` (separate grants, never inherited from portfolio access), cannot be exported (queued, run or downloaded) until APPROVED, and cannot be approved or rejected by their author. A rejection needs a reason. Each step writes an audit event; the audit log is the approval history.
- **Not built (needs schema or a real source; API guide section 15.1).** Capital projects (budget, change orders, commitments, forecast at completion), the P3 obligation tracker and partnership dashboard, the investor report centre screens (ownership commitments, distributions), legal obligations with evidence, and client screens for approvals. Restricted scopes by ownership vehicle and partner agreement already exist in the grant model (`OWNERSHIP_VEHICLE`) but no endpoint yet reads data through them. No seeded role holds both a dashboard permission and `INVESTOR.READ` or `PARTNER.READ`, so no seeded user can author an outside report today; the tests use a test-only role. Decide which role should, when the investor persona is built.
- **Needs you.** `cd server; dotnet build; dotnet test` (new: `ApprovalAndWatchlistTests.cs`). The seed gained a permission, so reset the database (`./db/reset-db.ps1`, which destroys all data; every `02-verify.sql` row must PASS) so `demo.legal` can call `/reports/approvals`.

**Phase 12 follow-up, part 2: capital projects (built 2026-12-07; front end checks, `db:check`, `api:gen:check` pass; .NET and SQL not run by me).**

- **Shipped.** `app.fnAllowedProject|fnAllowedAgreement|fnAllowedVehicle` (restricted scopes: reached only through a grant of their own type, never through region, property or portfolio access; the agreement and vehicle functions are for parts 3 and 4); `sem.fnCapitalProjects|fnProjectMilestones`; DEV-001 (cost variance) and DEV-002 (schedule variance) in the registry, seed and KPI dictionary; `Metrics/DevelopmentCalculator|Store|Service.cs`, `Services/DevelopmentDashboardBuilder.cs`, `Contracts/DevelopmentContracts.cs`, `Endpoints/DevelopmentEndpoints.cs` (`/development/projects`, `/development/projects/{projectId}`, `/dashboards/development`; `FINANCE.READ` and `OPERATIONS.READ` plus a PROJECT grant); the `DEVELOPMENT` persona (Home and a Projects tab); client `features/development/`; exportable (`ExportCatalog`). Fixture: `docs/kpi-fixtures.md` section 16, `db/fixtures/development-fixture.sql`.
- **Rules.** Forecast at completion is spent plus approved commitments, a floor (no estimate to complete exists); pending changes are never counted; amounts in two currencies are never added; a ratio without a budget has no value; schedule variance is the worst critical-milestone slip (positive is late); at risk is status AT_RISK or a critical slip over 14 days (untuned). A user with finance and operations access but no PROJECT grant sees no project (404 on a detail).
- **Not built.** DEV-003 cost per delivered bed and DEV-004 contingency remaining (no source data). Decision 2 in `docs/phase-11-12-completion-plan.md` is taken as: reuse `FINANCE.READ` plus `OPERATIONS.READ`.
- **Needs you.** `cd server; dotnet build; dotnet test` (new: `DevelopmentTests.cs`); reset the database (destroys all data; new functions and seed rows; every `02-verify.sql` row must PASS), run `db/fixtures/development-fixture.sql` (every row PASS), sign in as `demo.development` and open Projects.

**Phase 12 follow-up, part 3: partnerships (built 2026-12-07; front end checks, `db:check`, `api:gen:check` pass; .NET and SQL not run by me).**

- **Shipped.** `sem.fnPartnershipObligations` (counts per agreement); P3-001 in the registry, seed and KPI dictionary; `Metrics/PartnershipCalculator|Store|Service.cs`, `Services/PartnershipDashboardBuilder.cs`, `Contracts/PartnershipContracts.cs`, `Endpoints/PartnershipEndpoints.cs` (`/partnerships`, `/partnerships/{agreementId}`, `/partnerships/{agreementId}/obligations`, `/dashboards/partnerships`; `PARTNER.READ` plus a PARTNERSHIP grant, read through `app.fnAllowedAgreement`); the `UNIVERSITY_PARTNERSHIP` persona (Home and a Partners tab); client `features/partnerships/`; exportable. Seed adds a prior-quarter obligation per agreement so P3-001 has a value (Cedar: evidence missing; Summit: overdue). Fixture: `docs/kpi-fixtures.md` section 17, `db/fixtures/partnerships-fixture.sql`.
- **Rules.** An obligation is complete only with its evidence; a ratio of sums over obligations due in the period; none due means no value; an agreement outside the grant is a 404; asset managers hold `PARTNER.READ` and still see no agreement without a grant (tested).
- **Not built.** P3-002 (no separate delivery and acceptance dates). Obligations are read-only (no state changes).
- **Needs you.** `cd server; dotnet build; dotnet test` (new: `PartnershipTests.cs`); reset the database (destroys all data; every `02-verify.sql` row must PASS); run `db/fixtures/partnerships-fixture.sql`; sign in as `demo.partner` and open Partners.

**Phase 12 follow-up, part 4: investor and legal (built 2026-12-07; front end checks, `db:check`, `api:gen:check` pass; .NET and SQL not run by me).**

- **Shipped.** Schema: `dw.FactOwnershipCommitment` (quarterly snapshot per vehicle: committed and contributed), `dw.FactOwnershipDistribution` (dated, INCOME or CAPITAL), `dw.FactLegalObligation` (metadata only: code, name, category, due date, status, evidence status, owner role; no document content), `sem.fnOwnershipPosition` (latest snapshot on or before the as-of date plus distributions to date) and `sem.fnLegalObligations` (counts). Seed: snapshots and distributions for the four vehicles (Single has none, a future Fund snapshot is not read), eight obligations, the new permission `LEGAL.READ` (`LEGAL_RISK`), `demo.legal` granted every vehicle, `demo.investor` still only `OV-FUND`. Metrics INV-002 (contributed share), INV-003 (distributions to paid-in, realised only) and LEG-001 (legal obligation completion) in the registry, seed and KPI dictionary. Server: `Metrics/InvestorCalculator|Store|Service.cs`, `LegalCalculator|Store|Service.cs`, `Services/InvestorDashboardBuilder.cs` (investor and legal builders and dashboard services), `Contracts/InvestorLegalContracts.cs`, `Endpoints/InvestorEndpoints.cs`: `/analytics/investor/vehicles[/{vehicleId}]` and `/dashboards/investor` (`INVESTOR.READ`), `/analytics/legal/obligations[/{vehicleId}]` and `/dashboards/legal` (`LEGAL.READ`), all read through `app.fnAllowedVehicle`. Personas `INVESTOR_REPORTING` (Home and an Ownership tab) and `LEGAL_RISK` (Home, Legal and Ownership tabs); exportable (`ExportCatalog`). Client: `features/investor/`, `features/legal/`. Fixture: `docs/kpi-fixtures.md` section 18, `db/fixtures/investor-legal-fixture.sql`.
- **Rules.** A vehicle outside the grant is a 404; a role with the permission and no grant sees an empty list (never another vehicle); a vehicle with no snapshot has no value and is left out of the total; amounts are never added across currencies; a legal obligation is complete only with its evidence (the partnership rule, reused); distributions to paid-in is realised only and says so.
- **Changes from the plan.** (1) The plan listed no new permission; `LEGAL.READ` was added because `INVESTOR.READ` must not open the legal register. (2) These pages take no scope filters, so they send only `asOfDate`. (3) The investor and legal roles hold no `PORTFOLIO.READ`, which `/filters/context` requires, so the client no longer asks for filters without it and hides the context bar (`WorkspaceValue.usesContext`); a dashboard page can be `standalone` (`useDashboard(page, {}, true)`). (4) INV-001 (report reconciliation status) is a status, not a number, and is not built. (5) Investor reports use the existing approval gate unchanged; a direct table export of the investor dashboard is checked like the partnership one (permission and vehicle grant), and the approval gate applies to saved INVESTOR reports.
- **Not built.** Equity contribution transactions, a distribution history screen, legal evidence attachments and policy exceptions (LEG-003), a seeded role that holds both an investor grant and `REPORTS.EXPORT` plus a dashboard permission (the tests use a test-only role).
- **Verified by you (2026-12-07).** `dotnet build` and `dotnet test` pass; the database reset and `02-verify.sql` pass; the investor and legal fixture passes. One fix came out of it: granting `demo.legal` every vehicle widens its property scope to 16 (a vehicle reaches the properties it owns), so `02-verify.sql` now expects 16, not 4.
- **Needs you.** `cd server; dotnet build; dotnet test` (new: `InvestorLegalTests.cs`; `MetricRegistryTests` now lists three more metrics); reset the database (destroys all data; new tables, functions, permission and seed rows; every `02-verify.sql` row must PASS); run `db/fixtures/investor-legal-fixture.sql`; sign in as `demo.investor` (Ownership, one vehicle) and `demo.legal` (Legal and Ownership, four vehicles).

### Phase 13: Forecasting and scenarios (two parts)

**Part 13a:** forecast version lifecycle and the leasing and occupancy baselines. **Part 13b:** scenario workbench and the accuracy report.

Epic E16. Forecast version lifecycle (draft, reviewed, published, immutable), leasing-pace and occupancy baselines with backtests and confidence bands, scenario workbench clearly labelled hypothetical, forecast accuracy report. Forecast numbers are certified like any KPI.

### Phase 14: Governed AI (two parts)

**Part 14a:** use cases, tools, orchestration, budgets, prohibitions. **Part 14b:** assistant UI, grounding display and the evaluation set.

Epic E17. Use case catalogue and risk ratings, server-side orchestration with the user's own scope, curated tools only (metric lookup, variance contributors, property comparison, exception summary), grounded answers that cite period, scope, as-of and metric, token and cost budgets, a fixed evaluation set over the synthetic scenarios. **A test asserts no SQL-generation or unrestricted data tool exists.** Use `claude-api` skill guidance and the current Claude model IDs; keys only in user-secrets or environment.

### Phase 15: Data operations and production hardening (two parts)

**Part 15a:** the data operations workspace. **Part 15b:** load test, recovery drill, runbooks, readiness review.

Admin and data workspace (`/ops/data-health`, refresh history, data-quality results, metric certification, SCN-010 stale/partial feed and recovery), dependency and secret scanning, load testing against the query budgets, backup and restore drill, runbooks, accessibility audit of every workspace, and a written production-readiness review against `TA` section 23. Production hosting, real identity provider and real source integration remain **out of scope** until authorized discovery (documents' own boundary).

## 6. Test and verification strategy

| Layer | What | Where |
| --- | --- | --- |
| Pure logic | Formatting, filters, query keys, state mapping | Vitest, node environment, next to the module |
| Components | Widgets in each state, keyboard and focus behaviour | Vitest + Testing Library |
| Guards | No internal keys in the front end, no cached API responses in the service worker config, no direct storage access outside `deviceStorage.ts`, bundle and contrast budgets | `src/gates/`, `scripts/check-*` |
| Contract | OpenAPI validity, UUID path IDs, no numeric surrogate IDs, bearer security declared, generated client up to date | CI script plus .NET tests |
| API | The whole HTTP pipeline over in-memory stores (as `princess` does) plus a smaller set against your SQL instance; per-user allow and deny matrix; token rejection cases | xUnit, run by you |
| Data | Schema conventions, seed counts, reconciliation (leases versus beds, snapshots versus events) | `scripts/check-*`, SQL post-flight checks |
| KPI | Hand-calculated fixtures, SQL = API = fixture | `docs/kpi-fixtures.md` + xUnit |

No Playwright or other browser testing, matching the peer convention. Responsive and keyboard behaviour is covered by component tests plus the manual checks written into each phase's exit gate; the user does visual review.

## 7. Risks

| Risk | Impact | Mitigation |
| --- | --- | --- |
| The shipped SQL has never been run | Phase 1 expands | It is Phase 1's whole job; keep the all-in-one script working; fix in small commits. |
| Seed data does not reproduce catalogue scenarios | Demo stories fail | `check-seed` against the catalogue; fixtures are separate, small and hand-calculated, so tests do not depend on the large seed. |
| Sign-in is a demo scheme, not a production identity provider | A real deployment would need one | The seam is `ConfigureJwtBearer`; the UI and docs state it is a demonstration sign-in; an ADR records the swap path. |
| KPI definitions are ambiguous | Wrong numbers look right | Change-request rule: a clarification updates `02_KPI` in the same commit; every KPI has a fixture. |
| Scope creep from 16 personas and 79 endpoints | The vertical slice never ships | Phases 7 onward are sketches; each is re-planned (in its own `docs/*-plan.md`) when reached. |
| Offline cache leaks business data | Security finding | Gate test on the Workbox config; classification doc; D8. |
| Chart library cost or accessibility | Bundle size, a11y | Phase 4b spike with budgets before committing. |
| Version assumptions in the docs are wrong | Build breakage | Phase 0 reconfirms versions from registries before pinning. |
| Backend and SQL are verified only by you | I can write code that has never been compiled or run | Small parts (every backend phase is split), each ending with an explicit "run this" list; I do not mark a part done until you report the result; npm-side checks I run myself. |

## 8. Decisions answered (2026-12-06)

| ID | Question | Answer | Where it landed |
| --- | --- | --- | --- |
| O1 | Backend verification | You run every `dotnet` build and test, and hand-run the SQL provisioning and seeding scripts. I do not. | Principle 8, risks, `CLAUDE.md` |
| O2 | Identity | Lighter dev-only sign-in; follow `princess`. | D2, Phase 2a, Phase 4a |
| O3 | SQL Server | Your existing instance. | D4, Phase 1 |
| O4 | Data access | Dapper only, no EF. | D3 |
| O5 | Phase size | Pre-split into parts for visibility. | Status table, section 5 |
| O6 | v0.1 scope | Analyst, regional manager and property detail. | Phase 5 |
| O7 | Look and feel | `princess` for fonts, styling, auth and overall structure; the external site you named only for some colour and tone. | D5, Phase 4a |
| O8 | Real-company references | None anywhere; standalone. | Findings 1, Phase 0 scrub |

Answered since then (2026-12-06): SQL Server 2022 Developer 16.0.1000.6 on Windows; an empty `CampusInsights` database already exists on your instance, and provisioning resets the objects inside it, as `princess` does (D4, Phase 1); .NET SDK 9.0.308 (D1); colours follow `princess` for now, and a logo will come from you later (Phase 4a uses a text wordmark placeholder and a single `Logo` component to swap).

No open items remain before Phase 0. Phase 1 will give you the exact scripts and run order to execute.

**Phase 3a notes (built 2026-12-06; `dotnet test` and `db/fixtures/occupancy-fixture.sql` passed for the product owner the same day).**

- **Shipped.** `server/CampusInsights.Api/Metrics/`: `MetricRegistry` (OCC-001..007 as governed definitions, equal to the seeded `ops.MetricDefinition` rows and to the KPI dictionary headings, enforced by `MetricRegistryTests`), `MetricStatus` (CURRENT, PROVISIONAL, PARTIAL, STALE, FAILED, SYNTHETIC; resolver and mapping to the contract's `dataStatus`), `MetricValue` (a ratio with no value carries a reason, never 0), `OccupancyCalculator` (pure ratio-of-sums), `DapperOccupancyStore` (scope join first, counts only) and `OccupancyService` (store, freshness and status into one result, wired in `Program.cs`). SQL: `sem.fnOccupancyInventoryAsOf` and `sem.fnPreleasingAsOf` in `01-schema.sql`. Fixtures: `docs/kpi-fixtures.md`, `KpiFixtures.cs`, `db/fixtures/occupancy-fixture.sql`. KPI dictionary change request CR-001.
- **Changes from the plan.** (1) No endpoints in 3a: the plan puts all leasing and occupancy endpoints in 3b, so 3a stops at the service. (2) Counts come from SQL and each ratio is computed once, in C# (`OccupancyCalculator`), so there is one definition of every ratio; the SQL functions return counts only. The existing `sem.vwLatestPropertyOccupancy` still has its own percent columns (used by the Phase 2 inventory read); it is not an OCC metric source and should be retired when 3b replaces that read. (3) The seeded `ops.MetricDefinition` rows used a different OCC numbering from the dictionary (OCC-001 "Rentable Beds", OCC-002 "Physical Occupancy", OCC-003 "Leased Occupancy"); they were replaced with the dictionary's seven. (4) **Seed defect fixed:** the operating snapshots set rentable beds to full capacity even where offline beds were set, so rentable + offline exceeded capacity; the bridge now reconciles and available = rentable - leased. After pulling this you must reset the database (drop, schema, seed). (5) Held beds are not modelled, so OCC-007 uses held = 0 (CR-001). (6) "SQL = API = fixture": 3a proves SQL = fixture (the fixture script) and calculator/service = fixture (xUnit); the API leg arrives with the endpoints in 3b.
- **Untuned starting values:** `MetricStatusResolver.MaxSnapshotAgeDays` = 35.
- **For 3b:** the default as-of date is the endpoint's job (the seed has month-end snapshots through 2026-12-31, later than today); preleasing is requested by academic year and term type; LEA metrics extend the same registry, status model and fixture document.

**Phase 3b notes (built 2026-12-06; `dotnet test` and `db/fixtures/leasing-fixture.sql` passed for the product owner the same day).**

- **Shipped.** SQL: six `sem` functions (`fnLeasingPaceAsOf` with the matched prior-year snapshot, `fnLeasingPaceCurve`, `fnLeasingFunnel`, `fnApplicationStageTransitions`, `fnLeaseCancellationCohort`, `fnOccupancyTrend`), counts only, scope applied by the stores. API (`server/CampusInsights.Api/Metrics/`): LEA-001, 002, 004..013 and 015 added to `MetricRegistry` (and to the seeded `ops.MetricDefinition` rows), `LeasingCalculator` (pure ratio-of-sums; `Compare` is the one matched-cohort delta used by the summary and the curve), `ILeasingStore`/`DapperLeasingStore`, `LeasingService`, occupancy trend in `OccupancyCalculator`/`OccupancyService`, the shared `ScopeSql`, contracts in `Contracts/AnalyticsContracts.cs` (`MetricResult`, `MetricMapper`) and the eight endpoints in `Endpoints/AnalyticsEndpoints.cs`: `/analytics/leasing/summary|pace|funnel|stage-aging|cancellations` (`LEASING.READ`) and `/analytics/occupancy/summary|trend|availability` (`PORTFOLIO.READ`). Tests: `LeasingCalculatorTests`, `LeasingServiceTests`, `AnalyticsApiTests` over fixture stores (`FakeAnalyticsStore`), plus `db/fixtures/leasing-fixture.sql`. Docs: `kpi-fixtures.md` sections 6 to 12, dictionary change request CR-002, OpenAPI schemas and parameters for the eight operations, API reference section 8.2a.
- **Changes from the plan.** (1) **LEA-003 (tours completed) is not built**: the seed records tour bookings only, and a booking is not a completed tour (CR-002). LEA-014 and 016..020 were never in Phase 3. (2) **LEA-010 basis** is the property's target rentable beds, named in every response; LEA-011 uses the leasing target, a different number. (3) **LEA-012 is over the matched cohort at the exact same `DaysBeforeTermStart`**, in percentage points; the nearest milestone is never substituted, and a property without a matched prior-year snapshot is left out of the delta (not out of the current pace). (4) **LEA-015 uses agreements and a mature cohort** with a 30-day window; leases inside the window are excluded, and the result is PROVISIONAL while any exist. (5) **Pace staleness is 100 days** (`LeasingParameters.MaxPaceSnapshotAgeDays`), not the 35 days of the monthly occupancy snapshots, because pace snapshots come at milestones 90 to 95 days apart early on. (6) The leasing facts the plan lists for the summary but the contract stub also named (lead and application counts from the pace snapshot) are not returned: the funnel endpoint owns LEA-001..005 from the fact tables instead. (7) **No `comparison` or `academicTermId` parameter** on these endpoints (the comparison is always the matched prior year; a term row belongs to one campus), and a new `termType` parameter (default FALL). The OpenAPI stub schemas for the eight Data types were replaced to match what is built. (8) **The pace snapshots and the lease agreement rows are seeded independently**, so LEA-006..009 (from pace snapshots) and LEA-015 (from agreements) do not reconcile to each other in the demo data; each is proven against its own fixture. (9) `sem.vwLatestPropertyOccupancy` is still used by the Phase 2 inventory read and still has its own percent columns; retire it when a screen needs the inventory read to match OCC exactly.
- **Untuned starting values** (all in `LeasingParameters`, listed in `docs/kpi-fixtures.md` section 12): lead-to-application window 30 days, application-to-lease window 60 days, cancellation window 30 days, default cohort 90 days, pace staleness 100 days.
- **Found on the first reset.** A missing `GO` between `fnPreleasingAsOf` and the first new function broke `01-schema.sql`; fixed.
- **Reset needed.** The seed changed (the `LEA-010` metric row was replaced by the dictionary's thirteen LEA rows) and `01-schema.sql` has six new functions: drop, schema, seed again before running the fixtures.
- **For Phase 4 and 5.** Every endpoint returns `MetricResult` values with `unit`, so `KpiCard` can format without knowing a metric; `meta.warnings` is what the Partial and Stale states should show. The default as-of date is today, so the leasing endpoints show Fall 2027-28 at its 270-day milestone (2026-11-23) until 2026-12-22.

### Phase 2a/2b notes (built and tested by the user, 2026-12-06)

- **One API project, not D6's multi-project layout.** `server/CampusInsights.Api` (folders `Auth`, `Contracts`, `Data`, `Domain`, `Endpoints`, `Services`) plus `CampusInsights.Api.Tests`. Split later only if a second host appears.
- **Auth** is a port of `princess` (PBKDF2-SHA512 600k, 15-minute JWT with `sub` and `role` only, rotating single-use refresh token in `app.RefreshToken` with family revoke on reuse, opt-in httpOnly cookie guarded by `X-CI-Cookie`). Lockout after 5 failures in 15 minutes and the login rate limit are untuned starting values.
- **Scope** is one inline function, `app.fnAllowedProperty(@AppUserKey, @AsOfUtc)`, joined in every scoped query. Out-of-scope ids return 404. `02-verify.sql` checks the property count per demo user.
- **Permissions** are endpoint metadata plus a filter (`RequirePermission`); identity endpoints need sign-in only, reference endpoints need `PORTFOLIO.READ`. A contract test fails any `/api/v1` endpoint without it, any non-GUID id route, and any numeric key on a contract type.
- **Contract changes from the generated YAML:** list data are arrays (properties use items and page), navigation returns an array, identity endpoints list no business permission. Ownership relationships are left out of property detail until restricted scopes (Phase 12b).
- **Schema:** `PublicId` restored on academic year, university, organization, ownership vehicle and role (ADR-011).
