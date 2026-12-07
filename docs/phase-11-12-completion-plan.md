# Phase 11 and 12 completion plan

Resumable: each part is self-contained, so the session can be cleared after any part. Read this file, `CLAUDE.md` and the Phase 10, 11 and 12 notes in `docs/implementation-plan.md`, then start the first part marked TODO.

## Status

| Part | Scope | Status |
|---|---|---|
| 1 | XLSX and PDF export, report schedules, in-app export notices, reports screen (saved views with Apply, reports, jobs, approvals), Save as report, ASSET_MANAGER outside-audience grants | DONE (commit "Phase 11: XLSX and PDF export, report schedules...") |
| 2 | Capital projects and development dashboard (tables already exist) | DONE (commit "Phase 12: Capital projects...") |
| 3 | Partnerships: agreements, obligation tracker (SCN-007), partner restricted scope | DONE (commit "Phase 12: Partnerships...") |
| 4 | Investor and ownership reporting, legal obligations (new tables needed) | DONE (see the part 4 notes in `docs/implementation-plan.md`; needs your build, test, database reset and fixture run) |
| 5 | Separate Worker project | DEFERRED (decided 2026-12-07: keep the in-API runner; revisit on the triggers in Part 5) |

## Summary

The first Phase 12 pass said capital projects and partnerships "need new tables". That was wrong for both: `dw.DimProject`, `dw.FactProjectMilestone` and `dw.FactCapitalProjectCost` (`db/01-schema.sql:258`, `:492`, `:498`) and `dw.FactPartnershipAgreement` and `dw.FactPartnershipObligation` (`:507`, `:515`) exist and are seeded (`db/seed/01-synthetic-seed.sql` around lines 510 to 520). Only investor commitments and distributions, and legal obligations with evidence, have no tables (API guide section 15.1). Parts 2 and 3 therefore need no schema change; Part 4 does.

## What the code does today

- Finance pattern to copy: `Metrics/FinanceCalculator.cs` (pure), `FinanceStore.cs`, `FinanceService.cs`, `Services/FinanceDashboardBuilder.cs`, `Contracts/FinanceContracts.cs`, `Endpoints/FinanceEndpoints.cs`; registry `Metrics/MetricRegistry.cs` must equal the seeded `ops.MetricDefinition` rows and the `## CODE — Name` headings in `docs/02_KPI_and_Financial_Calculation_Dictionary.md` (`MetricRegistryTests`).
- Persona catalogue: `Domain/WorkspaceCatalog.cs` (tabs, personas, `CanOpenHome`); `DEVELOPMENT`, `UNIVERSITY_PARTNERSHIP`, `INVESTOR_REPORTING`, `LEGAL_RISK` personas exist in the seed (`db/seed/01-synthetic-seed.sql:527-531`) but have no workspace configuration yet.
- Permissions: `Auth/Permissions.cs` (`PARTNER.READ`, `INVESTOR.READ`, `REPORTS.APPROVE`). Seed grants at `db/seed/01-synthetic-seed.sql:541-556`.
- Scope: `app.fnAllowedProperty`; scope grants already include `OWNERSHIP_VEHICLE` (`Services/WorkspaceService.cs:52`, `Data/IdentityStore.cs:62`). No endpoint reads data through an ownership-vehicle or partner-agreement grant yet. Restricted scopes must be separate grants, never inherited from portfolio or region access (`docs/implementation-plan.md` Phase 12 text).
- Export and approval: `Services/ExportService.cs`, `Domain/ExportRules.cs` (`ExportCatalog.Dashboards` lists exportable dashboards and their permissions), `Domain/ReportApproval.cs`, `Endpoints/ReportEndpoints.cs`. A new dashboard becomes exportable by adding it to `ExportCatalog` and `ExportService.LoadAsync`.
- OpenAPI stubs to replace (not match the "never serialise internal keys" and "count, never list" rules unchecked): `getAssetDashboard` (`docs/CampusInsights_API_OpenAPI_3.1.yaml:954`), `getPartnershipsDashboard` (`:1098`), `getInvestorDashboard` (`:1134`), `listDevelopmentProjects` (`:2152`), `getDevelopmentProject` (`:2182`), `listPartnerships` (`:2209`), `listPartnershipObligations` (`:2239`).
- Client pattern: `features/finance/ui/FinanceScreen.tsx` with `useDashboard` and `DashboardBody` (pass `exportPage` to get the Download bar), tabs in `app/routes/tabs.ts` and `app/screens.ts`, routes in `app/App.tsx`.

## Part 2: capital projects (Development persona)

