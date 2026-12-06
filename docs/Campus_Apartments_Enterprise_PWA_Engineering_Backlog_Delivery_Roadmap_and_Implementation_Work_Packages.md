# Campus Apartments Enterprise PWA
## Engineering Backlog, Delivery Roadmap & Implementation Work Packages

**Document ID:** CA-EIP-EBL-001  
**Version:** 1.0 — Assumption-Based Engineering Baseline  
**Prepared:** December 6, 2026  
**Status:** Proposed engineering plan; not authorized, approved or validated by Campus Apartments  
**Primary audience:** Product owner, business analyst, solution architect, data engineer, backend engineer, frontend engineer, QA, security and demonstration stakeholders  
**Upstream product documents:**
- CA-EIP-VIS-002 — Full Product Vision, Persona Operating Model & Enterprise Functional Requirements
- CA-EIP-MFR-001 — Master Functional Requirements & Traceability Specification
- CA-EIP-BIM-001 — Business Information Model & Analytical Specification
- CA-EIP-KPI-001 — Enterprise KPI & Financial Calculation Dictionary
- CA-EIP-SYN-001 — Canonical Synthetic Enterprise & Scenario Catalogue
- CA-EIP-TAI-001 — Technical Architecture & Implementation Specification

**Technology baseline:** SQL Server / SQL data warehouse; C# and ASP.NET Core REST API; React + TypeScript responsive PWA; JWT bearer access tokens issued by an OIDC/OAuth 2.0 identity provider; governed AI tool orchestration.

---

# 0. Executive Summary

This document converts the product vision, master requirements, business information model, KPI dictionary, synthetic enterprise definition and technical architecture into an actionable engineering plan. It defines the work to be performed, the order in which it should be performed, the evidence required to accept each work package, and the release gates that prevent the project from accumulating disconnected database, API and frontend components.

The recommended delivery method is **incremental vertical-slice development over a governed shared foundation**. Build one complete path—from synthetic source data, through ingestion and SQL, through certified KPI services and a secured API, into a responsive persona workspace—before multiplying modules and personas. Expand the same reusable architecture as each new business capability is delivered.

The first demonstrable slice is:

> A leasing analyst or regional manager signs in through the configured identity provider, receives a JWT access token, opens an authorized property/region workspace, views current and historical leasing pace and occupancy metrics calculated from synthetic SQL warehouse data, drills into a property-level explanation, and sees data freshness and quality metadata. Automated tests prove the same result is calculated consistently in SQL/API/report fixtures and that no BIGINT database identifier is exposed to the browser.

This first slice is intentionally narrow but architecturally complete. It validates the highest-risk cross-layer assumptions early: SQL conventions, synthetic data, metric correctness, API contracts, JWT validation, scope authorization, React data loading, responsive layout, freshness, telemetry and end-to-end testing.

## 0.1 Delivery principles

1. **Requirements traceability:** every meaningful backlog item references one or more requirement IDs from CA-EIP-MFR-001 and the applicable business/KPI model.
2. **One shared data truth:** every role workspace consumes the same certified metrics and business definitions.
3. **No numeric database IDs at the client boundary:** every PK/FK is BIGINT internally; every client-addressable entity uses a separate GUID public reference.
4. **JWT, not a custom authentication protocol:** the identity provider authenticates users and issues JWT access tokens; the API validates tokens and enforces authorization.
5. **Secure by default:** deny by default, least privilege, scope-aware API/data access and positive/negative authorization tests.
6. **Synthetic data only:** use the canonical fictional Northstar Student Living data set, not real Campus Apartments data or copied real resident/employee information.
7. **Read-only integration first:** source integration is read-only by default; write-back requires an approved, separately scoped work package.
8. **Metric correctness precedes AI:** AI may explain certified results but must not originate financial calculations or unrestricted SQL.
9. **Operational integrity is a feature:** stale, partial, failed or uncertified data states must be visible and must not be silently presented as current.
10. **Release value in every increment:** each release should produce a demonstrable user outcome, not just infrastructure completion.

## 0.2 Important scope boundary

The plan is designed for a fictional demonstration product using industry-derived assumptions. It does not assert that Campus Apartments uses any named technology, database, accounting platform, property-management system, role hierarchy or workflow. Company-specific source mappings, access policy, retention, partner disclosures and financial definitions remain validation items until authorized discovery is possible.

## 0.3 Planning vocabulary

| Term | Meaning |
|---|---|
| Epic | A large business or technical capability delivered through related stories. |
| Feature | A coherent user-visible or platform capability within an epic. |
| Story | A small, testable unit of user or platform value. |
| Task | A specific engineering activity that contributes to a story. |
| Spike | Time-boxed investigation used to resolve uncertainty; it must produce an artifact or decision. |
| Gate | A set of conditions that must pass before a release or dependent work begins. |
| Vertical slice | An end-to-end capability across data, API, security and UI. |
| P0 / P1 / P2 | Backlog priority: P0 essential foundation / first slice; P1 core product; P2 advanced or later capability. |
| Must / Should / Bonus | Business priority from the requirements documents; distinct from delivery order. |
| H0–H5 | Product horizon: foundation, shared analytics, operational execution, financial/planning intelligence, asset/partner intelligence, advanced optimization/AI. |

---

# 1. How to Use This Backlog

## 1.1 Relationship to the upstream documents

This backlog does not replace the earlier requirements or architecture documents. It operationalizes them.

| Upstream artifact | How this plan uses it |
|---|---|
| Full Product Vision | Defines business outcomes, personas, domains and long-term product direction. |
| Master Functional Requirements | Provides requirement IDs, persona needs, priority, acceptance intent, security and telemetry expectations. |
| Business Information Model | Defines domain entities, relationships, event lifecycles, grains, temporal rules and data ownership assumptions. |
| KPI Dictionary | Defines metrics, formulas, aggregation rules, caveats and deterministic test scenarios. |
| Synthetic Enterprise Catalogue | Defines the fictional company, 16 properties, 11,000 bed-equivalent inventory, demo users and demonstration scenarios. |
| Technical Architecture | Defines component boundaries, SQL conventions, .NET API, JWT/OIDC, React PWA, AI, deployment and non-functional targets. |

If an implementation choice conflicts with an upstream requirement or business definition, do not silently change the definition. Create a change request, identify the impacted requirements/metrics/tests, obtain product/data-owner approval and update the relevant documents.

## 1.2 Backlog traceability fields

Every story should carry:

- Story ID and title.
- Epic and feature.
- User/platform value statement.
- Related master requirement IDs.
- Related persona(s) and decision(s).
- Related business entities and KPI IDs.
- Priority and delivery horizon.
- Dependencies and blockers.
- Acceptance criteria.
- Security/data classification considerations.
- Required automated tests.
- Telemetry and operational evidence.
- Demo/release inclusion.
- Status, owner and change history.

## 1.3 Delivery order versus business priority

A requirement marked Must is not automatically an early sprint item. For example, investor reporting may be a Must for that persona but cannot be delivered responsibly until the ownership model, scope authorization, report approval and data classification capabilities are ready. Conversely, developer tooling and CI/CD may not be visible to users but are essential delivery foundations.

## 1.4 Recommended board structure

Use a single backlog board with these work item types:

- Epic
- Feature
- User Story
- Engineering Task
- Defect
- Spike / Research
- Data Quality Issue
- Security Finding
- Architecture Decision

Suggested workflow states:

`Proposed → Ready for Refinement → Ready → In Progress → In Review → QA / Validation → Accepted → Released`

Use `Blocked` as a visible state with a mandatory blocker reason and owner. Do not use `Done` to mean merely “code merged”; a story is Done only when its acceptance, test, security and documentation evidence is complete.

---

# 2. Product Delivery Strategy and Release Horizons

## 2.1 Recommended release sequence

| Release | Name | Primary outcome | Included capability |
|---|---|---|---|
| R0 | Engineering foundation | Repeatable, secure development environment | Repository, coding standards, CI, environments, secrets, telemetry skeleton, test framework |
| R1 | Data foundation | Reproducible synthetic enterprise data | SQL schemas, BIGINT/GUID pattern, reference data, seed generator, staging/load controls |
| R2 | Certified leasing/occupancy analytics | Trusted shared metrics | Leasing/occupancy facts, semantic views, KPI tests, freshness and quality metadata |
| R3 | First end-to-end vertical slice | Demonstrable secured product | OIDC/JWT, API contracts, role/scope, React app shell, analyst/regional workspace, drill-down |
| R4 | Shared persona workspaces | Reusable multi-role experience | Executive, property manager, leasing manager, analyst, regional, finance and asset views |
| R5 | Financial and operating intelligence | Connect operational drivers to financial outcomes | GL-like transactions, P&L, budget/actual, NOI, expenses, work orders, turns, exceptions |
| R6 | Reporting and action management | Turn analysis into accountable work | Saved views, exports, report packs, actions, notes, audit and workflow telemetry |
| R7 | Extended enterprise domains | Broader operating model | Marketing, procurement, vendor, projects, development, P3/partnership and investor reporting |
| R8 | Forecasting and scenario management | Forward-looking decision support | Leasing forecast, occupancy forecast, rolling financial forecast, scenario comparison and accuracy |
| R9 | Governed AI and optimization | Lower-friction analysis and insight | AI tool orchestration, grounded explanations, summaries, recommendations for human review |
| R10 | Production hardening and scale | Operable enterprise service | Resilience, DR, performance, governance, integrations, advanced admin and production support |

These releases are capability groupings, not calendar commitments. The release boundary should be adjusted using actual team size, source readiness, acceptance results and business feedback.

## 2.2 Foundation before feature multiplication

Do not start by creating 16 fully separate dashboards. First implement reusable concepts: user context, property/region scope, selected academic term, certified metric service, filter model, drill-down, freshness metadata, exception pattern and responsive page shell. Persona workspaces should compose these common capabilities.

## 2.3 Release success measures

Each release must define:

- User-visible outcome.
- Requirements satisfied.
- Data and KPI coverage.
- Security and authorization tests passed.
- Performance and reliability evidence.
- Known limitations and data caveats.
- Demonstration script.
- Adoption/telemetry measures where real users are involved.
- Rollback or feature-disable plan.

---

# 3. Epic Catalogue

The following epics form the recommended engineering structure. The epic IDs should remain stable even if the delivery order or feature names change.

