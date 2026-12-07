# Campus Insights

A student-housing enterprise analytics PWA (mobile-first, responsive, installable like the peer projects `princess` and `eclipse-court`). It is a standalone demonstration over entirely fictional synthetic data. Never reference any real company, and never connect it to a company system or load real tenant, employee, resident or financial data. (Some older files in `docs/` still name a real operator; a Phase 0 scrub removes them. Do not copy that wording.)

Status: the repo currently holds the specification and SQL/API package under `docs/`; no application code exists yet. The build order is `docs/implementation-plan.md` (phases and parts). Treat the docs as the source of truth until code lands, and update this file as the real layout appears.

## Stack

- Front end: Vite + React + TypeScript, plain CSS (no CSS framework), React Router, React Hook Form + Zod. `vite-plugin-pwa` for offline/installable support; `viewport-fit=cover` in `index.html` for notched phones.
- Back end: C# ASP.NET Core REST API (.NET 9, SDK 9.0.308, minimal endpoints with OpenAPI), **Dapper with hand-written parameterized SQL only, no EF Core**. Auth follows `princess` (in-API sign-in, PBKDF2, short-lived JWT access token, rotating refresh token in an httpOnly cookie, validated through `ConfigureJwtBearer`), not an external OIDC provider.
- UX follows `princess` for sign-in, app frame (top bar, phone bottom tab bar, desktop left rail from 1024px, coloured tab areas, `PageHeader` with Back) and the phone/tablet/desktop approach; see `docs/implementation-plan.md` section 3.1. Same fonts and tokens (Figtree via `@fontsource`, `tokens.css`/`themes.css`: light, dark, high contrast), `useDialog`, `applySettings()`. Before building any screen, read the matching `princess` file and reuse its pattern; content and data density differ, structure and feel do not.
- Data: the user's existing SQL Server 2022 Developer instance (compatibility level 160), database `CampusInsights`, schemas `ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit`. API route root `/api/v1`.
- Oxlint for linting (react, typescript, oxc and jsx-a11y plugins), Vitest for tests.
- Framework-free logic belongs in plain TypeScript modules separate from React components, so it can be unit tested in a node environment. React does presentation only: KPI and financial calculations live in the SQL semantic layer and C# services, never in the client.
- English only: do not add non-English strings or worry about translation coverage.
- Aim for WCAG 2.2 AA accessibility (keyboard use, focus-trapping dialogs that close on Escape, reduced-motion support, contrast checks).

## Docs (`docs/`)

- `00_README_...`, `01_...`, `02_...`, `03_...`: business information model, KPI and financial calculation dictionary, canonical synthetic enterprise and scenario catalogue (16 properties, 11,000 beds, 9 campuses, 4 regions). Read the KPI dictionary before touching any metric.
- `CampusInsights_Full_Product_Vision...`, `CampusInsights_Master_Functional_Requirements...`, `CampusInsights_Functional_Requirements_and_POC...`, `CampusInsights_Technical_Architecture...`, `CampusInsights_Engineering_Backlog...`: vision, requirements, traceability, POC and technical architecture specs.
- `CampusInsights_*` and `implementation/`: OpenAPI 3.1 contract, API reference, persona wireframes (PNGs in `implementation/PNG`), and the engineering runbook.
- Company-specific processes and definitions in the docs are assumptions, and every property, university, figure and user is synthetic. Never present them as facts about any real company.

## Non-negotiable conventions

- Every relational table PK and FK is `BIGINT`. API-addressable entities also have a distinct `UNIQUEIDENTIFIER` public ID (usually `PublicId`).
- Resolve public GUIDs to internal BIGINT keys only inside the trusted data-access layer after authorization. Never serialize internal BIGINTs in routes, JSON, query strings, exports, notifications, JWT claims, browser state, errors, telemetry or AI tools. (Business measures such as counts and amounts are fine.)
- The `CampusInsights` database already exists (created by the user). Scripts never create or drop the database. `db/00-drop-all.sql` drops only the objects the schema creates, listed by name, for test databases only; `db/01-schema.sql` is re-runnable. Their headers must say the reset destroys all data.
- AI services get governed, parameterized tools only: no raw SQL from users or models.
- Route guards in the client are UX only; authorization is enforced server-side.
- Secrets (connection string, signing key) go in user-secrets or environment variables, never git.

