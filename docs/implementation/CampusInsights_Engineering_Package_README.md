# Campus Insights — SQL & API Engineering Package

**Package version:** 1.0  
**Prepared:** December 6, 2026  
**Product:** Campus Insights  
**Local SQL database:** `CampusInsights`  
**API route root:** `/api/v1`  
**Data:** Entirely fictional synthetic student-housing demonstration data

> This is an independent technical demonstration package. It is not supplied, authorized or validated by Campus Apartments and contains no Campus Apartments internal data. Do not connect these scripts or this proposed API to any company system without explicit authorization.

## 1. Package contents

| File | Purpose |
|---|---|
| `CampusInsights_Provisioning_And_Seed.sql` | **Recommended first-run script.** Creates the local `CampusInsights` database if absent, provisions schemas/tables/constraints/indexes/views, seeds the synthetic portfolio and runs post-flight checks. |
| `CampusInsights_Provisioning.sql` | DDL-only version. Creates the database/schemas/tables/constraints/indexes/views, but does not seed business data. |
| `CampusInsights_Synthetic_Seed.sql` | Synthetic reference and fact data load. Run after the DDL-only script. It skips if `dw.DimProperty` already contains data. |
| `CampusInsights_API_OpenAPI_3.1.yaml` | Machine-readable OpenAPI 3.1 contract for Swagger UI, Scalar, Postman/Insomnia and TypeScript client generation. |
| `CampusInsights_API_Implementation_and_Swagger_Reference.md` | Human-readable API implementation guide, endpoint inventory, permission model, page composition, UX contract and SQL mapping. |
| `CampusInsights_Engineering_Package_README.md` | This runbook and package index. |

## 2. SQL Server prerequisites

- SQL Server 2019 or later is the stated minimum for this script baseline.
- Run in SQL Server Management Studio (SSMS) or Azure Data Studio with SQL script batch support (`GO`).
- The login must have permission to create a database and schemas, create tables/views/indexes, and insert seed data. Alternatively, create `CampusInsights` manually and grant the required database permissions.
- A **clean local development database** is strongly recommended for the first run.
- The seed includes generated dates, synthetic financial data, leasing history, academic calendars, operational data, demo user-role-scope records and dashboard state.
- No real tenant, employee, applicant, resident, company financial or partner data should be added to this independent demo.

## 3. Recommended first run: all-in-one

1. Open SSMS or Azure Data Studio and connect to your local SQL Server instance.
2. Open `CampusInsights_Provisioning_And_Seed.sql`.
3. Confirm the target server/instance in the query window. The script creates/uses database `[CampusInsights]`.
4. Execute the entire script, including all `GO` batch separators.
5. Review the result sets at the end of the script. The expected core counts are:
   - 16 properties.
   - 11,000 bed records / bed-equivalent inventory.
   - 9 campuses.
   - Four regions with bed totals that reconcile to the portfolio total.
   - Demo user records and populated leasing, finance and operations facts.
6. Review the PK/FK type validation queries. They should return **zero rows**.
7. Review the semantic view samples and confirm they return fictional data.

The script uses conditional DDL creation and does not drop an existing database. The synthetic seed is guarded and runs only when `dw.DimProperty` is empty. For a fully clean reset during development, manually drop/recreate the local demo database after confirming that it contains no data you need to keep, then rerun the all-in-one script. The delivered script does not automatically drop any database.

## 4. Alternative: run provisioning and seed separately

Use this when you want to inspect the schema before loading data:

1. Run `CampusInsights_Provisioning.sql` in SSMS/Azure Data Studio.
2. Confirm the database and schemas are present.
3. Run `CampusInsights_Synthetic_Seed.sql`.
4. Review the seed counts and validation output.

Do not run the seed before the DDL. Do not run both the all-in-one script and the separate provisioning/seed scripts against the same database unless you deliberately intend to verify their guarded rerun behavior.

## 5. Database layout

The initial database uses the following schemas:

| Schema | Purpose |
|---|---|
| `ref` | Reference data such as currencies, source systems and data statuses. |
| `stg` | Source-like landing/staging records, ingestion batches and rejected records. |
| `dw` | Conformed dimensions, bridge tables and leasing/occupancy/financial/operations facts. |
| `sem` | Business-friendly semantic views for UI/API query starting points. |
| `app` | Synthetic users/roles/scopes, preferences, dashboard layouts, notifications, actions, exceptions, saved views, reports and export jobs. |
| `ops` | Pipeline runs, dataset refreshes, data-quality rules/results and metric definitions. |
| `audit` | Application/data audit events. |

## 6. Non-negotiable SQL and API identifier convention

- Every relational table PK and FK column uses `BIGINT`.
- API-addressable entities have a distinct `UNIQUEIDENTIFIER` public ID (usually `PublicId`).
- Resolve public GUIDs to internal BIGINT keys only inside the trusted API/data-access layer after authorization.
- Never serialize internal BIGINTs in API routes, JSON, query strings, exports, notifications, JWT claims, browser state, client-visible errors, telemetry or AI tools.
- Numeric measures such as a count, balance, amount, page size or number of beds remain valid numeric fields; the rule prohibits surrogate identifiers, not business values.
- GUIDs are not authorization: every object lookup still requires role/scope/operation checks.

The SQL script includes catalog queries that identify any PK/FK column with a non-BIGINT SQL type. They should return no rows for this schema.

## 7. Synthetic data coverage