- Metrics (new registry codes, KPI dictionary headings, seeded definitions, hand fixtures in `docs/kpi-fixtures.md` section 16): approved budget, committed and spent cost (by `CostStatusCode`), forecast at completion (spent + committed + remaining estimate; the remaining estimate has no source, so FAC is "committed plus spent" and says so), budget variance, milestone slippage (forecast date minus baseline, critical milestones flagged), percent of budget spent. Ratios are ratios of sums; no budget gives UNAVAILABLE.
- SQL: `sem.fnCapitalProjects(@AsOfDate)` and `sem.fnProjectMilestones(@AsOfDate)` returning sums and counts with internal keys; scope through the project's property (`app.fnAllowedProperty`); a project with no property (portfolio-level) is visible only with a portfolio-wide grant (decide and record).
- API: `/analytics/development/projects`, `/analytics/development/projects/{projectId}` (public id), `/dashboards/development` (`OPERATIONS.READ` or a new `DEVELOPMENT.READ`; prefer reusing `FINANCE.READ` plus `OPERATIONS.READ`, which the `DEVELOPMENT` role already holds). Replace the OpenAPI stubs. Projects are counted and ranked, not row-dumped beyond what the detail needs.
- Client: `features/development/`, a Development tab for the `DEVELOPMENT` persona, workspace catalogue entry.
- Tests: calculator, fixtures store, API tests (scope, permission, no internal keys), `db/fixtures/development-fixture.sql` (rolls back).

## Part 3: partnerships (University Partnership persona)

- Obligation tracker (SCN-007): counts by status, overdue (due date before as-of and not complete), evidence incomplete, next due; per agreement and per university. Agreements are `IsConfidential`: visible only with `PARTNER.READ` plus a PARTNER_AGREEMENT scope grant. Check whether `app.ScopeGrant` can hold that scope type today (`db/01-schema.sql`, scope type column and `app.fnAllowedProperty`); if not, add a small additive `app.fnAllowedAgreement` and the seed grants for `demo.partner` (schema change: needs the user to reset the database).
- API: `/analytics/partnerships/obligations`, `/dashboards/partnerships`, agreement detail by public id. No contract terms or financials beyond what the tables hold.
- Client: `features/partnerships/`, a Partnerships tab, exportable via `ExportCatalog` (`PARTNER.READ`).
- Tests as Part 2, including a negative test that a portfolio-wide user without the partner grant sees nothing and gets 403.

## Part 4: investor and legal (schema needed)

- New additive tables (re-runnable, BIGINT keys, public ids): `dw.FactOwnershipCommitment`, `dw.FactOwnershipDistribution` (per ownership vehicle: committed, contributed, distributed, as-of), `dw.FactLegalObligation` (code, owner role, due date, status, evidence status; no document content). Seed synthetic rows for the existing `dw.DimOwnershipVehicle` rows (`db/01-schema.sql:125`, seed `:89`), then `npm run db:gen` and `db:check`.
- Scope: `OWNERSHIP_VEHICLE` grant is the restricted scope; add `app.fnAllowedVehicle` and grant `demo.investor` a vehicle subset. `INVESTOR.READ` alone must not reveal a vehicle outside the grant.
- API: `/analytics/investor/vehicles`, `/dashboards/investor`, `/analytics/legal/obligations`; investor reports flow through the existing approval gate before export.
- Client: `features/investor/`, `features/legal/` (or one Ownership tab each for `INVESTOR_REPORTING` and `LEGAL_RISK`).
- Needs the user to reset the database and run a new fixture.

## Part 5: Worker project

Move `ExportJobRunner` into `server/CampusInsights.Worker` only if external delivery or a separate deploy is wanted. It needs the DI registrations in `Program.cs` extracted to a shared extension method first. Until then the in-API hosted service (`Jobs:RunnerEnabled`) is the design.

**Deferred (decided 2026-12-07).** Exports are small tables, the demo has one user and one local database, and nothing is delivered outside the app, so a Worker would add a second project, process and DI extraction without a benefit. Revisit when either trigger arrives: (1) external delivery of scheduled reports (email or SFTP), which would put credentials in a process the API should not hold, or (2) a wish to show API and Worker as separate deployables. The schedule claim is already optimistic, so two runners cannot double-fire; that does not need a Worker.

## Phases

Each part: SQL and seed (if any) with `db:gen` and `db:check`, C# pure rules, store, service, endpoints, OpenAPI plus `npm run api:gen`, tests, client, KPI fixtures and dictionary, plan notes, CLAUDE.md paragraph, commit "Phase N: ..." and push. Never run `dotnet` or the SQL scripts; end each part with a "Needs you" run list in the plan notes.

## Risks

- Everything server-side is unbuilt and untested until the user runs `dotnet build` and `dotnet test`; expect compile fixes after the first build of parts 1 to 4.
- Restricted scopes are the highest-risk design: a leak here exposes confidential agreements or vehicles. Every endpoint needs a negative test.
- Part 4 adds seed data and a schema change; reset the test database after it.

## Open decisions

1. `ASSET_MANAGER` now holds `INVESTOR.READ` and `PARTNER.READ` so someone can author outside reports. Confirm or choose another role.
2. DECIDED in part 2: development data uses `FINANCE.READ` plus `OPERATIONS.READ` plus a PROJECT grant.
3. DECIDED 2026-12-07: keep the in-API runner; the Worker project is deferred (see Part 5).
4. Scheduled exports are CSV only; add a format to the schedule if wanted (needs a column or the definition JSON).