| Epic | Name | Horizon | Priority | Primary outcome |
|---|---|---|---|---|
| E00 | Product governance and traceability | H0 | P0 | Requirements, decisions and delivery remain controlled and traceable. |
| E01 | Repository, developer experience and CI/CD | H0 | P0 | Team can build, test and deploy reproducibly. |
| E02 | Identity, JWT authentication and authorization | H0 | P0 | Secure user identity and scope-aware data access. |
| E03 | SQL platform and relational conventions | H0 | P0 | Governed SQL environment with BIGINT/GUID standards. |
| E04 | Synthetic enterprise and source-feed generation | H0/H1 | P0 | Reproducible fictional data across the business domains. |
| E05 | Data ingestion, staging and quality | H0/H1 | P0 | Controlled, observable data loading and reconciliation. |
| E06 | Dimensional warehouse and historical model | H1 | P0 | Conformed entities, fact grains, snapshots and lineage. |
| E07 | KPI semantic layer and calculation certification | H1 | P0 | One reusable, tested definition for every published measure. |
| E08 | REST API foundation and domain services | H0/H1 | P0 | Versioned, secure, observable and documented APIs. |
| E09 | React application shell and design system | H0/H1 | P0 | Responsive, accessible shared UI foundation. |
| E10 | First leasing/occupancy vertical slice | H1 | P0 | End-to-end business value across data, API and UI. |
| E11 | Persona workspaces and navigation | H1/H2 | P1 | Tailored role experiences over shared capabilities. |
| E12 | Financial analytics and management reporting | H3 | P1 | Reconciled financial performance, variance and NOI insight. |
| E13 | Operations, exceptions and action management | H2/H3 | P1 | Connect performance insights to accountable follow-up. |
| E14 | Reporting, exports and distribution | H2/H3 | P1 | Reusable, controlled management reporting. |
| E15 | Extended domains: marketing, procurement, facilities, development and partnerships | H2/H4 | P1/P2 | Broader operational and institutional intelligence. |
| E16 | Forecasting, budgeting and scenario planning | H3/H5 | P1/P2 | Forward-looking planning and sensitivity analysis. |
| E17 | Governed AI business intelligence | H5 | P2 | Grounded natural-language exploration and explanation. |
| E18 | PWA experience, offline and performance | H1/H2 | P1 | Useful phone/tablet/desktop experience with safe caching. |
| E19 | Observability, quality engineering and production operations | H0–H5 | P0/P1 | Reliable, diagnosable and supportable service. |

---

# 4. Global Engineering Standards (Apply to Every Epic)

## 4.1 SQL key and public identifier standard

**Non-negotiable rule:** all SQL relational primary-key and foreign-key columns use `BIGINT`; each API-addressable entity has a separate `UNIQUEIDENTIFIER` public identifier, normally named `PublicId`.

Reference DDL pattern:

```sql
CREATE TABLE dw.DimProperty
(
    PropertyKey BIGINT IDENTITY(1,1) NOT NULL,
    PublicId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_DimProperty_PublicId DEFAULT NEWSEQUENTIALID(),
    PropertyBusinessId NVARCHAR(50) NOT NULL,
    PropertyName NVARCHAR(200) NOT NULL,
    RegionKey BIGINT NOT NULL,
    IsCurrent BIT NOT NULL CONSTRAINT DF_DimProperty_IsCurrent DEFAULT (1),
    EffectiveStartAt DATETIME2(3) NOT NULL,
    EffectiveEndAt DATETIME2(3) NULL,
    CreatedAtUtc DATETIME2(3) NOT NULL CONSTRAINT DF_DimProperty_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_DimProperty PRIMARY KEY CLUSTERED (PropertyKey),
    CONSTRAINT UQ_DimProperty_PublicId UNIQUE NONCLUSTERED (PublicId),
    CONSTRAINT UQ_DimProperty_BusinessVersion UNIQUE (PropertyBusinessId, EffectiveStartAt),
    CONSTRAINT FK_DimProperty_Region FOREIGN KEY (RegionKey)
        REFERENCES dw.DimRegion(RegionKey)
);
```

Implementation requirements:

- Do not use `INT` as a PK or FK. `INT` may be used for non-identity attributes such as counts, sequence numbers or small enumerations when appropriate.
- Every relationship FK uses `BIGINT` and references the corresponding BIGINT PK.
- `PublicId` is unique and indexed for every externally addressable entity.
- Public GUIDs must be generated server-side; clients must not choose internal identity values.
- Resolve incoming GUIDs to BIGINT keys inside a repository/query service after authorization context is established.
- Do not return BIGINT values in DTOs, URLs, query strings, logs visible to the user, CSV/XLSX/PDF exports, browser storage, telemetry payloads or AI tool contracts.
- If an external source has numeric keys, preserve them only in restricted source-key mapping tables; never serialize them to clients.
- GUIDs are opaque references, not authorization tokens. Every lookup must still check user role and scope.

Example API contract:

```http
GET /api/v1/properties/6f8a59d1-6438-4a17-9b83-6a6cc3a19d52/occupancy?termId=5e23f60d-c819-46fc-99b6-5fa0d0bc6e62
Authorization: Bearer <access-token>
```

```json
{
  "propertyId": "6f8a59d1-6438-4a17-9b83-6a6cc3a19d52",
  "propertyName": "Harborstone Flats",
  "academicTermId": "5e23f60d-c819-46fc-99b6-5fa0d0bc6e62",
  "asOf": "2026-12-01T08:00:00Z",
  "dataStatus": "Current",
  "metrics": {
    "rentableBeds": 620,
    "leasedBeds": 518,
    "leasedOccupancyPct": 83.55
  }
}
```

The API response contains GUID references and business values only. No `PropertyKey`, `AcademicTermKey`, `RegionKey` or other numeric surrogate keys appear.

## 4.2 JWT and identity standard

- Use an established OIDC/OAuth 2.0 identity provider; do not build a bespoke password store or custom JWT issuer.
- Browser sign-in uses Authorization Code Flow with PKCE.
- API uses JWT bearer validation for signature, issuer, audience, lifetime and required scopes/claims.
- Access tokens are short-lived according to identity-provider policy; refresh/session handling follows the provider's recommended SPA pattern.
- Do not store long-lived access or refresh tokens in `localStorage`.
- For a pure SPA, use the identity provider's supported browser library and memory/session handling strategy. If a Backend-for-Frontend is selected later, document that as an architecture decision; do not mix BFF and direct-SPA models ad hoc.
- JWT claims establish identity and token-level permissions; the API resolves current application role/scope assignments server-side where dynamic revocation and data scope are required.
- Never trust a client-supplied role, property GUID or region GUID without checking it against the authenticated user's assignments.
- Authorization is deny-by-default and must apply to list, detail, aggregate, export, AI tool and action endpoints.

## 4.3 API conventions

- Version routes using `/api/v1/...` until a formal versioning policy is selected.
- Use plural resource names and GUID route identifiers.
- Use standard HTTP status codes and RFC 9457 Problem Details for errors.
- Use UTC ISO 8601 timestamps; expose property-local timezone only as an explicit field/context.
- Use explicit currency codes and units for financial/quantity fields.
- Support server-side paging, sorting, filtering and constrained aggregation.
- Validate filter names, operators and maximum date windows on the server.
- Every analytic response includes `asOf`, `dataStatus`, `lastSuccessfulRefreshAt`, `metricDefinitionVersion` and, where needed, `sourceCoverage`.
- Never return raw SQL, stack traces, connection information, internal keys or secret values in errors.
- Use idempotency keys for any future write operation that may be retried.

## 4.4 React/frontend conventions

- Use generated or shared API contract types; do not duplicate server business rules in components.
- Components render server-provided metric values and metadata; client-side formatting is allowed, client-side authoritative calculation is not.
- Every dashboard has Loading, Empty, Error, Stale, Partial and Unauthorized states where relevant.
- Preserve GUID references in routes; do not construct route identifiers from database numbers.
- Query cache keys include the authorized scope/context and filters; clear sensitive query caches on sign-out or scope change.
- Do not persist sensitive API results in service-worker caches or offline stores without explicit data classification and approval.

---

# 5. Epic E00 — Product Governance and Traceability

**Outcome:** the product remains anchored to business requirements and documented decisions.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E00-S01 Establish requirement repository | P0 | Store upstream product documents and requirement register in a version-controlled project location. | All current documents are versioned; links are resolvable; document owners and status are recorded. | MFR framework; all requirement domains |
| E00-S02 Define architecture decision record (ADR) process | P0 | Record decisions that affect data, security, API, hosting or UX. | ADR template exists; BIGINT/GUID and JWT decisions are recorded; superseded decisions remain discoverable. | TAI architecture governance |
| E00-S03 Establish traceability fields in work tracker | P0 | Add requirement IDs, persona, KPI, entity, API, test and release references to stories. | New stories cannot enter Ready without mandatory traceability fields or documented N/A. | MFR requirements framework |
| E00-S04 Create assumption and validation register | P0 | Track industry assumptions and company-specific unknowns. | Each assumption has confidence, owner, impact and validation status; synthetic assumptions are visibly labelled. | MFR AS register; BIM assumptions |
| E00-S05 Define change-control workflow | P1 | Control changes to business definitions and requirement scope. | KPI or data-model changes identify affected stories, tests, APIs and reports; approval recorded. | GOV; DAT |
| E00-S06 Define demo-content disclaimers | P0 | Prevent synthetic content from being mistaken for company facts. | UI and exported reports label the environment and data as fictional; no Campus Apartments branding implies endorsement. | SYN; legal/risk |

---

# 6. Epic E01 — Repository, Developer Experience and CI/CD

**Outcome:** all contributors can build, test, review and deploy the same application reproducibly.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E01-S01 Create source repository and folder conventions | P0 | Establish a repository for SQL, API, frontend, data generator, tests and docs. | Repository has documented structure, license notice for dependencies, README and contribution guidance. | TAI repo structure |
| E01-S02 Configure local development environment | P0 | Provide repeatable setup for SQL Server, API, frontend and optional worker. | New developer can start services using documented steps; no secrets committed; health checks pass. | TAI deployment/dev environment |
| E01-S03 Add environment configuration model | P0 | Separate local, dev, test, staging and production-like settings. | Configuration is environment-driven; secrets are injected; unsafe production settings fail fast in local/demo mode. | OPS; IAM |
| E01-S04 Configure build and test pipeline | P0 | Run SQL checks, .NET build/tests and frontend build/tests on pull requests. | Pipeline fails on compilation, test or lint errors; artifacts and test results are retained. | OPS; quality standards |
| E01-S05 Configure code quality and formatting | P1 | Establish analyzers, nullable reference types, TypeScript strict mode and formatting. | CI enforces agreed rules; warnings policy documented; formatting is deterministic. | TAI technology baseline |
| E01-S06 Configure dependency and secret scanning | P0 | Detect vulnerable packages and committed secrets. | Pull request scan runs; critical/high findings block release or require approved exception. | IAM; OPS |
| E01-S07 Establish pull request and review policy | P0 | Require review for protected branches. | Branch protection, required checks and review ownership are active. | GOV; OPS |
| E01-S08 Add versioned release artifacts | P1 | Produce repeatable API, frontend and worker artifacts. | Build artifacts have version/commit metadata and can be deployed without rebuilding. | OPS; release management |

---

# 7. Epic E02 — Identity, JWT Authentication and Authorization

