# Phase 13 to 15 plan (forecasting, governed AI, data operations)

Resumable: each part is self-contained, so the session can be cleared after any part. Read this file, `CLAUDE.md` and the Phase 12.5 notes in `docs/implementation-plan.md`, then start the first part marked TODO. Branch: `phases-13-15` (from `main`). Pattern to copy for every metric or service slice: `Metrics/Enterprise*.cs`, `Endpoints/EnterpriseEndpoints.cs`, `Contracts/EnterpriseContracts.cs`.

## Status

| Part | Scope | Status |
|---|---|---|
| 13a | Forecast version lifecycle (draft, reviewed, published, immutable), leasing-pace and occupancy baselines with backtests and bands, registry rows | Built (awaiting your `dotnet` run and a database reset) |
| 13b | Scenario workbench (hypothetical), forecast accuracy report, client Forecast screen | Built (awaiting your `dotnet` run and a database reset) |
| 14a | AI use cases and risk ratings, curated tools, orchestrator, budgets, prohibitions test | Built (awaiting your `dotnet` run and a database reset) |
| 14b | Assistant screen, grounding display, evaluation set | Built (awaiting your `dotnet` run) |
| 15a | Data operations workspace: data health, refresh history, quality results, certification, SCN-010 recovery | Built (awaiting your `dotnet` run) |
| 15b | Load test script, backup and restore drill, runbooks, secret and dependency scanning, accessibility audit, readiness review | Built (awaiting your runs) |

## Summary

The user asked (2026-12-07, overnight, unattended) for Phases 13, 14 and 15 to be completed in one pass, each committed and pushed, then a requirements check across Phases 0 to 15. I cannot run `dotnet` or the SQL scripts, so every part ends with a run list and new C# copies existing patterns closely, with xUnit tests the user runs. Front-end checks (`npm run test`, `lint`, `npx tsc -b`, `build`, `api:gen:check`, `api:check`, `standalone:check`) are run by me.

Carried over from the 12.5 review (documented with reasons, nothing to build): REN-007 needs a lease-to-renewal link the schema lacks; REN-008 and EXP-001, 002, 004, 005, 007, 009 need records that are not in the data (purchase orders, invoices, budgets by vendor). The saved-views screen already exists as a section of the Reports screen.

## Decisions taken without asking (change any of them)

1. Forecast baselines are transparent, explainable methods (pace ratio, seasonal naive with drift), not fitted models; each carries a backtest and an empirical band. They are labelled BASELINE until a version is published.
2. Forecast versions are bound to the author's property scope (a link table); a reader may open a version only when every property in it is inside their own scope. Review and publish need a person other than the author.
3. New permissions `FORECAST.MANAGE` (create draft, scenarios) and `FORECAST.PUBLISH` (review, publish), seeded to the finance, executive and asset roles.
4. The AI layer calls Claude through the Messages API from the server with a key from user-secrets or environment. With no key it falls back to a deterministic router over the same tools, so the demo and the evaluation set run offline. Model id is configuration (default `claude-sonnet-5-5`).
5. AI tools are metric lookup, variance contributors, property comparison and exception summary. They call existing scoped services as the signed-in user; there is no SQL-generating or free-form data tool, and a test fails if one appears.
6. SCN-010 recovery is a synthetic demonstration: it records a new pipeline run and marks the dataset current, audited, `ADMIN.DATA` only.

## Risks

- Nothing in this branch has been compiled. Expect a first round of compiler fixes from the user's `dotnet build`.
- Schema additions need a database reset (`db/reset-db.ps1`) because tables and seed rows change.

## What shipped