## Source layout (`src/`)

Scaffolded in Phase 0; the folders fill in as phases land.

- `app/`: `main.tsx`, `App.tsx` (session restore, query client, routes), `ErrorBoundary.tsx`, `screen.tsx`/`screens.ts` (lazy screens, created once at module level), `shell/` (the app frame and tab icons), `routes/` (framework-free: `tabs.ts`, `scrollMemory.ts`).
- `features/<name>/`: one folder per feature or persona (`work/` holds the Work tab: actions, exceptions, notifications), with `ui/` (React) and `domain/` or `logic/` (framework-free TypeScript), sometimes `hooks/`.
- `shared/`: `ui/` primitives, `hooks/`, `api/` (`schema.d.ts` is generated from the OpenAPI file by `npm run api:gen`; `npm run api:gen:check` fails when stale; screens import `types.ts`, never the generated file), `auth/` (in-memory access token, cookie refresh, demo accounts), `context/` (the context bar's framework-free model), `workspace/` (`/me`, `/workspace` and filter data in a provider), `data/` (including `deviceStorage.ts`, the only way to reach browser storage), `settings/`, `design/` (contrast maths and text size), `diagnostics/`. Design reference: `docs/design-language.md`.
- Images: `src/assets/` (the logo and `mascot/`, 18 owl poses as 320 px WebP). Use `<Mascot pose="…" />` from `shared/ui`; `shared/ui/mascot.ts` lists each pose and when it suits, and a test keeps it in step with the folder. Convert new art to WebP (transparent, 320 px) before adding.
- `domain/`: shared framework-free rules no single feature owns.
- PWA: `pwa.config.ts` (repo root) is the only service-worker config: app shell only, no API response in any cache (`gates/pwa.test.ts`); the policy is `docs/data-classification.md`.
- `gates/`: guard tests that read the whole source tree (standalone product today; ID exposure, cache and wording later). `testing/`: fixtures and setup.
- Features import `shared/` and `domain/`; `shared/` must not import a feature.
- The front end is a thin client: it talks to the server through the typed API client and keeps no data store of its own. Only per-device display settings, the in-memory session, diagnostics and caches stay local. Do not build an in-browser mock API.

## Database

Scripts live in `db/` (run order and commands in `db/README.md`): `00-drop-all.sql` (generated: `npm run db:gen`), `01-schema.sql`, `seed/01-synthetic-seed.sql`, `02-verify.sql`, `03-roles.sql`, `reset-db.ps1`. `npm run db:check` runs the static checks. After editing `01-schema.sql` or the seed, run `npm run db:gen` and `npm run db:check`, then give the user the run list; do not run the scripts.

## API metrics (`server/CampusInsights.Api/Metrics/`)

The metric registry, status model and calculators live here (Phase 3a: OCC-001..007; Phase 3b: LEA-001, 002, 004..013, 015, the leasing and occupancy services, and the eight `/analytics/leasing|occupancy/*` endpoints in `Endpoints/AnalyticsEndpoints.cs`). Counts come from `sem` functions and views, every ratio is computed once in C# as a ratio of sums, a ratio without a value is UNAVAILABLE (never 0), and every metric has a hand-calculated fixture in `docs/kpi-fixtures.md`. `db/fixtures/` holds SQL fixture checks the user runs (`occupancy-fixture.sql`, `leasing-fixture.sql`); they roll back. Starting-value constants for the leasing windows are in `LeasingParameters` and listed in `docs/kpi-fixtures.md` section 12.

Phase 5a adds the composite pages: `Services/DashboardService.cs` (composes the leasing and occupancy services; merges their quality to the weakest), `Services/DashboardBuilder.cs` (pure: results to `DashboardData`, no calculation of its own), `Contracts/DashboardContracts.cs` and `Endpoints/DashboardEndpoints.cs` (`/dashboards/leasing|regional|property`, sharing the helpers in `AnalyticsEndpoints`).

Phase 6b adds `Services/RequestMetrics.cs` (per-route request counts and timings, in memory; middleware after the correlation middleware) and `GET /api/v1/ops/request-metrics` (`ADMIN.DATA`). The demo walk-through is `docs/demo-script.md`.

Phase 7a adds exceptions, actions, comments and in-app notifications: `Domain/Lifecycle.cs` (pure state rules), `Data/ActionStore.cs`, `Services/ActionService.cs`, `Endpoints/ActionEndpoints.cs`. Every state change writes an `audit.AuditEvent`; scope is applied in SQL through `app.fnAllowedProperty`.

Phase 8 adds the persona workspace framework: `Domain/WorkspaceCatalog.cs` (pure, versioned per-persona configuration of home dashboard, widget keys, tabs, default filters and permitted actions; `/workspace` returns it), `DashboardBuilder.Executive|Operations`, `DashboardService.ExecutiveAsync|OperationsAsync` and `/dashboards/executive|operations` (queues from `IActionService`). Client side, `features/home/` draws the configured cockpit; `useDashboard`, `DashboardBody` and `dashboardQuery` now live in `shared/widgets`. A new persona dashboard is a catalogue entry plus a builder and endpoint.

Phase 9 adds finance: `Metrics/FinanceCalculator.cs` (pure), `FinanceStore.cs`, `FinanceService.cs`, `Services/FinanceDashboardBuilder.cs`, `Contracts/FinanceContracts.cs` and `Endpoints/FinanceEndpoints.cs` (`/analytics/finance/*`, `/analytics/receivables/aging`, `/dashboards/finance`, all `FINANCE.READ`). Account classes come from the effective-dated `dw.AccountMapping` through `sem.fnFinance*`; an unmapped account or an unclosed month makes the result PROVISIONAL. The bridge reconciles per category. Fixture: `docs/kpi-fixtures.md` section 13 and `db/fixtures/finance-fixture.sql`. Client: `features/finance/`.

Phase 10 adds facilities and marketing: `Metrics/FacilitiesCalculator.cs|FacilitiesStore.cs|FacilitiesService.cs` and `Marketing*.cs` (same pattern), `sem.fnWorkOrderBacklog|WorkOrderCompletions|UnitTurns|TurnCycleDays|MarketingChannels`, `Services/FacilitiesDashboardBuilder.cs`, `Contracts/FacilitiesContracts.cs` and `Endpoints/FacilitiesEndpoints.cs` (`/analytics/facilities/*` and `/dashboards/facilities` need `OPERATIONS.READ`; `/analytics/marketing/channels` and `/dashboards/marketing` need `LEASING.READ`). Work orders are counted, never listed; marketing is first-source attribution and says so. Fixtures: `docs/kpi-fixtures.md` section 14 and `db/fixtures/facilities-fixture.sql`. Client: `features/facilities/`. Card hover styling for every card-like surface is one rule in `styles/widgets.css`.

Phase 11 adds saved views, CSV export and report jobs: `Domain/CsvWriter.cs` and `Domain/ExportRules.cs` (pure: formula-safe CSV, filter allow-list, export catalogue), `Data/ReportStore.cs`, `Services/ExportService.cs` (reuses the dashboard services, so an export never shows more than the dashboard) and `ExportJobRunner.cs` (hosted service; a job stores the request, not the data, and a download re-checks access), `Endpoints/ReportEndpoints.cs` (`/saved-views`, `/exports/table`, `/reports`, `/jobs`; `REPORTS.EXPORT` plus the dashboard's own permission). Client: `shared/widgets/ui/ExportBar.tsx`. Schedules and XLSX/PDF are not built.

Phase 12 (partly built) adds the asset watchlist (`Metrics/AssetWatchlist.cs`, `/analytics/asset/watchlist`, a pure rule over finance results) and report approval (`Domain/ReportApproval.cs`, `/reports/{id}/submit|approve|reject`, `/reports/approvals`, permission `REPORTS.APPROVE`): PARTNER and INVESTOR reports need their own read grant to author, approval by someone other than the author before any export, and the check repeats at run and download. Capital projects, partnerships and legal obligations are not built (they need schema); see the Phase 12 notes in `docs/implementation-plan.md`.

Phase 12 part 2 adds capital projects: restricted scopes `app.fnAllowedProject|fnAllowedAgreement|fnAllowedVehicle` (a project, agreement or vehicle is reached only through a grant of its own type, never through region, property or portfolio access), `sem.fnCapitalProjects|fnProjectMilestones`, `Metrics/Development*.cs` (DEV-001, DEV-002; forecast at completion is a floor), `Services/DevelopmentDashboardBuilder.cs`, `Endpoints/DevelopmentEndpoints.cs` (`/development/projects`, `/dashboards/development`), client `features/development/`. Fixture: `docs/kpi-fixtures.md` section 16 and `db/fixtures/development-fixture.sql`. The plan for the rest of Phases 11 and 12 is `docs/phase-11-12-completion-plan.md`.

Phase 12 part 3 adds partnerships: `sem.fnPartnershipObligations`, `Metrics/Partnership*.cs` (P3-001: an obligation is complete only with its evidence), `Services/PartnershipDashboardBuilder.cs`, `Endpoints/PartnershipEndpoints.cs` (`/partnerships`, `/dashboards/partnerships`; `PARTNER.READ` plus a PARTNERSHIP grant through `app.fnAllowedAgreement`), client `features/partnerships/`. Fixture: `docs/kpi-fixtures.md` section 17 and `db/fixtures/partnerships-fixture.sql`.

Phase 12 close-out adds `GET /analytics/finance/noi`, `/analytics/finance/cash-applications` (`Metrics/CashApplication.cs`; net received is receipts less reversals, not FIN-015), `GET /assets/{propertyId}/performance`, `/dashboards/asset` (`Services/AssetDashboardBuilder.cs`, the `ASSET_MANAGER` workspace, client `features/asset/`) and `PATCH /reports/{id}` (a PARTNER or INVESTOR report is editable only while DRAFT or REJECTED).

Phase 12 close-out part 2 adds the asset investment measures on synthetic best-guess data: `Metrics/AssetInvestment.cs` (AST-002..006), `GET /analytics/asset/investment`, seeded `dw.FactUnderwritingNoi|FactAssetPlanMilestone|FactPropertyValuation|FactDebtService|FactProjectBenefit` with their `sem.fn*` functions, FIN-014 and FIN-016..018 (`Metrics/FinanceForecast.cs`, `GET /analytics/finance/forecast-quality`) and AST-001 (`Metrics/AssetGrowth.cs`). Fixtures: `docs/kpi-fixtures.md` sections 13c and 13d, `db/fixtures/asset-fixture.sql`. Projects are reached only through project grants, so AST-004 needs one.

Phase 12 part 4 adds ownership reporting and the legal obligation register: `dw.FactOwnershipCommitment|FactOwnershipDistribution|FactLegalObligation` and `sem.fnOwnershipPosition|fnLegalObligations`, `Metrics/Investor*.cs` and `Legal*.cs` (INV-002, INV-003, LEG-001; a vehicle with no snapshot has no value, never added across currencies), `Services/InvestorDashboardBuilder.cs`, `Endpoints/InvestorEndpoints.cs` (`/analytics/investor/vehicles`, `/dashboards/investor` need `INVESTOR.READ`; `/analytics/legal/obligations`, `/dashboards/legal` need `LEGAL.READ`; both plus an OWNERSHIP_VEHICLE grant through `app.fnAllowedVehicle`; only `asOfDate` applies), client `features/investor/` and `features/legal/` (standalone dashboards: no context bar, which needs `PORTFOLIO.READ`). The legal register holds dates, owners and statuses only, never document content. Fixture: `docs/kpi-fixtures.md` section 18 and `db/fixtures/investor-legal-fixture.sql`.

Phase 12.5 (gap close-out, built, awaiting your `dotnet` run) adds: renewals and rent (`Metrics/Renewal*.cs`, REN-001..006, 009, LEA-016..018, REV-001..003; `/analytics/renewals/summary`, `/analytics/leasing/rent-realization`), readiness and leads (`Metrics/Pipeline*.cs`: OCC-008..011, 013, LEA-014, 019, 020; `/analytics/occupancy/readiness`, `/analytics/leasing/lead-performance`), enterprise exception and action measures (`Metrics/EnterpriseCalculator.cs`, ENT-001..004, `/analytics/enterprise/exceptions-and-actions`) and expenses and vendors (`Metrics/ExpenseCalculator.cs`, EXP-003, 006, 008, 010; `/analytics/expenses/summary`, `/analytics/vendors/performance`, `/dashboards/procurement`, `FINANCE.READ`, the `PROCUREMENT` workspace). Vendor spend is the actual cost of completed work orders. Unbuilt, with reasons: REN-007, 008, OCC-009 variants, EXP-001, 002, 004, 005, 007, 009 (records not in the data). Fixtures: `docs/kpi-fixtures.md` sections 19 to 22. Client: renewals and rent cards (`features/performance/ui/RentalCards.tsx`), forecast-quality cards (`features/finance/ui/ForecastQualityCards.tsx`), the Procurement screen (`features/facilities/ui/ProcurementScreen.tsx`). Guards: `IdentifierExposureTests.cs`, `src/gates/identifiers.test.ts`. Plan: `docs/phase-12-5-gap-plan.md`.

Phase 13a adds baseline forecasts and forecast versions: `Metrics/ForecastModels.cs` (pure pace-ratio and seasonal-drift baselines with backtests; FCT-001..003), `ForecastStore.cs`/`ForecastService.cs`, `Domain/ForecastLifecycle.cs` (DRAFT, REVIEWED, PUBLISHED, SUPERSEDED, DISCARDED; reviewer and publisher are never the author), `Data/ForecastVersionStore.cs` (a version is visible only when every property in it is in the reader's scope; a SQL trigger keeps a published version immutable), `Endpoints/ForecastEndpoints.cs` (`/forecasts/baselines/leasing-pace|occupancy`, `/forecasts/versions*`; `FORECAST.MANAGE`, `FORECAST.PUBLISH`). Client: `features/forecast/` is the Analysis tab. Plan for Phases 13 to 15: `docs/phase-13-15-plan.md`.

Phase 13b adds scenarios and the accuracy report: `Metrics/ScenarioCalculator.cs` (pure, HYPOTHETICAL what-ifs on the pace baseline), `ScenarioService.cs`, `ForecastAccuracy.cs` (published versions scored against actuals), `Endpoints/ScenarioEndpoints.cs` (`/forecasts/scenarios*`, `/forecasts/accuracy`); a saved scenario keeps inputs only and is recomputed under the owner's current scope when opened. Client: the Analysis screen's Accuracy and Scenario sections.

Phase 14 adds the governed assistant: `Domain/AiPolicy.cs` (use cases, prohibitions, limits, budget rules), `Metrics/AiEvidence.cs` (contributor ranking, answer labelling), `Services/Ai/` (`AiToolbox` is the only way to data: four fixed tools that call existing scoped services as the signed-in user; `AiModels.cs` holds the Claude Messages API client via the official SDK and the deterministic `OfflineAiModel`; `AiOrchestrator` checks, budgets, labels, audits and falls back), `Endpoints/AiEndpoints.cs` (`POST /ai/ask`, `GET /ai/catalogue`, `GET /ops/ai-usage`; `AI.USE`). The key comes from user-secrets (`Ai:ApiKey`) or `ANTHROPIC_API_KEY`, never git; with none the offline assistant answers. `ops.AiUsage` stores counts only. A test fails if a tool takes free text, a query, or a write path (`AiTests.cs`); the evaluation set is `AiEvaluationTests.cs` and `docs/ai-evaluation.md`. Client: `features/assistant/` at `/me/assistant`. Plan: `docs/phase-13-15-plan.md`.

Phase 15a adds data operations: `Domain/DataOpsRules.cs` (pure status order and the SCN-010 plan per action), `Data/DataOpsStore.cs`, `Services/DataOpsService.cs`, `Endpoints/DataOpsEndpoints.cs` (`ADMIN.DATA`: `/ops/data-health`, `/ops/dataset-refreshes`, `/ops/pipeline-runs`, `/ops/data-quality-results`, `/ops/metric-definitions/{metricCode}/certification`, and the audited demonstration writes `simulate-failure` and `recover`). A change writes a pipeline run, the dataset's status and quality results in one transaction, so dashboards show it through the existing freshness path. Client: `features/dataops/` at `/me/data-health`. Fixture: `docs/kpi-fixtures.md` section 25. The exception rules engine is not built (see the plan).

Phase 15b adds operational tooling: `scripts/load-test.mjs` (`npm run load:test`, needs `LOAD_TEST_PASSWORD`), `db/backup-restore-drill.ps1` (the user runs it), `scripts/check-secrets.mjs` (`npm run secrets:check`, also in CI), `docs/runbooks/`, `docs/accessibility-audit.md` and `docs/production-readiness-review.md` (gate-by-gate status against TA section 23; read it before claiming anything is production-ready). Guards: `src/gates/scripts.test.ts`, `src/gates/accessibility.test.ts`.

## Checks

`npm run standalone:check` fails if a real company name appears anywhere in the repo (file names included). `npm run contrast` runs the theme contrast test over every declared colour pair; `npm run api:gen:check` fails if the generated API types are stale. `npm run api:check` (`scripts/check-api.mjs`) fails when the OpenAPI file and the endpoint code disagree: every operation must have an endpoint unless it carries `x-status: planned`, every endpoint needs a spec entry, id route parameters must be `:guid`, and bearer security must be declared. CI (`.github/workflows/ci.yml`) runs the web checks and an `api` job (`dotnet build`, `dotnet test`, vulnerable-package scan).

## Keep in step

- When an endpoint, schema or KPI changes, update the OpenAPI YAML, the API reference, the SQL scripts and the KPI dictionary in the same commit.
- Numbers that are starting values must be named constants and be flagged as untuned in the relevant doc.

## Line endings

Before editing a file run `git ls-files --eol <file>` and keep its endings. Prefer small in-place edits over full-file rewrites, and check `git diff --stat` afterwards: a small edit showing hundreds of changed lines means the endings were flipped. New files are LF.

## Working rules (apply to every code request)

- Do not do Playwright testing or any browser testing. Verify front-end changes with `npm run test`, `npm run lint`, `npx tsc -b` and `npm run build` (once the app exists).
- Never run `dotnet` (build or test) and never run the SQL scripts: the user does all .NET builds and tests and deploys and tests the provisioning and seed scripts by hand. For backend work, finish with a short "run this" list (exact `dotnet` commands, SQL scripts in order) and wait for the result before calling the part done.
- Plans in `docs/*-plan.md` follow one format: status table, summary, what the code does today (with file:line), proposals, phases, risks, open decisions. Record what shipped and what changed from the plan.
- Work in phases, one commit per phase or part, named "Phase N: ...". Keep going through consecutive phases and parts without stopping; stop only when the user must act (a `dotnet` build or test, a SQL script run, a decision) or says to stop. Do not wait for the user to `/clear`.
- Only commit or push when asked.
- `main` is the main branch (remote `origin`, over SSH). Branch from it and open PRs against it; do not recreate `master`.