**Outcome:** users securely sign in and only see actions/data within their assigned role and scope.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E02-S01 Select and configure OIDC identity provider for demo | P0 | Use an established provider and configure SPA/API registrations. | Authorization Code + PKCE completes; configured issuer/audience/scopes are documented; no custom password store is created. | IAM-001 onward; TAI identity |
| E02-S02 Implement JWT bearer validation in API | P0 | Validate access-token signature, issuer, audience, lifetime and required claims. | Valid token succeeds; expired, wrong issuer, wrong audience, altered signature and missing required scope are rejected. | IAM; TAI JWT |
| E02-S03 Implement frontend sign-in/sign-out | P0 | Add secure OIDC login flow and session expiry behavior. | Sign-in redirects correctly; sign-out clears app state/cache; expired session prompts re-authentication without exposing data. | ENT; IAM |
| E02-S04 Create application user mapping | P0 | Map identity-provider subject to app user via GUID public reference. | Internal user PK is BIGINT; public user ID is GUID; no internal key is returned to browser. | IAM; SQL key convention |
| E02-S05 Implement role assignments | P0 | Support multiple persona roles per user with effective dates. | Role assignments are server-managed, auditable and reflected in workspace capabilities. | IAM; P01–P16 personas |
| E02-S06 Implement scope assignments | P0 | Support portfolio, region, property, entity, project and partner scopes. | Scope is evaluated server-side; changing a route GUID cannot grant new access. | IAM; POR; INV; P3 |
| E02-S07 Add policy-based authorization | P0 | Enforce authorization for list, detail, aggregate and export operations. | Positive and negative tests cover every protected route family; unauthorized results do not leak existence-sensitive data. | IAM; all data domains |
| E02-S08 Add audit events for access and administration | P1 | Capture sign-in outcome, role/scope changes and sensitive data actions. | Events include actor public GUID, timestamp, action, target public GUID, outcome and correlation ID; no tokens/secrets logged. | AUD; GOV |
| E02-S09 Add demo user/role seed utility | P0 | Create fictional users for all 16 personas and scope combinations. | Seed is repeatable; each user has documented access; default passwords are not hard-coded as production credentials. | SYN demo user matrix |
| E02-S10 Add authorization regression suite | P0 | Test property/region/entity/partner boundaries and exports. | Every demo identity has at least one allowed and one denied test across relevant endpoints. | IAM; test strategy |

---

# 8. Epic E03 — SQL Platform and Relational Conventions

**Outcome:** create a well-governed SQL foundation that supports both warehouse analytics and application workflow data.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E03-S01 Provision development SQL Server environment | P0 | Create SQL Server database for synthetic development. | Environment is private/local or appropriately network restricted; version/compatibility level recorded; backup/restore smoke test completed. | TAI SQL baseline |
| E03-S02 Create schemas | P0 | Create `ref`, `stg`, `dw`, `sem`, `app`, `audit`, `ops`. | Schemas have defined purposes and least-privilege roles; deployment is repeatable. | BIM; TAI SQL design |
| E03-S03 Establish BIGINT PK/FK template | P0 | Define standards for identity keys and relationships. | All relational PK/FK columns use BIGINT; schema linter/test detects prohibited INT key columns. | Explicit user decision; TAI ID rule |
| E03-S04 Establish GUID public identifier template | P0 | Add unique `PublicId` to API-addressable entities. | GUID is generated server-side, unique and indexed; public DTOs use GUID references only. | Explicit user decision; TAI ID rule |
| E03-S05 Create source-key mapping convention | P1 | Preserve source system identifiers in restricted mappings. | Source key is scoped by source system/entity; never serialized to client; duplicate and remapping behavior documented. | INT; DAT lineage |
| E03-S06 Create migration/deployment mechanism | P0 | Version database schema changes. | Fresh database can be created from migrations/scripts; upgrade test succeeds; rollback/forward-fix policy documented. | OPS; TAI database operations |
| E03-S07 Define database security principals | P0 | Separate app read, app write, ETL, migration and admin principals. | Application runtime cannot perform schema changes; ETL cannot access unrelated secrets/data; permissions are tested. | IAM; security |
| E03-S08 Establish indexes and constraints baseline | P1 | Add FK indexes, unique PublicId indexes, natural-key constraints and check constraints. | Constraints enforce core invariants; query plan baseline is captured for high-use tables. | BIM; TAI SQL design |
| E03-S09 Add BIGINT/GUID leakage tests | P0 | Detect numeric internal keys in API responses and exports. | Automated contract scan fails build if known internal key fields are exposed; route tests confirm GUID-only addressing. | Explicit user decision |

---

# 9. Epic E04 — Synthetic Enterprise and Source-Feed Generation

**Outcome:** create coherent, reproducible, entirely fictional data for all product capabilities.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E04-S01 Implement canonical reference data | P0 | Seed regions, markets, campuses, academic calendars, terms, accounts and categories. | IDs and attributes match the synthetic catalogue; referential and count checks pass. | SYN; BIM dimensions |
| E04-S02 Implement 16-property/11,000-bed inventory generator | P0 | Generate properties, buildings, units, rooms and bed-equivalent records. | Property and regional bed totals reconcile exactly; every inventory item references valid parents. | SYN canonical portfolio |
| E04-S03 Implement academic calendar generator | P0 | Generate past/current/future academic years and terms with milestone dates. | Term IDs stable across reruns; milestones support days-before-term-start comparisons. | BIM temporal; KPI LEA/OCC |
| E04-S04 Implement prospect and funnel-event generator | P0 | Generate leads, stage transitions and application activity. | Event sequences are chronological; unique prospects vs events are distinguishable; fixed seed reproduces records. | LEA; SYN |
| E04-S05 Implement lease and bed-allocation generator | P0 | Generate executed, future, cancelled, unit-based and bed-based leases. | Lease agreements and bed allocations are separate; allocations do not exceed capacity; no numeric PK escapes. | LEA/OCC; BIM lease grain |
| E04-S06 Implement renewal lifecycle generator | P1 | Generate eligibility cohorts, offers, decisions and executed renewals. | Cohort maturity and statuses support all renewal KPI fixtures. | REN; SYN scenarios |
| E04-S07 Implement occupancy/inventory event and snapshot generator | P0 | Generate move-in/out, inventory status events and periodic snapshots. | Physical occupancy is not inferred solely from lease execution; snapshots reconcile to event state. | OCC; BIM temporal |
| E04-S08 Implement financial transaction/budget/forecast generator | P1 | Generate fictional GL-like lines, account mapping, budgets and forecast versions. | Transactions reconcile by period/entity/currency; actual/budget/forecast/underwriting remain distinct. | FIN; KPI dictionary |
| E04-S09 Implement work-order/turn generator | P1 | Generate service events, unit turns, costs and readiness dates. | Work order event histories and turn durations reconcile; ready beds are derived from defined states. | MNT; SYN scenarios |
| E04-S10 Implement scenario toggles and fixed seed | P0 | Generate baseline and 15 repeatable scenario conditions. | Each scenario can be enabled/disabled; same seed+version produces same business outcomes and documented checksums. | SYN scenario catalogue |
| E04-S11 Add synthetic-data watermarking | P0 | Mark data, reports and UI clearly as fictional. | `SyntheticRecordFlag` and source labels exist; exports carry a fictional-data notice; no real personal records are generated. | GOV; demo disclaimer |

---

# 10. Epic E05 — Data Ingestion, Staging and Quality

**Outcome:** data enters the warehouse through observable, repeatable and reconcilable pipelines.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E05-S01 Create source and dataset registry | P0 | Define logical sources, datasets, owners, sensitivity and refresh expectations. | Each dataset has source ID, steward, purpose, refresh class, lineage and quality profile. | DAT; INT; GOV |
| E05-S02 Create staging load framework | P0 | Load synthetic source-like batches to `stg`. | Loads are batch identified, idempotent and retain source record identifiers. | TAI ingestion |
| E05-S03 Implement schema validation | P0 | Validate required columns, types, codes and nullability. | Invalid rows are quarantined with reason; pipeline result records rejected counts. | DAT quality |
| E05-S04 Implement deduplication and idempotency | P0 | Prevent duplicate events/transactions across retries. | Re-running the same batch does not double-count facts; corrections are handled by explicit version/event logic. | INT; data integrity |
| E05-S05 Implement conformance/mapping rules | P0 | Map source-like statuses/accounts/categories to enterprise terms. | Mapping is effective-dated/versioned; unmapped values raise quality exceptions, not silent default categories. | BIM; KPI ownership |
| E05-S06 Implement load orchestration and retry policy | P1 | Orchestrate staging, validation, conformance and fact loads. | Retries are bounded and idempotent; failed steps visible with correlation and run ID. | OPS; INT |
| E05-S07 Implement reconciliation control totals | P0 | Compare source batch totals to target row/amount totals. | Every applicable feed has row count, sum/count control and rejected/unallocated balance; material mismatch blocks certification. | DAT; KPI tests |
| E05-S08 Implement data quality dashboards/endpoint | P1 | Expose pipeline status, quality failures and affected metrics to admins. | Data steward can see failure, time, impacted domain and remediation owner; users see metric status. | ADM; DAT |
| E05-S09 Implement freshness metadata | P0 | Publish source and dataset last-success timestamps. | API returns freshness status per dataset/metric; stale threshold is configurable by domain. | DAT; response metadata |
| E05-S10 Implement late-arriving/correction policy | P1 | Handle backdated leases, corrections and financial restatements. | Recorded time and effective time retained; restated reports are identifiable and auditable. | BIM temporal |

---

# 11. Epic E06 — Dimensional Warehouse and Historical Model

**Outcome:** build conformed dimensions, facts, bridges and snapshots using documented grain and temporal rules.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E06-S01 Implement conformed organization/property dimensions | P0 | Create region, market, campus, organization and property dimensions. | Stable business keys, BIGINT surrogate keys and GUID PublicIds; effective-dated assignments tested. | BIM core domains |
| E06-S02 Implement inventory dimensions | P0 | Create building, unit, room, floor-plan and bed dimensions/bridges. | Supports bed-based and unit-based leasing; capacity rollups reconcile. | BIM inventory |
| E06-S03 Implement academic/fiscal date dimensions | P0 | Create date, academic year, term, milestone and fiscal period structures. | Multiple calendars coexist; term offset and fiscal-period logic test correctly. | BIM temporal |
| E06-S04 Implement leasing event and allocation facts | P0 | Create prospect event, application stage, lease, lease-space allocation and lease charge facts. | Fact grain documented; lease count not inflated by bed allocation bridge; cancellation logic is idempotent. | LEA; BIM facts |
| E06-S05 Implement inventory status and snapshot facts | P0 | Create effective-dated inventory lifecycle and periodic snapshots. | Snapshot is date/term scoped; semi-additive handling documented; physical and leased occupancy differ. | OCC; BIM facts |
| E06-S06 Implement renewal fact structures | P1 | Store renewal cohort, eligibility and lifecycle events. | Cohort definition/version retained; accepted and executed renewals are distinguishable. | REN; BIM facts |
| E06-S07 Implement financial transaction and summary facts | P1 | Create account, financial transaction, period summary and budget/forecast facts. | Currency, accounting date, posting date and version basis retained; summaries reconcile to details. | FIN; BIM facts |
| E06-S08 Implement maintenance and turn facts | P1 | Store work-order events/snapshots and unit-turn cycles. | Unique work-order count and event count remain separate; days-to-ready calculation has timestamp basis. | MNT; BIM facts |
| E06-S09 Implement ownership/project/partner bridges | P2 | Model ownership interests, partnership agreement asset scope and project relationships. | Effective dates and authorization scope are represented without duplicating financial facts. | POR; INV; P3; DEV |
| E06-S10 Implement historical dimension versioning | P1 | Add Type 2 history where historical reporting requires it. | Effective intervals are valid/non-overlapping where exclusive; current vs historical rollup can be selected. | DAT; BIM temporal |