- **13a.** `Metrics/ForecastModels.cs` (pure `LeasingPaceForecaster`, `OccupancyForecaster`, `BacktestSummary`; FCT-001..003), `ForecastStore.cs`, `ForecastService.cs`, `Domain/ForecastLifecycle.cs`, `Data/ForecastVersionStore.cs`, `Contracts/ForecastContracts.cs`, `Endpoints/ForecastEndpoints.cs` (`/forecasts/baselines/*`, `/forecasts/versions*`). Schema: `app.ForecastVersion`, `app.ForecastVersionProperty` and an immutability trigger. Seed: permissions `FORECAST.MANAGE`, `FORECAST.PUBLISH`, `AI.USE` (the last for Phase 14), FCT registry rows. Client: `features/forecast/` replaces the Analysis placeholder (baseline cards, version list with review/publish/discard). Fixture: `docs/kpi-fixtures.md` section 23; tests `ForecastTests.cs`.
- **13b.** `Metrics/ScenarioCalculator.cs` (pure what-if on the pace baseline), `ScenarioService.cs`, `Domain/ScenarioRules.cs`, `Metrics/ForecastAccuracy.cs` (WAPE and bias of published versions against actuals, scored only over properties still in the caller's scope), `Endpoints/ScenarioEndpoints.cs` (`/forecasts/scenarios*`, `/forecasts/accuracy`). Schema: `app.ForecastScenario` (inputs only, owner only; figures recomputed on open). Client: Scenario and Accuracy sections on the Analysis screen. Fixture: `docs/kpi-fixtures.md` section 23; tests `ScenarioTests.cs`.
- **14a.** `Domain/AiPolicy.cs` (use cases with risk, prohibitions, limits, budget and question rules; pure), `Metrics/AiEvidence.cs` (exact contributor ranking, answer labelling parser, number formats), `Services/Ai/AiToolbox.cs` (the only four tools, each a thin call to a scoped service as the signed-in user), `AiModels.cs` (Claude Messages API through the official C# SDK with a manual tool loop, and the deterministic offline router), `AiOrchestrator.cs` (validation, budgets, labelling, grounding, audit, fallback), `AiUsageStore.cs`, `Contracts/AiContracts.cs`, `Endpoints/AiEndpoints.cs` (`POST /ai/ask`, `GET /ai/catalogue`, `GET /ops/ai-usage`). Schema: `ops.AiUsage` (counts only, no question or answer text). Tests: `AiTests.cs` including the prohibitions test (exactly four approved tools; no free-text or query-like argument; the toolbox constructor can only take the occupancy and action services, the user and the clock; no write method in its source), integration checks in `IdentifierExposureTests.cs`.
- **14b.** `features/assistant/` (`logic/assistantModel.ts`, `hooks/useAssistant.ts`, `ui/AssistantScreen.tsx`, route `/me/assistant`, linked from Me and from Analysis). Every answer shows labelled statements, scope, as-of date, data status, sources as in-app links and the mode. `docs/ai-evaluation.md` and `AiEvaluationTests.cs` hold the fixed evaluation set (offline).

### Decisions made while building 14

- The model is the configured id (default `claude-sonnet-5-5`). The call sets no `tool_choice`, no sampling settings and no prefill, and echoes thinking blocks back unchanged. **Not done:** the server-side `fallbacks` beta and `effort` setting, because I could not verify the C# type names without compiling; a refusal or failure falls back to the offline assistant instead. Add them once the build is green if wanted.
- The orchestrator is single-turn: `conversationId` is echoed, nothing is kept. Follow-ups are fixed suggested questions.
- The offline router refuses by keyword (SQL, deletes, credentials, personal details, exports, approvals, instruction tampering) and by missing topic: no tool is called and a fixed sentence is returned. A false refusal costs one rephrase.
- Variance contributors use the exact split of the scope rate (each property's leased beds over scope rentable beds, then against now); the parts sum to the change.
- Test factory sets `Ai:Enabled=false`, so no test can reach the paid API.
- **15a.** `Domain/DataOpsRules.cs` (pure: status order, guidance, the SCN-010 plan per action, preconditions), `Data/DataOpsStore.cs` (reads, and one transaction per change: a pipeline run, the dataset's new state, a quality result for each rule on the dataset), `Services/DataOpsService.cs` (audits every change and refusal), `Contracts/DataOpsContracts.cs`, `Endpoints/DataOpsEndpoints.cs` (`/ops/data-health`, `/ops/dataset-refreshes`, `/ops/pipeline-runs`, `/ops/data-quality-results`, `/ops/metric-definitions/{metricCode}/certification`, `POST .../simulate-failure`, `POST .../recover`). The four planned operations were un-planned and their placeholder schemas replaced. No schema change. Client: `features/dataops/` at `/me/data-health` (Me tab, `ADMIN.DATA`). Fixture: `docs/kpi-fixtures.md` section 25; tests `DataOpsTests.cs`.
  - Not built: the exception rules engine (auto-raising an exception when a dataset goes stale). An exception needs a property and a dataset is not one; it needs a design decision, so it is a gap, not a guess.
  - Demonstration to run by hand: sign in as `demo.dataadmin`, Me, Data health, start STALE on LEASING; sign in as `demo.coo` and open the leasing dashboard (status STALE); back as the administrator, Recover LEASING.
- **15b.** `scripts/load-test.mjs` (`npm run load:test`; reads only, local URLs only unless `--allow-remote`, password from `LOAD_TEST_PASSWORD`; p50/p95/p99 per route against the 2 s p95 budget; statistics in `scripts/lib/stats.mjs`), `db/backup-restore-drill.ps1` (backup, verify, restore under another name, compare row counts, drop), `docs/runbooks/` (seven runbooks), `scripts/check-secrets.mjs` (`npm run secrets:check`, offline, in CI beside gitleaks; the patterns are in `scripts/lib/secretPatterns.mjs`), `src/gates/scripts.test.ts` and `src/gates/accessibility.test.ts`, `docs/accessibility-audit.md`, `docs/production-readiness-review.md`. CI already had `npm audit` and the NuGet vulnerable-package scan.
  - Not done: the load test and the drill have not been run (they need your database); manual accessibility passes; a formal threat model. All are listed in the readiness review.
