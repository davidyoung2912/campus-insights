# Campus Insights

A student-housing enterprise analytics PWA (mobile-first, responsive, installable like the peer projects `princess` and `eclipse-court`). It is a standalone demonstration over entirely fictional synthetic data. Real companies may be named in competitive analysis, in the docs and in the UX (competitors, integration partners), but nothing here may be presented as a fact about a real company's own operations, and the product must never connect to a company system or load real tenant, employee, resident or financial data. Keep claims about named companies to public, sourced information.

Status: the application is built; specifications and the SQL/API package are under `docs/`. `docs/implementation-plan.md` gives the original build order.

## Stack

- Front end: Vite + React + TypeScript, plain CSS (no CSS framework), React Router, React Hook Form + Zod. `vite-plugin-pwa` for offline/installable support; `viewport-fit=cover` in `index.html` for notched phones.
- Back end: C# ASP.NET Core REST API (.NET 9, SDK 9.0.308, minimal endpoints with OpenAPI), **Dapper with hand-written parameterized SQL only, no EF Core**. Auth follows `princess` (in-API sign-in, PBKDF2, short-lived JWT access token, rotating refresh token in an httpOnly cookie, validated through `ConfigureJwtBearer`), not an external OIDC provider.
- UX follows `princess` for sign-in, app frame (top bar, phone bottom tab bar, desktop left rail from 1024px, coloured tab areas, `PageHeader` with Back) and the phone/tablet/desktop approach; see `docs/implementation-plan.md` section 3.1. Same fonts and tokens (Figtree via `@fontsource`, `tokens.css`/`themes.css`: light, dark, high contrast), `useDialog`, `applySettings()`. Before building any screen, read the matching `princess` file and reuse its pattern; content and data density differ, structure and feel do not.
- Data: the user's existing SQL Server 2022 Developer instance (compatibility level 160), database `CampusInsights`, schemas `ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit`, `comm` (communication hub), `mycroft` (Mycroft, below) and, on a demonstration database only, `cdcsim` (the simulated change capture, created by `db/mycroft-capture-sim.sql`) and `slacksim` (the simulated Slack, created by `db/slack-sim.sql`), neither ever by the schema script. API route root `/api/v1`.
- Oxlint for linting (react, typescript, oxc and jsx-a11y plugins), Vitest for tests.
- Framework-free logic belongs in plain TypeScript modules separate from React components, so it can be unit tested in a node environment. React does presentation only: KPI and financial calculations live in the SQL semantic layer and C# services, never in the client.
- English only: do not add non-English strings or worry about translation coverage.
- Aim for WCAG 2.2 AA accessibility (keyboard use, focus-trapping dialogs that close on Escape, reduced-motion support, contrast checks).
- Every button with words has an icon to the left of them. `Button` and `LinkButton` require `icon`; other button-like controls (chips, sub-navigation) draw one with `className="btn__icon"`. Icons come from `shared/ui/icons.ts`; keypad keys are the exception. Those icons animate (`styles/motion.css`, keyed on the lucide class) unless Reduce motion or the device setting is on; give a new icon a movement there or it takes the default one.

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
- `Program.cs` has five `Remote*Override` constants (JWT key, allowed hosts, connection string, CORS origins, Anthropic API key) for publishing to the test host from Visual Studio. The user fills them in on that machine; they are always committed empty (`npm run secrets:check` fails otherwise).

## Source layout (`src/`)

Scaffolded in Phase 0; the folders fill in as phases land.