---

# 12. Epic E07 — KPI Semantic Layer and Calculation Certification

**Outcome:** publish common, deterministic, tested measures for all personas, reports and AI tools.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E07-S01 Create metric registry | P0 | Store metric ID, name, definition, unit, grain, owner, version and certification state. | Every exposed metric maps to KPI dictionary entry or is explicitly labelled derived/non-certified. | KPI-001; GOV |
| E07-S02 Implement occupancy and inventory measures | P0 | Implement rentable, offline, leased, physical occupied, available and preleased metrics. | Portfolio percentages use summed numerator/denominator; denominator policy and as-of date visible. | OCC; KPI occupancy |
| E07-S03 Implement leasing pace and target attainment | P0 | Implement executed/net leased beds, pace %, target attainment and prior-year pace delta. | Academic milestone alignment is tested; percentage-point deltas are labelled correctly. | LEA; KPI leasing |
| E07-S04 Implement funnel conversion and cancellation measures | P1 | Implement cohort-based stage conversion, stage duration and cancellations. | Count grain and cohort window exposed; mature/provisional cohort status visible. | LEA; KPI funnel |
| E07-S05 Implement renewal measures | P1 | Implement eligible, offered, accepted, executed and conversion measures. | Cohort maturity and eligibility rule version exposed; accepted != executed. | REN; KPI renewal |
| E07-S06 Implement rent/concession measures | P1 | Implement contractual, scheduled and effective rent definitions. | Per bed/unit basis explicit; concession inclusion rules versioned; not conflated with GL revenue. | REV/LEA; KPI rent |
| E07-S07 Implement financial and NOI measures | P1 | Implement operating revenue, expense, NOI, margin and budget variance. | Account mapping certification required; unfavorable/favorable logic category-aware; reconciliation tests pass. | FIN; KPI finance |
| E07-S08 Implement operations and readiness measures | P1 | Implement work-order, turn, backlog and cost-per-bed measures. | Event vs unique entity counts separate; time zone and business-hour policies documented. | MNT; KPI operations |
| E07-S09 Implement aggregation and weighted rollups | P0 | Centralize proper aggregation by supported dimensions. | No unweighted average of property percentages for portfolio KPIs; many-to-many joins do not inflate values. | KPI aggregation rules |
| E07-S10 Add deterministic calculation fixture suite | P0 | Build small hand-calculated fixtures for 120 KPI definitions, phased by use. | All metrics used in release have expected values and edge-case coverage; fixture suite expands with each domain. | KPI dictionary test fixtures |
| E07-S11 Publish metric metadata endpoint | P1 | Expose definitions, units, caveats, freshness and version to UI/API consumers. | UI can display metric help and source/definition context; only authorized metadata is returned. | DAT; GOV |
| E07-S12 Implement certified/provisional/stale states | P0 | Distinguish certified, provisional, partial, stale, failed and synthetic states. | Unmapped accounts, failed reconciliations or stale feeds downgrade status; no missing values silently become zero. | DAT; KPI governance |

---

# 13. Epic E08 — REST API Foundation and Domain Services

**Outcome:** expose business capabilities through stable, secure and reusable REST contracts.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E08-S01 Create ASP.NET Core API host | P0 | Establish routing, DI, config, health checks and OpenAPI. | API starts in local environment; OpenAPI generated; health/readiness endpoints separated. | TAI API |
| E08-S02 Establish API error and response envelope conventions | P0 | Use Problem Details and consistent paging/metadata patterns. | Validation, not-found, forbidden, conflict and server errors are consistent; no internal IDs or stack traces leak. | TAI API standards |
| E08-S03 Implement public GUID resolver | P0 | Resolve public GUIDs to internal BIGINTs after authorization context. | Missing/invalid GUID returns safe error; resolver never exposes numeric key. | BIGINT/GUID convention |
| E08-S04 Implement authorization-aware query services | P0 | Apply scope filters before database query/result materialization. | Property, region, entity and partner scopes enforced in query service; no post-filter-only security. | IAM; TAI scope |
| E08-S05 Implement dashboard context endpoints | P0 | Provide user profile, roles, permitted scopes and default workspace context. | Context contains GUID identifiers only; role changes take effect within documented session behavior. | ENT; IAM |
| E08-S06 Implement portfolio/property reference endpoints | P0 | Provide permitted property, region, campus and term lookups. | Search/list is scope-filtered and paged; no numeric surrogate keys. | POR; BIM |
| E08-S07 Implement leasing/occupancy analytics endpoints | P0 | Expose certified pace, occupancy, trend and property detail. | API returns KPI result, unit, period, as-of, freshness, metric version and drilldown GUIDs. | LEA/OCC; vertical slice |
| E08-S08 Implement filter/sort/paging contract | P1 | Support reusable table query behavior. | Server validates supported fields/operators; enforces maximum page and date ranges. | REP; analytics |
| E08-S09 Implement background-job status endpoints | P1 | Expose data load/export/forecast job state. | Status contains GUID job reference, state, progress and timestamps; no internal job PK leaks. | OPS; reporting |
| E08-S10 Generate typed API client or contract package | P1 | Share OpenAPI-derived types with React. | CI checks contract drift; client types use strings for GUIDs and never numeric internal key fields. | TAI frontend/API |

---

# 14. Epic E09 — React Application Shell and Design System

**Outcome:** establish shared navigation, role context, responsive layouts and reusable data components.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E09-S01 Initialize React/TypeScript app | P0 | Set up supported React, TypeScript, Vite, lint and strict type checks. | Production build passes; strict mode enabled; dependencies pinned; bundle report generated. | TAI frontend |
| E09-S02 Implement OIDC/JWT client integration | P0 | Integrate supported identity-provider browser library. | Login/logout/token acquisition works; tokens are not persisted to localStorage; API calls use bearer tokens. | IAM; JWT |
| E09-S03 Build responsive application shell | P0 | Create header, navigation, content frame, user menu and workspace area. | Works across phone/tablet/desktop breakpoints; navigation is keyboard accessible. | ENT; UX requirements |
| E09-S04 Implement role-aware navigation | P0 | Present available workspaces based on server-provided role context. | UI only reflects capabilities; API authorization still denies direct unauthorized calls. | IAM; personas |
| E09-S05 Implement global context selectors | P0 | Allow permitted property, region, academic year and term selection. | Context is retained as GUID references; selection is validated against authorized options. | ENT; LEA/OCC |
| E09-S06 Build common KPI card | P0 | Display value, unit, target/comparison, trend and freshness state. | Supports loading/empty/stale/partial/error and accessibility labels; no client-side authoritative calculation. | KPI/UI |
| E09-S07 Build common chart framework | P1 | Create reusable trend, bar, stacked, funnel and variance chart wrappers. | Charts have accessible data alternatives, empty state, responsive behavior and source metric links. | UX; KPI |
| E09-S08 Build common filterable data table | P0 | Implement server-driven sorting, filtering, paging and row drilldown. | Query state reflected in URL using GUIDs and safe filters; table works on narrow screens. | REP; UX |
| E09-S09 Build metric definition/freshness display | P0 | Show what a KPI means, its as-of date and last refresh. | User can inspect definition/caveat and data status; stale or provisional states are visually unambiguous. | DAT; KPI |
| E09-S10 Add accessibility and visual regression checks | P1 | Test keyboard, focus, screen reader labels and responsive visual behavior. | Critical paths meet agreed WCAG 2.2 AA target; regressions reviewed and approved. | NFR; UX |

---

# 15. Epic E10 — First Leasing/Occupancy Vertical Slice

**Outcome:** deliver the first complete, demonstrable user journey over real SQL-backed synthetic facts.

## 15.1 Slice scope

Personas: Leasing Data Analyst and Regional Manager, with a Property Manager read-only property view for drilldown.  
Data: 16-property portfolio, academic terms, inventory, prospect/application/lease events, lease-bed allocations, occupancy snapshots, leasing targets and at least three historical leasing cycles.  
Metrics: rentable beds, leased beds, available beds, leased occupancy, preleasing, leasing pace, target attainment, prior-year pace delta and cancellation rate.  
UI: portfolio/region summary, property ranking, leasing trend, term selector, property detail and data quality/freshness indicator.  
Security: JWT, role/scope filtering, GUID-only client identity.

## 15.2 Stories

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E10-S01 Define slice data fixture | P0 | Create fixed-seed dataset with known expected outcomes. | At least one strong, one weak and one average property; expected measures independently hand-calculated. | SYN scenarios; LEA/OCC KPIs |
| E10-S02 Implement portfolio leasing endpoint | P0 | Return permitted portfolio/region aggregate by term and as-of date. | Aggregation uses summed numerators/denominators; scope applied server-side; freshness returned. | LEA/OCC; API |
| E10-S03 Implement property leasing detail endpoint | P0 | Return property trend and contributing metric values. | Property GUID required; forbidden scope cannot access; trend periods align by academic pace day. | LEA/OCC; IAM |
| E10-S04 Build analyst leasing workspace | P0 | Present portfolio pace, trend and property ranking. | Analyst can select academic year/term, filter region, compare prior cycle and drill into property. | P08; LEA |
| E10-S05 Build regional manager workspace | P0 | Present authorized properties and regional exceptions. | Region scope restricts all values and drilldowns; weak property stands out with explanatory context. | P05; LEA/OCC |
| E10-S06 Build property detail view | P0 | Display inventory, leasing pace, cancellation and availability context. | Lease execution and physical occupancy are clearly distinct; metric definitions accessible. | P06/P08; OCC |
| E10-S07 Add scenario switcher for demo | P1 | Enable deterministic scenario profiles for guided demonstration. | Scenario changes are labelled synthetic; metrics and expected outcomes update consistently. | SYN scenarios |
| E10-S08 Complete end-to-end authorization and ID tests | P0 | Validate allowed/denied flow and GUID-only contracts. | API, UI, export-like response and browser route contain no internal numeric keys; out-of-scope property returns safe denial/not-found behavior. | IAM; BIGINT/GUID |
| E10-S09 Complete first slice demo script | P0 | Prepare repeatable user journey. | Analyst and regional manager journeys run from clean database reset; expected outcomes and caveats documented. | Product outcomes |