The canonical demonstration portfolio has 16 fictional properties across four regions and nine university campuses, totaling exactly 11,000 bed-equivalent inventory. The seed provides a multi-year academic calendar, a mixture of per-bed and unit-based lease allocations, leasing leads/applications/events, lease charges and concessions, renewals, leasing-pace snapshots, property operating snapshots, GL-like transactions, budgets, forecasts, receivables, cash applications, work orders, unit turns, marketing spend, projects, capital costs, P3 agreements/obligations, users/roles/scopes, dashboard preferences/layouts, notifications, exceptions, actions and data-quality metadata.

The fictional company/property data is intended to exercise:

- Academic-year and academic-term comparisons.
- Matched days-before-term leasing pace.
- Gross leases versus net leased beds and cancellations.
- Future leased inventory versus physical occupancy.
- Contractual/scheduled rent versus recognized GL revenue and cash application.
- Revenue, contra-revenue/concessions, operating expenses and illustrative NOI.
- Actual, budget, forecast and scenario distinction.
- Work-order backlog and turn readiness.
- Scoped user dashboards and negative permission tests.
- Stale/partial data warnings and data quality failures.

## 8. API contract quick start

### 8.1 Import the OpenAPI contract

Open `CampusInsights_API_OpenAPI_3.1.yaml` in one of:

- Swagger UI / ASP.NET Core OpenAPI tooling.
- Scalar API Reference.
- Postman or Insomnia (OpenAPI import).
- TypeScript codegen via `openapi-typescript` or an equivalent tool.

The OpenAPI file defines 81 paths, 92 operations and 169 named schemas. It is a contract, not a live server. The local sample API URL is `https://localhost:7143`; use your actual ASP.NET Core launch profile URL when implementing.

### 8.2 Authentication

The protected endpoints expect `Authorization: Bearer <JWT access token>`. The proposed PWA sign-in uses OIDC Authorization Code + PKCE with an established identity provider. The API must validate signature, issuer, audience, expiry and required scopes/claims. Role and property/region/entity/partner scope grants are resolved server-side. The `/health/live` and `/health/ready` routes are intentionally unauthenticated probes and must not reveal secrets.

### 8.3 First frontend calls

Recommended initial UI call sequence:

1. Sign in through the development OIDC provider / test tenant.
2. `GET /api/v1/me`.
3. `GET /api/v1/workspace`.
4. `GET /api/v1/filters/context`.
5. `GET /api/v1/dashboards/leasing` or `/api/v1/dashboards/regional`.
6. Open a drill-down using `/api/v1/analytics/leasing/pace` or `/api/v1/analytics/occupancy/summary`.

Use the composite dashboard response for first render; use focused analytics endpoints for tabs, detailed tables and drill-down. Do not call one endpoint per KPI tile.

## 9. UX response conventions

Every non-file response uses a `data` object and a `meta` object. Metadata includes request/correlation IDs, generation/as-of timestamps, data status, freshness, scope and warnings. The synthetic seed must be displayed as `ILLUSTRATIVE` in the UX. A 200 response may legitimately contain `STALE`, `PARTIAL` or `UNCERTIFIED` status so the UI can render a degraded-but-usable view; do not turn missing data into zero. Errors use `application/problem+json` with a stable error `code`, correlation ID and optional field errors.

Dashboard response models are page-ready: KPI cards, chart widgets, table widgets, exception/action lists, available filters and drill-down routes. The same domain calculations back standalone analytics endpoints.

## 10. Current limitations and validation status

- The SQL scripts were statically reviewed for table/view counts, FK dependency order, the BIGINT PK/FK convention, and seed consistency checks embedded in the scripts. They have **not** been executed against a live SQL Server instance in this creation environment. Run them on your local SQL Server and resolve any environment-specific compatibility or permission issues before beginning API integration.
- The OpenAPI YAML was parsed and structurally checked: all `$ref` values resolve, operation IDs are unique, path parameters match their placeholders, and no numeric surrogate-ID schema fields were found. A full OpenAPI validator and generated TypeScript compile should be added to CI as an additional gate.
- The SQL is a local/demo bootstrap, not a production migration framework. Use versioned migrations and a controlled migration process for future development.
- Some long-term API routes intentionally anticipate future schema/source expansion (notably detailed procurement POs/invoices, expanded vendor parent/contract model, richer inventory-status event history, utility metering, formal investor distribution/capital structures and external report approval history). The API implementation guide calls these gaps out; they do not block the first leasing/occupancy vertical slice.
- The proposed API endpoints have not yet been implemented or deployed.
- Authentication provider, tenant, issuer, audience, token claims, CORS origins and app-user provisioning need local configuration.

## 11. Recommended implementation sequence

1. Run SQL provisioning and seed locally; confirm post-flight checks pass.
2. Create the .NET solution and configure OIDC/JWT validation.
3. Implement `GET /me`, `/workspace`, `/filters/context` and property/reference reads.
4. Implement leasing/occupancy semantic query services and reconcile against the SQL views/fixtures.
5. Implement composite leasing/regional dashboard endpoints.
6. Build the first React persona dashboard using generated OpenAPI types.
7. Add scope-based authorization denial tests and automated BIGINT/GUID leak tests.
8. Add financial analytics, actions, reports, operations and extended domains.
9. Add AI only after metric and permission behavior has been verified.

## 12. File integrity and safe use

Keep this package together under version control. When changing a SQL table or API field, update the business/data dictionary, OpenAPI contract, API implementation guide, migrations, seed data and automated tests together. Never edit production data through the synthetic seed script. Never use live Campus Apartments credentials/data in an independent local demo.
