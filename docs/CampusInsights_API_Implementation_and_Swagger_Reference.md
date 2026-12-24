# Campus Insights
## API Implementation Guide & Swagger Reference

**Document ID:** CAI-API-001  
**Version:** 1.0 — UX-oriented API contract baseline  
**Prepared:** December 6, 2026  
**Status:** Proposed implementation specification; not an existing or approved real-company API  
**Companion machine-readable contract:** `CampusInsights_API_OpenAPI_3.1.yaml`  
**Related SQL artifacts:** `db/01-schema.sql`, `db/seed/01-synthetic-seed.sql`, `db/02-verify.sql` (see `db/README.md`)  
**Product name:** Campus Insights  
**API base path:** `/api/v1`  
**Primary stack:** ASP.NET Core / C# / SQL Server / React + TypeScript / JWT bearer tokens from the API's own sign-in

> **Important boundary:** This is a proposed API contract for the independent Campus Insights synthetic demonstration product. It is not an API specification supplied by a real company. All names, entities, example IDs, values and data are fictional. No a real company internal systems or data are connected.

---

# 1. Purpose and design goals

This document describes the API as though it were an existing, documented service. It is intended to let backend implementation and frontend UX development proceed in parallel. The YAML OpenAPI 3.1 file is the machine-readable source of truth for routes, operations, request/response schemas, authentication declaration and common errors. This guide explains the design decisions, UX composition rules, data dependencies, permissions, error states and implementation conventions.

The API is deliberately designed to support rapid construction of the React/TypeScript PWA:

1. **Page-ready composite dashboard endpoints** return the widgets, KPI cards, charts, tables, action queues, exceptions, filter context and drill-down routes needed to paint a persona page with a small number of requests.
2. **Reusable domain analytics endpoints** power filters, tabs, deeper drill-downs, saved views, exports and independent feature areas.
3. **Consistent response envelopes** make freshness, certification, scope, as-of date, warnings and request correlation visible without bespoke handling for every page.
4. **Stable public GUID references** allow client navigation and state persistence without exposing internal database identifiers.
5. **Server-side permission enforcement** ensures that dashboard composition, analytics, drill-down, exports, saved views and AI tools all use the same authorized scope.
6. **A deterministic semantic layer** computes financial and operational measures once. The browser formats and visualizes values but does not recreate business calculations.
7. **Synthetic seed coverage** enables the UI to be developed immediately against the local `CampusInsights` database.

## 1.1 What the API is—and is not

The API is the trust and composition layer between the PWA and SQL data platform. It is responsible for authentication validation, authorization, input validation, business rules, semantic calculations, filtering, pagination, response shaping, auditing and freshness metadata.

The API is not a generic SQL proxy, a query language that accepts user-supplied SQL, or an alternate path into upstream source systems. No frontend component, AI model or external client may connect directly to SQL Server.

## 1.2 Recommended implementation shape

Start with a **modular monolith** in one ASP.NET Core application. Organize by domain modules and keep clear interfaces between modules. Use one shared authorization and response-metadata pipeline. A separate .NET Worker can process exports, scheduled reports, imports and heavier forecast jobs. Do not split every domain into a separately deployed microservice at the beginning.

Suggested modules:

- Identity & Workspace
- Portfolio & Reference Data
- Dashboard Composition
- Leasing
- Inventory & Occupancy
- Renewals
- Finance & Revenue
- Expense & Procurement
- Facilities & Readiness
- Marketing & Market Context
- Asset & Investment
- Development
- University Partnerships
- Exceptions & Actions
- Saved Views & Reporting
- Notifications
- AI Orchestration
- Administration & Data Operations

---

# 2. Non-negotiable identity and key conventions

## 2.1 BIGINT internal / GUID public contract

All SQL table primary keys and foreign keys are `BIGINT`. API-addressable records carry a separate `UNIQUEIDENTIFIER` public identifier (normally `PublicId`). C# entities represent internal database keys as `long` / `long?` and public identifiers as `Guid`.

**No internal SQL numeric key may cross the API/client boundary.** This rule applies to:

- URL path values and query parameters.
- JSON request and response properties.
- Pagination cursors (must be opaque and protected, not a raw key).
- JWT claims.
- Browser state, local/session storage and service-worker caches.
- CSV, XLSX, PDF and other exports.
- Notifications, deep links and AI tool inputs/outputs.
- Client-visible errors and product telemetry.

Numeric business measures such as `bedCount`, `totalCount`, `amount`, `days` or `pageSize` are valid. The prohibition applies to internal database identifiers, not numeric measurements.

## 2.2 Public reference rules

- Use UUID strings in canonical hyphenated format for all public IDs.
- Do not expose a database identity value under another name such as `key`, `rowId`, `internalId` or `sequenceId`.
- Do not rely on UUID secrecy for authorization. A GUID is a reference, not a capability token.
- Resolve GUIDs to internal `BIGINT` keys inside a repository/query handler after checking user context and scope.
- Use business codes only when they are intentionally human-readable and stable (e.g. property code `E-001`, metric code `LEA-010`). Business codes supplement, not replace, public UUID references.
- For API-addressable parent/child relations, return the parent's public GUID, never its BIGINT FK.

## 2.3 Automated enforcement

CI must scan:

1. API JSON response bodies and route values for internal key field names (`PropertyKey`, `RegionKey`, `LeaseKey`, etc.).
2. Generated TypeScript API types for `int64` ID definitions.
3. Export files and AI tool schemas for numeric surrogate identifiers.
4. JWT claims for internal database IDs.
5. Application logs and user-visible telemetry for ID leakage.

The OpenAPI contract uses UUID formats for public references. Its `PageInfo.totalCount` is an `int64` *count*, not an identifier, and is acceptable.

---

# 3. Authentication, identity and authorization

## 3.1 JWT bearer authentication

> **Changed from the original design (ADR-003):** the original text required an external OpenID Connect provider with Authorization Code and PKCE. Campus Insights instead has its own sign-in inside the API, following the peer project `princess`. The rest of this section describes what is built.

`POST /api/v1/auth/login` takes an email address or demo user name and a password. Passwords are stored as PBKDF2-HMAC-SHA512 (600,000 iterations). The response carries a 15-minute JWT access token and a single-use rotating refresh token. Refresh tokens are stored only as SHA-256 hashes in `app.RefreshToken`, grouped in a family; presenting a spent or revoked token ends the whole family. A client that sends the `X-CI-Cookie` header receives the refresh token as an httpOnly, Secure cookie scoped to `/api/v1/auth`, so page script never sees it. Five wrong passwords lock an account for 15 minutes and sign-in is rate limited per address (both starting values, untuned). Every sign-in failure returns the same 401.

The API validates every request's token through the standard JWT bearer path:

- Signature (HMAC-SHA256, key from user-secrets or an environment variable).
- Exact configured issuer (`iss`) and audience (`aud`).
- Lifetime (`exp`, `nbf`) with 30 seconds of clock skew.
- The user must still exist and be active, and the session must not have been ended since the token was issued.

Route guards in the client are UX only; every endpoint requires a signed-in user unless it is explicitly anonymous (health probes, login, refresh).

## 3.2 Token claims

The token's `sub` is the user's public GUID (`app.AppUser.PublicId`). Use only the minimal claims needed by the application. Do not place SQL `BIGINT` keys in claims. Roles and coarse API scopes may be represented by IdP claims, but property/region/owner/fund/project/partnership data scope should be resolved from server-side application grants, not trusted from a client-modifiable payload.

Illustrative token claims:

```json
{
  "iss": "https://login.example.invalid/tenant/v2.0",
  "aud": "campus-insights-api",
  "sub": "opaque-identity-provider-subject",
  "scp": "campusinsights.api.read campusinsights.api.write",
  "roles": ["Analyst"],
  "exp": 1796559300
}
```

## 3.3 Authorization model: role + data scope + operation

Authorization is a three-part decision:

- **Role/persona:** e.g. executive, leasing analyst, property manager, finance, asset, legal, investor reporting.
- **Data scope:** portfolio, region, property, legal entity, ownership vehicle, project, partnership agreement or vendor domain.
- **Operation permission:** view, export, create action, update action, manage thresholds, certify metric, approve report, administer scope.

Each request must derive the user from the validated token, load active role and scope grants, resolve requested GUIDs to internal keys, enforce scope in the query itself and authorize the operation. Client-supplied `propertyId`/`regionId` filters are requested context—not proof of entitlement.

Re-check authorization when an export runs and when its download is requested. Re-check saved views and scheduled reports at execution time, not just creation time. AI tools must execute under the same user context.

## 3.4 Permission codes used by the current contract

| Permission | Purpose |
|---|---|
| `PORTFOLIO.READ` | Read approved enterprise context, workspace, property/reference metadata, general dashboards and actions in granted scope. |
| `LEASING.READ` | Read leasing funnel, pace, rent realization, cancellations and renewals. |
| `FINANCE.READ` | Read financial actuals, budgets, forecasts, NOI, account detail, receivables and vendor financial metrics. |
| `OPERATIONS.READ` | Read maintenance, unit turns, readiness and facilities metrics. |
| `PARTNER.READ` | Read authorized university/P3 partnership summaries and obligations. |
| `ACTIONS.WRITE` | Create/update exceptions and action records; still subject to resource and role rules. |
| `REPORTS.EXPORT` | Create report definitions, exports, schedules and retrieve export jobs. |
| `REPORTS.APPROVE` | Approve or reject partner and investor reports before they can be exported (never the author). |
| `ADMIN.DATA` | Read restricted pipeline, dataset refresh, data quality and metric certification status. |

These are permission codes in the proposed product. The eventual real-company permission names, role-to-permission mapping and approval process must be validated. The SQL seed creates synthetic roles and grants for demo purposes only.

## 3.5 HTTP security behavior

- `401 Unauthorized`: missing, expired, malformed or invalid bearer token.
- `403 Forbidden`: authenticated user lacks the required operation or scope. For resources whose existence must be concealed, return `404` instead.
- `404 Not Found`: unknown or intentionally concealed resource.
- `429 Too Many Requests`: rate or AI budget limit; include `Retry-After` where meaningful.

---

# 4. API-wide conventions

## 4.1 Base URLs

| Environment | Base URL |
|---|---|
| Local API | `https://localhost:7143` (adjust to launch profile) |
| Local route prefix | `https://localhost:7143/api/v1` |
| Demo / hosted | Environment-specific host; never hard-code in the frontend build |

The OpenAPI `servers` section includes a local example. Frontend configuration should use an environment variable such as `VITE_API_BASE_URL`.

## 4.2 Content types and headers

- Requests: `Accept: application/json`; JSON bodies use `Content-Type: application/json`.
- Success responses: `application/json`.
- Errors: `application/problem+json`.
- Authentication: `Authorization: Bearer <access-token>`.
- Correlation: optional `X-Correlation-Id: <uuid>`; server creates one if absent and returns it in metadata.
- Idempotent create/export operations: use `Idempotency-Key` where operation contract declares it.
- Conditional updates: use `If-Match` / ETag where optimistic concurrency is supported by the implementation.

## 4.3 Standard success envelope

All non-file success responses use a consistent envelope:

```json
{
  "data": {
    "example": "domain-specific response model"
  },
  "meta": {
    "requestId": "21b2f8a5-40d6-40a9-b5be-346e6dc7e21d",
    "generatedAtUtc": "2026-12-06T15:00:00Z",
    "asOfUtc": "2026-12-06T14:55:00Z",
    "dataStatus": "ILLUSTRATIVE",
    "freshness": {
      "status": "CURRENT",
      "lastSuccessfulRefreshUtc": "2026-12-06T14:55:00Z"
    },
    "scope": {
      "regionId": "cf394200-60c0-44ca-83e4-9fce95bb1801",
      "academicTermId": "b22c1bea-0775-41dc-9d94-148ecf3a0b32"
    },
    "metricDefinitionVersion": "1.0",
    "warnings": ["Synthetic Campus Insights demonstration data."],
    "correlationId": "21b2f8a5-40d6-40a9-b5be-346e6dc7e21d",
    "processingMs": 42
  }
}
```

`dataStatus` describes the overall trust state of the response:

- `CURRENT`: source feeds are within configured freshness thresholds.
- `STALE`: one or more critical dependencies exceed their threshold.
- `PARTIAL`: some data is available but a required domain/partition is missing.
- `UNCERTIFIED`: data is present but reconciliation/definition approval is incomplete.
- `UNAVAILABLE`: required source or calculation could not be produced.
- `ILLUSTRATIVE`: synthetic demonstration dataset; never confuse it with company actuals.

`freshness.status` uses `CURRENT`, `STALE`, `PARTIAL`, `UNCERTIFIED` or `UNAVAILABLE`. A response can be returned with HTTP 200 and a `STALE`/`PARTIAL` state when the UI can still display usable data with an explicit warning. Use 503 only when no meaningful response can be provided.

## 4.4 Paged response envelope

Paged endpoints return:

```json
{
  "data": {
    "items": [],
    "page": {
      "pageSize": 25,
      "nextCursor": "opaque-signed-cursor-token",
      "hasMore": true,
      "totalCount": 147
    }
  },
  "meta": {
    "requestId": "21b2f8a5-40d6-40a9-b5be-346e6dc7e21d",
    "generatedAtUtc": "2026-12-06T15:00:00Z",
    "dataStatus": "ILLUSTRATIVE",
    "freshness": {"status":"CURRENT"},
    "correlationId": "21b2f8a5-40d6-40a9-b5be-346e6dc7e21d"
  }
}
```

Use cursor pagination for large tables. Cursor contents must be opaque and tamper-protected; never return a raw BIGINT sort key. `totalCount` may be omitted when expensive or unavailable, or supplied as a count. Page sizes are capped server-side.

## 4.5 Error envelope (RFC 9457-style problem detail)

```json
{
  "type": "https://campus-insights.example.invalid/problems/validation-error",
  "title": "The request could not be processed.",
  "status": 400,
  "detail": "The selected academic term is not valid for this property.",
  "code": "INVALID_FILTER",
  "correlationId": "21b2f8a5-40d6-40a9-b5be-346e6dc7e21d",
  "errors": {
    "academicTermId": ["Select an available term for the selected campus."]
  }
}
```

Never return SQL messages, stack traces, table names, connection strings, secret values, internal key values or raw source payloads.

## 4.6 Filtering and context semantics

Common filters use public UUIDs where the reference is an entity, date values for date parameters, and codes for enumerated comparison modes. The OpenAPI contract defines reusable query parameters including:

- `regionId`, `propertyId`, `academicYearId`, `academicTermId` (UUIDs).
- `fromDate`, `toDate`, `asOfDate` (ISO `YYYY-MM-DD`).
- `comparison` (e.g. prior year, budget, prior period—allowed values defined in YAML).
- `daysBeforeTermStart` (integer count, not an identifier).
- `pageSize`, `cursor`, `status`, `severity` for lists.

Rules:

1. A property filter must be inside the user's allowed scope.
2. A region filter cannot broaden the user's grant.
3. If property and region filters conflict, return 422 with a clear validation code.
4. Academic term and academic year must be compatible.
5. If neither an as-of date nor a period is supplied, the API may apply a documented persona default from `GET /filters/context`; return the resolved values in `meta.scope`.
6. Every metric response includes its date basis and comparison basis either in the data object or metadata.
7. Unknown, inactive or inaccessible GUIDs must not be silently ignored.

---

# 5. UX composition contract: page-first, drill-down second

## 5.1 Why composite endpoints matter

The PWA should not request one API endpoint for every KPI tile and chart. A dashboard page commonly needs a user context, filter context, KPI strip, 3–6 charts/tables, exception queue and action queue. Returning this as one composite page response improves initial rendering, simplifies loading/error handling and allows the server to enforce a coherent scope and data-as-of context.

Use a dashboard endpoint for initial page render; use dedicated analytics endpoints for tab changes, detail panels and deeper exploration. It is still acceptable for a dashboard endpoint to compose the same internal application services used by standalone endpoints. Avoid duplicate calculations.

## 5.2 Dashboard response shape

`DashboardData` contains:

- `dashboardCode`, `personaCode`, `title`, `subtitle`.
- `context` — selected authorized region/property/academic term/date/period/comparison context.
- `availableFilters` — filter definitions and available choices.
- `kpis` — standard `KpiCard` objects.
- `widgets` — ordered widgets (`KPI_STRIP`, `LINE`, `AREA`, `BAR`, `STACKED_BAR`, `FUNNEL`, `TABLE`, `EXCEPTION_LIST`, `ACTION_QUEUE`, `NARRATIVE`, `RANKING`).
- `priorityExceptions` — current relevant issues, impact, owner and deep link.
- `actionQueue` — assigned/upcoming/overdue actions.
- `quickActions` — permitted user actions / route links.

Each widget has a stable `key`, type, title, explanatory text, priority, visibility flag and one relevant payload (`kpis`, `chart`, `table`, `items` or narrative `text`). `route` is a frontend-deep-link suggestion, not an authorization shortcut.

### 5.2.1 Built dashboards (Phase 5a)

`GET /dashboards/leasing`, `/dashboards/regional` and `/dashboards/property` need `PORTFOLIO.READ` and `LEASING.READ`. They take the analytics query (`regionId`, `marketId`, `campusId`, `propertyId`, `academicYearId`, `termType`, `asOfDate`, `fromDate`, `toDate`); `property` requires `propertyId`. An out-of-scope or unknown property, or an unknown academic year, is a 404 that reveals nothing. `meta.dataStatus`, `freshness` and `warnings` are the weakest of the parts the page was built from. Widget keys: `pace-curve` (LINE), `pace-ranking` (RANKING), `property-comparison` and `funnel` (TABLE), `stage-aging` (BAR), `occupancy-trend` (LINE), `inventory` (KPI_STRIP). A RANKING item is `{ label, value, unit, note, route, propertyId }`; its `route` is `/performance/properties/{propertyId}`, the property detail screen of Phase 5c. `priorityExceptions` and `actionQueue` are absent until Phase 7.

### 5.2.2 Persona cockpits (Phase 8)

`GET /dashboards/executive` (P01) and `GET /dashboards/operations` (P02) need `PORTFOLIO.READ` and `LEASING.READ` and take the same query as the leasing dashboards. They compose the leasing and occupancy services like the other composites and add the caller's open exceptions and unfinished actions from the action service, so scope is applied exactly where it already is. Widget keys, in priority order:

- Executive: `executive-kpis` (KPI_STRIP: pace, physical and leased occupancy, target attainment, cancellation rate), `executive-briefing` (NARRATIVE: sentences that print calculator results, never a figure of their own), `portfolio-scorecard` (TABLE, one row per property), `material-movements` (RANKING: properties whose pace moved `DashboardParameters.MaterialMovementPoints` or more against last year, largest first), `occupancy-trend` (LINE), `exception-queue` (EXCEPTION_LIST).
- Operations: `operations-kpis` (KPI_STRIP: physical and leased occupancy, available and offline beds, pace, pre-leasing, cancellation rate), `operations-briefing`, `properties-needing-attention` (RANKING, lowest physical occupancy first), `property-comparison` (TABLE), `occupancy-trend`, `exception-queue`, `action-queue` (ACTION_QUEUE). Work orders join in Phase 10a.

`priorityExceptions` and `actionQueue` carry the same lists as the two queue widgets. The queues show at most `CockpitListLimit` items and say how many there are in all.

### 5.2.3 Workspace configuration (Phase 8, E11-S01)

`GET /workspace` now returns the persona's server-side configuration from `Domain/WorkspaceCatalog.cs`: `configVersion`, `homeDashboard` (`executive`, `operations` or absent for the plain Home; absent too when the caller lacks the permissions the dashboard needs), `homeWidgets` (the widget keys Home draws, in order; the client keeps only those and orders them as listed), `defaultFilters` (`comparison` is read today), `permittedActions` (configured action codes the caller has the permission for; the endpoints still enforce the permission) and `navigation` (the configured tabs the caller has permission for). A persona with no entry gets the default configuration: the Phase 7 tabs and the plain Home. Adding a persona dashboard is a catalogue entry plus a dashboard payload.

## 5.3 KPI card contract

A `KpiCard` includes:

- Stable widget/card `key`.
- Display `title` and optional subtitle.
- `metric` with code, label, value, unit, formatted display value, target, prior, variance, trend, favorability, certification status and definition version.
- `freshness` / certification state.
- `route` or `drilldownRoute` to the supporting detail.

The API should supply formatted text for quick display, but the frontend may also localize values based on currency/locale. Do not infer favorability solely from whether a number is higher or lower; use the metric's domain-specific favorable direction.

## 5.4 Chart contract

The reusable `ChartWidget` model supports:

- `chartType`, `title`, `xAxis`, `yAxis` / units, series and data points.
- Each series has stable key/name, unit, optional color token and data points.
- Data points include x value/label, numeric y, optional comparison values, target and annotations.
- Null/missing values are represented as null, not zero.
- Chart metadata may include `isInterpolated`, `isForecast`, source/definition references and drill-down.

The front end should be able to render line, area, bar, stacked bar and funnel from the same normalized chart component library. Keep chart colors and typography in design tokens rather than hard-coded into data contracts unless a semantic color is required.

## 5.5 Table contract

`DataTableWidget` provides stable column keys, labels, types, sorting/filtering flags, alignment, unit/format metadata and row values. Row records use GUID public identifiers for links/actions. Column definitions should state whether the field is sortable/filterable and which public route the row opens. Avoid returning dynamic arbitrary SQL column names.

## 5.6 Persona dashboard mapping

The twelve current dashboard routes are shared page templates, not one route per every job title. Role assignments decide which dashboard route is shown and which widgets/data are included.