## 15.3 Vertical slice release gate

The vertical slice is accepted only when:

- A clean environment can be provisioned from documented scripts.
- Synthetic seed generation is repeatable.
- SQL constraints and financial/operational fixture tests pass.
- KPI results match independent hand-calculated expected values.
- JWT validation rejects invalid/expired/wrong-audience tokens.
- Authorization denies unauthorized properties/regions at the API layer.
- All external identifiers are GUIDs; no database BIGINT appears in any client-visible artifact.
- UI works at supported phone, tablet and desktop breakpoints.
- Loading, empty, stale, partial, failed and unauthorized states are demonstrated.
- P95 response target is measured under a defined demo load and any miss is documented.
- Demo narrative can be completed without manual database editing.

---

# 16. Epic E11 — Persona Workspaces and Navigation

**Outcome:** expand from the first analyst/regional slice to reusable workspaces for the full role model.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E11-S01 Define workspace configuration model | P1 | Configure persona home route, widget set, default filters and permitted actions. | Workspace configuration is server-controlled/versioned; role overlap supported. | ENT; P01–P16 |
| E11-S02 Implement executive portfolio cockpit | P1 | Show portfolio KPI, top exceptions, trend and forecast context. | Aggregates respect executive scope and finance disclosure rules; data status visible. | P01; ENT/FIN/AST |
| E11-S03 Implement COO operations cockpit | P1 | Show cross-property execution, service/readiness and overdue issues. | Filters by authorized operating scope; links to responsible teams/actions. | P02; MNT/ACT |
| E11-S04 Implement finance/FP&A workspace | P1 | Show actual/budget/forecast, close status and financial drilldown. | Financial basis, period, currency, account mapping certification and reconciliation status shown. | P03; FIN |
| E11-S05 Implement asset management workspace | P1 | Show NOI, business plan, underwriting and capital context. | Lease-up/stabilized cohorts separated; valuation/underwriting content restricted. | P04; AST |
| E11-S06 Implement property manager mobile cockpit | P1 | Show daily availability, turns, leads, renewal and work queues. | Quick triage and action navigation usable on phone; sensitive resident detail not introduced by default. | P06; OCC/LEA/MNT |
| E11-S07 Implement leasing management workspace | P1 | Show leasing funnel, pace, rent/concessions and renewals. | Gross agreements vs bed counts clearly distinguished; team/property scope enforced. | P07; LEA/REN |
| E11-S08 Implement marketing workspace | P2 | Show campaigns, spend, source quality and funnel conversion. | Attribution caveats and source completeness visible; no causal ROI claim without evidence. | P09; MKT |
| E11-S09 Implement university partnership workspace | P2 | Show approved obligations, milestone and performance reporting. | Agreement and partner scopes separately authorized; external report approval required. | P10; P3 |
| E11-S10 Implement facilities/procurement/development workspaces | P2 | Add domain-specific views over shared navigation and tables. | Assigned properties/vendors/projects are scoped; status and financial totals reconcile. | P11–P13; MNT/EXP/DEV |
| E11-S11 Implement investor and legal/risk restricted workspaces | P2 | Provide approved, narrowly scoped reports and obligations. | Separate authorization scopes and approvals; no inherited portfolio-wide access. | P14/P16; INV/LEG |
| E11-S12 Implement IT/data admin workspace | P1 | Show feed health, data quality, users/roles and system operations. | Admin permissions are separated; no automatic entitlement to financial approval. | P15; DAT/OPS/IAM |

---

# 17. Epic E12 — Financial Analytics and Management Reporting

**Outcome:** connect operational activity to financial performance and produce a reliable management P&L view.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E12-S01 Implement account and category mapping administration | P1 | Maintain synthetic chart-of-accounts-to-semantic-category mapping. | Effective-dated mappings; unmapped accounts block certification; changes audited. | FIN; DAT |
| E12-S02 Implement GL transaction drilldown | P1 | Allow authorized finance users to inspect transaction summaries/detail. | Detail scope is restricted; currency, posting/accounting date and source lineage visible. | FIN; IAM |
| E12-S03 Implement property/region P&L | P1 | Present revenue, operating expenses and NOI by period. | Totals reconcile to transaction facts; definitions and exclusions are visible. | FIN; KPI dictionary |
| E12-S04 Implement actual-vs-budget analysis | P1 | Compare actual and approved budget by period/account/property. | Budget version identified; variance favorability category-aware; zero-budget edge case handled. | FIN; KPI dictionary |
| E12-S05 Implement forecast comparison | P1 | Compare actuals, budget and forecast without conflating periods. | Forecast version, run date and horizon shown; actualized periods excluded from forecast totals as defined. | FIN; AST |
| E12-S06 Implement NOI variance bridge | P1 | Attribute NOI movement to revenue/expense categories and operational drivers. | Contributors reconcile to total variance; no double-counting through joins. | FIN; AST; KPI |
| E12-S07 Implement expense run-rate and controllability view | P1 | Identify controllable spend, committed spend and emerging run-rate risks. | Commitments, invoices and paid cash remain separate; categories and materiality documented. | EXP; FIN |
| E12-S08 Implement receivable/collection view | P2 | Show authorized aggregate aging and collection measures. | Balance snapshots are date-aware; no resident PII in default analytical workspace. | REV; IAM |
| E12-S09 Implement per-bed/per-unit normalization | P1 | Add cost/revenue/NOI rates using consistent denominator/period. | Denominator and bed-equivalent method labelled; property/portfolio calculations weighted correctly. | KPI dictionary |
| E12-S10 Implement financial certification/close status | P1 | Mark periods provisional, closed, restated or uncertified. | Reports show financial basis and certification status; closed periods require controlled restatement. | FIN; DAT; GOV |

---

# 18. Epic E13 — Operations, Exceptions and Action Management

**Outcome:** turn analytical findings into managed work with accountable owners and measurable results.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E13-S01 Implement configurable exception rules | P1 | Define thresholds, cohorts, periods and materiality by metric. | Rules versioned; thresholds cannot silently rewrite history; false-positive tuning logged. | ACT; DAT |
| E13-S02 Implement exception lifecycle | P1 | Support new, acknowledged, investigating, in progress, resolved, dismissed and reopened. | State transitions authorized and timestamped; notes/owner/due date required where configured. | ACT |
| E13-S03 Implement action assignment and ownership | P1 | Assign corrective action to user/team with due date. | Only authorized users can assign/close; assignment and state changes audited. | ACT; IAM |
| E13-S04 Link action to KPI/property/period evidence | P1 | Preserve exact analytical context. | Action links use GUIDs and metric version; evidence snapshot remains retrievable. | ACT; DAT |
| E13-S05 Implement escalation and overdue queue | P2 | Surface overdue or repeated high-impact actions. | Escalation policy configurable; timezone and business calendar clear. | ACT; COO/Regional |
| E13-S06 Implement action outcome measurement | P2 | Compare baseline, intervention and post-action result. | Outcome is descriptive unless suitable causal evaluation exists; confounding caveats captured. | ACT; GOV |
| E13-S07 Implement mobile-first action updates | P1 | Allow quick review, acknowledgement and note from phone. | Works on supported phone viewport; no offline write queue without conflict/security design. | PWA; ACT |

---

# 19. Epic E14 — Reporting, Exports and Distribution

**Outcome:** reduce manual report preparation while retaining approval, lineage and disclosure controls.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E14-S01 Implement filtered CSV export | P1 | Export authorized rows matching current table filters. | Export re-applies server-side scope and filters; formula injection mitigated; metadata includes period/as-of/fictional notice. | REP; IAM |
| E14-S02 Implement print-friendly report | P1 | Produce printable view with charts, tables and definitions. | Shows filters, report run time, data freshness and metric definitions. | REP |
| E14-S03 Implement saved views | P1 | Save reusable filters, sort and visible columns. | Owner/scope controlled; GUID-only keys; deleted or changed metrics handled gracefully. | REP; ENT |
| E14-S04 Implement report template/versioning | P2 | Create reusable packs for regional, finance, asset and partner reviews. | Versioned metrics and filters; approval and audience scope explicit. | REP; P3; INV |
| E14-S05 Implement asynchronous report job framework | P2 | Generate larger exports/reports in background. | Job state, timeout, retry and cancellation documented; download is authorized and expires. | OPS; REP |
| E14-S06 Implement controlled report approval | P2 | Require approval before external investor/university reports are distributed. | Recipient scope and approval identity are audited; no send occurs before approval. | INV; P3; LEG |
| E14-S07 Implement scheduled report definitions | P2 | Allow scheduled generation for authorized internal audiences. | Schedule timezone, data period, recipients and failure notifications configurable; external send is separately approved. | REP; OPS |

---

# 20. Epic E15 — Extended Domains

**Outcome:** extend the common platform into marketing, facilities, procurement, development, P3 and investor domains without fragmenting the semantic model.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E15-S01 Marketing channel/campaign facts | P2 | Load campaign spend, source, impressions/clicks where available, leads and attributed outcomes. | Source/date/attribution window and missing coverage are visible; no causal ROI claim by default. | MKT |
| E15-S02 Marketing cost funnel | P2 | Calculate cost per lead/application/lease with consistent attribution. | Shared spend allocation documented; counts align to cohort definitions. | MKT; LEA |
| E15-S03 Maintenance and work-order analytics | P1 | Load work order lifecycle and service outcomes. | SLA, priority, status aging and unique work order counts validated. | MNT |
| E15-S04 Unit-turn readiness analytics | P1 | Link move-out, inspection, work and ready dates. | Days-to-ready, waiting days and vacancy impact use explicit time basis. | MNT; OCC |
| E15-S05 Vendor and procurement analytics | P2 | Load vendor, contract, PO, invoice and commitment data. | PO/commitment/invoice/payment facts remain separate; vendor scope is restricted. | EXP; P12 |
| E15-S06 Utility and cost-normalization analytics | P2 | Add energy/water/utility usage and normalized cost. | Meter coverage, estimated reads, unit of measure and allocation method visible. | EXP; MNT |
| E15-S07 Development project and milestone analytics | P2 | Track baseline, forecast and actual milestone dates. | Schedule variance, critical milestone and forecast changes are versioned. | DEV |
| E15-S08 Capital project cost-control analytics | P2 | Distinguish approved budget, change orders, commitments, actuals and forecast-at-completion. | Pending changes do not modify approved budget; totals reconcile. | DEV; FIN |
| E15-S09 P3 agreement and obligation register | P2 | Track agreement scope, milestone, KPI and report obligations. | Contractual data access is restricted; deadlines/status/owner visible; external data minimized. | P3; LEG |
| E15-S10 Investor/ownership report scope | P2 | Map authorized recipients to specific ownership vehicles/reports. | Data scopes derive from approved relationships; report approval and delivery audited. | INV; IAM |
| E15-S11 Market and competitor context | P2 | Load approved public/licensed market indicators. | Source rights, observation date, methodology and confidence visible. | MKT; AST |
| E15-S12 Legal/risk obligation and evidence index | P2 | Provide metadata-level obligation tracking and evidence links. | Restricted contract/evidence access; no unauthorized legal advice or automated conclusion. | LEG; GOV |