- `app/`: `main.tsx`, `App.tsx` (session restore, query client, routes), `ErrorBoundary.tsx`, `screen.tsx`/`screens.ts` (lazy screens, created once at module level), `shell/` (the app frame and tab icons), `routes/` (framework-free: `tabs.ts`, `scrollMemory.ts`).
- `features/<name>/`: one folder per feature or persona (`work/` holds the Work tab: actions, exceptions, notifications), with `ui/` (React) and `domain/` or `logic/` (framework-free TypeScript), sometimes `hooks/`.
- `shared/`: `ui/` primitives, `hooks/`, `api/` (`schema.d.ts` is generated from the OpenAPI file by `npm run api:gen`; `npm run api:gen:check` fails when stale; screens import `types.ts`, never the generated file), `auth/` (in-memory access token, cookie refresh, demo accounts), `context/` (the context bar's framework-free model), `workspace/` (`/me`, `/workspace` and filter data in a provider), `data/` (including `deviceStorage.ts`, the only way to reach browser storage), `settings/`, `design/` (contrast maths and text size), `diagnostics/`. Design reference: `docs/design-language.md`.
- Images: `src/assets/` (the logo and `mascot/`, 18 owl poses as 320 px WebP). Use `<Mascot pose="…" />` from `shared/ui`; `shared/ui/mascotPoses.ts` lists each pose and when it suits, and a test keeps it in step with the folder. Convert new art to WebP (transparent, 320 px) before adding.
- `features/about/`: the marketing site at `/about/*`, outside the app shell, holding no API data. Its words are data in `domain/`, checked against the code by gates (`src/gates/about*.test.ts`): describe only what is built, keep Built/Preview/Planned labels true, and give a new chart view a sample (`domain/samples.ts`).
- The North Star pages (`features/about/suite/domain/vision.ts`, menu entry on Campus One and the six working apps) are the one place that describes what is not built: they say so on every page, carry no build labels and name no company (`gates/aboutVision.test.ts`).
- `features/persona/`: the first-sign-in introduction (`shared/persona/personaIntros.ts`); only list what that role can reach.
- `domain/`: shared framework-free rules no single feature owns.
- PWA: `pwa.config.ts` (repo root) is the only service-worker config: app shell only, no API response in any cache (`gates/pwa.test.ts`); the policy is `docs/data-classification.md`.
- `gates/`: guard tests that read the whole source tree (standalone product today; ID exposure, cache and wording later). `testing/`: fixtures and setup.
- Features import `shared/` and `domain/`; `shared/` must not import a feature.
- The front end is a thin client: it talks to the server through the typed API client and keeps no data store of its own. Only per-device display settings, the in-memory session, diagnostics and caches stay local. Do not build an in-browser mock API.

## Database

Scripts live in `db/` (run order and commands in `db/README.md`): `00-drop-all.sql` (generated: `npm run db:gen`), `01-schema.sql`, `seed/01-synthetic-seed.sql` (then the other `seed/` files), `02-verify.sql`, `mycroft-capture-sim.sql`, `03-roles.sql`, `reset-db.ps1`. `reset-manifest.json` is the one list of those steps in order: `reset-db.ps1` reads it, `run-all.sql` lists it and `npm run db:check` fails if they disagree (a new seed file goes in the manifest and in `run-all.sql`). `npm run db:check` runs the static checks. After editing `01-schema.sql` or the seed, run `npm run db:gen` and `npm run db:check`, then give the user the run list; do not run the scripts.

## Code map

`docs/code-map.md` records what each phase built: files, endpoints, rules, fixtures and gates. **Search it for your area before changing that area**, and add new notes there, not here. Plans are `docs/*-plan.md`.

| Area | Search `docs/code-map.md` for | Plan in `docs/` |
| --- | --- | --- |
| Metrics, dashboards, finance, facilities, reports | `API metrics`, `Phase 5a` to `Phase 16` | `phase-13-15-plan.md` |
| Charts, sections, tools, Home, KPI pages | `Phase 19`, `Phase 24` to `Phase 27`, `Page sections` | `charts-action-engines-plan.md` |
| Winston | `Phase 14`, `Phase 22`, `Phase 23`, `Winston`, `Table experience` | `winston-*-plan.md` |
| Mycroft (M0 to M8 built; stop for your review before M9; read the plan's Status and Decisions first) | `Mycroft` | `mycroft-plan.md` |
| Pricing, collections, turns, reviews, teamwork | `Expansion` | `data-and-review-expansion-plan.md` |
| Campus Living | `Campus Living` | `campus-living-plan.md`, `campus-living-personas-plan.md` |
| Family, Crew, Leasing, Connect, proposed apps | `Campus Ecosystem`, `Extended apps`, `personas` | `campus-ecosystem-plan.md` (stops for your review before CE5), `campus-leasing-personas-plan.md` |

## Rules across areas

- **Use `clock.Today` for business dates and `clock.UtcNow` for times that happened.** The seed holds data past the demonstration date, so limit every read of it to the as-of date.
- Metrics: counts come from `sem`, a ratio is computed once in C# as a ratio of sums, a ratio without a value is UNAVAILABLE (never 0), and each metric has a fixture in `docs/kpi-fixtures.md`.
- `dw.*` facts are read-only to the API; changes people make are overlays in `app.*` (the Mycroft Simulator procedures are the exception).
- External systems, payments, signing, verification and sending are simulated. No card or bank fields and no file uploads (evidence is a reference code).
- Residents and constituent audiences reach only their own product's endpoints (`PermissionFilter`, `AccessRules.AudienceAllows`). Campus Safety is never emergency dispatch.
- User-facing wording says Winston or intelligence, never "AI" or "language model". Suggestions never claim a cause or promise an outcome.
- Catalogues and registries (Winston pages and destinations, page sections, widgets, quick tasks, tools, constituent apps, Living stages) are kept in step by tests in `src/gates/`; when one fails, update the registry.
- A database script goes in `db/reset-manifest.json` and `run-all.sql`, and uses no sqlcmd directives.

## Checks

`npm run contrast` runs the theme contrast test over every declared colour pair; `npm run api:gen:check` fails if the generated API types are stale. `npm run api:check` (`scripts/check-api.mjs`) fails when the OpenAPI file and the endpoint code disagree: every operation must have an endpoint unless it carries `x-status: planned`, every endpoint needs a spec entry, id route parameters must be `:guid`, and bearer security must be declared. CI (`.github/workflows/ci.yml`) runs the web checks and an `api` job (`dotnet build`, `dotnet test`, vulnerable-package scan).

## Keep in step

- When an endpoint, schema or KPI changes, update the OpenAPI YAML, the API reference, the SQL scripts and the KPI dictionary in the same commit.
- Numbers that are starting values must be named constants and be flagged as untuned in the relevant doc.

## Line endings

Before editing a file run `git ls-files --eol <file>` and keep its endings. Prefer small in-place edits over full-file rewrites, and check `git diff --stat` afterwards: a small edit showing hundreds of changed lines means the endings were flipped. New files are LF.

## Working rules (apply to every code request)

- Do not do Playwright testing or any browser testing. Verify front-end changes with `npm run test`, `npm run lint`, `npx tsc -b` and `npm run build` (once the app exists).
- Never run `dotnet` (build or test) and never run the SQL scripts: the user does all .NET builds and tests and deploys and tests the provisioning and seed scripts by hand. For backend work, finish with a short "run this" list (exact `dotnet` commands, SQL scripts in order) and wait for the result before calling the part done.
- Plans in `docs/*-plan.md` follow one format: status table, summary, what the code does today (with file:line), proposals, phases, risks, open decisions. Record what shipped and what changed from the plan.
- Work in phases, one commit per phase or part, named "Phase N: ...". Run the parts of a phase back to back, then stop at the end of the phase so the user can `/clear` before the next one: record where to resume in the plan first. Also stop when the user must act (a `dotnet` build or test, a SQL script run, a decision) or says to stop.
- Only commit or push when asked.
- `main` is the main branch (remote `origin`, over SSH). Branch from it and open PRs against it; do not recreate `master`.

## Visualisation and seed shape (see `docs/visualisation-and-seed-plan.md`, ADR-012 and ADR-013)

Charts are our own React SVG; layout-only d3 modules (`d3-hierarchy`, `d3-sankey`, `d3-shape`) may be used, each in a lazily loaded chunk (ADR-013). `ChartWidget` offers only the views that read honestly for its data (`shared/widgets/logic/chartViews.ts`, `compatibleKinds`); `DataTable` lets a person reorder, hide, filter and sort columns (kept per device in `deviceStorage`) and exports through the server (`GET /exports/table`, never built in the browser). The seed reads a table of property profiles (`#Prof` in `db/seed/01-synthetic-seed.sql`) that tells each property's story from the scenario catalogue; change a property's story there, not in the individual generators. Money is on one scale through `@RevScale` and `@ExpScale` (`db/02-verify.sql` checks it against the leases and the cash). The expansion plan after Phase 26 is `docs/data-and-review-expansion-plan.md`. After editing the seed run `npm run db:check`, then give the user the run list.

Scenario switchers: `shared/scenarios/scenarios.ts` is the one catalogue (a scenario is a property plus the expected insight, tagged with the screens that list it) and `shared/ui/ScenarioSwitcher.tsx` the one component (`<ScenarioSwitcher area="finance" />`). A new persona screen with the context bar mounts it with its own area; a new scenario needs a profile in the seed and an entry here.