| Persona | Default dashboard | Typical first-screen focus |
|---|---|---|
| Executive leadership | `/dashboards/executive` | Portfolio scorecard, NOI, leasing/occupancy, exceptions, forecast exposure |
| COO / portfolio operations | `/dashboards/operations` | Operating exceptions, service/turn readiness, property performance, actions |
| CFO / Controller / FP&A | `/dashboards/finance` | Actual vs budget/forecast, P&L, NOI bridge, close and receivables (restricted) |
| Asset / investment manager | `/dashboards/asset` | Asset-plan performance, NOI drivers, underwriting comparison, capex/scenario |
| Regional manager | `/dashboards/regional` | Assigned property ranking, leasing pace, occupancy, finance, action queue |
| Property manager | `/dashboards/property` | Daily property cockpit, beds, turns, leads, upcoming expirations, urgent tasks |
| Leasing operations manager | `/dashboards/leasing` | Funnel, pace, renewals, rent and concessions |
| Leasing / business data analyst | `/dashboards/leasing` | Filterable leasing metrics, comparison trends, funnel, property ranking |
| Marketing analyst | `/dashboards/marketing` | Campaign/channel spend, cost per lead/application/lease, conversion |
| University partnership / P3 manager | `/dashboards/partnerships` | Obligations, milestone status, report due dates, approved partner measures |
| Facilities / maintenance leader | `/dashboards/facilities` | Work-order backlog, SLA, turns, ready-by-date risk |
| Procurement / vendor manager | `/dashboards/operations` initially | Spend/commitments/vendor performance as widgets become enabled |
| Development / capital projects | `/dashboards/development` | Project schedule, cost-to-complete, approved changes, risk |
| Investor / ownership reporting | `/dashboards/investor` | Authorized vehicle-level report status and performance summaries only |
| CIO / data/platform administrator | Dedicated admin views; `/ops/data-health` APIs | Refresh, quality, lineage, API/platform health and access administration |
| Legal / risk / compliance | `/dashboards/partnerships` or restricted admin view | Obligation, agreement, audit and compliance metadata by scope |

The role-to-dashboard mapping is configurable. UI route selection is not the security boundary; the API enforces the effective role/scope.

## 5.7 UX loading, empty, stale and error states

Every page and widget should support the following state contract:

| State | API representation | UX behavior |
|---|---|---|
| Initial loading | Request pending | Skeletons shaped like expected widgets; avoid layout shift. |
| Current with data | HTTP 200, `dataStatus=CURRENT` | Display values normally with as-of timestamp / freshness detail. |
| Illustrative synthetic data | HTTP 200, `dataStatus=ILLUSTRATIVE` | Persistent demo banner; never imply real company performance. |
| Stale but usable | HTTP 200, `dataStatus=STALE` | Show stale warning, last refresh time and affected metrics. |
| Partial | HTTP 200, `dataStatus=PARTIAL` | Show available data with missing domain/metric warnings; disable comparisons that are invalid. |
| Uncertified | HTTP 200, `dataStatus=UNCERTIFIED` | Show provisional/unverified label; prevent official report publishing if certification required. |
| Empty but valid | HTTP 200, empty arrays with current metadata | Show explanatory empty state, not an error. |
| Invalid filter | HTTP 400/422 ProblemDetails | Inline field/filter error; retain previous good page if possible. |
| Not authorized | HTTP 403 or concealed 404 | Show access message; do not keep sensitive data in screen/cache. |
| Dependency unavailable | HTTP 503 or widget-specific unavailable metadata | Show retry/fallback; other page widgets can remain usable if independently valid. |
| Rate limited | HTTP 429 with optional Retry-After | Debounce or ask user to retry; do not auto-loop. |

A composite dashboard may return per-widget `UNAVAILABLE` states when one optional domain fails, while the page envelope remains 200 if the rest is usable. The UI must not interpret missing metrics as numeric zero.

---

# 6. Reference and workspace endpoints

The routes in this section support application bootstrapping, navigation and universal filter controls.

### 6.1 `GET /api/v1/me`

Returns the current user context: public user ID (UUID), display name, status, effective persona/roles, granted scope summaries, preference/feature information. Never returns IdP access tokens, internal AppUserKey or sensitive HR details.

### 6.2 `GET /api/v1/workspace`

Returns the initial workspace composition: active persona, title, navigation, default dashboard route, default property/region/term context, feature flags and saved layout metadata. The frontend should call this once after authentication and cache it for the session, invalidating it after role/scope changes.

### 6.3 `GET /api/v1/navigation`

Returns the authorized navigation tree with route, label, icon key, badge/count hints and required permission. It is a UX convenience only; every route request still requires authorization.

### 6.4 `GET /api/v1/filters/context`

Returns allowed regions, properties, markets, academic years and terms plus default selections. This prevents the PWA from constructing a universal list that the user cannot access. It should include property/term pairing information to prevent invalid filter combinations.

### 6.5 User preferences and dashboard layouts

`GET/PUT /api/v1/me/preferences` stores user-level options such as locale, timezone, default date/term, density and landing persona. `GET/PUT /api/v1/me/dashboard-layouts/{personaCode}` stores visible widgets/order/width/selected defaults. Validate submitted layout against server-approved widget keys and permissions; the client cannot enable a hidden widget the user is not allowed to access.

### 6.6 Reference data

Reference endpoints expose authorized regions, markets, universities, campuses, properties, academic years, academic terms and metric definitions. They use GUIDs for every addressable resource. List endpoints are pageable where size warrants; filter options may be cached with an appropriate short TTL and invalidated after administrative changes.

---

# 7. Dashboard endpoints and UX payload requirements

The OpenAPI contract defines twelve composite dashboard routes. Each should be assembled from shared services rather than hard-coded duplicated calculations.

| Dashboard route | Primary roles | Recommended first response composition |
|---|---|---|
| `GET /api/v1/dashboards/executive` | P01 | 6–8 portfolio KPIs, region ranking, NOI trend, leasing/occupancy trend, material exceptions, forecast exposure and action summary. |
| `GET /api/v1/dashboards/operations` | P02, P12 | Property exception ranking, maintenance/turn risk, open actions, spend warnings and service trends. |
| `GET /api/v1/dashboards/leasing` | P07, P08 | Lease pace, target attainment, funnel, stage aging, cancellation, renewal and rent/concession summary. |
| `GET /api/v1/dashboards/regional` | P05 | Region KPIs, comparable-property table, property trend charts, leasing/occupancy/financial exceptions and actions. |
| `GET /api/v1/dashboards/property` | P06 | Property summary, rent/bed/occupancy, leasing pipeline, upcoming availability, turn queue, open work orders, budget-to-date. |
| `GET /api/v1/dashboards/finance` | P03 | Revenue, expense, NOI, actual vs budget/forecast, variance contributors, close/certification status and receivables if allowed. |
| `GET /api/v1/dashboards/asset` | P04 | Asset portfolio ranking, same-store NOI, business-plan/underwriting variance, capex, scenario exposure. |
| `GET /api/v1/dashboards/marketing` | P09 | Channel spend, lead/application/lease funnel, cost-per outcomes, source quality and attribution caveat. |
| `GET /api/v1/dashboards/facilities` | P11 | Work-order backlog/aging, SLA, turns, ready-by-date and cost. |
| `GET /api/v1/dashboards/development` | P13 | Active project list, cost/schedule variance, milestones due, approved/pending change exposure. |
| `GET /api/v1/dashboards/partnerships` | P10, P16 | Partner agreement summaries, obligations due, evidence completion, report status and restricted access hints. |
| `GET /api/v1/dashboards/investor` | P14 | Authorized ownership-vehicle performance summary, report status and approved historical trend. No cross-vehicle data. |

Query parameters share the common filter context (`regionId`, `propertyId`, academic year/term, date range, as-of date, comparison). The server validates the user's allowed scope and returns the resolved context in the response.

## 7.1 Dashboard composition performance

- Return enough for first paint, not every possible drill-down row.
- Use top-N rows for rankings and exception lists, with a detail endpoint for the full list.
- Avoid returning raw transaction detail in dashboard responses.
- Execute independent widget queries in parallel where database load permits.
- Attach per-widget key/status/warnings so the client can render partial success.
- Keep chart series bounded (e.g. 24–60 points depending on context); paginate tables independently.
- Return route keys with public GUIDs for drill-down (never internal numeric IDs).

---

# 8. Analytics endpoints and data dependencies

The tables below describe the intended service behavior. Physical object names reference the local CampusInsights SQL bootstrap. If a semantic view is added or changed, update both SQL tests and this API contract.

## 8.1 Leasing analytics

| Endpoint | Intended data / calculation | UX use | Important rule |
|---|---|---|---|
| `GET /analytics/leasing/summary` | `FactLeasingPaceSnapshot`, `FactProspect`, `FactApplication`, `FactLeaseAgreement` and semantic leasing measures | KPI strip and portfolio/property comparison | Distinguish gross leases, net leased beds and unique prospect/application counts. |
| `GET /analytics/leasing/pace` | `FactLeasingPaceSnapshot`, `DimAcademicTerm`, `DimProperty` | Historical pace chart by days before term start | Compare matched academic milestones; mark interpolated points. |
| `GET /analytics/leasing/funnel` | `FactProspect`, `FactLeadEvent`, `FactApplication`, `FactApplicationStageEvent`, `FactLeaseAgreement` | Funnel chart and stage conversion table | Specify cohort attribution, unique prospect vs event grain and matured cohort. |
| `GET /analytics/leasing/stage-aging` | `FactApplicationStageEvent`, `DimLeaseStage` | Stage aging bar/table and bottleneck diagnosis | Use entered/exited timestamps; open stages measured as of requested time. |
| `GET /analytics/leasing/cancellations` | `FactLeaseEvent`, `FactLeaseAgreement`, space allocations | Cancellation trend, reason and time-to-cancel | Count cancellation once; separate lease agreement count and allocated bed count. |
| `GET /analytics/leasing/rent-realization` | `FactLeaseChargeSchedule`, lease agreements, concession components | Contractual/effective rent and concessions | Do not equate lease charge schedule with GL-recognized rent. |

## 8.2 Occupancy and inventory

| Endpoint | Intended data / calculation | UX use | Important rule |
|---|---|---|---|
| `GET /analytics/occupancy/summary` | `FactPropertyOperatingSnapshot` / `sem.vwLatestPropertyOccupancy` | Physical/leased/preleasing KPI cards and inventory bars | Physical occupancy requires move-in/occupancy facts; future leases are not occupied. |
| `GET /analytics/occupancy/trend` | `FactPropertyOperatingSnapshot` snapshots | Occupancy trend and history | Snapshot measures are semi-additive; require date/period selection. |
| `GET /analytics/occupancy/availability` | Current property inventory plus future lease events and unit turns | Future available inventory calendar | Initial schema supports simplified readiness; richer status-event history is a later extension. |

## 8.2a Built in Phase 3b (leasing and occupancy endpoints)

The eight endpoints of 8.1 and 8.2 (all but `rent-realization`) are implemented. What they do today, which supersedes the "intended" wording above:

| Endpoint | Permission | Source (all through `sem` functions) | Result |
|---|---|---|---|
| `GET /analytics/leasing/summary` | `LEASING.READ` | `sem.fnLeasingPaceAsOf` | LEA-006..012 for the term, group and per property, with the matched prior-year comparison |
| `GET /analytics/leasing/pace` | `LEASING.READ` | `sem.fnLeasingPaceCurve` | Pace curve by days before term start, current year against the prior year at the same offset |
| `GET /analytics/leasing/funnel` | `LEASING.READ` | `sem.fnLeasingFunnel` | LEA-001, 002, 004, 005 for a cohort period, group and per property |
| `GET /analytics/leasing/stage-aging` | `LEASING.READ` | `sem.fnApplicationStageTransitions` | LEA-013 per stage with median and 90th percentile |
| `GET /analytics/leasing/cancellations` | `LEASING.READ` | `sem.fnLeaseCancellationCohort` | LEA-015 over the mature executed lease cohort, plus the separate bed counts |
| `GET /analytics/occupancy/summary` | `PORTFOLIO.READ` | `sem.fnOccupancyInventoryAsOf`, `sem.fnPreleasingAsOf` | OCC-001..005, 007 and OCC-006 preleasing for the requested or next term |
| `GET /analytics/occupancy/trend` | `PORTFOLIO.READ` | `sem.fnOccupancyTrend` | One point per snapshot date with its property coverage |
| `GET /analytics/occupancy/inventory-mix` | `PORTFOLIO.READ` | `dw.DimBed`, `DimUnit`, `DimBuilding`, `DimFloorPlan`, `BridgeLeaseSpaceAllocation` (hand-written SQL in `Metrics/InventoryMix.cs`) | Beds by building and floor plan for one required property; leased beds from lease records |
| `GET /analytics/occupancy/inventory-regions` | `PORTFOLIO.READ` | `dw.DimUnit`, `DimBed`, `DimFloorPlan` (`Metrics/InventoryMix.cs`) | Beds by region and floor plan over the scope |
| `GET /analytics/occupancy/availability` | `PORTFOLIO.READ` | `sem.fnOccupancyInventoryAsOf` | Current available beds by property, most first (held beds are not modelled; readiness risk is later) |

Conventions that hold for every one of them:

- **Query:** `regionId`, `marketId`, `campusId`, `propertyId` (public GUIDs, narrowing only: the caller's scope is applied first in SQL), `asOfDate` (default: today), plus `academicYearId` and `termType` (default `FALL`) where a term is meant, and `fromDate` / `toDate` where a period is. With no `academicYearId` the next term of the type that starts after the as-of date is used (else the latest). The endpoints take no `comparison` parameter: the prior-year comparison is always the matched one. `academicTermId` is not accepted, because a term row belongs to one campus.
- **Metrics:** every measure is a `MetricResult` (`code`, `name`, `unit`, `value`, `numerator`, `denominator`, `unavailableReason`). `PERCENT` is a ratio as a decimal (0.925 is 92.5%); `PERCENT_POINTS` is in points. A metric with no value omits `value` and says why (`NoData`, `ZeroDenominator`); it is never 0.
- **Quality:** `meta.dataStatus` carries the metric status (ILLUSTRATIVE for a healthy synthetic result, otherwise PARTIAL, STALE, UNCERTIFIED or UNAVAILABLE), `meta.warnings` says in plain language what is missing or provisional, and `meta.metricDefinitionVersion` names the registry version.
- **Errors:** an out-of-scope or unknown `propertyId`, an unknown `academicYearId`, or a `termType` with no term is a 404 that reveals nothing; a malformed date, a `fromDate` after `toDate`, a `toDate` after `asOfDate` (funnel, stage aging), or a range longer than the limit (1,100 days; 1,830 for the trend) is a 400.

## 8.3 Renewal analytics

| Endpoint | Intended data / calculation | UX use | Important rule |
|---|---|---|---|
| `GET /analytics/renewals/summary` | `FactRenewalEvent`, lease and academic-term cohorts | Renewal funnel, offer coverage and conversion | Eligible/offer/accepted/executed are separate states; cohort maturity applies. |

## 8.4 Finance, receivables and cash

| Endpoint | Intended data / calculation | UX use | Important rule |
|---|---|---|---|
| `GET /analytics/finance/summary` | `FactFinancialTransaction`, `DimAccount`, budget and forecast lines | Finance KPI strip | Use approved account mapping, selected currency and close status. |
| `GET /analytics/finance/profit-and-loss` | Financial transactions grouped by statement line/account/property/entity | P&L table with period columns | Match accounting basis, fiscal period and plan version. |
| `GET /analytics/finance/variance-bridge` | Actual vs budget/forecast and account/category contributors | Waterfall/bridge chart | Favorability depends on revenue/expense sign rules. |
| `GET /analytics/finance/noi` | Net operating revenue less mapped operating expenses | NOI bridge and trend | Concessions must reduce rental revenue where the approved definition says so; NOI basis remains configurable. |
| `GET /analytics/finance/account-detail` | Authorized financial transaction drill-down | Account transaction table | Restricted financial scope; transactions are not available to every persona. |
| `GET /analytics/finance/forecast` | Versioned `FactForecastLine` and actuals | Forecast line chart and scenarios | Forecast version/as-of date is mandatory. |
| `GET /analytics/receivables/aging` | `FactReceivableSnapshot` | Aging buckets and delinquency trend | Resident-level detail excluded by default; aggregate and scope-filtered. |
| `GET /analytics/asset/investment` | `FactUnderwritingNoi`, `FactAssetPlanMilestone`, `FactPropertyValuation`, `FactDebtService`, `FactProjectBenefit` through `sem.fn*` | AST-002..006 asset investment table and cards | Synthetic demonstration data, stated in the response. Projects need a project grant. |
| `GET /analytics/finance/forecast-quality` | `FactFinancialTransaction`, `FactBudgetLine`/`FactForecastLine` through `sem.fnFinance*` | FIN-014 run rate and FIN-016..018 accuracy, bias, actualized share | The forecast is the latest version, not a frozen horizon; the run rate is not seasonality adjusted. Both are stated in the response. |
| `GET /analytics/finance/cash-applications` | `FactCashApplication` | Collections / cash application table and trend | Treat `REVERSAL` application type as negative in net applied calculations; avoid double-counting receipts and allocations. |

## 8.5 Expense, vendor and facilities

| Endpoint | Intended data / calculation | UX use | Important rule |
|---|---|---|---|
| `GET /analytics/expenses/summary` | Expense transactions by account/category, property and period | Expense composition and variance | Keep capex and operating expense separate. |
| `GET /analytics/vendors/performance` | Vendor reference and operational service data; extended vendor/PO/invoice ingestion | Vendor ranking, spend and SLA | Current local seed is illustrative; full procurement invoice/PO domain needs later schema/source extension before production-grade vendor spend. |
| `GET /analytics/facilities/work-orders` | `FactWorkOrder`, `FactWorkOrderEvent`, property/unit dimensions | Backlog, aging, priority and category table | Count unique work orders, not events. |
| `GET /analytics/facilities/turns` | `FactUnitTurn` and related work-order/inventory context | Turn time, cost and ready-by-date | Distinguish normal turns from renovations/capex projects. |
| `GET /analytics/facilities/maintenance-sla` | Work-order event timestamps, priority/category targets | SLA compliance chart/table | Include overdue open tasks as exposure; don't report completed-only denominator as total backlog. |

## 8.6 Marketing, asset and extended enterprise

| Endpoint | Intended data / calculation | UX use | Important rule |
|---|---|---|---|
| `GET /analytics/marketing/channels` | `FactMarketingSpend`, lead source and leasing funnel facts | Spend versus lead/application/lease outcome | Label attribution methodology; descriptive attribution is not causal ROI. |
| `GET /assets/{propertyId}/performance` | Financial, occupancy, leasing, capex and plan measures | Asset scorecard | `propertyId` is a GUID public reference; enforce asset/ownership access. |
| `GET /assets/{propertyId}/scenarios` | `DimScenario`, scenario facts/assumptions | Scenario list and selection | Scenario values never overwrite actual/approved forecast. |
| `POST /assets/{propertyId}/scenarios` | Create hypothetical scenario | Scenario authoring form | Scenario is non-binding and requires separate approval to become plan/forecast. |
| `GET /development/projects` and `GET /development/projects/{projectId}` | `DimProject`, `FactProjectMilestone`, `FactCapitalProjectCost` | Project list and detail timeline | Separate approved baseline, pending change, committed spend and forecast-at-completion. |
| `GET /partnerships` and `GET /partnerships/{agreementId}/obligations` | `FactPartnershipAgreement`, `FactPartnershipObligation` | Agreement/obligation view | Agreement-specific access, disclosure and contract terms must be validated. |

---

# 9. Actions, exceptions, saved views and reporting

## 9.1 Exceptions and actions

`app.Exception`, `app.ActionItem` and `app.ActionComment` back the first workflow layer.

- Exception = a detected condition with metric/entity context, severity, impact, status and evidence.
- Action = assigned work intended to investigate or respond to an exception (or a manual management task).
- Comment = append-only note / activity evidence; updates should not overwrite prior comments.

The API supports list/create/get exceptions; list/create/get/update actions; and append comments. Updates must validate state transitions, assignee scope and operation permissions. Store an audit event for each state/owner/due-date change.

Action creation should support `Idempotency-Key` so retrying a request does not create duplicates. Use optimistic concurrency (`ETag` or row-version) to prevent lost updates when multiple users update the same action.

## 9.2 Saved views

A saved view stores a named set of module/filter configuration. It must not store a frozen permission grant. When the view is reopened, the API re-evaluates current user entitlements and filters the underlying query accordingly. Shared views can be shared only to a known approved audience/scope; avoid arbitrary public links.

## 9.3 Reports and exports

Report definition, report run, export job and scheduled report are separate concepts:

1. Report definition captures the template, modules, filters, columns, period basis and audience.
2. Export request creates a job (CSV/XLSX/PDF).
3. Worker generates output using the caller's current authorization, data certification/freshness and saved definition.
4. User polls job status using a public GUID.
5. Download re-checks authorization and expiry; use a short-lived server-controlled download URL/stream.

**Export this view.** `GET /exports/table` takes an optional `view` query: a JSON object (at most 4000 characters) with `columns` (column keys, order and visibility), `sorts` (up to three of `{key, dir}`), `filters` (per column key: `{values}` for text, `{min, max}` for numbers, `{from, to}` as yyyy-mm-dd for dates) and `rows` (10 or 25). The server applies it to the table the dashboard built (`Domain/TableViewRules.cs`), so an export never holds a row the dashboard would not show. An unknown column or a filter that does not suit its column is a 400; a row with no value never passes a filter; the file's comment lines say what the view did. A text search is not part of it, and a built report refuses a view. Report and job exports do not take a view.

**Screen tables.** Some tables are not dashboard widgets, so `GET /exports/table` also takes three pseudo-dashboards and two extra widgets (`Domain/ExportRules.cs` `ScreenTableCatalog`, built by `Services/ScreenTables.cs` through the service each screen uses, with the caller's own scope): `forecast` (widgets `versions` and `accuracy`, `PORTFOLIO.READ`), `kpi` (the widget is the lower-case measure code, such as `occ-001`; the by-property table, `PORTFOLIO.READ` plus the measure's own permission), `ops` (widget `exception-rules`, `ADMIN.DATA`), `development` widget `comparison` and `partnerships` widget `commitments` (needs `agreementId`, a public id; the agreement grant is checked by the same store as the screen). All need `REPORTS.EXPORT`. A view applies to them exactly as to a dashboard table. Access grants and requests and service notices are never exportable.

Do not synchronously export large datasets from an interactive request. Apply row limits, watermark/demo labels, formula-injection protection for CSV/XLSX, and audit export creation/download. Revalidate all permissions at job execution and download time.

## 9.4 Notifications

Notifications are user-scoped, lightweight activity signals (e.g. action assigned, exception escalated, report complete, data issue). They should link to a public GUID-backed route. Don't put sensitive report contents or internal numeric IDs into notification text. A richer push/email integration is optional and needs channel consent/policy.

---

# 10. AI business-intelligence endpoint

`POST /api/v1/ai/ask` is intentionally a single controlled conversational entry point, not an unrestricted query system.

### Request example

```json
{
  "question": "Which properties in my region are behind leasing pace, and what appears to be driving the gap?",
  "conversationId": "0d101c6c-6c5b-49dc-b4fc-c68c916e4c41",
  "context": {
    "regionId": "cf394200-60c0-44ca-83e4-9fce95bb1801",
    "academicTermId": "b22c1bea-0775-41dc-9d94-148ecf3a0b32",
    "comparison": "PRIOR_YEAR"
  },
  "responseStyle": "CONCISE",
  "maxToolCalls": 4
}
```

### Expected response behavior

The server resolves the user's scope and validates every provided GUID. The orchestrator chooses from a fixed tool catalogue (leasing pace, funnel, property scorecard, NOI bridge, top variance contributors, exceptions, actions and metric definition). Tools execute through normal domain services with the same user authorization. The model receives compact aggregate results, not raw SQL or unfiltered tables.

A grounded answer should include:

- Summary statement.
- Facts with metric code, selected property/region/term, period/as-of and value.
- Interpretation clearly labeled as explanation, not measured fact.
- Candidate hypotheses clearly labeled as hypotheses.
- Suggested investigative actions for a human, never autonomous approval.
- Links to supporting PWA views.
- Freshness/certification warning when applicable.

Never expose prompts, secrets, token contents or internal database keys. Enforce token, tool-call, time and spending budgets. Core dashboards must remain usable if the LLM is disabled or over budget.

---

# 11. Route and operation catalogue (complete OpenAPI inventory)

The following endpoint list is generated from the companion OpenAPI 3.1 file. It is the complete proposed route inventory for this baseline. Each `{...Id}` value is a GUID public identifier unless it is a descriptive business code. The OpenAPI file contains the full request and response schemas and common error responses.

### System

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/health/live|getLiveness|None (health only)|—|HealthEnvelope|
|GET|/health/ready|getReadiness|None (health only)|—|HealthEnvelope|

### Identity & Workspace

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/me|getCurrentUser|PORTFOLIO.READ|—|UserContextEnvelope|
|GET|/api/v1/workspace|getWorkspace|PORTFOLIO.READ|—|WorkspaceEnvelope|
|GET|/api/v1/navigation|getNavigation|PORTFOLIO.READ|—|WorkspaceEnvelope|
|GET|/api/v1/filters/context|getFilterContext|PORTFOLIO.READ|—|FilterContextEnvelope|
|GET|/api/v1/kpis/{metricCode}|getKpiDetail|Signed in; figures need the dashboard's permission|—|KpiDetailDataEnvelope|
|GET|/api/v1/me/preferences|getUserPreferences|PORTFOLIO.READ|—|UserPreferenceEnvelope|
|PUT|/api/v1/me/preferences|updateUserPreferences|PORTFOLIO.READ|UserPreferenceRequest|UserPreferenceEnvelope|
|GET|/api/v1/me/dashboard-layouts/{personaCode}|getDashboardLayout|PORTFOLIO.READ|—|WorkspaceEnvelope|
|PUT|/api/v1/me/dashboard-layouts/{personaCode}|saveDashboardLayout|PORTFOLIO.READ|DashboardLayoutRequest|WorkspaceEnvelope|

### Reference Data

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/regions|listRegions|PORTFOLIO.READ|—|RegionListEnvelope|
|GET|/api/v1/markets|listMarkets|PORTFOLIO.READ|—|MarketListEnvelope|
|GET|/api/v1/universities|listUniversities|PORTFOLIO.READ|—|UniversityListEnvelope|
|GET|/api/v1/campuses|listCampuses|PORTFOLIO.READ|—|CampusListEnvelope|
|GET|/api/v1/properties|listProperties|PORTFOLIO.READ|—|PropertyListEnvelope|
|GET|/api/v1/properties/{propertyId}|getProperty|PORTFOLIO.READ|—|PropertyDetailEnvelope|
|GET|/api/v1/properties/{propertyId}/inventory|getPropertyInventory|PORTFOLIO.READ|—|InventoryEnvelope|
|GET|/api/v1/academic-years|listAcademicYears|PORTFOLIO.READ|—|AcademicYearListEnvelope|
|GET|/api/v1/academic-terms|listAcademicTerms|PORTFOLIO.READ|—|AcademicTermListEnvelope|
|GET|/api/v1/metric-definitions|listMetricDefinitions|PORTFOLIO.READ|—|MetricDefinitionListEnvelope|
|GET|/api/v1/metric-definitions/{metricCode}|getMetricDefinition|PORTFOLIO.READ|—|MetricDefinitionEnvelope|

### Dashboards

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/dashboards/executive|getExecutiveDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/operations|getOperationsDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/leasing|getLeasingDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/regional|getRegionalDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/property|getPropertyDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/finance|getFinanceDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/asset|getAssetDashboard|FINANCE.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/marketing|getMarketingDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/facilities|getFacilitiesDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/development|getDevelopmentDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/partnerships|getPartnershipsDashboard|PORTFOLIO.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/investor|getInvestorDashboard|INVESTOR.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/legal|getLegalDashboard|LEGAL.READ|—|DashboardEnvelope|
|GET|/api/v1/dashboards/platform|getPlatformDashboard|ADMIN.DATA|—|DashboardEnvelope|
|GET|/api/v1/me/widgets|getMyWidgetLibrary|Signed in|—|WidgetLibraryEnvelope|
|GET|/api/v1/analytics/investor/vehicles|listInvestorVehicles|INVESTOR.READ|—|InvestorVehiclesEnvelope|
|GET|/api/v1/analytics/investor/vehicles/{vehicleId}|getInvestorVehicle|INVESTOR.READ|—|InvestorVehicleEnvelope|
|GET|/api/v1/analytics/legal/obligations|listLegalObligations|LEGAL.READ|—|LegalRegisterEnvelope|
|GET|/api/v1/analytics/legal/obligations/{vehicleId}|getLegalVehicleObligations|LEGAL.READ|—|LegalVehicleEnvelope|

### Leasing Analytics

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/analytics/leasing/summary|getLeasingSummary|LEASING.READ|—|LeasingSummaryEnvelope|
|GET|/api/v1/analytics/leasing/pace|getLeasingPace|LEASING.READ|—|LeasingPaceEnvelope|
|GET|/api/v1/analytics/leasing/funnel|getLeasingFunnel|LEASING.READ|—|LeasingFunnelEnvelope|
|GET|/api/v1/analytics/leasing/stage-aging|getLeasingStageAging|LEASING.READ|—|StageAgingEnvelope|
|GET|/api/v1/analytics/leasing/cancellations|getLeaseCancellations|LEASING.READ|—|CancellationEnvelope|
|GET|/api/v1/analytics/leasing/rent-realization|getRentRealization|LEASING.READ|—|RentRealizationEnvelope|

### Occupancy Analytics

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/analytics/occupancy/summary|getOccupancySummary|PORTFOLIO.READ|—|OccupancySummaryEnvelope|
|GET|/api/v1/analytics/occupancy/trend|getOccupancyTrend|PORTFOLIO.READ|—|OccupancyTrendEnvelope|
|GET|/api/v1/analytics/occupancy/inventory-mix|getInventoryMix|PORTFOLIO.READ|—|InventoryMixEnvelope|
|GET|/api/v1/analytics/occupancy/inventory-regions|getInventoryRegions|PORTFOLIO.READ|—|InventoryRegionEnvelope|
|GET|/api/v1/analytics/occupancy/availability|getAvailability|PORTFOLIO.READ|—|AvailabilityEnvelope|

### Renewal Analytics

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/analytics/renewals/summary|getRenewalSummary|LEASING.READ|—|RenewalSummaryEnvelope|

### Financial Analytics

Phase 9 implements summary, profit-and-loss, variance-bridge, account-detail and receivables/aging, plus `GET /api/v1/dashboards/finance`. Optional query: `asOfDate`, `fromDate`, `toDate` (read as the months they fall in, capped at the last complete month; default year to date), and the scope filters. Every response carries a `basis` (period, currency, budget and forecast versions, period statuses, unmapped accounts, certification). Account detail is by ledger account code, not by transaction.

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/analytics/finance/summary|getFinancialSummary|FINANCE.READ|—|FinancialSummaryEnvelope|
|GET|/api/v1/analytics/finance/profit-and-loss|getProfitAndLoss|FINANCE.READ|—|ProfitAndLossEnvelope|
|GET|/api/v1/analytics/finance/variance-bridge|getVarianceBridge|FINANCE.READ|—|VarianceBridgeEnvelope|
|GET|/api/v1/analytics/finance/noi|getNoiAnalysis|FINANCE.READ|—|NoiEnvelope| (not built; stub)
|GET|/api/v1/analytics/finance/account-detail|getAccountDetail|FINANCE.READ|—|AccountDetailEnvelope|
|GET|/api/v1/analytics/finance/forecast|getFinancialForecast|FINANCE.READ|—|ForecastEnvelope| (not built; stub)
|GET|/api/v1/analytics/receivables/aging|getReceivablesAging|FINANCE.READ|—|ReceivablesEnvelope|
|GET|/api/v1/analytics/asset/investment|getAssetInvestment|FINANCE.READ|—|AssetInvestmentEnvelope|
|GET|/api/v1/analytics/finance/forecast-quality|getForecastQuality|FINANCE.READ|—|ForecastQualityEnvelope|
|GET|/api/v1/analytics/finance/cash-applications|getCashApplications|FINANCE.READ|—|CashFlowEnvelope| (not built; stub)

### Operations Analytics

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/analytics/expenses/summary|getExpenseSummary|FINANCE.READ|—|ExpenseSummaryEnvelope|
|GET|/api/v1/analytics/vendors/performance|getVendorPerformance|FINANCE.READ|—|VendorPerformanceEnvelope|
|GET|/api/v1/analytics/facilities/work-orders|getWorkOrders|OPERATIONS.READ|—|WorkOrderEnvelope|
|GET|/api/v1/analytics/facilities/turns|getUnitTurns|OPERATIONS.READ|—|TurnEnvelope|
|GET|/api/v1/analytics/facilities/maintenance-sla|getMaintenanceSla|OPERATIONS.READ|—|MaintenanceSlaEnvelope|

### Marketing Analytics

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/analytics/marketing/channels|getMarketingChannels|LEASING.READ|—|MarketingChannelEnvelope|

### Asset & Development

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/assets/{propertyId}/performance|getAssetPerformance|FINANCE.READ|—|AssetPerformanceEnvelope|
|GET|/api/v1/assets/{propertyId}/scenarios|listAssetScenarios|FINANCE.READ|—|ScenarioEnvelope|
|POST|/api/v1/assets/{propertyId}/scenarios|createAssetScenario|FINANCE.READ|ScenarioCreateRequest|ScenarioEnvelope|
|GET|/api/v1/development/projects|listDevelopmentProjects|PORTFOLIO.READ|—|ProjectPageEnvelope|
|GET|/api/v1/development/projects/{projectId}|getDevelopmentProject|PORTFOLIO.READ|—|ProjectEnvelope|

### Partnerships

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/partnerships|listPartnerships|PARTNER.READ|—|PartnershipPageEnvelope|
|GET|/api/v1/partnerships/{agreementId}/obligations|listPartnershipObligations|PARTNER.READ|—|ObligationEnvelope|

### Exceptions & Actions

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/exceptions|listExceptions|PORTFOLIO.READ|—|ExceptionPageEnvelope|
|POST|/api/v1/exceptions|createException|ACTIONS.WRITE|ExceptionCreateRequest|ExceptionEnvelope|
|GET|/api/v1/exceptions/{exceptionId}|getException|PORTFOLIO.READ|—|ExceptionEnvelope|
|PATCH|/api/v1/exceptions/{exceptionId}|updateException|ACTIONS.WRITE|ExceptionUpdateRequest|ExceptionEnvelope|
|GET|/api/v1/actions|listActions|PORTFOLIO.READ|—|ActionPageEnvelope|
|POST|/api/v1/actions|createAction|ACTIONS.WRITE|ActionCreateRequest|ActionEnvelope|
|GET|/api/v1/actions/{actionId}|getAction|PORTFOLIO.READ|—|ActionEnvelope|
|PATCH|/api/v1/actions/{actionId}|updateAction|ACTIONS.WRITE|ActionUpdateRequest|ActionEnvelope|
|GET|/api/v1/actions/{actionId}/comments|listActionComments|PORTFOLIO.READ||ActionCommentListEnvelope|
|GET|/api/v1/actions/summary?regionId=&propertyId=|getActionSummary|PORTFOLIO.READ|—|ActionCountsEnvelope|
|GET|/api/v1/actions/assignees?propertyId=|listActionAssignees|PORTFOLIO.READ||ActionAssigneeListEnvelope|
|POST|/api/v1/actions/{actionId}/comments|addActionComment|ACTIONS.WRITE|ActionCommentRequest|ActionCommentEnvelope|

### Saved Views & Reports

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/saved-views|listSavedViews|PORTFOLIO.READ|—|SavedViewPageEnvelope|
|POST|/api/v1/saved-views|createSavedView|PORTFOLIO.READ|SavedViewRequest|SavedViewEnvelope|
|GET|/api/v1/saved-views/{viewId}|getSavedView|PORTFOLIO.READ|—|SavedViewEnvelope|
|PATCH|/api/v1/saved-views/{viewId}|updateSavedView|PORTFOLIO.READ|SavedViewRequest|SavedViewEnvelope|
|DELETE|/api/v1/saved-views/{viewId}|deleteSavedView|PORTFOLIO.READ|—| no body|
|GET|/api/v1/reports|listReports|PORTFOLIO.READ|—|ReportPageEnvelope|
|POST|/api/v1/reports|createReport|REPORTS.EXPORT|ReportCreateRequest|ReportEnvelope|
|GET|/api/v1/reports/{reportId}|getReport|PORTFOLIO.READ|—|ReportEnvelope|
|PATCH|/api/v1/reports/{reportId}|updateReport|REPORTS.EXPORT|ReportUpdateRequest|ReportEnvelope|
|POST|/api/v1/reports/{reportId}/exports|createReportExport|REPORTS.EXPORT|ExportCreateRequest|ExportJobEnvelope|
|PUT|/api/v1/reports/{reportId}/schedule|saveReportSchedule|REPORTS.EXPORT|ReportScheduleRequest|ReportEnvelope|
|GET|/api/v1/jobs/{jobId}|getJob|REPORTS.EXPORT|—|ExportJobEnvelope|
|GET|/api/v1/jobs/{jobId}/download|downloadJob|REPORTS.EXPORT|—|ExportJobEnvelope|

### Notifications

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/notifications|listNotifications|Signed in (own only)|—|NotificationPageEnvelope|
|POST|/api/v1/notifications/{notificationId}/read|markNotificationRead|Signed in (own only)|—|NotificationEnvelope|

### AI Business Intelligence

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|POST|/api/v1/ai/ask|askBusinessIntelligence|PORTFOLIO.READ|AiAskRequest|AiAnswerEnvelope|

### Tools

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/tools|listTools|any signed-in user (list filtered by permission)|—|ToolListDataEnvelope|
|POST|/api/v1/tools/{code}/run|runTool|the tool's own|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/living/tools|listLivingTools|LIVING.USE|—|ToolListDataEnvelope|
|POST|/api/v1/living/tools/{code}/run|runLivingTool|LIVING.USE|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/living/household-member/tools|listHouseholdTools|HOUSEHOLD.USE|—|ToolListDataEnvelope|
|POST|/api/v1/living/household-member/tools/{code}/run|runHouseholdTool|HOUSEHOLD.USE|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/living/team/tools|listLivingTeamTools|any of LIVINGTEAM.USE, LIVINGDESK.USE, LIVINGASSIST.USE, LIVINGMANAGE.USE|—|ToolListDataEnvelope|
|POST|/api/v1/living/team/tools/{code}/run|runLivingTeamTool|any of LIVINGTEAM.USE, LIVINGDESK.USE, LIVINGASSIST.USE, LIVINGMANAGE.USE|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/family/tools|listFamilyTools|FAMILY.USE|—|ToolListDataEnvelope|
|POST|/api/v1/family/tools/{code}/run|runFamilyTool|FAMILY.USE|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/leasing/public/tools-calc|listLeasingVisitorTools|anonymous|—|ToolListDataEnvelope|
|POST|/api/v1/leasing/public/tools-calc/{code}/run|runLeasingVisitorTool|anonymous|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/leasing/me/tools|listLeasingMeTools|LEASING.USE|—|ToolListDataEnvelope|
|POST|/api/v1/leasing/me/tools/{code}/run|runLeasingMeTool|LEASING.USE|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/leasing/team/tools|listLeasingTeamTools|any of LEASINGTEAM.USE, LEASINGTEAM.LEADS, LEASINGTEAM.TOURS, LEASINGTEAM.MANAGE, LEASINGTEAM.MARKETING|—|ToolListDataEnvelope|
|POST|/api/v1/leasing/team/tools/{code}/run|runLeasingTeamTool|any of LEASINGTEAM.USE, LEASINGTEAM.LEADS, LEASINGTEAM.TOURS, LEASINGTEAM.MANAGE, LEASINGTEAM.MARKETING|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/crew/tools|listCrewTools|CREW.USE|—|ToolListDataEnvelope|
|POST|/api/v1/crew/tools/{code}/run|runCrewTool|CREW.USE|ToolRunRequest|ToolResultDataEnvelope|
|GET|/api/v1/connect/tools|listConnectTools|CONNECT.USE|—|ToolListDataEnvelope|
|POST|/api/v1/connect/tools/{code}/run|runConnectTool|CONNECT.USE|ToolRunRequest|ToolResultDataEnvelope|

The tool drawer's calculating tools (`pace-target`, `net-rent`, `funnel-back`, `whatif`, `compare`; finance: `noi-sense`, `dscr`, `value`, `variance-note`, `close-check`, `collect`, which need `FINANCE.READ`; operations and others: `backlog`, `turns`, `vendor-sheet`, `headroom`, `gate-check`, `visit`, `channel-shift`, which pick a vendor, project, property or channel through `choices`; registers and data: `deadlines` (any of the partnership, legal or project permission sets), `capital`, `blast`). A run takes the allow-listed filters, numbers for the tool's declared inputs inside their limits and, for `compare`, two to four property ids. An unknown tool or a property outside scope is 404; a missing permission 403; an input or filter outside the rules 400; `whatif` with no pace baseline 409. Nothing is written. The apps with no Insights workspace have the same two routes per audience (tool expansion TA0); a list holds only that audience's tools. Campus Living, its household and team, and Campus Family read through their own page services (the team and family lists hold only what the person's role or relationship gets, and another's tool is 404); Campus Leasing's visitor, prospect and team have `monthly-cost`. The answer holds figures (with a reason and no value where one cannot be worked out), an optional comparison or table, the working in sentences and the basis, and for some a one-line summary or a draft to edit; data status and warnings are in `meta`.

### Administration & Data Operations

|method|path|operationId|permission|request|response|
|---|---|---|---|---|---|
|GET|/api/v1/ops/data-health|getDataHealth|ADMIN.DATA|—|DataHealthEnvelope|
|GET|/api/v1/ops/request-metrics|getRequestMetrics|ADMIN.DATA|—|RequestMetricsEnvelope|
|GET|/api/v1/ops/dataset-refreshes|listDatasetRefreshes|ADMIN.DATA|—|DatasetRefreshPageEnvelope|
|GET|/api/v1/ops/data-quality-results|listDataQualityResults|ADMIN.DATA|—|DataQualityPageEnvelope|
|GET|/api/v1/ops/metric-definitions/{metricCode}/certification|getMetricCertification|ADMIN.DATA|—|MetricDefinitionEnvelope|

**Contract inventory:** 81 paths, 92 operations, 169 named component schemas. The complete YAML—not this summary table—is authoritative for exact optionality, formats, constraints and response schemas.

---

# 12. Request and response schema catalogue

The OpenAPI file defines the exact JSON Schema structures. This index groups the principal UX-facing model families. For field-level contracts, inspect the matching `components.schemas` section in the YAML or import it into Swagger UI / Scalar.

### Common envelopes and infrastructure

- `ApiEnvelope`
- `PagedEnvelope`
- `ResponseMeta`
- `DataFreshness`
- `ScopeContext`
- `PageInfo`
- `ProblemDetails`
- `HealthData`
- `HealthEnvelope`

### Identity, role and workspace

- `UserContext`
- `WorkspaceData`
- `WorkspaceEnvelope`
- `NavigationItem`
- `FilterContextData`
- `FilterContextEnvelope`
- `UserContextEnvelope`
- `UserPreferenceRequest`
- `DashboardLayoutRequest`

### Dashboard composition

- `DashboardData`
- `DashboardEnvelope`
- `Widget`
- `KpiCard`
- `MetricValue`
- `MetricFreshness`
- `ChartWidget`
- `ChartSeries`
- `ChartPoint`
- `DataTableWidget`

### Reference and portfolio

- `RegionListEnvelope`
- `MarketListEnvelope`
- `UniversityListEnvelope`
- `CampusListEnvelope`
- `PropertyListEnvelope`
- `PropertyDetailEnvelope`
- `InventoryEnvelope`
- `AcademicYearListEnvelope`
- `AcademicTermListEnvelope`
- `MetricDefinitionListEnvelope`
- `MetricDefinitionEnvelope`

### Leasing, occupancy and renewal

- `LeasingSummaryData`
- `LeasingSummaryEnvelope`
- `LeasingPaceData`
- `LeasingPaceEnvelope`
- `LeasingFunnelData`
- `LeasingFunnelEnvelope`
- `StageAgingData`
- `StageAgingEnvelope`
- `CancellationData`
- `CancellationEnvelope`
- `RentRealizationData`
- `RentRealizationEnvelope`
- `OccupancySummaryData`
- `OccupancySummaryEnvelope`
- `OccupancyTrendData`
- `OccupancyTrendEnvelope`
- `AvailabilityData`
- `AvailabilityEnvelope`
- `RenewalSummaryData`
- `RenewalSummaryEnvelope`

### Finance and operations

- `FinancialSummaryData`
- `FinancialSummaryEnvelope`
- `ProfitAndLossData`
- `ProfitAndLossEnvelope`
- `VarianceBridgeData`
- `VarianceBridgeEnvelope`
- `NoiAnalysisData`
- `NoiEnvelope`
- `AccountDetailData`
- `AccountDetailEnvelope`
- `ForecastData`
- `ForecastEnvelope`
- `ReceivablesData`
- `ReceivablesEnvelope`
- `CashFlowData`
- `CashFlowEnvelope`
- `ExpenseSummaryData`
- `ExpenseSummaryEnvelope`
- `VendorPerformanceData`
- `VendorPerformanceEnvelope`
- `WorkOrderData`
- `WorkOrderEnvelope`
- `TurnData`
- `TurnEnvelope`
- `MaintenanceSlaData`
- `MaintenanceSlaEnvelope`
- `MarketingChannelData`
- `MarketingChannelEnvelope`

### Asset, development and partnership

- `AssetPerformanceData`
- `AssetPerformanceEnvelope`
- `ScenarioData`
- `ScenarioEnvelope`
- `ProjectEnvelope`
- `PartnershipAgreementEnvelope`
- `ObligationEnvelope`

### Exceptions, actions, saved views, reports and jobs

- `ExceptionEnvelope`
- `ExceptionPageEnvelope`
- `ExceptionCreateRequest`
- `ActionEnvelope`
- `ActionPageEnvelope`
- `ActionCreateRequest`
- `ActionUpdateRequest`
- `ActionCommentRequest`
- `ActionCommentEnvelope`
- `SavedViewEnvelope`
- `SavedViewPageEnvelope`
- `SavedViewRequest`
- `ReportEnvelope`
- `ReportPageEnvelope`
- `ReportCreateRequest`
- `ReportUpdateRequest`
- `ReportScheduleRequest`
- `ExportCreateRequest`
- `ExportJobEnvelope`
- `NotificationEnvelope`
- `NotificationPageEnvelope`

### AI and administration

- `AiAskRequest`
- `AiAnswerEnvelope`
- `DataHealthData`
- `DataHealthEnvelope`
- `DatasetRefreshEnvelope`
- `DatasetRefreshPageEnvelope`
- `DataQualityEnvelope`
- `DataQualityPageEnvelope`

There are {len(schemas)} named component schemas in the current contract. Many are domain-specific response envelopes (for example `LeasingPaceEnvelope`) that wrap a domain `data` schema and shared `ResponseMeta`. The OpenAPI schema definition is the source of exact field types and required fields.

---

# 13. Frontend rapid-development integration pattern

## 13.1 Generate TypeScript types from OpenAPI

Recommended workflow:

1. Keep `CampusInsights_API_OpenAPI_3.1.yaml` under source control.
2. Add a CI validation job that parses the YAML and validates the OpenAPI 3.1 document.
3. Generate TypeScript types/client functions using `openapi-typescript` or an equivalent maintained generator.
4. Do not hand-maintain duplicate request/response interfaces where the API schema already exists.
5. Regenerate on every contract change and fail CI when generated types are out of date.

Suggested package scripts (illustrative):

```json
{
  "scripts": {
    "api:types": "openapi-typescript ../../docs/api/CampusInsights_API_OpenAPI_3.1.yaml -o src/api/generated/schema.d.ts",
    "api:check": "npm run api:types && git diff --exit-code -- src/api/generated/schema.d.ts"
  }
}
```

## 13.2 Suggested frontend API client layout

```text
src/
  api/
    generated/
      schema.d.ts
    httpClient.ts
    authProvider.ts
    queryKeys.ts
    endpoints/
      workspace.ts
      referenceData.ts
      dashboards.ts
      leasing.ts
      occupancy.ts
      finance.ts
      operations.ts
      actions.ts
      reports.ts
      ai.ts
  features/
    executive/
    leasing/
    regional/
    property/
    finance/
    asset/
    operations/
    marketing/
    facilities/
    development/
    partnerships/
    investor/
    administration/
  components/
    dashboard/
    kpi/
    charts/
    tables/
    filters/
    freshness/
    exceptions/
    actions/
```

## 13.3 Query caching and invalidation

Use TanStack Query (or equivalent) with keys that include endpoint, authorized user/session scope, filter context, academic term, date/comparison and data version. Clear all user-scoped cache on logout/account switch and refresh after role/scope changes. Never share cached responses between users unless the cache layer proves identical authorization scope and data version.

Suggested hooks:

- `useWorkspace()` → `/workspace`.
- `useFilterContext()` → `/filters/context`.
- `useLeasingDashboard(filters)` → `/dashboards/leasing`.
- `useLeasingPace(filters)` → `/analytics/leasing/pace`.
- `useOccupancySummary(filters)` → `/analytics/occupancy/summary`.
- `useFinancialSummary(filters)` → `/analytics/finance/summary`.
- `useActionQueue(filters)` → `/actions`.

## 13.4 Page rendering strategy

For each persona route:

1. Load workspace context and default role.
2. Load the composite dashboard endpoint using resolved filter values.
3. Render skeleton layout using stable widget keys.
4. Render each widget according to type and certification/freshness.
5. Lazy-load detail data only when a user opens a tab/panel/drill-down.
6. Preserve filters in URL query state using GUID refs and dates only.
7. Use route values and drill-down routes supplied by server, but do not trust them for access.
8. Show `ILLUSTRATIVE` banner persistently in the synthetic demo.

## 13.5 Responsive behavior

Dashboard composition is semantic, not tied to fixed desktop coordinates. `priority` and widget type support responsive reflow. Typical behavior:

- Desktop: multi-column KPI strip, charts side by side, dense sortable tables.
- Tablet: 2-column cards/charts, stacked tables or horizontally scrollable data grid.
- Phone: single-column priority KPI cards, short trend charts, prioritized exceptions/actions, compact filters and drill-down to detailed tables.

The API should not return a separate dataset per screen width. The client chooses presentation and may use `DashboardLayout` preferences to personalize arrangement.

---

# 14. C# implementation guidance

## 14.1 Project structure

Recommended solution modules:

```text
src/
  CampusInsights.Api/
  CampusInsights.Application/
  CampusInsights.Domain/
  CampusInsights.Infrastructure/
  CampusInsights.Semantics/
  CampusInsights.Worker/
  CampusInsights.SyntheticData/
```

Keep the initial deployment as a single API plus worker, but enforce module ownership. Controllers/endpoints should be thin and delegate to application handlers.

## 14.2 Internal entity versus public DTO

```csharp
public sealed class PropertyEntity
{
    public long PropertyKey { get; set; }       // SQL BIGINT; internal only
    public Guid PublicId { get; set; }         // public UUID
    public string PropertyCode { get; set; } = string.Empty;
    public string PropertyName { get; set; } = string.Empty;
    public long RegionKey { get; set; }        // SQL BIGINT FK; internal only
}

public sealed record PropertyDto(
    Guid PropertyId,
    string PropertyCode,
    string PropertyName,
    Guid RegionId);
```

Mapping must be explicit. Do not return EF entities or anonymous objects containing internal key fields. Repository method signatures can accept resolved internal `long` IDs; handlers receive public GUIDs and obtain access-scoped internal key mappings from a service.

## 14.3 Data access

- EF Core can manage transactional application tables such as actions, comments, report definitions, preferences and notifications.
- Dapper/ADO.NET or carefully tuned EF projections can serve warehouse analytics.
- Use parameterized SQL and approved query builders.
- `sem` views are a stable shared starting point, but complex queries may use parameterized stored procedures/query objects.
- Keep query filters scope-aware. Do not fetch broad data and filter it in C# after the fact.
- Use `AsNoTracking` for read-only EF projections.
- Return projections/DTOs, never tracked entities.
- Log SQL timing and query IDs, not full sensitive parameter values.

## 14.4 Validation and error handling

Use typed request models, server-side validation and consistent exception mapping. Invalid field constraints return 400 with `errors`; semantically incompatible filters return 422; stale/partial data can still return 200 plus warnings; concurrency returns 409; missing/inaccessible resource returns 404 or 403 depending disclosure policy.

## 14.5 Background jobs

Exports, scheduled report generation, data ingestion, metric refresh and longer forecast runs use durable job records. The HTTP request returns a public job GUID; the client polls or subscribes for job status. Worker execution re-checks permissions and data freshness. Retries must be bounded, logged and idempotent.

---

# 15. SQL endpoint mapping and current schema coverage

The local SQL bootstrap creates schemas `ref`, `stg`, `dw`, `sem`, `app`, `ops` and `audit`. It provides a coherent development baseline, not a full real-world source-system replacement.

| API area | Primary SQL tables / views |
|---|---|
| Workspace / role / scope | `app.AppUser`, `app.Role`, `app.Permission`, `app.UserRole`, `app.RolePermission`, `app.UserScopeGrant`, `app.UserPreference`, `app.DashboardLayout` |
| Reference / property | `dw.DimRegion`, `dw.DimMarket`, `dw.DimUniversity`, `dw.DimCampus`, `dw.DimProperty`, `dw.BridgePropertyCampus`, `dw.BridgePropertyOwnership`, `dw.BridgePropertyManagement` |
| Inventory | `dw.DimBuilding`, `dw.DimFloorPlan`, `dw.DimUnit`, `dw.DimRoom`, `dw.DimBed` |
| Calendar | `dw.DimDate`, `dw.DimAcademicYear`, `dw.DimAcademicTerm` |
| Leasing | `dw.FactProspect`, `dw.FactLeadEvent`, `dw.FactApplication`, `dw.FactApplicationStageEvent`, `dw.FactLeaseAgreement`, `dw.BridgeLeaseSpaceAllocation`, `dw.FactLeaseEvent`, `dw.FactLeaseChargeSchedule`, `dw.FactLeasingPaceSnapshot`, `dw.FactRenewalEvent` |
| Occupancy / readiness | `dw.FactPropertyOperatingSnapshot`, `dw.FactUnitTurn`, `dw.FactWorkOrder`, `dw.FactWorkOrderEvent` |
| Finance | `dw.DimAccount`, `dw.FactFinancialTransaction`, `dw.FactBudgetLine`, `dw.FactForecastLine`, `dw.FactReceivableSnapshot`, `dw.FactCashApplication` |
| Marketing | `dw.DimLeadSource`, `dw.FactMarketingSpend`, lead/application facts |
| Asset / development | `dw.DimOwnershipVehicle`, `dw.DimLegalEntity`, `dw.DimProject`, `dw.FactProjectMilestone`, `dw.FactCapitalProjectCost`, `dw.DimScenario` |
| Partnerships | `dw.FactPartnershipAgreement`, `dw.FactPartnershipObligation` |
| Actions / reports | `app.Exception`, `app.ActionItem`, `app.ActionComment`, `app.SavedView`, `app.ReportDefinition`, `app.ReportSchedule`, `app.ExportJob`, `app.AppNotification` |
| Pipeline/data quality | `stg.IngestionBatch`, `stg.InboundRecord`, `stg.RejectRecord`, `ops.PipelineRun`, `ops.DatasetRefresh`, `ops.DataQualityRule`, `ops.DataQualityResult`, `ops.MetricDefinition` |
| Audit | `audit.AuditEvent` |

## 15.1 Coverage gaps to close before production

The synthetic database intentionally prioritizes the first vertical slice and core demonstrator. Some long-term API routes require schema expansion or real source integrations before they can be production-grade:

- Vendor purchase orders, invoices, contract line items and vendor parent hierarchy.
- Detailed source-native inventory status event ledger and richer availability/hold history.
- Resident/lease receivable detail if a future approved use case truly requires it (not needed for aggregate aging demo).
- Explicit cash receipt header + allocations + reversal semantics if required beyond the synthetic `FactCashApplication` fact.
- Ownership fund/investor commitments and distributions are built as synthetic snapshots (`dw.FactOwnershipCommitment`, `dw.FactOwnershipDistribution`, Phase 12 part 4); equity contribution transactions and partner reporting package approval history are not.
- Legal obligation register metadata is built (`dw.FactLegalObligation`: dates, owners, statuses; Phase 12 part 4). The contract repository and obligation evidence attachments are not, by design: the register holds no document content.
- Utility meter reads, tariffs, estimated read flags and weather normalization.
- Detailed staffing capacity and payroll inputs; avoid personal HR records unless approved.
- Report approval history, distribution recipient registry and external portal entitlements.

These are planned extensions, not reasons to block the initial leasing/occupancy vertical slice.

---

# 16. Testing and release gates

## 16.1 OpenAPI contract tests

- YAML parses and validates as OpenAPI 3.1 in CI.
- Every `operationId` is unique.
- Every route parameter is declared and matches the path placeholder.
- Every `$ref` resolves.
- Every resource path ID is `format: uuid`.
- No public request/response schema contains numeric surrogate identifiers.
- Every protected endpoint declares bearer security and required permission metadata.
- Liveness/readiness probes are explicitly unauthenticated and reveal no secrets.
- All success bodies conform to declared response envelopes.
- All error responses conform to `ProblemDetails`.

## 16.2 API/SQL integration tests

- Seeded property count is 16, bed count is 11,000 and regions reconcile.
- Leasing pace API equals SQL semantic result for same scope/as-of/term.
- Occupancy summary follows ratio-of-sums and never treats future lease as physical occupancy.
- Portfolio P&L reconciles to transaction facts and approved account mapping.
- NOI bridge nets concessions correctly per illustrative management basis.
- Cash application reversal types reduce net applied amount.
- Work-order count counts distinct work orders, not event rows.
- API filters cannot expand beyond authorized scope.
- Out-of-scope public GUIDs return the configured concealment behavior.
- Action and saved-view ownership/assignment rules are enforced.
- Export generation and download re-check permissions.
- Stale/partial data produces the correct metadata and UX state.

## 16.3 User-experience tests

- Dashboard first render uses one composite request plus reference/workspace context.
- Filters persist in the URL using GUIDs/dates/codes only.
- Mobile first-screen shows key actions without requiring wide tables.
- Empty values are not shown as zero unless the API returned an actual zero.
- Charts contain accessible titles, labels, units and tabular fallback.
- Every KPI card has metric definition, comparison basis and freshness access.
- Drill-down routes preserve selected scope and period.
- Logout/account switch clears sensitive client cache.
- Network loss shows a clear reconnect state; stale private data is not retained beyond policy.

---

# 17. Build sequence for the API

Recommended implementation order, aligned to the SQL bootstrap and engineering backlog:

1. **API foundation:** host, health probes, OpenAPI, ProblemDetails, correlation, JWT validation and CORS.
2. **Identity/workspace:** `/me`, `/workspace`, `/navigation`, `/filters/context`, user preferences and layouts.
3. **Reference APIs:** property, region, campus, academic year/term and metric definitions.
4. **First analytics services:** leasing summary/pace, occupancy summary/trend, property directory.
5. **First dashboard composite:** leasing or regional dashboard using shared semantic services.
6. **Drill-down endpoints:** funnel, stage aging, cancellations, availability and renewals.
7. **Finance APIs:** summary, P&L, variance bridge, NOI and forecast.
8. **Actions/exceptions:** action queue, assignment, comments, audit.
9. **Reporting/export jobs:** saved views, reports, async jobs and downloads.
10. **Extended domains:** facilities, marketing, vendor, asset, development, partnership and investor APIs.
11. **AI orchestration:** add only after deterministic services, permissions, freshness and usage controls are tested.
12. **UX hardening:** response-time tuning, paging, caching, stale/error states, responsive E2E and accessibility.

## 17.1 First API vertical slice

The first slice is complete when:

- A test user signs in through OIDC and receives a valid API access token.
- `GET /me` and `GET /workspace` return the expected persona and GUID-only references.
- `GET /filters/context` returns authorized property/term options.
- `GET /dashboards/leasing` or `/dashboards/regional` returns KPI cards + chart + property ranking + freshness.
- `GET /analytics/leasing/pace` supports the dashboard chart drill-down.
- A property details link resolves using GUID and checks scope.
- SQL results reconcile to deterministic test fixtures.
- The same request with a user lacking property scope is denied/concealed.
- Response bodies, route values, exports and JWT claims contain no internal numeric database keys.
- A responsive React page displays loading/current/illustrative/stale/empty/error states correctly.

---

# 18. Swagger / OpenAPI usage

## 18.1 Import into tooling

Use `CampusInsights_API_OpenAPI_3.1.yaml` as the contract file.

- **ASP.NET Core Swagger UI:** expose generated OpenAPI from the API once endpoint DTOs are implemented; keep the committed YAML as the reviewed external contract.
- **Scalar:** import the file into a local Scalar API Reference instance for interactive browsing.
- **Postman / Insomnia:** import OpenAPI 3.1 to generate request collections, then configure local environment and bearer token.
- **TypeScript:** use `openapi-typescript` or generated client tooling to create strongly typed frontend contracts.
- **CI:** run OpenAPI parser and schema validation, uniqueness checks and a contract diff on each pull request.

The local server URL shown in the document is a suggested development profile; update it to the actual launch URL. The YAML does not contain a live authenticated endpoint and is a contract, not a running service.

## 18.2 OpenAPI tooling validation status

The YAML has been parsed and structurally inspected: all `$ref` references resolve; route parameters align with declared placeholders; operation IDs are unique; and public entity ID properties use UUID format. A full OpenAPI schema validator / code-generation compile test should be added to the local CI pipeline before implementation is considered contract-complete.

---

# 19. Implementation decisions that must be reviewed before production

1. Identity provider and exact issuer/audience/scope/claim mapping.
2. User provisioning lifecycle and authoritative employee identity source.
3. Actual role, scope and separation-of-duties model.
4. Whether external investor/partner users are in the same identity tenant or separate tenant.
5. Approved financial and NOI definitions/account mapping.
6. Academic calendar authority and term matching rules.
7. Source refresh frequency and stale thresholds per dataset.
8. Which metrics can be certified and by which business steward.
9. Export approval, recipient and retention rules.
10. Data classification, privacy, retention and legal hold.
11. Whether BFF/cookie pattern is required instead of direct SPA token handling.
12. Hosting/network, key vault, database availability and disaster-recovery objectives.
13. Licensed source/market data rights.
14. AI provider, data retention/training policy, region, token budget and model monitoring.
15. Production data volumes and performance SLAs.

Until these are validated, use synthetic data, demo identities and read-only analytics.

---

# 20. Document control

| Attribute | Value |
|---|---|
| Document ID | CAI-API-001 |
| Version | 1.0 |
| Status | Proposed API implementation baseline |
| OpenAPI | `CampusInsights_API_OpenAPI_3.1.yaml` |
| SQL database | `CampusInsights` |
| API route version | `/api/v1` |
| Authentication | In-API sign-in issuing JWT bearer access tokens (ADR-003) |
| Internal identifiers | SQL BIGINT PK/FK only |
| Public identifiers | GUID / UUID |
| Primary UX objective | Composite page responses + reusable drill-down APIs |
| Data context | Synthetic Campus Insights demonstration portfolio only |
| Next implementation artifact | C# API project and generated client/contract tests |

---

## Appendix A — Route count by tag

|tag|operations|
|---|---|
|System|2|
|Identity & Workspace|8|
|Reference Data|11|
|Dashboards|12|
|Leasing Analytics|6|
|Occupancy Analytics|3|
|Renewal Analytics|1|
|Financial Analytics|8|
|Operations Analytics|5|
|Marketing Analytics|1|
|Asset & Development|5|
|Partnerships|2|
|Exceptions & Actions|8|
|Saved Views & Reports|13|
|Notifications|2|
|AI Business Intelligence|1|
|Administration & Data Operations|4|

## Appendix B — Complete named schema count

- `DataFreshness`
- `ScopeContext`
- `ResponseMeta`
- `ApiEnvelope`
- `PageInfo`
- `PagedEnvelope`
- `ProblemDetails`
- `MetricFreshness`
- `MetricValue`
- `KpiCard`
- `ChartPoint`
- `ChartSeries`
- `ChartWidget`
- `TableColumn`
- `DataTableWidget`
- `Widget`
- `DashboardData`
- `RoleSummary`
- `ScopeGrantSummary`
- `UserContext`
- `NavigationItem`
- `WorkspaceData`
- `FilterContextData`
- `Region`
- `Market`
- `University`
- `Campus`
- `PropertySummary`
- `PropertyDetail`
- `InventorySummary`
- `AcademicYear`
- `AcademicTerm`
- `MetricDefinition`
- `PropertyRankingRow`
- `ExceptionSummary`
- `ActionSummary`
- `QuickAction`
- `LeasingSummaryData`
- `PacePoint`
- `LeasingPaceData`
- `FunnelStage`
- `LeasingFunnelData`
- `StageAgingRow`
- `StageAgingData`
- `CancellationData`
- `RentRealizationData`
- `OccupancySummaryData`
- `OccupancyTrendPoint`
- `OccupancyTrendData`
- `AvailabilityRow`
- `AvailabilityData`
- `RenewalSummaryData`
- `FinancialSummaryData`
- `PnlLine`
- `ProfitAndLossData`
- `VarianceContributor`
- `VarianceBridgeData`
- `NoiAnalysisData`
- `AccountDetailRow`
- `AccountDetailData`
- `ForecastData`
- `ReceivablesData`
- `CashFlowData`
- `ExpenseSummaryData`
- `VendorPerformanceData`
- `WorkOrderRow`
- `WorkOrderData`
- `UnitTurnRow`
- `TurnData`
- `MaintenanceSlaData`
- `MarketingChannelData`
- `AssetPerformanceData`
- `ScenarioData`
- `DevelopmentProject`
- `PartnershipAgreement`
- `PartnershipObligation`
- `ActionItem`
- `ActionComment`
- `ExceptionDetail`
- `SavedView`
- `ReportDefinition`
- `ExportJob`
- `Notification`
- `DataHealthData`
- `DatasetRefresh`
- `DataQualityResult`
- `AiSourceReference`
- `AiAnswer`
- `ActionCreateRequest`
- `ActionUpdateRequest`
- `ActionCommentRequest`
- `ExceptionCreateRequest`
- `SavedViewRequest`
- `ReportCreateRequest`
- `ReportUpdateRequest`
- `ExportCreateRequest`
- `ScenarioCreateRequest`
- `AiAskRequest`
- `UserPreferenceRequest`
- `DashboardLayoutRequest`
- `ReportScheduleRequest`
- `UserContextEnvelope`
- `WorkspaceEnvelope`
- `FilterContextEnvelope`
- `RegionListEnvelope`
- `MarketListEnvelope`
- `UniversityListEnvelope`
- `CampusListEnvelope`
- `PropertyListEnvelope`
- `PropertyDetailEnvelope`
- `InventoryEnvelope`
- `AcademicYearListEnvelope`
- `AcademicTermListEnvelope`
- `MetricDefinitionListEnvelope`
- `MetricDefinitionEnvelope`
- `DashboardEnvelope`
- `LeasingSummaryEnvelope`
- `LeasingPaceEnvelope`
- `LeasingFunnelEnvelope`
- `StageAgingEnvelope`
- `CancellationEnvelope`
- `RentRealizationEnvelope`
- `OccupancySummaryEnvelope`
- `OccupancyTrendEnvelope`
- `AvailabilityEnvelope`
- `RenewalSummaryEnvelope`
- `FinancialSummaryEnvelope`
- `ProfitAndLossEnvelope`
- `VarianceBridgeEnvelope`
- `NoiEnvelope`
- `AccountDetailEnvelope`
- `ForecastEnvelope`
- `ReceivablesEnvelope`
- `CashFlowEnvelope`
- `ExpenseSummaryEnvelope`
- `VendorPerformanceEnvelope`
- `WorkOrderEnvelope`
- `TurnEnvelope`
- `MaintenanceSlaEnvelope`
- `MarketingChannelEnvelope`
- `AssetPerformanceEnvelope`
- `ScenarioEnvelope`
- `ProjectEnvelope`
- `PartnershipAgreementEnvelope`
- `ObligationEnvelope`
- `ExceptionEnvelope`
- `ActionEnvelope`
- `ActionCommentEnvelope`
- `SavedViewEnvelope`
- `ReportEnvelope`
- `ExportJobEnvelope`
- `NotificationEnvelope`
- `DataHealthEnvelope`
- `DatasetRefreshEnvelope`
- `DataQualityEnvelope`
- `AiAnswerEnvelope`
- `PropertyPageEnvelope`
- `ActionPageEnvelope`
- `ExceptionPageEnvelope`
- `NotificationPageEnvelope`
- `WorkOrderPageEnvelope`
- `ProjectPageEnvelope`
- `SavedViewPageEnvelope`
- `ReportPageEnvelope`
- `DatasetRefreshPageEnvelope`
- `DataQualityPageEnvelope`
- `PartnershipPageEnvelope`
- `HealthData`
- `HealthEnvelope`
## Forecasting (Phase 13)

| Operation | Route | Permission |
|---|---|---|
| getLeasingPaceForecast | `GET /api/v1/forecasts/baselines/leasing-pace` | `PORTFOLIO.READ`, `LEASING.READ` |
| getOccupancyForecast | `GET /api/v1/forecasts/baselines/occupancy` | `PORTFOLIO.READ` |
| listForecastVersions, getForecastVersion | `GET /api/v1/forecasts/versions[/{versionId}]` | `PORTFOLIO.READ`; only versions whose every property is in the caller's scope |
| createForecastVersion | `POST /api/v1/forecasts/versions` | plus `FORECAST.MANAGE`; stores a DRAFT |
| reviewForecastVersion, publishForecastVersion | `POST .../{versionId}/review`, `.../publish` | `FORECAST.PUBLISH`; never the author (403) |
| discardForecastVersion | `POST .../{versionId}/discard` | author only, before publication |

A baseline is labelled `BASELINE` and carries its method text, range and backtest. A published version is immutable (also enforced by a SQL trigger) and supersedes the earlier published version of the same model, subject and scope.

| Operation | Route | Permission |
|---|---|---|
| evaluateScenario | `POST /api/v1/forecasts/scenarios/evaluate` | `PORTFOLIO.READ`, `LEASING.READ`, `FORECAST.MANAGE`; HYPOTHETICAL, not stored |
| createScenario, listScenarios, getScenario, deleteScenario | `/api/v1/forecasts/scenarios[/{scenarioId}]` | same; owner only; a saved scenario keeps inputs, and opening it recomputes under the caller's current scope |
| getForecastAccuracy | `GET /api/v1/forecasts/accuracy` | `PORTFOLIO.READ`; published versions scored against actuals (FCT-003) |

### Governed assistant (Phase 14a)

| Operation | Route | Permission |
|---|---|---|
| askBusinessIntelligence | `POST /api/v1/ai/ask` | `PORTFOLIO.READ`, `AI.USE`; one question, one answer, nothing stored but a usage row |
| getAiCatalogue | `GET /api/v1/ai/catalogue` | `AI.USE`; use cases, approved tools, limits, prohibitions, and which mode is answering |
| getAiUsage | `GET /api/v1/ops/ai-usage` | `ADMIN.DATA`; today's totals, no per-person detail, no question text |
| getWinstonPages | `GET /api/v1/winston/pages` | any signed-in person; the pages their permissions allow, with help, starters, prepared steps, role jobs and `canAsk`, and `destinations` (pages and sections they may be sent to, with a server-built route) |
| getWinstonBriefing | `GET /api/v1/winston/briefing?personaCode=` | Signed in; own exceptions and actions only with `PORTFOLIO.READ`, plus scorecard, approval, data, access, obligation, project, work-order and ownership signals the person's permissions and grants allow. At most 12 items |
| getWinstonStarters | `GET /api/v1/winston/starters?pageCode=&propertyId=&personaCode=` | any signed-in person; the page must be one they may use (422 otherwise). At most three questions built by rules over their own briefing, each with the rule that raised it; an exception question carries its property's public id; empty when no rule fires |
| previewWinstonProposal | `POST /api/v1/winston/proposals/preview` | any signed-in person; each kind checks its own permission; writes nothing. `TABLE_VIEW` (effect `DISPLAY`) takes `params.view`: the table's own column keys, a sort, filters of the kind each column allows, rows 0, 10 or 25, columns to hide or show and an optional name; it needs no permission and only describes a screen arrangement |
| countWinstonProposalOutcome | `POST /api/v1/winston/proposals/outcome` | any signed-in person; adds to a daily count, no content or person |
| getWinstonUse | `GET /api/v1/ops/winston-use` | `ADMIN.DATA`; counts by kind and an untuned time estimate |

The answer carries `segments` (each labelled `FACT_SUMMARY`, `INTERPRETATION` or `SUGGESTED_ACTION`), `scopeLabel`, `asOfDate`, `dataStatus`, `sources` (the view that supports each claim) and `mode` (`MODEL` or `OFFLINE`). A suggestion or interpretation sets `requiresHumanReview`. Over budget returns 429 with a plain message and the dashboards keep working; a model failure or refusal falls back to the offline assistant over the same tools and says so in `notice`.

### Data operations (Phase 15a)

All need `ADMIN.DATA`.

| Operation | Route | Notes |
|---|---|---|
| getDataHealth | `GET /api/v1/ops/data-health` | worst status, datasets with guidance, quality failures, latest run |
| listDatasetRefreshes | `GET /api/v1/ops/dataset-refreshes?status=` | one row per dataset |
| listPipelineRuns | `GET /api/v1/ops/pipeline-runs?limit=` | newest first, default 25, at most 100 |
| listDataQualityResults | `GET /api/v1/ops/data-quality-results?status=` | latest result per active rule |
| getMetricCertification | `GET /api/v1/ops/metric-definitions/{metricCode}/certification` | recorded certification against the code registry; 404 for an unknown code |
| simulateDatasetFailure | `POST /api/v1/ops/dataset-refreshes/{datasetCode}/simulate-failure` | body `{scenario: STALE\|PARTIAL\|FAILED}`; 409 unless the dataset is CURRENT; audited |
| recoverDataset | `POST /api/v1/ops/dataset-refreshes/{datasetCode}/recover` | 409 when already CURRENT; audited |

The two writes exist for the SCN-010 demonstration on synthetic data. They record a pipeline run and quality results and set the dataset status, so every dashboard reading that dataset shows the same STALE, PARTIAL or UNAVAILABLE label through the existing freshness path. `datasetCode` is a code such as `LEASING`, never an internal key.

### Requirements close-out (Phase 16)

Permissions and scope are in the OpenAPI file (`x-required-permissions`). Writes are audited; a record outside the caller's scope is a 404.

| Area | Routes | Notes |
|---|---|---|
| Report delivery (REP-004) | `GET\|POST /reports/{id}/recipients`, `GET /reports/{id}/deliveries`, `GET /report-recipients/candidates\|pending`, `POST /report-recipients/{id}/approve`, `DELETE /report-recipients/{id}` | owner asks, an `ADMIN.ACCESS` holder who is neither owner nor recipient approves; deliveries show QUEUED, DELIVERED or FAILED |
| Meeting packs (REP-007) | `GET\|POST /meeting-packs`, `PUT /meeting-packs/{id}`, `POST /meeting-packs/{id}/held`, `PUT /meeting-packs/{id}/covered` | agenda items open allow-listed in-app views; recording a meeting rolls the next date; `covered` saves today’s ticked positions |
| Report follow-up (REP-008) | `POST /actions` with `reportId` | the report must be the caller's own or approved and shared with them |
| Partner packs, issues, commitments (P3-003..007) | `GET\|POST /partnerships/{id}/packs`, `POST .../packs/{packId}/approve`, `GET\|POST .../issues`, `POST .../issues/{issueId}/resolve`, `GET .../commitments` | `PARTNER.READ` plus the agreement grant; approving a pack also needs `REPORTS.APPROVE` and someone other than the generator |
| Project comparison and stage gates (DEV-005..007) | `GET /development/comparison`, `GET\|POST /development/projects/{id}/gates`, `POST .../gates/{gateId}/evidence\|approve\|reject` | project grant required; gates in order; evidence is a reference code, never a link |
| Collections forecast (REV-005) | `GET /analytics/finance/collections-forecast?horizon=` | `FINANCE.READ`; no forecast without three months of cash |

Earlier close-out parts (exception rules, governance, access delegation and review, property structure, annotations and search) are in the OpenAPI file under their own tags.

### Expansion batch 3: reviews

| Method and route | Permission | Notes |
|---|---|---|
| `GET /reviews` | signed in | The reviews the caller may open. |
| `GET /reviews/{reviewCode}?propertyId=` | the review's own | `contracts`, `capital`: `FINANCE.READ`; `utilities`, `people`: `OPERATIONS.READ`; `market`: `PORTFOLIO.READ`; `experience`: `LEASING.READ`; `close`: `PLAN.WORK`; `risk`: `RISK.READ`. |
| `POST /reviews/{reviewCode}/actions/{actionCode}` | the action's own | Accepted only if the caller's page offers it for that row; returns the refreshed page. 409 when it is no longer offered. Decisions need a second person. |
| `GET /reviews/{reviewCode}/workbook?propertyId=` | `REPORTS.EXPORT` and the review's own | The page as one Excel file. |
| `POST /reviews/{reviewCode}/actions/{actionCode}/bulk` | the action's own | One action on up to 60 rows, each checked and audited on its own, with a result per row. 409 for an approval or any second-person action. |
| `GET /reviews/{reviewCode}/rows/{rowRef}/detail?propertyId=` | the review's own | The records about a listed row, with stages, line items, evidence reference codes and history. |
| `POST /reviews/{reviewCode}/records/{recordId}/lines`, `DELETE .../lines/{lineId}` | a permission that works that kind | Line items of a live record. At most 50. |
| `POST /reviews/{reviewCode}/records/{recordId}/evidence` | a permission that works that kind | A title and a reference code (never a file or a link). At most 20. |
| `GET /actions/calendar` | `PORTFOLIO.READ` | Your open action due dates as an `.ics` file. |

### Expansion batch 1: shared actions, pricing, collections, turns

Request and response shapes are in the OpenAPI file. Every write returns the refreshed record or page. Records are scoped to the reader's properties; a second person decides rate changes and write-offs.

| Routes | Permission |
| --- | --- |
| `GET /actions/{actionId}/collaboration`; `PUT .../kind`; `POST .../participants`, `.../checklist`, `.../escalate`, `.../mentions`; `PATCH .../checklist/{itemId}`; `DELETE .../participants/{userId}` | reading actions; writing them |
| `GET /shares/recipients?route=`, `POST /shares`, `GET /approvals` | any signed-in person; the lists hold only what they may reach or decide. A sent link is an allow-listed path plus `propertyId`, `regionId`, `academicYearId`, `termType` only; with `route`, each person says whether they can see it (`canSee`, a warning, not a block) |
| `GET /pricing/floor-plans?propertyId=`; `POST /pricing/rate-changes`, `.../{id}/decide`, `.../{id}/withdraw`; `POST /pricing/concessions`, `.../{id}/end` | `LEASING.READ`, plus `PRICING.PROPOSE` or `PRICING.APPROVE` to change |
| `GET /collections?propertyId=`; `PUT /collections/accounts/{id}/case`; `POST .../write-offs`; `POST /collections/write-offs/{id}/decide` | `COLLECTIONS.WORK`; deciding also `COLLECTIONS.APPROVE` |
| `GET /turns/board?propertyId=`, `GET /maintenance?propertyId=`; turn, triage and preventive writes | `OPERATIONS.READ`; writing also `TURNS.WORK` |

### Expansion batch 2: follow-through, snapshots, sell-out and the demonstration date

| Routes | Permission |
| --- | --- |
| `GET /actions/{actionId}/follow-through`, `GET /actions/team-queue`, `POST /actions/requests/{id}/answer` | `PORTFOLIO.READ` |
| `PUT /actions/{actionId}/measure`, `.../team`; `POST .../handoffs`, `.../requests`, `.../claim`; `POST /actions/handoffs/{id}/decide` | `ACTIONS.WRITE` |
| `GET /snapshots`, `GET /snapshots/{id}`, `POST /snapshots`, `.../{id}/discard` | `REPORTS.EXPORT` plus the frozen page's own permission |
| `POST /snapshots/{id}/approve` | also `REPORTS.APPROVE`; never the person who kept it |
| `GET /dashboards/pricing`, `/dashboards/collections`, `/dashboards/turns` | the page's own permission |
| `GET /demo/date` | any signed-in person |
| `PUT /demo/date` | `ADMIN.DATA`; 1 December 2026 to 30 September 2027, or empty for the real date |

The demonstration date replaces "today" for business dates only. Sign-in, access expiry, audit and notification times always use the real clock.

### Campus Living (CL2)

| Routes | Permission |
| --- | --- |
| `GET /living/me`, `POST /living/me/phase-seen` | `LIVING.USE` (residents only) |
| `POST /living/demo/next-phase` | `LIVING.USE`; 404 unless `Living:DemoControls`; demonstration residents only; audited |
| `GET /living/my-data` | `LIVING.USE`; a CSV of the resident's own record, no codes or identifiers; `no-store`; audited with the row count |

A resident token reaches only `LIVING.*` endpoints, and no other token reaches them. No route takes a resident identifier: the record is resolved from the token. `POST /auth/login` returns `user.accessDomain`.

### Campus Living touchpoints (CL4)

All `LIVING.USE`. The only identifier is a touchpoint's public id (`{touchpointId:guid}`), resolved against the signed-in resident's own items: another resident's id answers 404, exactly as an unknown one does.

| Route | What it does |
| --- | --- |
| `GET /living/touchpoints?kind=&view=` | The resident's touchpoints (`view`: all, needs-you, open, done), what waits on them first and soonest due first. Each item carries `allowed`, the actions the lifecycle permits now. `counts` ignore the filter. 400 for an unknown kind or view |
| `GET /living/touchpoints/summary` | Needs-you and unopened counts and the three soonest (the bell and Home) |
| `GET /living/touchpoints/{touchpointId}` | One item with its events and, for an acknowledgement, the exact wording and version it was sent with |
| `POST /living/touchpoints/{touchpointId}/respond` | One action: SEE, ACKNOWLEDGE, DISPUTE, COMPLETE, DECLINE, EXTEND, ANSWER, SKIP or DISMISS. Writes an event row and an audit event (`LIVING_TOUCHPOINT_<ACTION>`, no free text) |
| `GET`, `PUT /living/notification-preferences` | Choices per category (URGENT, SERVICE, ACTION, COMMUNITY, PROMOTION) and channel (IN_APP, PUSH, SMS, EMAIL) and quiet hours in minutes after midnight. Locked settings are forced on |
| `GET /living/delivery-log` | What would have been sent under the current choices (SENT, HELD_QUIET_HOURS, MUTED, CAPPED). Nothing is sent anywhere |

Respond rules (`Domain/TouchpointLifecycle.cs`): opening (SEE) only marks an item seen; ACKNOWLEDGE needs `confirmed: true` (400 without) and the `ackVersion` that was shown (409 when the wording has changed); DISPUTE and DECLINE need a reason of 3 to 500 characters, and a dispute keeps the item open; EXTEND is given once, for 7 days, to an item with a due date; ANSWER needs a rating from 1 to 5. Any action the lifecycle does not allow now is 409. Silence is never agreement: a template's silence outcome is a reminder, an escalation or expiry (EXPIRED). The catalogue is `Domain/TouchpointCatalog.cs` and the acknowledgement wording `Domain/AckCatalog.cs` (versioned, never edited). Discipline (`Domain/NotificationRules.cs`): urgent cannot be muted and ignores quiet hours; in-app is always on except for offers; offers are off by default and capped at one a week; community at three a week on outward channels; quiet hours default 22:00 to 07:00.

### Expansion R8: working together and the export studio

Shapes are in the OpenAPI file. Everything is built under the caller's own access.

| Routes | Permission | Notes |
| --- | --- | --- |
| `GET /annotations/{id}/thread`; `POST .../replies`; `PUT .../resolved` | any signed-in person who can see the note | A mention notifies only someone who can see it. |
| `GET /threads`; `POST /threads/messages`; `PUT`, `DELETE /threads/messages/{id}`; `PUT`, `DELETE .../reactions/{code}`; `PUT /threads/stands`; `PUT /threads/read` | `PORTFOLIO.READ`, and sight of the record | Internal conversations (collaboration C2b). Action comments, note replies and finding comments are the same messages. |
| `GET`, `PUT /saved-views/{id}/shares` | `PORTFOLIO.READ`, owner only | Named people or roles. |
| `GET`, `POST /page-collections`; `POST`, `DELETE .../items`; `DELETE /page-collections/{id}` | any signed-in person; writes by the owner | In-app links only, never data. |
| `GET`, `POST /decisions` | `PORTFOLIO.READ` | A decision with a property is seen by everyone with that property. |
| `GET /meeting-packs/{id}/minutes?date=` | `PORTFOLIO.READ` | Plain text. |
| `GET`, `POST /follows`; `DELETE /follows/{id}` | `PORTFOLIO.READ` | Checked by the hourly job; in-app notices only. |
| `GET /me/since?sinceUtc=` | `PORTFOLIO.READ` | The client keeps the last visit time on the device. |
| `GET /exports/actions` | `REPORTS.EXPORT`, `PORTFOLIO.READ` | CSV or XLSX, filtered by property, initiative code or yourself. |
| `GET /calendar/dates` | any signed-in person | `.ics` of the dates you may see. |
| `GET /reports/builder/catalogue`, `/reports/builder` | `PORTFOLIO.READ` | Each measure also needs its own permission. |
| `GET /exports/builder` | `REPORTS.EXPORT`, `PORTFOLIO.READ` | CSV or XLSX. |

A built report can be saved with `POST /reports` (definition `{"dashboard":"builder","widget":"table","filters":{"measures","groupBy","compare"}}`), and is then run, scheduled and delivered like any other report.

A saved DataScope table is a report too: definition `{"dashboard":"datascope","widget":"analysis","filters":{"analysisId"}}`, needing `DATASCOPE.USE` as well as `REPORTS.EXPORT`. Each run and download reads the analysis as it stands, under the access of the person the file is for; stories and method views are refused, and an analysis with a chosen end date needs `"fixedPeriod":"CONFIRMED"`. `PUT /reports/{reportId}/schedule` takes `format` (CSV, XLSX or PDF). A run that makes no file sends the report's owner an `EXPORT_FAILED` notice with the reason.

Also added in this run: `GET /partnerships/{id}/outcomes` (`PARTNER.READ`; money only with `FINANCE.READ`), and `GET /dashboards/contracts|utilities|market|experience|capital|close|people|risk` (the review's own permission) for the Home board.

Industry expansion V2 adds reviews behind the same two routes (`GET /reviews/{code}`, `POST /reviews/{code}/actions/{actionCode}`) and a Home dashboard for each: `leads` (`LEASING.READ`; `ask-follow-up` and `close-follow-up` need `ACTIONS.WRITE`; `GET /dashboards/leads`). `addons` (`PORTFOLIO.READ`), `shortstays` (`LEASING.READ`) and `movedays` (`OPERATIONS.READ`), with a dashboard each. `payments` (`FINANCE.READ`; work needs `COLLECTIONS.WORK`, plan approval `COLLECTIONS.APPROVE`). `deposits` (`PORTFOLIO.READ`; statements and disputes need `ACTIONS.WRITE`, approval `COLLECTIONS.APPROVE`). `assignments` (`OPERATIONS.READ`; actions need `ACTIONS.WRITE`). `changes` (`LEASING.READ`; work needs `PRICING.PROPOSE`, waivers `PRICING.APPROVE`). `screening` (`SCREENING.READ`, its own permissions `SCREENING.WORK` and `SCREENING.APPROVE`). `assurance` (`FINANCE.READ`; requests need `COLLECTIONS.WORK`, approvals `COLLECTIONS.APPROVE`). `renewals` (`LEASING.READ`; offers, responses and releases need `PRICING.PROPOSE`, price exceptions `PRICING.APPROVE`).

### Resident communications (CL7)

Staff side of Campus Living. Scope is applied in SQL through `app.fnAllowedProperty`; residents appear as account and unit codes only.

| Endpoint | Permission | Notes |
|---|---|---|
| `GET /resident-comms` | `RESIDENTCOMMS.READ` | Totals, by property and lease phase, status counts, oldest open items, recent sends and the templates. `canSend` says whether the caller holds `.SEND`. |
| `POST /resident-comms/preview` | `RESIDENTCOMMS.SEND` | Who a send would reach; writes nothing. 422 for a template or audience that does not apply. |
| `POST /resident-comms/send` | `RESIDENTCOMMS.SEND` | Staff pick a catalogue template (notice, request or acknowledgement), never write text. More than 3 residents is PENDING until a second person decides. Audited (`RESIDENT_COMMS_SENT`). |
| `POST /resident-comms/broadcasts/{broadcastId}/decision` | `RESIDENTCOMMS.SEND` | APPROVE or REJECT by someone other than the requester; the audience is re-resolved under the approver's scope. |
| `POST /resident-comms/touchpoints/{touchpointId}/withdraw` | `RESIDENTCOMMS.SEND` | 204; the resident sees it as withdrawn. |
| `GET /dashboards/resident-comms` | `RESIDENTCOMMS.READ` | Home board widgets `comms-by-property`, `comms-oldest-open`. |

### Campus Living: pre-arrival and move-in (CL8)

All `LIVING.USE` (residents only); none names a resident. Items and areas are addressed by catalogue code, a slot by its public id.

| Endpoint | Notes |
|---|---|
| `GET /living/balance` | Open charges by status (due now, overdue, next 30 days) and the ledger lines of the last 180 days with a plain sentence each. Paying is a labelled hand-off; nothing is charged. |
| `GET /living/requests`, `POST /living/requests` | A resident's own repair requests with stage and an estimated window; a report is a category, 10 to 300 plain characters, permission to enter, pets and an optional sample photo code. 400 on a bad field. Defects found at inspection are offered as suggestions. |
| `POST /living/requests/{id}/advance` | Demonstration only: next stage. 404 when the controls are off, 403 for a real resident, 409 when done. |
| `POST /living/requests/{id}/rate` | 1 to 5 once when done; 2 or less records a private follow-up. 409 otherwise. |
| `GET /living/packages`, `POST /living/packages/{id}/collect` | Parcels with pickup code and shelf; collecting stands in for the desk scan. |
| `GET /living/guests`, `POST /living/guests`, `DELETE /living/guests/{id}` | Guest passes (first name, date, 1 or 2 nights, at most 3 active; 409 beyond that). A pass is a code, not a key. |
| `GET /living/amenities`, `POST /living/amenities/bookings`, `DELETE /living/amenities/bookings/{id}` | Seven days of slots per amenity with places left; one booking per amenity per day, 3 upcoming at most; 409 for full, 404 for a time that is not a slot. |
| `GET /living/community/events`, `POST /living/community/events/{id}/rsvp`, `DELETE /living/community/events/{id}/rsvp` | Events at the resident's own property (a week back to 60 days ahead) with status, places left, food offered and your own dietary needs only. A place takes up to four needs from the list; 409 when full, past, or six places are held; 422 for an unknown need. |
| `POST /living/requests/{id}/notes`, `POST /living/requests/{id}/still-not-fixed` | Resident gaps (LVP2): a clarification (open requests) or follow-up, at most 10 per request; one recovery case for a finished repair that is still not fixed. 409 otherwise. A report also takes urgency, location and contact preference. |
| `POST /living/packages/{id}/issue` | A missing, damaged or misdelivered parcel; 409 while one is open. |
| `POST /living/amenities/waitlist`, `DELETE /living/amenities/waitlist/{id}` | Wait for a full time, at most 3 at once. Nothing is booked automatically. |
| `PUT /living/community/interests` | Replaces the event kinds the resident is interested in. |
| `GET /living/community/announcements` | Building announcements, pinned first; older than 30 days and not pinned is `earlier`. Read only. |
| `GET /living/community/board`, `POST /living/community/board`, `POST /living/community/board/{id}/resolve`, `.../report`, `.../demo-approve` | The moderated board with lost and found. A post is 3 to 60 and 5 to 200 plain characters (no address, link or phone number), waits for the property team, and the author is never named. Two reports hold a post; 409 beyond three open posts. `demo-approve` is demonstration only. |
| `GET /living/community/clubs`, `POST /living/community/clubs/{id}/join`, `DELETE /living/community/clubs/{id}/join` | Clubs at the property with member counts; at most five joined. |
| `GET /living/household/packing`, `POST /living/household/packing/{code}/claim`, `DELETE /living/household/packing/{code}/claim` | The shared packing list: claim an item once, release only your own. |
| `GET /living/household/bills`, `POST /living/household/bills`, `DELETE /living/household/bills/{id}` | Shared bills paid by a member, an equal split in cents, each person's net and a short settle-up list. Non-binding: nothing is collected. You may remove only a bill you paid. |
| `GET /living/renewal/offer`, `POST /living/renewal/decision`, `GET /living/renewal/group` | CL11: the resident's renewal offer, their answer (explicit tick and wording version; changeable until the offer closes; signs nothing) and who in the household has answered, never what. |
| `GET /analytics/renewals/intentions` (`LEASING.READ`) | CL11, for staff: counts of answers and leaving reasons in scope; no resident, home or property. |
| `GET /living/move-out`, `PUT .../checks/{itemCode}`, `PUT .../bookings/{kind}`, `PUT .../forwarding`, `POST .../pulse`, `POST .../demo-advance` | CL12: self-audit, inspection and key-return times, deposit tracker, forwarding address, final bills and check-in. Deductions are confirmed or disputed through their update. Nothing moves money. |
| `GET /turns/move-outs` (`OPERATIONS.READ`) | CL12, for staff: units in a property with a booked inspection or key return; no resident is named and no turn stage moves. |
| `GET /living/readiness` | The checklist in three groups with each item's status, `allowed` actions and progress (required items done over required items; `percent` is absent when nothing is required). |
| `POST /living/readiness/{itemCode}/act` | `START`, `COMPLETE`, `REFERENCE` (4 to 24 letters, digits or hyphens; a business code, never a document) or `RESET`. 409 for an action the item does not allow now or a staff-verified item; 400 for a bad reference. Recording or removing the readiness milestone follows from progress. Audited with codes only. |
| `GET /living/arrival` | Move-in date, open slots at the resident's property (room left, `full`, `mine`), the booking and its fast-pass code. Past slots are not offered. |
| `POST /living/arrival/booking` | Books a slot (replaces an earlier booking). 409 full or past, 404 unknown. `DELETE` cancels; safe to repeat. |
| `GET /living/inspection` | Eight areas with answers, the bundled sample-photo codes (nothing is uploaded), counts, `canSubmit`, `submitted`. |
| `PUT /living/inspection/{areaCode}` | `OK` or `DEFECT` (a defect needs a 3 to 200 character note; a photo is a sample code). 409 once submitted. |
| `POST /living/inspection/submit` | Needs every area answered (400 otherwise); records `INSPECTION_SUBMITTED`, which can move the lease phase on. Audited. |

`GET /living/me` page `availability` is now `LIVE`, `PREVIEW` or `PLANNED`.

### Mycroft administration (M2)

For the data administrator. Public ids and fixed codes only; the capture position is a hex LSN (it orders, it is not a key) and a property is its business code.

| Endpoint | Permission | Notes |
|---|---|---|
| `GET /admin/mycroft/overview` | `ADMIN.DATA` | Capture provider and label, agent state, changes waiting and the age of the oldest, source, event and quarantine counts, and each worker's heartbeat (RUNNING, FAILING or STALE). `capture.verified` is false for the real CDC provider until it has run against a live instance; `capture.canPause` is true only for the simulation. A capture that is not installed reports `NOT_INSTALLED` instead of failing. |
| `GET /admin/mycroft/sources` | `ADMIN.DATA` | Registered sources with state, event count, checkpoint and each captured column with its sensitivity and purpose. |
| `GET /admin/mycroft/events` | `ADMIN.DATA` | Newest accepted events, optional `sourceCode`, `categoryCode` (one of the eight event categories) and `limit` (1 to 200, default 50). 400 for an unknown code. |
| `GET /admin/mycroft/quarantine` | `ADMIN.DATA` | Changes set aside (unregistered shape, no business code, no property, half an update, a gap), newest first. |
| `POST /admin/mycroft/capture/pause`, `/resume` | `ADMIN.DATA` and `MYCROFT.ADMIN` | Simulated capture only: freezes or releases the capture agent's watermark. 409 with any other provider. Audited (`CAPTURE_AGENT_PAUSED`, `CAPTURE_AGENT_RESUMED`) in `audit.AuditEvent` and `mycroft.AdminAudit`. |

Findings (M3). Public ids and business codes only; a finding is listed only when the person is in its audience, its property is in their scope now and they hold the permission its evidence needs.

| Endpoint | Permission | Notes |
|---|---|---|
| `GET /mycroft/findings` | `MYCROFT.READ` | Findings addressed to you. `scope` (open, recovered, all), `severity`, `limit` (1 to 200, default 50). Baselined findings are not listed. 400 for an unknown value. |
| `GET /mycroft/findings/{id}` | `MYCROFT.READ` | One finding with evidence and history. 404 when not addressed to you, out of scope or without the evidence permission. |
| `GET /mycroft/findings/{id}/evidence` | `MYCROFT.READ` | Structured readings only, newest first. |
| `POST /mycroft/findings/{id}/acknowledgements` | `MYCROFT.READ` | Idempotent; an owner or action person also moves an active finding to Acknowledged. Audited. |
| `GET /admin/mycroft/findings` | `ADMIN.DATA` | Every finding with audience, delivered and acknowledged counts; also `ruleCode`. |
| `GET /admin/mycroft/rules` | `ADMIN.DATA` | The monitors, whether an evaluator is built, finding counts and the last outcome. |

Simulator, activity and the Winston setup page (M4). Codes, counts, times and finding public ids only.

| Endpoint | Permission | Notes |
|---|---|---|
| `GET /admin/mycroft/simulator` | `ADMIN.DATA` | The scenario cards: what changes, who should hear (resolved from the rule's audience policy at the scenario's severity, never written on the card), what to watch, how it recovers, the properties it can use (with how many records) and the last 15 runs. `enabled` is false when `Mycroft:Simulator:Enabled` is off. |
| `POST /admin/mycroft/simulator/runs` | `ADMIN.DATA` and `MYCROFT.SIMULATE` | Body `{scenarioCode, propertyCode, count}` from the lists above. Calls a fixed stored procedure (`mycroft.usp_Sim_*`) that changes demonstration data in one transaction. 400 for a value outside the lists; 409 when the property has nothing usable (the run is recorded as FAILED). Audited (`SIMULATOR_RUN`). |
| `POST /admin/mycroft/simulator/runs/{runId}/recover` | `ADMIN.DATA` and `MYCROFT.SIMULATE` | Undoes the run's effect so the finding can recover. 409 when nothing is left. Audited (`SIMULATOR_RECOVER`). |
| `GET /admin/mycroft/activity` | `ADMIN.DATA` | The timeline, newest first: `kind` (CAPTURE, EVALUATION, FINDING, DELIVERY, SIMULATOR, ADMIN), `windowHours` (default 24, at most 168), `limit` (1 to 200, default 50). A finding row carries the finding's public id. |
| `GET /admin/mycroft/activity/summary` | `ADMIN.DATA` | Findings by state and severity, 24 hourly counts (oldest first) of captured changes and of finding changes, and failed deliveries. |
| `GET /admin/winston/overview` | `ADMIN.DATA` | Read-only: MODEL or OFFLINE, where the key comes from (never the key), the approved tools, use cases, prohibitions, limits and the counts of pages, persona packs and proposal kinds. |

The workers run in the API process when `Mycroft:Enabled` is true. Configuration: `Mycroft:Capture:Provider` (`Simulated` or `Cdc`), `PollMs`, `BatchSize`, `MaxReadsPerCycle`, `AgentTickMs`, `LeaseSeconds`.

## Campus Leasing staff sign-in (LSG8)

`GET /api/v1/leasing/team/me` (`LEASINGTEAM.USE`) answers like the other Campus apps' `/me` for the consultant, tour coordinator, leasing manager and marketing manager, with `assignedProperties` (names only). These accounts are in the `LEASING_STAFF` access domain and reach no other API. The prospect's own `/api/v1/leasing/me/prospect`, verification, saved places and application routes now also need a `VERIFIED` or `APPLICANT` relationship, so a family supporter or co-applicant is refused. Plan: `docs/campus-leasing-personas-plan.md`.

## Campus Living roommate and staff sign-in (LVP1)

`GET /api/v1/living/household-member/me` (`HOUSEHOLD.USE`) and `GET /api/v1/living/team/me` (`LIVINGTEAM.USE`) answer like the other Campus apps' `/me`, the second with `assignedProperties` (names only). A roommate is in the `HOUSEHOLD` access domain and the community assistant, community manager and front desk coordinator in `LIVING_STAFF`; neither reaches a resident endpoint or any other API, and residents reach neither route. Plan: `docs/campus-living-personas-plan.md`.

## Campus Living roommate pages (LVP3)

All under `/api/v1/living/household-member` (`HOUSEHOLD.USE`). `GET /workspace` returns the whole page set; every write returns it again: `POST /tasks`, `POST /tasks/{taskId}/done`, `POST /tasks/{taskId}/notes`, `PUT /arrival`, `PUT /observations/{areaCode}`, `POST /bookings/{bookingId}/reply`, `PUT /card`, `POST /leave` and `POST /return` (demonstration only). No route or field names a resident; members are numbered within the household, and a member who has not chosen to share is "Roommate N". Only what a resident shared (a repair's category and status, an arrival slot, a booking the roommate is named on) appears. After leaving, the workspace is empty and writes are refused (403). Limits are starting values, untuned (`Domain/HouseholdRules.cs`): titles 3 to 80 characters, messages 3 to 300, 20 open tasks, 30 messages per task, arrival up to 120 days ahead.

## Campus Living front desk (LVP4)

All under `/api/v1/living/team/desk` (`LIVINGDESK.USE`, front desk role only; the property is the caller's own assignment). `GET /workspace` returns the whole page set and every write returns it again: `POST /packages`, `/packages/{packageId}/release`, `/package-issues/{issueId}/resolve`, `/guests/check`, `/questions`, `/questions/{questionId}/close`, `/requests/{requestId}/comments`, `/notice-flags`, `/bookings/{bookingId}/arrive`, `/bookings/{bookingId}/release`, `/callbacks`, `/callbacks/{callbackId}/outcome`, `/handoffs` and `/handoffs/{handoffId}/acknowledge`. `POST /lookup` takes an exact preferred name or unit number, is logged and answers preferred name, unit, resident state and open repair requests (category, status, date and reply preference, never the description). A parcel is released only against its pickup code; a guest pass is accepted only on a day it covers; no detail is kept for a billing or safety question; nobody acknowledges their own handoff. Carriers, doors and phones are simulated. Limits and contacts are starting values, untuned and fictional (`Domain/DeskRules.cs`); counts under 5 are not shown exactly.

## Campus Living community assistant (LVP5)

All under `/api/v1/living/team/assistant` (`LIVINGASSIST.USE`, community assistant role only; the property is the caller's own appointment, and an ended appointment is refused). `GET /workspace` returns the whole page set and every write returns it again: `POST /shifts/{shiftId}/acknowledge`, `/shifts/{shiftId}/requests`, `/duties/{dutyId}/steps/{stepId}/done`, `/duties/{dutyId}/complete`, `/duties/{dutyId}/escalate`, `PUT /events/{eventId}/steps/{stepCode}`, `POST /events/{eventId}/code`, `/inspections`, `/announcements`, `/concerns`, `/handoffs` and `/handoffs/{handoffId}/acknowledge`. A swap or absence request never changes the schedule; a duty needing a course that is missing or expired is refused; an inspection answers every item of the current list; an announcement comes from a template and waits for approval; a concern holds no free text; no resident is named. A resident checks in with `POST /living/community/events/{eventId}/check-in` (`LIVING.USE`), once per event, against the current code. Limits, templates and courses are starting values, untuned and fictional (`Domain/AssistantRules.cs`).

## Campus Leasing applicant workspace (LSG10)

For a signed-in applicant (`LEASING.USE` and an `APPLICANT` relationship; a verified prospect, co-applicant or supporter is refused). Every route is under `/api/v1/leasing/me/application-workspace` and answers the whole refreshed workspace: `GET` (read), `PUT /details`, `POST /identity/start|report`, `POST /documents`, `POST /documents/{documentId}/report`, `POST /submit`, `POST /report`, `POST /questions`. Nothing private is returned until the simulated identity check says VERIFIED. The report routes stand in for the identity service, the property's document review and the application system. A document is a sample code and a reference, never a file; starting and sending an application are separate states.

**Co-applicant and guarantor (LSG11).** The applicant also has `POST /parties`, `POST /parties/{partyId}/revoke`, `POST /fees/{feeCode}/pay` and `POST /signature/report`; the workspace adds parties, fees, signatures and, after a signed lease, the Campus Living hand-over. An invited person (a `CO_APPLICANT` or `GUARANTOR` relationship) uses `/api/v1/leasing/me/party-workspace`: `GET`, `POST /identity/start|report`, `PUT /details`, `POST /documents`, `POST /documents/{documentId}/report`, `POST /signature/report`. The invitation is read and accepted anonymously at `GET|POST /api/v1/leasing/invitations/{token}[/accept]`, rate limited. Neither side sees the other's documents, details or messages. A fee's amount is the published figure; a signature and a payment keep a status and a reference only.

**Family supporter (LSG12).** A prospect (`VERIFIED` or `APPLICANT`) uses `/api/v1/leasing/me/shares`: `GET`, `POST`, `POST /revoke-all`, `PUT /{shareId}/notes`, `POST /{shareId}/revoke`, `POST /{shareId}/family`. A supporter (`SUPPORTER`) uses `/api/v1/leasing/support`: `GET`, `PUT /shares/{shareId}/party`, `POST /callbacks`, `PUT /preferences`, `GET /properties/{propertyId}` and `GET /properties/{propertyId}/costs?planCode=&months=&parking=&pet=`. A share is matched to the supporter by account email address, shows chosen public places, the owner's notes and at most one tour, ends on its date or when stopped, and never carries an application, lease, payment or contact detail. An estimate uses published values only and keeps the deposit apart.

**Leasing consultant (LSG13).** `LEASINGTEAM.LEADS` (consultant role only), scoped to assigned properties, under `/api/v1/leasing/team`: `GET /leads`, `GET /leads/{leadId}`, `POST /leads/{leadId}/owner|match|interactions|next-step/done`, `PUT /leads/{leadId}/next-step`, `GET|POST /leads/{leadId}/share-card`, `POST /leads/{leadId}/tours`, `GET /tours`, `POST /tours/{bookingId}/change`, `GET /escalations`, `POST /escalations/{escalationId}/handle`, `GET /activity`, `GET /quality`. A lead is one email address at one property over public leads, tours, questions and application hand-offs; its id is that of its earliest record. Outbound contact is recorded and never sent, is refused when the follow-up choice does not allow it, and is idempotent by `requestId`. Screening detail and decision reasons are never returned.

**Tour coordinator (LSG14).** `LEASINGTEAM.TOURS` (tour coordinator role only), scoped to assigned properties, under `/api/v1/leasing/team/tour-day`: `GET ?date=` (7 days back to 14 ahead), `POST /tours/{bookingId}/check-in|host|outcome|credential|messages|move|exceptions`, `POST /walk-ins|closeout`, `PUT /readiness`, `POST /exceptions/{exceptionId}/close`; every write answers with the refreshed day. Contact details are masked. The credential and its events are simulated (four digits, opens nothing) and messages are recorded, never sent. `GET /api/v1/leasing/me/self-guided` (`LEASING.USE`, verified or applicant) is the prospect's own eligibility check.

**Leasing manager (LSG15).** `LEASINGTEAM.MANAGE` (leasing manager role only), scoped to assigned properties, under `/api/v1/leasing/team/manage`: `GET /measures?propertyId=&extraPlaces=` (nine pages of tables worked out on the server; extra places are a what-if and schedule nothing), `GET /recovery` (Mycroft leasing findings, recovery plans, weekly briefs), `POST /findings/{findingId}/review` (acknowledge, assign or defer; the finding is not changed), `POST /plans`, `/plans/{planId}/milestones/{milestoneId}|checks|status`, `POST /briefs` and `/briefs/{briefId}/approve`. Every write answers with the refreshed recovery read. A plan's baseline is read by the server. Briefs are fixed rules, visible to their author, and nothing is sent.

**Marketing manager (LSG16).** `LEASINGTEAM.MARKETING` (marketing role only), scoped to assigned properties, under `/api/v1/leasing/team/marketing`: `GET` (one read for twelve pages), `POST /content` and `/content/{versionId}/{step}` (submit, publish, retire), `/campaigns`, `/sources`, `/campaigns/{campaignId}/landing`, `/landing/{pageId}/{step}`, `/campaigns/{campaignId}/experiments`, `/experiments/{experimentId}/{step}`, `/feedback/{feedbackId}/reply`, `/campaigns/{campaignId}/send` (simulated), `/packs` and `/packs/{packId}/{step}`. Publishing, starting and approving need a second person. No lead name, address or number is returned. `GET /api/v1/leasing/public/landing/{code}` is anonymous. `POST /leasing/public/leads` accepts an optional `campaignCode` and `variant`.

## Campus Leasing discovery (LSG9)

The public list now carries `fromMonthlyRate`, `roomTypes`, `leaseMonths` and `features` (`PETS_ALLOWED`, `STEP_FREE_ENTRY`, `LIFT`, `ADAPTED_UNITS`). The public property adds `reviewedOn`, dated `facts` (fees, deposit, utilities, parking, transit, pets, accessibility, policies, contact), `nearby` places with estimated minutes, and `answers` built only from those facts. A fee is never added into a total and there is no safety score. `POST /leasing/public/tours` takes `partySize` (1 to 4) and `accessNeed`; a booking shows both and its `hostName`.

For a signed-in prospect (`LEASING.USE` and a `VERIFIED` or `APPLICANT` relationship): `GET /leasing/me/tours` (verified email only), `PUT /leasing/me/saved/{propertyId}/note`, `PUT /leasing/me/preferences` (marketing consent apart from tour and application messages; opting out needs no verification) and `POST /leasing/me/forget`. `GET /leasing/me/prospect` adds `preferences`.

## Campus Living community manager (LVP6)

All under `/api/v1/living/team/manager` (`LIVINGMANAGE.USE`, community manager role only). The optional `propertyId` picks one of the manager's own properties (the first when absent); any other is not found. `GET /workspace` returns the whole page set and every write returns it again: `POST /directory`, `/directory/{entryId}/approve`, `/events`, `/events/{eventId}/cancel`, `/closures`, `/closures/{closureId}/end`, `/recovery/{caseId}/reply`, `/callbacks/{callbackId}/complete`, `/pulses`, `/duties`, `/shift-requests/{shiftId}/decision`, `/handoffs/{handoffId}/acknowledge`, `/announcements/{announcementId}/decision`, `PUT /lifecycle/{ruleCode}`, `POST /findings/{findingCode}/handoff`, `/updates` and `/updates/{updateId}/publish`. `GET /export` is the measures as CSV. Publishing an event, approving a whole-building announcement, publishing an update and sending a question show in the resident app; nothing leaves it. A closure refuses new bookings and waitlist places. Ratios are ratios of sums, and "Unavailable" without a denominator; groups under 5 are not shown as numbers. Limits are starting values, untuned (`Domain/LivingManagerRules.cs`).

## Campus Family sharing (FAM6)

The resident decides what a family supporter or move-in delegate sees. Resident routes (`LIVING.USE`): `GET /living/family`, `POST /living/family/invitations`, `POST /living/family/invitations/{invitationId}/withdraw`, `PUT /living/family/{relationshipId}`, `POST /living/family/{relationshipId}/revoke`. Family routes (`FAMILY.USE`): `GET /family/sharing`, `POST /family/sharing/leave`. The resident also gives and takes back supporter tasks: `POST /living/family/{relationshipId}/tasks`, `POST /living/family/tasks/{taskId}/withdraw`. The supporter's pages (FAM7, `FAMILY.USE`, own SUPPORTER relationship only, private data only under an active grant): `GET /family/supporter/progress|arrival|tasks|contact|cases|answers`, `POST /family/supporter/tasks/{taskId}/acknowledge|done`, `PUT /family/supporter/contact/{category}`, `POST /family/supporter/cases`. No route names a person. Acceptance turns the invitation's topics into grants; nothing is shared without one. The guarantor's record (FAM9, `FAMILY.USE`, own GUARANTOR relationship only): `GET /family/guaranty|guaranty/history|guaranty/cases`, `POST /family/guaranty/cases`; from the day after the guaranty ends the task, document, charge, move-in and notification routes answer 403 (`Domain/FamilyGuarantyRules.cs`). The delegate's pages (FAM8, `FAMILY.USE`, own DELEGATE relationship only): `GET /family/delegate/arrival|tasks|pickups|status|delay|receipt`, `POST /family/delegate/tasks/{taskId}/done`, `POST /family/delegate/delay`, `POST /family/delegate/delay/withdraw`. A delegate or emergency contact: `GET /family/contacts/verification|notices`, `POST /family/contacts/verification/start|confirm`, `PUT /family/contacts/notices/{category}`. The resident: `GET /living/family/delegates`, `POST /living/family/{relationshipId}/pickups`, `POST /living/family/pickups/{pickupId}/withdraw`. The front desk (`LIVINGDESK.USE`): `GET /living/team/desk/delegate-pickups`, `POST /living/team/desk/delegate-pickups/release`. The authorized payer's pages (FAM10, `FAMILY.USE`, own PAYER relationship only): `GET /family/payer/authority|payments|payments/export|autopay|reminders|cases|answers`, `PUT /family/payer/autopay`, `POST /family/payer/autopay/end`, `PUT /family/payer/reminders/{category}`, `POST /family/payer/cases`. `POST /family/charges/{chargeId}/pay` takes an optional `{ "outcome": "APPROVE" | "DECLINE" }` for the simulated page; a declined payment changes no charge and is never retried. From the day after the payer's authority ends the charge, payment, notification and billing-answer routes answer 403 (`Domain/FamilyPayerRules.cs`). Access limits (180 days supporter, 90 delegate, or the end of move-in day for a delegate) are starting values, untuned (`Domain/FamilySharingRules.cs`).

## Responsibility and exception owners (collaboration C0)

Who answers for a duty at a property, region or the whole organization, and who owns each exception. Responsibility never grants access.

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/responsibilities` | PORTFOLIO.READ | Duties, visible places, who is named, and duties with no primary or backup |
| `PUT /api/v1/responsibilities` | RESPONSIBILITY.MANAGE | Name or clear the primary and backup for one duty at one place the caller sees in full |
| `GET /api/v1/responsibilities/who?propertyId=` | PORTFOLIO.READ | First and second in line for every duty at a property |
| `GET /api/v1/responsibilities/people?scopeType=&scopeId=` | RESPONSIBILITY.MANAGE | Who can be named |
| `GET /api/v1/exceptions/{id}/ownership` | PORTFOLIO.READ | Owner, acknowledgement and history |
| `POST .../ownership/acknowledge`, `.../not-mine` | PORTFOLIO.READ, owner only | Acknowledge, or return with a reason |
| `POST .../ownership/assign` | ACTIONS.WRITE | The owner or a map manager moves it; anyone takes an ownerless one |

Raising an exception routes it to the next person in line. The owner gets an `EXCEPTION_OWNER` notice (action needed); others are told for information. Exception lists and details carry `ownerName`.

## Inbox, notice choices and cover (collaboration C1c)

The inbox is built from live records. Acting on a row uses the record's own endpoint (acknowledge, answer, decide a hand-off, approve). Every route is the caller's own, except delivery activity and measures.

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/me/inbox` | PORTFOLIO.READ | Get my inbox |
| `GET /api/v1/me/inbox/summary` | PORTFOLIO.READ | Summarise my inbox |
| `POST /api/v1/me/inbox/snoozes` | PORTFOLIO.READ | Snooze an inbox row |
| `DELETE /api/v1/me/inbox/snoozes/{subjectType}/{subjectId}` | PORTFOLIO.READ | Wake a snoozed row |
| `POST /api/v1/me/inbox/reminders` | PORTFOLIO.READ | Remind the person a row waits on |
| `POST /api/v1/me/inbox/read` | PORTFOLIO.READ | Mark notices read |
| `GET /api/v1/duty-handoffs/options` | PORTFOLIO.READ | Where I can pass work |
| `POST /api/v1/duty-handoffs` | PORTFOLIO.READ | Pass work to a team |
| `POST /api/v1/duty-handoffs/{handoffId}/accept`, `/done`, `/return` | PORTFOLIO.READ | Act on work passed to me |
| `GET /api/v1/living/team/inbox`, `/handoff-options`, `POST .../inbox/handoffs` | LIVINGTEAM.USE | Living team inbox and hand-off |
| `GET /api/v1/leasing/team/inbox`, `/handoff-options`, `POST .../inbox/handoffs` | LEASINGTEAM.USE | Leasing team inbox and hand-off |
| `GET /api/v1/communications/preferences` | PORTFOLIO.READ | Get my notice choices |
| `PUT /api/v1/communications/preferences` | PORTFOLIO.READ | Save my notice choices |
| `POST /api/v1/communications/mutes` | PORTFOLIO.READ | Mute a record or place |
| `DELETE /api/v1/communications/mutes/{subjectType}/{subjectId}` | PORTFOLIO.READ | Unmute a record or place |
| `GET /api/v1/me/cover` | PORTFOLIO.READ | Get my cover |
| `POST /api/v1/me/cover` | PORTFOLIO.READ | Set cover while away |
| `DELETE /api/v1/me/cover/{absenceId}` | PORTFOLIO.READ | Cancel cover |
| `GET /api/v1/me/cover/{absenceId}/summary` | PORTFOLIO.READ | What went to my cover |
| `GET /api/v1/communications/activity/{entityType}/{entityId}` | PORTFOLIO.READ | Was this person told |
| `GET /api/v1/communications/measures` | RESPONSIBILITY.MANAGE | Get collaboration measures |

## Slack, simulated (collaboration SL1)

Nothing is sent to Slack. `Slack:Mode=Simulated` turns the simulation on; the `/demo/slack` routes answer 404 otherwise.

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/admin/communications/slack` | ADMIN.ACCESS | Get the Slack integration health |
| `PUT /api/v1/admin/communications/slack/switch` | ADMIN.ACCESS | Switch Slack off or on |
| `PUT /api/v1/admin/communications/slack/bindings/{bindingId}` | ADMIN.ACCESS | Change a channel binding |
| `PUT /api/v1/admin/communications/slack/policies/{eventCode}` | ADMIN.ACCESS | Change an event policy |
| `POST /api/v1/admin/communications/slack/outbox/{outboxId}/replay` | ADMIN.ACCESS | Send a failed message again |
| `PUT /api/v1/admin/communications/slack/installation` | ADMIN.ACCESS | Install or revoke the simulated app |
| `GET /api/v1/demo/slack/workspace` | staff: ADMIN.ACCESS or PORTFOLIO.READ | Get the simulated workspace: your own places' channels, or all (404 unless simulated) |
| `POST /api/v1/demo/slack/press` | as above; COMMS.SIMULATE to press as another | Press a button: signed and handed to the real receiver |
| `POST /api/v1/demo/slack/consent` | staff | The pretend consent screen; returns a one-time code |
| `GET /api/v1/communications/slack/link` | staff | Get my Slack link |
| `POST /api/v1/communications/slack/link/start` | staff | Make a one-time state (ten minutes, untuned) |
| `POST /api/v1/communications/slack/link/complete` | staff | Exchange the code; the state must be your own |
| `DELETE /api/v1/communications/slack/link` | staff | Disconnect |
| `GET /api/v1/communications/slack/targets` | staff, record's read rule | Channels this record can be shared to |
| `GET /api/v1/communications/slack/references` | staff, record's read rule | Cards and shares about the record, in channels you can see |
| `POST /api/v1/communications/slack/share/preview` | staff, record's read rule | The exact card before sending |
| `POST /api/v1/communications/slack/share` | staff, record's read rule | Queue the share (note at most 200 characters, untuned) |
| `POST /api/v1/demo/slack/digest` | ADMIN.ACCESS | Send the held daily summaries now (demonstration) |
| `POST /integrations/slack/interactions` | signature | Receive a press (form-encoded, outside `/api/v1`) |
| `POST /integrations/slack/events` | signature | Receive an event or the URL check |
| `PUT /api/v1/demo/slack/faults/{faultCode}` | ADMIN.ACCESS | Make the simulation fail |
| `DELETE /api/v1/demo/slack/faults` | ADMIN.ACCESS | Clear every fault |
| `POST /api/v1/demo/slack/backfill` | ADMIN.ACCESS | Post cards for current items |
| `POST /integrations/slack/commands` | signature | Receive a `/campus` command; the reply is the response body (SL4) |
| `POST /api/v1/demo/slack/message` | as press | Type a message; record links are sent as `link_shared` |
| `POST /api/v1/demo/slack/command` | as press | Run a `/campus` command |
| `POST /api/v1/demo/slack/shortcut` | as press | Add to Campus One, make a follow-up or raise a heads-up from a message |
| `POST /api/v1/demo/slack/view` | as press | Send in the open modal |
| `DELETE /api/v1/demo/slack/view` | as press | Close the open modal |
| `POST /api/v1/demo/slack/home` | as press | Open App Home |
| `POST /api/v1/admin/communications/slack/turn-channels` | ADMIN.ACCESS | Open a temporary turn channel with an end date (at most 400 days, untuned) |
| `GET /api/v1/communications/slack/external` | ADMIN.ACCESS or COMMS.EXTERNAL_APPROVE | Channels shared with a vendor or university partner, simulated (SL5) |
| `POST /api/v1/communications/slack/external` | ADMIN.ACCESS | Ask for a shared channel: organisation, NOTICE or TEXT, end date (at most 365 days, untuned) |
| `POST /api/v1/communications/slack/external/{shareId}/approve` | COMMS.EXTERNAL_APPROVE | A second person opens it |
| `POST /api/v1/communications/slack/external/{shareId}/revoke` | ADMIN.ACCESS or COMMS.EXTERNAL_APPROVE | End it; unsent cards are removed |

Acting from Slack (SL2): a press is checked by signature (HMAC SHA-256, five-minute window), stored once, and run by the delivery loop as the linked person with their permissions now. Acknowledge and Assign to me are offered only on channels that allow actions. The card and its thread then follow the record. The signing secret is `Slack:SigningSecret` (user-secrets); a simulation without one makes its own per process.

Commands, shortcuts and modals (SL4): run inside the request, because Slack waits three seconds, as the linked person with their permissions now. Lists carry a kind, a reference, a date and a link, never a title. A preview is the same for everyone in the channel; a linked person who can open the record also gets an only-you line with its property and status. Modal actions need the same permission as the screen (PORTFOLIO.READ for a heads-up, ACTIONS.WRITE for a follow-up, INCIDENT.MANAGE for an incident). A copied message is at most 1000 characters (untuned). App Home and previews are done by the worker.

## Live updates (collaboration C1d)

`/hubs/live` is one SignalR hub for every signed-in app. It pushes one message, `changed`, with `kind` and `subjectId` (a public id), to the person concerned only. It takes the access token in the query string (`/hubs` paths only) and closes at token expiry and at sign-out. A switched-off Campus app cannot connect. `/hubs/mycroft` is unchanged.

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/me/changes?after=` | Any signed-in audience, own rows only | What changed since the cursor |

A missed hint loses nothing: the cursor is the guarantee. Starting values, untuned: 100 changes a page, the server looks for new rows every 2 seconds, and `Jobs:LiveHintsEnabled=false` switches the pushing off.

Starting values, untuned: an action due more than 7 days ahead is Coming up; a snooze lasts at most 14 days; cover runs at most 60 days; measures look back 30 days (at most 90).

## Cases, blockers and questions on figures (collaboration C3)

Staff only. A case belongs to one property and grants nothing: each linked record is read by that record's own rule, and records a reader may not see are only counted.

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/cases`, `/cases/options`, `/cases/{caseId}` | PORTFOLIO.READ, and the property | List, choices and one case |
| `POST /api/v1/cases`, `PUT /cases/{caseId}`, `GET /cases/{caseId}/linkable` | ACTIONS.WRITE | Open, change, find records to add |
| `POST /cases/{caseId}/stage`, `/lead`, `/lead/accept`, `/lead/return` | ACTIONS.WRITE | Stages spotted to closed; offer and answer the lead |
| `POST`, `DELETE /cases/{caseId}/links`, `/participants` | ACTIONS.WRITE | Records and people on the case |
| `GET /api/v1/blockers`; `POST /api/v1/blockers` | PORTFOLIO.READ; ACTIONS.WRITE | The chain under an action or a case; record a blocker (an open action becomes BLOCKED) |
| `POST /api/v1/blockers/{blockerId}/clear` | ACTIONS.WRITE, or the person waited on | Clear it; no status changes |
| `GET`, `POST /api/v1/figure-questions`; `PUT .../{questionId}/answer` | PORTFOLIO.READ, the property and the figure's permission | Ask about a number and answer it; only those asked answer |

`PATCH` of an action to BLOCKED is refused (409) when it has no open blocker.

## Places, announcements and the day (collaboration C4)

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/places`, `/places/page`, `/places/threads/{threadId}` | PORTFOLIO.READ; a project also FINANCE.READ and its own grant | The places a person belongs to, a place's front page, one titled conversation |
| `POST /api/v1/places/threads`; `/places/archive` | PORTFOLIO.READ; ACTIONS.WRITE | Start a conversation (messages use `/threads` with subject `ROOM_THREAD`); archive a project page |
| `GET /api/v1/announcements`, `/{announcementId}`; `POST .../confirm`, `.../questions` | PORTFOLIO.READ, and it was addressed to you | Read, confirm, ask |
| `POST /api/v1/announcements`, `.../decision`, `.../remind`, `.../withdraw`; `PUT .../questions/{questionId}/answer` | ACTIONS.WRITE and access to the whole scope | Write, approve by a second person, remind, withdraw, answer |
| `/api/v1/living/team/announcements...`, `/api/v1/leasing/team/announcements...` | LIVINGTEAM.USE, LEASINGTEAM.USE | The same reading side for those apps |
| `GET /api/v1/day`; `GET /api/v1/living/team/day` | PORTFOLIO.READ; LIVINGTEAM.USE | The morning board and day book for one property |
| `POST .../day/entries`, `.../pass`, `.../acknowledge`, `.../done`, `.../checks`; `PUT .../tick`; `DELETE .../checks/{checkId}` | ACTIONS.WRITE; LIVINGTEAM.USE | Keep the day book and checks |

Residents and families never call these: an announcement for them is written to the announcement or notice store they already read.

## Record pages (industry expansion V6a)

`GET /records/{kind}/{recordId}` for `property`, `building`, `unit`, `lease`, `vendor`, `equipment`, `project`, `campus` and `deal`. Each returns header facts, related sections (the first rows and the total), a timeline, open items and links. The permission depends on the kind (`LEASING.READ` for a lease, `OPERATIONS.READ` for vendor and equipment, `DEALS.READ` for a deal, `FINANCE.READ` and `OPERATIONS.READ` for a project, otherwise `PORTFOLIO.READ`); a section needing more is absent. Search returns these kinds, and each takes a conversation through `/threads`. A lead keeps its page on the leasing desk.

## Why NOI moved (industry expansion V6b)

`GET /analytics/finance/noi-tree` (`FINANCE.READ`, the usual analytics filters): the budget-to-actual NOI difference as a tree of section, reporting category, property and account. Each node carries actual, budget, its effect on NOI, an owner role (a starting value, untuned) and related pages, which are never added into any figure. No tree when there is no actual or no budget.

## Early warning (collaboration C5)

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/early-warning/horizon?days=14|30|90` | PORTFOLIO.READ; each kind also needs its own screen's permission | What is coming at your properties, with readiness and its rule, and load by duty and week |
| `GET /api/v1/early-warning/knock-ons`; `POST .../{alertId}/response` | PORTFOLIO.READ; your own alerts | Alerts that another team's problem may affect you; answer useful, not relevant or case |
| `GET /api/v1/early-warning/rules`; `PUT .../{ruleCode}` | RESPONSIBILITY.MANAGE | Not-relevant share by rule; switch a rule on or off |
| `GET`, `POST /api/v1/heads-ups`; `POST .../{headsUpId}/close`, also under `/living/team` and `/leasing/team` | PORTFOLIO.READ; LIVINGTEAM.USE; LEASINGTEAM.USE | Say something may happen; close it as happened, prevented or did not happen |

The horizon is computed on each read. Alerts are raised by the hourly job.

## Operating cycles and commentary (collaboration C7)

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/cycles`; `GET .../{cycleId}` | PORTFOLIO.READ; steps only at your properties | Cycles and templates; the board with owners, dates, late effect and time per step |
| `POST /api/v1/cycles` | RESPONSIBILITY.MANAGE or PLAN.APPROVE | Start a cycle for a period |
| `POST /api/v1/cycles/{cycleId}/steps/{stepId}/complete` | ACTIONS.WRITE; the step's owner or a manager | Complete a step no record can show |
| `PUT /api/v1/cycle-templates/{code}/steps/{step}`; `POST .../steps` | RESPONSIBILITY.MANAGE or PLAN.APPROVE | Change a due day or add a step; running cycles keep their copy |
| `GET /api/v1/commentary?period=` | PORTFOLIO.READ; money subjects and summaries need FINANCE.READ | Blocks by place and subject with figures, last period and who will read |
| `PUT /api/v1/commentary`; `POST .../{id}/submit` | ACTIONS.WRITE; summaries also a manager | Write and submit a block |
| `POST /api/v1/commentary/{id}/review|return|lock` | A manager; review and return by someone other than the author | Review, return with a question, lock |
| `GET`, `PUT /api/v1/partnerships/{id}/packs/{packId}/commentary` | PARTNER.READ on the agreement | Choose locked, non-money blocks for a draft pack |

## Meetings and decisions (collaboration C8)

| Route | Permission | What it does |
|---|---|---|
| `GET /api/v1/meeting-packs/{packId}/meeting` | PORTFOLIO.READ; the owner and attendees | Attendees, topics, open actions; suggestions for whoever runs it |
| `PUT .../attendees` | The pack's owner | Name the attendees and the facilitator |
| `POST .../topics` | Anyone on the meeting; suggestions only the facilitator | Add a topic, or accept or drop a suggestion |
| `PUT .../topics/{topicId}`, `PUT .../topic-order` | Owner or facilitator | Accept, drop, finish and reorder |
| `POST .../held` | Owner or facilitator | Also takes `absentIds`; carries unfinished topics and tells attendees |
| `GET /api/v1/decision-requests`; `GET .../{id}` | PORTFOLIO.READ; only people named on a request, or the decider's cover | Requests, views, votes and history |
| `POST /api/v1/decision-requests` | PORTFOLIO.READ | Ask: options, recommendation, decider, consulted or voters, needed by |
| `PUT .../{id}/view` | A consulted person or voter | View or vote |
| `POST .../{id}/return|decide` | The decider or their cover | Return with a question; record the choice and reason |
| `POST .../{id}/answer|withdraw` | The requester | Answer the question; withdraw |
| `POST .../{id}/review` | The requester or decider | What came of it |
| `GET /api/v1/approvals` | unchanged | Items now carry age, due date and what waits, and include decision requests |

No decision or approval can be given from Slack.

### Entries from other apps (industry expansion V2l)

`GET` and `POST /living/asks` (`LIVING.USE`): what a resident can ask of the office and what they have asked. `POST /leasing/me/group-enquiry` (`LEASING.USE`): a group or short-stay enquiry about a listed property. `POST /leasing/team/leads/{leadId}/lost` (`LEASINGTEAM.LEADS`): why a lead did not go ahead. Each files a record on the matching Insights review.

Industry expansion V3 adds reviews behind the same two routes, each with a Home dashboard. `tax` (`FINANCE.READ`; `GET /dashboards/tax`): `log-notice`, `propose-appeal`, `record-result` and `update-accrual` need `PLAN.WORK`; `approve-appeal` and `reject-appeal` need `PLAN.APPROVE` and a second person.

`cash` (`FINANCE.READ`; `GET /dashboards/cash`): `propose-transfer`, `request-draw`, `start-hedge`, `close-hedge` and `explain-week` need `PLAN.WORK`; `approve-*` and `reject-*` need `PLAN.APPROVE` and a second person. No action moves money.

`deals` (`DEALS.READ`; `GET /dashboards/deals`): `add-deal`, `advance-stage`, `assign-diligence`, `submit-committee` and the close steps need `DEALS.WORK`; `approve-deal` and `reject-deal` need `DEALS.APPROVE` and a second person.

`agreements` (`PORTFOLIO.READ`; `GET /dashboards/agreements`): every action needs `ACTIONS.WRITE`.

`emergencies` (`RISK.READ`; `GET /dashboards/emergencies`): every action needs `RISK.WORK`. It is not emergency dispatch.

`energy` (`OPERATIONS.READ`; `GET /dashboards/energy`): every action needs `ACTIONS.WRITE`.

`licences` (`RISK.READ`; `GET /dashboards/licences`): every action needs `RISK.WORK`.

`condition` (`OPERATIONS.READ`; `GET /dashboards/condition`): every action needs `ACTIONS.WRITE`.

`POST /crew/jobs/{jobId}/unit-records` (`CREW.USE`) files a treatment or replacement from an accepted unit job onto the condition review. `GET /leasing/team/manage/late-openings` (`LEASINGTEAM.MANAGE`) lists openings running late with the signed beds affected.

`openings` (`PORTFOLIO.READ`; `GET /dashboards/openings`): `close-item`, `declare-risk` and `propose-fallback` need `PLAN.WORK`; their approvals need `PLAN.APPROVE` and a second person; `accept-unit` and `notify-leaseholders` need `ACTIONS.WRITE`. Nothing is sent to a leaseholder.

Nine exception rule kinds cover the V3 reviews, three on by default.

## Incident command and resident notices (collaboration C6)

The app is not an alarm system and contacts no emergency service. Plan `collaboration-c6-plan.md`.

| Route | Permission | Does |
|---|---|---|
| `GET /api/v1/incidents`, `/incidents/{id}`, `/incidents/status` | PORTFOLIO.READ, at least one affected property | List, one incident, the status lines for my properties |
| `POST /api/v1/incidents` | INCIDENT.MANAGE at every property named | Declare: roles filled, playbook tasks, "reachable and safe" asked |
| `POST .../{id}/log`, `/tasks`, `PUT .../tasks/{taskId}`, `POST .../reports`, `PUT .../status`, `POST .../roles/{role}/offer` | ACTIONS.WRITE, plus the role rules | Run it |
| `POST .../{id}/status/approve`, `/severity`, `/stand-down`, `/review` | the lead or INCIDENT.MANAGE (the writer never approves their own line) | Approve the line, change severity, stand down, review and close |
| `POST .../{id}/safe`, `/roles/{role}/accept` | PORTFOLIO.READ | Answer the check; take an offered role |
| `/api/v1/living/team/incidents`, `/status`, `/{id}/safe` | LIVINGTEAM.USE | The Living team's view and check |
| `GET /api/v1/living/incident-status` | LIVING.USE | A resident's approved status lines |
| `GET`, `POST /api/v1/resident-notices`, `POST .../{noticeId}/decision`, `/withdraw` | RESIDENTCOMMS.READ, RESIDENTCOMMS.SEND | Resident notices: written from parts, approved by a second person |
| the same under `/api/v1/living/team/notices` | LIVINGMANAGE.USE | The community manager's copy of those routes |

Conversations use `/threads` with subject `INCIDENT`. Starting values (untuned): a situation report every 2, 4 or 24 hours by severity; status line 160 characters; notice part 120, composed notice 400.

`fees` (`PORTFOLIO.READ`; `GET /dashboards/fees`): proposals, retirements and waivers need `COLLECTIONS.WORK` and are decided by a second person with `COLLECTIONS.APPROVE`; listing checks and corrections need `MARKET.WORK`.

`requests` (`OPERATIONS.READ`; `GET /dashboards/requests`): every action needs `ACTIONS.WRITE`.

`programmes` (`PORTFOLIO.READ`; `GET /dashboards/programmes`): planning and records need `ACTIONS.WRITE`; a budget is approved by a second person with `SUPPLY.APPROVE`.

`reputation` (`LEASING.READ`; `GET /dashboards/reputation`): every action needs `MARKET.WORK`.

`conduct` (`CONDUCT.READ`; `GET /dashboards/conduct`): restricted by `CONDUCT.READ`; every action needs `CONDUCT.WORK`. Single cases are listed only with one property in view.

`accommodations` (`ACCOMMODATION.READ`; `GET /dashboards/accommodations`): restricted by `ACCOMMODATION.READ`; work needs `ACCOMMODATION.WORK` and a decision is approved by a second person with `ACCOMMODATION.DECIDE`.

`network` (`OPERATIONS.READ`; `GET /dashboards/network`): tickets, upgrades and notices need `ACTIONS.WRITE`; credits need `SUPPLY.WORK`.

`access` (`OPERATIONS.READ`; `GET /dashboards/access`): every action needs `ACTIONS.WRITE`; a replacement charge is approved by a second person with `COLLECTIONS.APPROVE`.

`sharedservices` (`OPERATIONS.READ`; `GET /dashboards/sharedservices`): every action needs `ACTIONS.WRITE`; a move to a central team is approved by a second person with `SUPPLY.APPROVE`.

`controls` (`CONTROLS.READ`; `GET /dashboards/controls`): restricted by `CONTROLS.READ`; work needs `CONTROLS.WORK` and a fix is signed off by a second person with `CONTROLS.SIGN`.

`supplychain` (`OPERATIONS.READ`; `GET /dashboards/supplychain`): every action needs `SUPPLY.WORK`; count adjustments, bulk buys and turn orders are approved by a second person with `SUPPLY.APPROVE`.

`campus` (`PORTFOLIO.READ`; `GET /dashboards/campus`): planning and records need `ACTIONS.WRITE`; admissions marketing needs `MARKET.WORK`.

Industry expansion V4 adds nine count rule kinds: `LISTINGS_MISSING_FEES_ABOVE`, `REQUESTS_UNREPLIED_ABOVE`, `PROGRAMME_THIN_ABOVE`, `LOW_REVIEWS_UNANSWERED_ABOVE`, `NETWORK_BREACH_DAYS_ABOVE`, `LIVE_FOBS_ABOVE`, `SERVICE_WORK_LATE_ABOVE`, `URGENT_PART_WAITS_ABOVE`, `LARGE_EVENTS_AHEAD_ABOVE`.

Industry expansion V4 screens in other apps: `GET /leasing/public/properties/{propertyId}/fees` (anonymous, rate limited) lists the approved mandatory monthly fees; `POST /living/asks` takes `ACCOMMODATION_ASK`, `LOCKOUT_REPORT` and `LOST_FOB`; `POST /crew/jobs/{jobId}/unit-records` also takes `PART_USED` and `DOOR_REPAIR`.

## Publishing outward (collaboration C9)

Staff (`PORTFOLIO.READ`, then `OPERATIONS.READ` for vendor jobs, `PARTNER.READ` for university packages and `INVESTOR.READ` with a vehicle grant for owners): `GET /publications/targets`, `GET /publications?kind=&targetId=`, `POST /publications/preview`, `POST /publications`, `POST /publications/{id}/withdraw`, `POST /publications/{id}/answers`. Owners (`INVESTOR.READ`, investor access domain): `GET /owner/publications`, `POST /owner/publications/{id}/acknowledge`, `POST /owner/publications/{id}/questions`. Vendors and partners read publications in `GET /crew/jobs` and the Connect evidence room, which also carry `replyNote`. A vendor may have three questions waiting. Starting values (untuned): 1000 characters; a Campus reply due after 2 working days.

`opportunities` (`PORTFOLIO.READ`; `GET /reviews/opportunities`, `GET /dashboards/opportunities`): read-only. Each source is read only with its own review's permission, so a kind the person may not read is absent. No amount is added across kinds. Starting value (untuned): a deposit is at risk 14 days before its deadline.

`GET /exceptions/{exceptionId}/plan` (`PORTFOLIO.READ`): the drafted action of the rule that raised the exception: title, details, due date, checklist steps, what to watch, the review that holds the work and the exception's owner. Read-only; 404 where no rule raised it. Due days are starting values, untuned (`Domain/RulePlans.cs`).

Tools added: `hold-sell` (`FINANCE.READ`; cap rate, selling cost, years, growth, discount) and `penalty-exposure` (any of `PORTFOLIO.READ`, `OPERATIONS.READ`, `RISK.READ`; each line only with its own). Both read-only. Starting values are untuned.

`benchmarks` (`PORTFOLIO.READ`; `GET /reviews/benchmarks?measure=`, `GET /dashboards/benchmarks`): `PHYSICAL_OCCUPANCY`, `LEASED_OCCUPANCY` or `NOI_MARGIN` (`FINANCE.READ`, else 403). `propertyId` picks one property out and does not narrow the comparison. Values are ratios of sums.

`GET /field-checks?propertyId=` (`OPERATIONS.READ`): the kinds of check with their items and answers, the chosen property's units, and recent checks with what needs attention. `POST /field-checks` (also `ACTIONS.WRITE`): every item of the kind answered once, not all `NOT_CHECKED`; 404 for a unit outside the person's properties. `GET|POST /crew/jobs/{jobId}/field/condition-checks` (`CREW.USE`): pest, water and unit checks on the technician's own job while on site.

## Handover, knowledge, roll-outs and health (collaboration C10)

Staff only. Reads need `PORTFOLIO.READ`; writes need `ACTIONS.WRITE`.

Handover: `GET /handovers`, `GET /handovers/options`, `GET /handovers/preview?propertyId=`, `GET /handovers/{id}`, `POST /handovers`, `POST /handovers/{id}/answer`, `POST /handovers/{id}/withdraw`. Offering another person's work needs `RESPONSIBILITY.MANAGE`. Accepting moves duties, exception ownership, case lead (whole property only), Slack channel ownership and saved answers; actions are listed, not moved. It grants no access.

Knowledge: `GET|POST /knowledge`, `PUT /knowledge/{id}`, `POST /knowledge/{id}/retire`, `GET /knowledge/earlier?question=`, `GET /knowledge/search?q=` (saved answers, staff conversations, decisions asked of or by the reader, announcements; each through the record's own access rule), `GET /cases/{id}/seen-before`, `GET /case-templates/saved`, `POST /cases/{id}/template`, `POST /case-templates/saved/{id}/decide` (`RESPONSIBILITY.MANAGE`, never the proposer). A company-wide answer needs `RESPONSIBILITY.MANAGE`.

Roll-outs: `GET /roll-outs`, `GET /roll-outs/{id}`, `POST /roll-outs` (accepts `Idempotency-Key`; 2 to 20 properties; one action each under one initiative code, in one transaction).

Health: `GET /communications/health?days=` (`RESPONSIBILITY.MANAGE`): process measures as ratios of sums, grouped by kind or property, never by person.

Winston tools added: `waiting_on`, `case_catch_up`, `who_handles`, `saved_answers`, `draft_note`. All read-only; none returns text people wrote about a case or conversation.

Starting values (untuned): answer title 120, question 300, answer 1500, review after 180 days; handover note 500; 25 search hits, 5 earlier answers, 5 seen-before cases.

## Planners, process times and the value record (industry expansion V6c to V6e)

| Route | Permission | What it does |
| --- | --- | --- |
| `GET /planners` | any planner's read permission | Planners the caller may use and recent accepted plans |
| `POST /planners/{plannerCode}/propose` | that planner's read permission | A proposal: goal, constraints, lines and what could not be satisfied |
| `POST /planners/{plannerCode}/accept` | that planner's accept permission | Works the proposal out again and saves only the kept keys; no line content is taken from the client |
| `GET /process-time` | OPERATIONS.READ | Days by step and team, waiting and returns, and two figures around a recorded change. No person |
| `GET /value-record` | PORTFOLIO.READ | Findings from the reviews the caller may read, by quarter. Measured, estimated and not known are kept apart |
| `POST /value-record/refresh` | PORTFOLIO.READ and ACTIONS.WRITE | Records new findings from the opportunity board and judges changed ones |

Planner starting values are named constants in `Metrics/Planners.cs` (`PlannerDefaults`) and are untuned. The history behind process times, and the earlier value record, are invented seed data.

## Fields added for the pictures (visual pages VP13)

No new route. Responses gained these fields.

| Response | Fields |
| --- | --- |
| Day board | `visits[].startMinute`, `endMinute` (window hours are starting values, untuned: morning 08:00 to 12:00, afternoon 12:00 to 17:00, any time 08:00 to 17:00) |
| Desk workspace | `bookings[].startMinute`, `endMinute` |
| Resident events, move-out | `capacity` beside `spotsLeft` and `remaining` |
| Turn board | `items[].floorNumber` |
| Family payer authority, guaranty | `asOf` |
| Applicant workspace | `stagesAhead` |
| Living manager workspace | `measures[].percent`, `numerator`, `denominator` (absent when unavailable) |
| Assistant answers | evidence row `number` |
| Leasing manager measures | `sections[].tables[].series` |
| Season | `run.weeks` (running totals) |
| Predictions | `misses` (the latest 12 past periods, a starting value, untuned) |
| Automations | `history` (the latest 60 drafts in any state) |
| Marketing dashboard | widget `campaign-river`, type `RIVER` (up to 40 campaigns) |

## DataScope (DS0 to DS8)

Self-service exploration (`datascope-plan.md`, ADR-020). `DATASCOPE.USE` opens it and each dataset also needs its own permission. The screen is `/datascope`.

| Route | Needs | What |
| --- | --- | --- |
| `GET /datascope/datasets` | DATASCOPE.USE | Datasets the caller may explore, with their fields, figures and limits |
| `POST /datascope/query` | DATASCOPE.USE and the dataset's permission; FINANCE.READ for a money figure | Runs an analysis spec. A POST because the spec is a document; it changes nothing. Audited with the spec, never the results. A filter with `exclude` leaves its members out. The answer carries `freshness` (from `ops.DatasetRefresh`: worst status, oldest load, whether the period is complete); an export names the filtered members and each figure's formula and repeats the freshness |
| `GET /leasing/team/datascope/datasets`, `POST …/query` | LEASINGTEAM.MANAGE or LEASINGTEAM.MARKETING | The leasing team's own datasets (funnel; marketing spend for marketing) at assigned properties. No staff dataset |
| `GET /living/team/datascope/datasets`, `POST …/query` | LIVINGMANAGE.USE | Service requests, community events and amenity use at assigned properties. No staff dataset |
| `GET /crew/datascope/datasets`, `POST …/query` | CREW.USE; administrator, dispatcher or supervisor | The person's own company's jobs. No worker, resident or amount |
| `GET /connect/datascope/datasets`, `POST …/query` | CONNECT.USE; an agreement in force that permits the data product for the role | Approved reporting package figures and due obligations of the person's own organization; queries are narrowed to the permitted agreements |
| `POST /datascope/explain` | As for a query | `{spec, measure}`; the spec needs a `compare`. Ranks up to 6 cuts by how concentrated the change is, 5 members each; a ratio is split into mix and rate. Says where, never why. Audited |
| `POST /datascope/method` | As for a query | `{spec, method, measure, field, by, peers, against, paceShiftPoints, rentChangePercent, offlineBeds}`; COMPARE, BRIDGE, CONTRIBUTION, FUNNEL, TREND, PACE, DISTRIBUTION (days figures of work and turns: histogram, box plot of members with at least 5 rows) or RELATIONSHIP (`measure` up, `against` across, up to 60 points, a correlation only from 5) or COHORT (FUNNEL: share reaching TOURED, APPLIED or LEASED within 1 to 6 months of 30 days, by inquiry MONTH or QUARTER, blank until the whole cohort has had that long; RENEWALS: the campaigns side by side), WHATIF (FUNNEL or LEASES: `paceShiftPoints`, `rentChangePercent`, `offlineBeds` on the leasing-pace baseline; also needs PORTFOLIO.READ, LEASING.READ and FORECAST.MANAGE; HYPOTHETICAL, nothing saved) or OUTLOOK (OCCUPANCY: the latest published forecast over exactly the same properties, else the live BASELINE) over the spec's filters, period and comparison. Figures, charts, a table and notes. Bridge steps 8, chart items 30, peer group of at least 3 (all untuned). Audited |
| `POST /datascope/drillthrough` | As for a query; money columns need FINANCE.READ where the figures do | `{spec, measure, cell}`; `cell` holds one value per field of the figure. Returns the rows behind it (at most 200, with the total), each with a record page where the caller may open one. Audited |
| `GET`, `POST /datascope/sets`, `DELETE /datascope/sets/{setId}` | DATASCOPE.USE | Saved property sets of the caller: `{name, propertyIds}`, 2 to 100 properties in their scope, at most 20 sets (untuned). Holds no people and gives no access; applied as an ordinary property filter. Save and delete are audited |
| `GET`, `POST /datascope/analyses`; `GET`, `PUT`, `DELETE /datascope/analyses/{analysisId}` | DATASCOPE.USE; a starter also DATASCOPE.PUBLISH | Saved analyses (the screen's address) and stories (1 to 12 captioned addresses), at most 50 per person (untuned). PERSONAL, TEAM (opens and is listed for the holders of one team role, `teamRoleCode`), SHARED (opens by link) or STARTER (also listed). Carries an optional description (500), intended use (300) and notes for readers (2,000). Never a figure; opening runs under the reader's own access, and is refused where they could not run it. A PUT replaces the whole item |
| `GET /datascope/analyses/{analysisId}/versions` | DATASCOPE.USE; owner only | The arrangements that changes replaced, newest first, at most 20 (untuned). Restoring is an ordinary PUT |
| `governance` on each figure of `GET /datascope/datasets` | As the catalogue | Owner role, certification (CERTIFIED, ILLUSTRATIVE, NOT_CERTIFIED), definition version, effective date (1 December 2026, untuned) and limitations. A figure naming a metric takes that metric's owner and certification; any other is not certified, with an untuned owner by dataset (`FigureRules`) |
| `POST /actions` with `analysisAddress` | ACTIONS.WRITE | Links an action back to a DataScope analysis (codes and member keys, never a figure); returned on the action |
| `POST /automations` and `/automations/dry-run` with `watch` | AUTOMATION.MANAGE, and the figure's own permissions | "Watch this": a figure above or below a limit, per property, over the latest whole month; dry run covers three. Drafts, history and notices only for people who may read the figure; switching on needs that too, by a second person |
| `POST /datascope/export` | As for a query, and REPORTS.EXPORT | `{spec, format}`; CSV, XLSX or PDF of the pivot as the exporter sees it. Audited |
| `POST /datascope/draft` | DATASCOPE.USE; the model path also AI.USE | `{question, current}`; reads words into a spec and runs no analysis. Grammar without a key, otherwise one `draft_analysis` tool call with the grammar as fallback. Returns the spec, what was understood, unused words and other readings. At most 500 characters; the text is not stored |
| `POST /datascope/look` | As for a query | A spec; returns up to 3 cards (GAP, CHANGE, RUN) on its first figure by property, each with the spec that opens it. Thresholds untuned. Audited |
| `POST /datascope/summary` | As for a query; Winston's wording also AI.USE | A spec without a method; run again for the caller. Returns `sentences`, `filters`, `freshness`, the period and `mode` (`RULES` or `MODEL`). Wording with a number not in the result, or a claimed cause or outcome, is replaced by the fixed sentences. Audited; no text stored. Limits untuned |
| `POST /datascope/tieout` | As for a query | The same totals worked out as the Finance, Leasing or Facilities page does them: `MATCH`, `DIFFERENT` or `NOT_COMPARABLE` with the reason |

A spec also takes one `compare` (`BUDGET`, `FORECAST`, `PRIOR_YEAR`, `PRIOR_PERIOD`) or one `lens` (`SHARE`, `RANK`, `RUNNING`, `INDEX`, `PER_BED`, `PER_OCCUPIED_BED`), as the dataset lists them. A compared cell carries `compare`, `change` and `changePercent`; a budget with no line is absent, not 0. A lensed cell keeps the figure it came from in `numerator`.

Datasets added in DS2: `RESULTS` (operating results, FINANCE.READ; complete months only; expense, revenue, NOI and NOI margin by place, month, section, category and account) and `FUNNEL` (leasing funnel, LEASING.READ; prospects by place, inquiry month and source, with how far each had got by the as-of date, with no conversion window).

A spec holds registry codes and member keys only: `dataset`, `method` (only `PIVOT`), `rows` (up to 3), `columns` (up to 2), `measures` (1 to 8), `filters` (up to 200 values each, 1,000 in all; no date before 2000), `period` (`basis` OPENED or COMPLETED for maintenance work; default the last 12 months), `sort`, `top`, `asOfDate` (never later than today).

In the result, rows are a tree in display order with subtotals at each level, `cells[column][measure]`, then row totals, column totals and a grand total. A ratio is computed from summed parts at every level; one with nothing to divide by has no value. Rows past 500 and columns past 24 are summed into "Other" and the response says so. The limits and the default period are starting values, untuned.

Dataset added in DS6b: `RENEWALS` (renewal cohorts, LEASING.READ; beds that could renew and the shares offered, accepted, signed, declined and pending, by place and campaign; default period 60 months).

Datasets added in DS6c: `SERVICE` (resident service requests, OPERATIONS.READ; requests, hours to first reply, replied and escalated shares by place, opened month, topic, channel and outcome) and `FEEDBACK` (resident surveys, LEASING.READ; responses and average scores by place and complete month). Both carry `minimumGroup` 5 (untuned): a smaller group, and as many others as stop it being subtracted from a total in the same result, has no value (reason `SmallGroup`); they offer no comparison, lens, drill-through or explain. Comparing two different queries is not protected.

Datasets: `WORK` (maintenance work, OPERATIONS.READ): 12 fields, 8 figures. The two cost figures also need `FINANCE.READ`, as cost by vendor does on the procurement pages: without it they are not listed and a query naming one is refused (403).