---

# 21. Epic E16 — Forecasting, Budgeting and Scenario Planning

**Outcome:** improve forward visibility while making assumptions, accuracy and uncertainty explicit.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E16-S01 Define forecast version lifecycle | P1 | Support draft, reviewed, published and superseded forecast versions. | Published versions immutable; creator, time, assumption set and horizon retained. | FIN; AST |
| E16-S02 Implement leasing pace baseline forecast | P1 | Forecast executed leases/bed leasing to term milestones. | Backtest and confidence bands shown; property stage and historical comparability considered. | LEA; OCC |
| E16-S03 Implement occupancy forecast | P1 | Forecast future leased/physical occupancy from lease, move-out and readiness facts. | Physical vs leased forecast separated; assumptions visible; no false precision. | OCC; MNT |
| E16-S04 Implement renewal forecast | P2 | Forecast expected renewal outcomes by cohort. | Training/evaluation cohort separation; no resident-level sensitive targeting; calibration monitored. | REN |
| E16-S05 Implement financial driver forecast | P2 | Forecast rent, concessions, vacancy, expense categories and NOI. | Driver definitions and forecast bridge reconcile; finance validates before use in planning. | FIN; KPI dictionary |
| E16-S06 Implement scenario workbench | P2 | Compare changes to rent, occupancy, concession, expenses, capex and delivery timing. | Scenario results are clearly hypothetical and do not overwrite budget or latest forecast. | AST; DEV |
| E16-S07 Implement forecast accuracy reporting | P2 | Compare archived forecast versions to actuals by horizon/domain. | Accuracy metric and denominator defined; bias and error displayed by cohort. | GOV; FIN |
| E16-S08 Implement forecast approval workflow | P2 | Support finance/asset approval before a forecast becomes official. | Approver, version, comments and changes audited; permissions segregated. | IAM; FIN |

---

# 22. Epic E17 — Governed AI Business Intelligence

**Outcome:** provide low-friction explanations and analytical assistance without creating an ungoverned data access path or unnecessary token expense.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E17-S01 Define approved AI use-case catalogue | P1 | Map permitted intents to roles, tools, model tier and data classes. | Each use case has cost ceiling, risk rating, fallback and human review rule. | AI; GOV |
| E17-S02 Implement AI orchestration service | P2 | Route model requests through server-side orchestration. | Model credentials stay server-side; user authorization passed to tool layer; prompts/results monitored for policy. | AI; IAM |
| E17-S03 Implement curated analytics tools | P2 | Expose metric lookup, variance contributors, property comparison and exception summary. | Tools accept GUID/context filters, enforce role/scope and return typed metric metadata. | AI; KPI; API |
| E17-S04 Prohibit direct model-to-SQL | P0 | Ensure the model cannot submit raw SQL or call unrestricted data tools. | No SQL generation/execution path exists in production configuration; tests reject unapproved tools. | TAI AI safety |
| E17-S05 Ground answers and cite metric context | P2 | Include period, scope, as-of, freshness and supporting metric/report links. | Answer distinguishes fact, inference and suggested investigation; unsupported statements are declined or qualified. | AI; DAT |
| E17-S06 Add token/cost budget controls | P1 | Enforce user/system budgets, token limits, cache and rate controls. | Usage/cost class logged without storing unnecessary prompts; over-budget response falls back gracefully. | AI; OPS |
| E17-S07 Add human-reviewed report commentary | P2 | Draft summaries for reports from approved facts. | User can edit; no automatic external distribution; source links retained. | REP; AI |
| E17-S08 Add answer feedback and evaluation set | P2 | Score groundedness, usefulness, refusal and tool correctness. | Regression evaluation on fixed synthetic scenarios; privacy-safe feedback; model/version tracked. | AI; GOV |

---

# 23. Epic E18 — PWA Experience, Offline and Performance

**Outcome:** deliver a useful device-adaptive experience without creating unsafe offline copies of sensitive information.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E18-S01 Add web app manifest and installability | P1 | Support installable PWA on agreed browsers/devices. | Valid manifest/icons/theme; HTTPS required; installation experience documented. | PWA; UX |
| E18-S02 Add service worker for app shell/assets | P1 | Cache static resources using versioned strategy. | Updated deployment invalidates old shell; no API business data cached by default. | PWA; security |
| E18-S03 Define sensitive-data offline policy | P0 | Classify API payloads and decide what may be cached. | Default is no sensitive offline storage; permitted offline data is minimized, encrypted where supported and expires. | IAM; GOV |
| E18-S04 Implement connectivity/stale UI | P1 | Show online/offline and last successful data refresh. | User cannot mistake cached or stale values for current data; writes disabled offline unless explicitly designed. | DAT; PWA |
| E18-S05 Responsive testing across role workflows | P1 | Validate desktop, tablet and phone layouts. | Analyst tables usable on desktop/tablet; field/action tasks optimized for phone; no horizontal overflow on critical views. | UX; P01–P16 |
| E18-S06 Performance budgets and bundle optimization | P1 | Set bundle, render and API performance budgets. | CI/build report tracks budgets; high-volume charts are lazy loaded; dashboard widgets fail independently. | NFR |
| E18-S07 Push notification feasibility spike | P2 | Evaluate opt-in notifications for exceptions/actions. | Document browser support, consent, privacy and service worker limitations; no implementation without owner approval. | ACT; PWA |

---

# 24. Epic E19 — Observability, Quality Engineering and Production Operations

**Outcome:** detect failures, prove correctness and support the application after release.

| Story | Priority | Description | Acceptance criteria | Traceability |
|---|---|---|---|---|
| E19-S01 Establish structured logging | P0 | Capture correlation IDs and structured events. | Logs omit tokens, secrets, resident PII and raw sensitive payloads; errors are searchable by correlation. | OPS; security |
| E19-S02 Add metrics and distributed tracing | P1 | Measure API latency, DB duration, job duration and failure rate. | Dashboards show p50/p95/p99, error rates, throughput and dependencies. | OPS; NFR |
| E19-S03 Add data pipeline observability | P0 | Measure batch runs, rows, rejects, duration and freshness. | Failed/late pipeline raises visible operational state and affected metric list. | DAT; OPS |
| E19-S04 Implement automated test pyramid | P0 | Add unit, repository, API integration, contract, authorization and E2E tests. | Pipeline runs required suites; test data isolated/reproducible; flaky tests are tracked. | QA; DoD |
| E19-S05 Add KPI reconciliation regression | P0 | Compare API/semantic results to deterministic expected fixtures. | Every release metric has regression test; totals/weights/temporal edge cases included. | KPI dictionary |
| E19-S06 Add backup/restore and recovery test | P1 | Document and test backup/restore path. | Restore to clean environment succeeds; RPO/RTO measured against provisional targets. | TAI operations |
| E19-S07 Add security testing and threat review | P0 | Test OWASP risks, authZ, secrets, injection, CORS, CSRF model and dependency issues. | No unresolved critical/high findings at release unless formal exception; evidence retained. | IAM; security |
| E19-S08 Add accessibility and device regression | P1 | Test keyboard, contrast, screen reader and mobile workflows. | Critical journeys meet agreed standard; regressions logged. | NFR; UX |
| E19-S09 Establish incident and data-issue runbooks | P1 | Document API outage, stale feed, bad KPI mapping, export failure and security incident response. | Runbook contains detection, triage, containment, recovery, communication and postmortem steps. | OPS; GOV |
| E19-S10 Establish production readiness review | P2 | Review ownership, on-call, support, SLO, cost and change control. | Named service owner, support model, SLO/SLI, capacity, backup, retention and security approvals exist. | OPS; governance |

---

# 25. First Delivery Plan: Work Packages and Dependency Order

The following sequence is the recommended initial execution path. Each work package should result in a tangible artifact that can be reviewed before dependent work begins.

## WP-00 — Project bootstrap and product controls

**Objective:** establish the repository, work tracker, development rules and decision record.

Work:
1. Create repository and top-level folder structure.
2. Add upstream documents and requirement register.
3. Create backlog epics and story templates.
4. Record architecture decisions: BIGINT/GUID, JWT/OIDC, modular monolith, semantic layer, synthetic data.
5. Define local/dev/test environment conventions.
6. Configure CI skeleton and secret scanning.

Deliverables:
- Source repository.
- README and architecture overview.
- ADRs.
- Traceability-enabled backlog.
- CI build skeleton.

Exit gate:
- A clean clone can follow setup instructions.
- No secret is required in source control.
- CI executes at least one API build/test and frontend build/test.

## WP-01 — SQL foundation and identity conventions

**Objective:** prove the database standards before creating the complete schema.

Work:
1. Provision SQL Server development database.
2. Create schemas and deployment scripts.
3. Implement sample parent/child entities using BIGINT PK/FK and GUID PublicId.
4. Add unique constraints, FK indexes and source-key mapping pattern.
5. Create separate SQL principals for app, ETL and migration.
6. Add schema validation test forbidding INT PK/FK and missing PublicId on API entities.

Deliverables:
- Versioned SQL deployment scripts/migrations.
- DDL conventions document.
- Database smoke test.
- BIGINT/GUID automated test.

Exit gate:
- Database can be created repeatedly from scratch.
- All relational PK/FK columns are BIGINT.
- Every API-addressable entity has a GUID PublicId.

## WP-02 — Canonical synthetic reference and inventory data

**Objective:** establish the reusable fictional portfolio.

Work:
1. Seed four regions, markets, nine campuses and academic calendars.
2. Generate 16 properties and 11,000 bed-equivalent inventory.
3. Create buildings/units/rooms/beds according to each property archetype.
4. Add effective-dated region/campus/ownership/management references.
5. Add data generator version, fixed seed and scenario configuration.
6. Validate capacity and region totals.

Deliverables:
- Repeatable data generator.
- Reference/inventory load scripts.
- Reconciliation report.

Exit gate:
- Region inventory totals match synthetic catalogue.
- Property-to-unit/bed relationships pass constraints.
- Reset and regenerate produces consistent results.

## WP-03 — Leasing and occupancy facts

**Objective:** create the first business facts required for the vertical slice.

Work:
1. Generate prospect and application stage events.
2. Generate executed leases and lease-space allocations.
3. Generate cancellations, transfers and renewals.
4. Generate move-in/out and inventory status events.
5. Generate daily/weekly/monthly snapshots for multiple academic cycles.
6. Create staging, validation and warehouse load jobs.
7. Reconcile leases, bed allocations, physical occupancy and future preleasing.

Deliverables:
- Staging and warehouse schemas for leasing/occupancy.
- Synthetic feed batches.
- Load/quality metadata.
- Data reconciliation suite.

Exit gate:
- Lease-agreement counts and bed counts are separate and correct.
- Physical occupancy derives from occupancy events/snapshot rules, not lease execution alone.
- Historical pace data is reproducible by term milestone.

## WP-04 — KPI semantic layer

**Objective:** certify initial leasing and occupancy metrics.

Work:
1. Implement metric registry and metadata.
2. Implement rentable, offline, leased, available, occupied and preleased measures.
3. Implement leasing pace and target attainment.
4. Implement prior-year pace delta at matched academic milestone.
5. Implement cancellation rate on a defined cohort.
6. Add hand-calculated fixture tests and API/SQL reconciliation.
7. Implement Current/Provisional/Partial/Stale/Failed/Synthetic metric status.

Deliverables:
- Semantic SQL views/functions or query components.
- KPI calculation service.
- Metric metadata.
- Deterministic test fixtures.

Exit gate:
- All vertical-slice metric values match independent expected calculations.
- Portfolio percentages are weighted correctly.
- Missing data is not reported as zero.

## WP-05 — Secure API vertical slice

**Objective:** expose the first metrics through a secure API.

Work:
1. Configure OIDC provider for demo.
2. Configure React SPA and API registrations.
3. Implement JWT bearer validation.
4. Seed demo identities, roles and scopes.
5. Implement property/region GUID resolution and scope query service.
6. Create portfolio, region, property and metric endpoints.
7. Add OpenAPI contracts and Problem Details.
8. Add contract tests for GUID-only output and denied scope.

Deliverables:
- Running ASP.NET Core API.
- Demo login and JWT-secured endpoints.
- OpenAPI document.
- Authorization and identifier tests.

Exit gate:
- Invalid JWT rejected.
- Out-of-scope GUID cannot reveal protected data.
- No BIGINT appears in JSON or user-visible error response.

## WP-06 — Responsive React vertical slice

**Objective:** deliver analyst and regional manager workflows.

Work:
1. Create React shell, routing and token integration.
2. Implement user/workspace context.
3. Add shared term/region selectors.
4. Add KPI cards, pace chart, property ranking and data table.
5. Add property detail drill-down.
6. Add metric definition/freshness display.
7. Add loading/empty/error/stale/partial states.
8. Test phone/tablet/desktop behavior.

Deliverables:
- Installable-ready PWA shell (full offline later).
- Analyst leasing workspace.
- Regional manager workspace.
- Property detail page.

Exit gate:
- Complete demo journey works from sign-in to drilldown.
- Responsive acceptance checks pass.
- Unauthorized property cannot be opened by direct URL/API.

## WP-07 — First demonstrator hardening

**Objective:** make the first slice stable and repeatable for external demonstration.

Work:
1. Add app/API/SQL observability.
2. Add demo reset and scenario selector.
3. Add UI and API smoke tests.
4. Capture baseline performance.
5. Create product demo script and fictional-data disclaimer.
6. Document limitations and future capability roadmap.

Deliverables:
- Versioned demo release.
- Demo dataset/reset process.
- Test evidence and performance report.
- Guided demonstration script.

Exit gate:
- Clean environment reset works.
- Every scenario has expected results.
- No manual SQL changes are needed to run the demonstration.

After WP-07, proceed with persona workspaces, financial analytics, action management, reporting, extended domains, forecasts and AI using the same platform.

---

# 26. Suggested Initial Sprint Backlog

This is a dependency-ordered starter queue, not a calendar estimate. The first sprint should be small enough to complete and review before expanding scope. Story sizing should be done by the actual engineering team.

| Order | Story / task | Role | Output | Depends on |
|---:|---|---|---|---|
| 1 | E00-S02 Create ADR template | Product/architect | Decision record template | None |
| 2 | E00-S03 Add backlog traceability fields | Product/BA | Work item template | None |
| 3 | E01-S01 Create source repository | Engineering lead | Repo | None |
| 4 | E01-S02 Local development setup | Full stack | Local environment | Repo |
| 5 | E01-S04 Configure build/test pipeline | DevOps | CI | Repo |
| 6 | E03-S01 Provision development SQL | Data engineer | SQL environment | Environment |
| 7 | E03-S02 Create SQL schemas | Data engineer | Schema baseline | SQL |
| 8 | E03-S03 Implement BIGINT PK/FK rule | Data engineer | DDL template/check | Schemas |
| 9 | E03-S04 Implement GUID PublicId rule | Data engineer | DDL template/check | Schemas |
| 10 | E03-S06 Establish migration/deployment mechanism | Data engineer | Repeatable schema deploy | DDL standards |
| 11 | E04-S01 Seed reference dimensions | Data engineer | Regions/markets/campuses/terms | SQL deploy |
| 12 | E04-S02 Generate portfolio inventory | Data engineer | 16 properties/11,000 beds | Reference dimensions |
| 13 | E04-S10 Fixed seed and scenario config | Data engineer | Reproducible generator | Generator skeleton |
| 14 | E19-S04 Add first automated test framework | QA/engineering | Unit/integration pipeline | CI |
| 15 | E19-S05 Add inventory reconciliation tests | QA/data | Verified synthetic capacity | Inventory generator |

Do not add a large feature backlog to the first sprint simply because all future stories are already known. The goal is to prove that the team can complete a small work package with clean code, traceability, review and automated verification.

---

# 27. Test Strategy and Acceptance Evidence

## 27.1 Test pyramid

| Test type | Purpose | Examples |
|---|---|---|
| Unit | Validate small deterministic functions | KPI formulas, date/term alignment, GUID resolver mapping, validation rules |
| Repository/data | Validate SQL constraints and query behavior | FK integrity, BIGINT/GUID conventions, SCD effective dates, snapshot rules |
| Data pipeline | Validate ingestion, idempotency and reconciliation | Duplicate batch retry, unmapped account, missing inventory feed |
| Contract | Verify API shapes and compatibility | OpenAPI schema, GUID strings only, error contract, pagination |
| Authorization | Prove security boundaries | Property scope, finance scope, partner scope, export and AI tool access |
| Integration | Verify connected layers | API to SQL, JWT provider, background job to warehouse |
| End-to-end | Prove user journey | Sign in, select term, view pace, drilldown, export if enabled |
| Visual/responsive | Prevent layout regressions | Desktop/tablet/phone, navigation, tables, charts |
| Accessibility | Validate operability | Keyboard, focus, labels, contrast, screen reader behavior |
| Performance/load | Verify response under defined load | Dashboard p95, concurrent users, large filters, report jobs |
| Security | Find vulnerabilities and misconfiguration | Dependency scan, secrets, injection, token validation, CORS, CSP |
| Recovery | Prove operational recovery | Restore SQL, redeploy API, recover failed pipeline |

## 27.2 Mandatory BIGINT/GUID tests

1. Schema inspection fails if any relational PK/FK is `INT` rather than `BIGINT`.
2. API-addressable tables have unique GUID PublicId.
3. Route templates accept GUID, never numeric surrogate key.
4. JSON schema contains no known internal key names (`PropertyKey`, `RegionKey`, `LeaseKey`, etc.).
5. DTO serializers cannot accidentally serialize EF entities.
6. Error bodies do not contain database key values or SQL details.
7. CSV/XLSX/PDF exports contain GUID or business reference where appropriate, never internal surrogate keys.
8. AI tool schemas and tool results contain public GUIDs only.
9. Browser telemetry and URL state contain no database keys.
10. GUID guessing does not bypass authorization.

## 27.3 Mandatory JWT/security tests

- Valid token from configured issuer/audience is accepted.
- Expired, not-yet-valid, wrong-issuer and wrong-audience tokens are rejected.
- Invalid signature / key rollover behavior is tested.
- Required scope/role policy is enforced.
- Role assignment alone does not grant out-of-scope property access.
- Direct route/API call is denied even if UI menu is hidden.
- Sign-out clears sensitive client state.
- Token, secret and sensitive source payloads are not written to logs.
- CORS and Content Security Policy are restrictive to known origins.
- CSRF handling is appropriate to selected token/session architecture.

## 27.4 KPI acceptance evidence

For every KPI released:

- Metric ID and version recorded.
- Hand-calculated fixture created.
- Positive and negative/edge case covered.
- Zero denominator/missing value handled explicitly.
- Date/time and academic/fiscal calendar rule tested.
- Weighting/aggregation rule tested.
- Source lineage and freshness returned.
- API result reconciles to semantic calculation.
- UI formatting does not change numeric meaning.
- Export and AI answer use same API metric result.

---

# 28. Definition of Ready and Definition of Done

## 28.1 Definition of Ready

A story can enter Ready only when:

- Business problem and user/platform value are clear.
- Persona and decision are identified, or story is explicitly platform-only.
- Master requirement ID(s) are linked.
- Related business entity and KPI IDs are known, or documented N/A.
- Data source, synthetic fixture or dependency is available.
- Acceptance criteria are testable and independent of implementation wording.
- API/UI behavior is understood enough to estimate.
- Security/data classification and scope are considered.
- BIGINT/GUID contract impact is specified where relevant.
- JWT/authentication/authorization impact is specified where relevant.
- Stale/failure/empty behavior is considered.
- Dependencies and rollout/feature flag are known.
- Telemetry/test evidence is defined.

## 28.2 Definition of Done

A story is Done only when:

- Implementation is merged through approved review.
- Automated tests pass at the appropriate levels.
- Acceptance criteria are demonstrated.
- Authorization positive and negative tests pass for protected functionality.
- KPI calculations reconcile to independent fixtures where applicable.
- No internal BIGINT key leaks to client-visible surfaces.
- UI meets supported responsive/accessibility expectations where applicable.
- Freshness, partial failure and error states are handled.
- Audit and telemetry are implemented without unnecessary sensitive data.
- OpenAPI, schema, glossary and runbook docs are updated as required.
- Product owner accepts behavior and known limitations are documented.
- Feature is deployable, observable and reversible/disableable.

---

# 29. Quality Attributes and Initial Engineering Budgets

These values are starting targets from the architecture specification. Validate them after defining actual user volume and data size.

| Attribute | Initial target | Implementation control |
|---|---|---|
| Common analytics API | p95 ≤ 2 seconds for typical dashboard queries | SQL query plan, indexes, server paging, bounded date ranges, aggregate tables where needed |
| First meaningful dashboard content | ≤ 3 seconds under normal demo conditions | Independent widget requests, skeletons, lazy charts, cache only safe reference data |
| PWA app shell | ≤ 2.5 seconds on agreed baseline device/network | Bundle splitting, hashed assets, compression, CDN |
| Availability | 99.5% monthly early production target | Health probes, deployment rollback, backups, alerting |
| Data integrity | No silent loss or duplicate fact records | Idempotent loads, reconciliation and quality gates |
| Security | No unresolved critical/high vulnerability without explicit exception | CI scanning, threat review and patch cadence |
| Accessibility | WCAG 2.2 AA target for critical flows | Component tests and manual assistive-technology validation |
| Initial recovery | RPO ≤ 24h / RTO ≤ 8h for demo-like service | Backup/restore exercise; production targets negotiated later |
| Observability | All API/job errors traceable by correlation ID | Structured logs, metrics, distributed traces |
| Maintainability | Versioned APIs, ADRs, automated tests and clear domain boundaries | Pull request gates and architecture review |

Do not optimize prematurely. Measure a real baseline, identify bottlenecks and preserve the simplest implementation that meets the target.

---

# 30. Principal Risks, Dependencies and Mitigations

| ID | Risk | Impact | Mitigation / trigger |
|---|---|---|---|
| R-001 | Business assumptions mistaken for company facts | Product credibility / redesign | Label synthetic assumptions; validate roles, data and policies before production. |
| R-002 | KPI definitions differ from business practice | Incorrect decisions | Metric owner and certification; glossary review; hand-calculated fixtures. |
| R-003 | Bed/unit model oversimplified | Occupancy/lease totals wrong | Support unit and bed allocation grains; explicit bridge and invariants. |
| R-004 | Financial accounting basis unclear | NOI/revenue misstatement | Finance approval of mapping; provisional vs certified status. |
| R-005 | Historical data missing or inconsistent | Forecast and trend quality poor | Define minimum history; confidence/freshness; do not fabricate as fact. |
| R-006 | Data load duplicates or drops records | Untrusted analytics | Idempotency, batch IDs, source control totals and reconciliation. |
| R-007 | Numeric database keys leak to clients | Contract/security/data design breach | Static schema tests, API contract tests, serialization controls and code review. |
| R-008 | JWT treated as complete authorization | Cross-property data exposure | Scope-aware server authorization on every query/action. |
| R-009 | Identity provider choice delayed | Authentication integration rework | Use local dev/test provider abstraction; decide production provider before external pilot. |
| R-010 | Premature microservices | Delivery complexity | Start modular monolith with clear boundaries and extract only for justified scaling/team need. |
| R-011 | PWA offline cache exposes sensitive data | Privacy/security incident | Default no business API caching; classify any offline requirement separately. |
| R-012 | AI answers unsupported by metrics | Misleading management insight | Curated tools, source links, facts/inference separation, evaluation and human review. |
| R-013 | AI token costs grow unpredictably | Operating cost | Budgets, caching, rate limits, small model, call only on user intent, usage telemetry. |
| R-014 | External data licensing unclear | Rights/compliance exposure | Record source rights and redistribution terms before ingestion. |
| R-015 | Scope expands to all personas before foundation | Delayed value | Deliver vertical slice and release gates; expand by dependencies. |
| R-016 | Dashboard adoption low | Benefits not realized | Co-design, report migration, measure time saved, train champions, retain useful exports. |
| R-017 | Technical quality measured but business outcomes not measured | Cannot demonstrate ROI | Establish baseline for report prep time, decision/action cycle and forecast accuracy. |
| R-018 | Synthetic data scenarios are implausible or internally inconsistent | Weak demonstration | Reconcile all fact generations and scenario outcomes; maintain reproducible seed. |
| R-019 | Report exports bypass scope controls | Unauthorized disclosure | Server-generated exports reapply scope; signed/expiring links; audit downloads. |
| R-020 | Data freshness differs by domain | Users infer incorrect recency | Per-metric freshness metadata; no global “last updated” if feeds differ. |

---

# 31. Architecture and Product Decision Log

The following decisions are considered baseline for engineering unless explicitly superseded by an approved ADR.

| ADR | Decision | Status | Revisit trigger |
|---|---|---|---|
| ADR-001 | Start with modular monolith/cohesive API rather than premature microservices. | Baseline | Independent team scaling, deployment isolation or measured bottleneck. |
| ADR-002 | All SQL relational PK/FK columns are BIGINT. | Non-negotiable | Only a documented enterprise constraint would justify reconsideration; user explicitly requested this. |
| ADR-003 | API-addressable entities have GUID PublicId; never expose BIGINT/INT surrogate identifiers. | Non-negotiable | No routine exception. |
| ADR-004 | JWT bearer access tokens issued by OIDC/OAuth identity provider. | Baseline | Enterprise identity/provider requirement changes; do not implement custom JWT issuance. |
| ADR-005 | Browser uses Authorization Code + PKCE. | Baseline | A formally selected BFF architecture supersedes direct SPA token handling. |
| ADR-006 | Authorization is role + scope, enforced server-side. | Non-negotiable | No client-only authorization. |
| ADR-007 | SQL semantic layer and domain services provide certified measures. | Baseline | Measured scale may lead to materialized aggregates/semantic platform, not duplicate formulas. |
| ADR-008 | Synthetic data is the only initial source of business facts. | Baseline | Authorized customer data access and security review. |
| ADR-009 | Read-only system integration by default. | Baseline | Approved write-back use case with system-of-record owner and controls. |
| ADR-010 | AI uses curated API tools, never unrestricted SQL. | Non-negotiable | No routine exception. |
| ADR-011 | No sensitive analytical data is cached offline by default. | Baseline | Explicit data classification and approved device/offline threat model. |
| ADR-012 | Reports/exports are generated server-side and reauthorize scope. | Baseline | No client-generated sensitive export. |

---

# 32. First 10 Engineering Outcomes to Complete

The project should be considered to have moved from planning into active implementation once these ten outcomes are complete:

1. The repository builds from a clean clone.
2. CI runs API/frontend checks and enforces code/dependency hygiene.
3. SQL database is deployable from versioned scripts/migrations.
4. Schema checks prove BIGINT PK/FK and GUID PublicId rules.
5. Canonical 16-property/11,000-bed synthetic reference/inventory data can be regenerated deterministically.
6. Leasing/occupancy facts and snapshots reconcile to documented rules.
7. Initial KPI calculations pass independent fixture tests.
8. JWT sign-in, API validation and server-side role/scope authorization work.
9. React analyst/regional workspace displays API-backed leasing/occupancy metrics and drilldown.
10. The complete vertical slice passes end-to-end, data quality, identifier leakage and responsive tests.

This is the correct moment to invite selected reviewers to assess the product concept and demonstration—while continuing to describe the product as an independent, assumption-based prototype rather than an authorized Campus Apartments project.

---

# Appendix A — Standard User Story Template

```markdown
## [STORY-ID] — [Title]

**Epic:**  
**Priority:** P0 / P1 / P2  
**Product priority:** Must / Should / Bonus  
**Delivery horizon:** H0–H5  
**Persona(s):**  
**Decision supported:**  
**Requirement traceability:** CA-EIP-MFR-001: [IDs]  
**Business entities:**  
**KPI IDs:**  
**Dependencies:**  
**Security/data classification:**  

### User / platform value
As a [persona/system], I need [capability], so that [outcome].

### Context and assumptions
[Verified facts, industry assumptions, design proposal, validation needed.]

### Functional behavior
[Inputs, rules, outputs, edge cases and state transitions.]

### UI/API/data behavior
[Routes, DTOs, filters, tables, data grain, freshness and failure behavior.]

### Acceptance criteria
Given ... When ... Then ...

### Automated tests
[Unit, data, API contract, authorization, integration, E2E, responsive, accessibility.]

### Audit and telemetry
[Events, actor, outcome, business usage, performance, privacy controls.]

### Definition of Done notes
[Docs, runbooks, release flags, known limitations.]
```

---

# Appendix B — Standard Definition of Ready / Done Checklist

## Ready

- [ ] Problem/value and persona/decision are clear.
- [ ] Requirement IDs linked.
- [ ] Entities and KPI IDs linked or N/A documented.
- [ ] Data/source or synthetic fixture available.
- [ ] Acceptance criteria are testable.
- [ ] API/UI behavior is described.
- [ ] JWT and authorization impact addressed.
- [ ] BIGINT/GUID impact addressed.
- [ ] Freshness/failure/empty states considered.
- [ ] Test and telemetry plan identified.
- [ ] Dependencies and release target understood.

## Done

- [ ] Code reviewed and merged.
- [ ] Unit/integration/contract tests pass.
- [ ] Acceptance criteria demonstrated.
- [ ] Positive and negative authorization tests pass.
- [ ] KPI/data results reconcile to fixtures where applicable.
- [ ] No numeric database identifiers exposed.
- [ ] Responsive/accessibility checks pass where relevant.
- [ ] Stale/partial/error states handled.
- [ ] Audit and telemetry verified.
- [ ] Documentation/runbooks updated.
- [ ] Product owner accepts the result.
- [ ] Release can be observed and reversed/disabled.

---

# Appendix C — Glossary of Engineering Terms

| Term | Definition |
|---|---|
| BIGINT surrogate key | Internal SQL Server 64-bit integer PK used for joins and storage efficiency; not public. |
| PublicId | Separate GUID exposed as a client-safe entity reference; not an authorization mechanism. |
| JWT | Signed token format used for API bearer authentication; issued by configured identity provider. |
| OIDC | OpenID Connect identity layer used for user authentication and identity claims. |
| PKCE | Proof Key for Code Exchange; protects authorization code flow for public clients such as browser SPAs. |
| Scope authorization | Server-side restriction limiting records/actions to assigned property, region, entity, fund, project or partner. |
| Semantic layer | Governed metric/calculation layer reused by all users and channels. |
| Staging | Landing area for source-like/raw data before validation and conformance. |
| Conformed dimension | Shared dimension used consistently by multiple fact domains. |
| Fact grain | Exact statement of what one row in a fact table represents. |
| Snapshot fact | Periodic state record, often semi-additive across time. |
| Idempotent load | Repeating a batch does not duplicate its business effect. |
| Vertical slice | Complete feature path across data, API, security and UI. |
| ADR | Architecture Decision Record, documenting decision/context/consequences. |
| SLO/SLI | Service Level Objective / Service Level Indicator used to measure reliability. |
| PWA | Progressive Web App, a web application with installability and service-worker capabilities. |

---

# Document Control

| Attribute | Value |
|---|---|
| Document ID | CA-EIP-EBL-001 |
| Version | 1.0 |
| Status | Proposed engineering baseline |
| Prepared | December 6, 2026 |
| Product owner | TBD — proposed role |
| Engineering owner | TBD — proposed role |
| Data owner | TBD — proposed role |
| Security owner | TBD — proposed role |
| Approval | Not approved by Campus Apartments |
| Supersedes | None |
| Upstream baseline | CA-EIP-VIS-002, CA-EIP-MFR-001, CA-EIP-BIM-001, CA-EIP-KPI-001, CA-EIP-SYN-001, CA-EIP-TAI-001 |
| Next review | Before implementation kickoff and when source/hosting/identity decisions are validated |

**End of document.**
