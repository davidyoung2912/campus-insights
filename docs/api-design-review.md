# API design review

Date: 2026-12-15. Scope: `server/CampusInsights.Api` (C# structure, data usage, performance, security).

**Method and limits.** Read `Program.cs`, `Auth/`, and sampled the endpoint, store and service layers and the SQL composition. No `dotnet` build, no API calls and no SQL were run, so the performance points are reasoned from the code, not measured. Not all 54k lines were read; counts are indicative.

**Overall.** The security fundamentals are strong for a demo app. The weaker areas are per-request overhead and a few layering inconsistencies.

## Strengths

- **SQL composition.** Every interpolated SQL string traced inserts only constants (column lists, scope fragments). `ReferenceStore` interpolates `q.OrderBy` from an allow-list. The CDC provider interpolates `{instance}` after a regex and registry check.
- **Auth.** HS256 pinned; issuer, audience and lifetime validated; token carries only `sub` and roles. Each token is re-checked against current user status and session-valid-from time; a store outage returns 503, not 401. A dummy hash equalises timing for unknown accounts and every sign-in failure looks the same. Refresh tokens rotate with reuse detection that revokes the family. The opt-in cookie header doubles as the CSRF guard.
- **Authorization.** Fallback policy is authenticated-only; permissions come from the database, not the token; `PermissionFilter` also keeps product audiences apart.
- **Errors.** One problem-details shape with a correlation ID; no stack or SQL detail in responses.
- **Public IDs.** No `long ...Key/Id` fields found in `Contracts/`.

## Findings

### High

**1. Anonymous endpoints, login and refresh share one rate-limit bucket.**
All 13 anonymous routes use the `LoginLimiter` policy (login, refresh, 11 leasing-public routes, 2 family-invitation routes): fixed window, 10 per minute, partitioned by IP only (`Program.cs:327-345`). A prospect browsing properties and booking a tour can lock themselves out of sign-in, and everyone behind one NAT or proxy shares the budget. The global limiter has the same flaw for anonymous traffic.
*Fix:* a separate, higher-limit policy for public browse routes; keep the tight policy for login, refresh, lead and question creation, and invitation acceptance.

**2. No `UseForwardedHeaders`.**
The app sits behind a Vercel rewrite and a Visual Studio publish host, and nothing configures forwarded headers. `RemoteIpAddress` is then the proxy's address, which makes finding 1 worse. Trusting `X-Forwarded-For` blindly would let anyone spoof it.
*Fix:* configure `ForwardedHeadersOptions` with known proxies or networks; add the middleware before `UseRateLimiter`.

**3. Three database round-trips on every request before any business query.**
`OnTokenValidated` calls `FindByPublicIdAsync` (`ConfigureJwtBearer.cs:55`); `PermissionFilter` calls `ICurrentUser.LoadAsync`, running the same query again (`CurrentUser.cs:17`); `AccessService.PermissionsAsync` runs a permissions query. There is no `IMemoryCache` or output cache anywhere.
*Fix, cheap:* store the `UserRecord` from `OnTokenValidated` in `HttpContext.Items` and have `CurrentUser` read it (removes one query per request).
*Fix, larger:* cache permissions per user for 15 to 30 seconds, invalidated on grant or revoke; short cache for reference data (regions, markets, universities, campuses), keyed by user and as-of date.

**4. `app.fnAllowedProperty` cost is unverified.**
It appears in about 127 queries and is joined into nearly every read. If it is not an inline table-valued function, it may cost far more than it looks. The schema defines 285 indexes, but that cannot be judged from the C# alone.
*Action:* run `SET STATISTICS IO` on the Home dashboard, finance summary and exceptions list as a medium-privileged user and confirm the function is inline. Everything after this depends on whether it is a real cost.

### Medium

**5. Layering is inconsistent.**
10 of 74 endpoint files inject stores directly (`AiEndpoints`, `AnalyticsEndpoints`, `ChartLoopEndpoints`, `DevelopmentGateEndpoints`, `ForecastEndpoints`, `IdentityEndpoints`, `ReferenceEndpoints`, `ReportEndpoints`, `ScenarioEndpoints`, `WorklistDashboardEndpoints`); the other 64 go through services. Endpoints call `current.LoadAsync` 317 times and use `u.Id` (the internal BIGINT) 117 times, passing it through services and stores. That conflicts with the rule that internal keys stay in the trusted data-access layer. They do not reach responses, but they travel the whole stack. Only one service injects `ICurrentUser`.
*Fix:* move the direct-store cases behind services; build one `Caller`/scope object (user key, `now`, as-of) per request and inject it.

**6. Stores live in two places.**
`Data/` has 63 store files and `Metrics/` has 12 (`FinanceStore`, `LeasingStore`, and others); `Dapper*` classes appear in 8 folders.
*Fix:* make `Data/` the one home and move `Metrics/*Store.cs`.

**7. Paging has two shapes and two error behaviours.**
Some lists return `{items, hasMore}` and clamp silently (`ReportEndpoints`, 1 to 100); others return total plus skip/take and throw 422 on a bad `pageSize` (`ActionService`); `ForecastEndpoints` clamps to its own `MaxListSize`.
*Fix:* one `PageRequest` and one `Page<T>` contract; reject out-of-range values with 422 so client bugs are not hidden.

**8. No resilience for transient SQL failures.**
No retry and no handling of deadlock error 1205, with 106 `BeginTransaction` calls and several `Serializable` transactions (leasing public and prospect, community). A deadlock currently surfaces as a 500.
*Fix:* a small retry for 1205, 1222 and transient connection errors on the serializable write paths; map exhausted retries to 503 with `Retry-After`.

**9. Default 30-second Dapper command timeout everywhere except demo reset.**
Dashboard builds, workbook export and forecast backtests run on request threads under it.
*Fix:* explicit timeouts per call class (for example 15 s interactive, longer for export jobs); use the existing `TimedConnection` for slow-query logging.

**10. Swagger UI and the OpenAPI document are served in production.**
A documented decision over synthetic data, but it publishes every endpoint, including admin and simulator routes, to anonymous visitors.
*Fix:* gate behind a config flag that defaults to on only in Development and Demo.

**11. The real-time hub accepts the access token in the query string.**
Limited to `/hubs` paths and the standard approach, but the token can land in proxy or host access logs.
*Fix:* make sure the host does not log query strings; keep the 15-minute token lifetime.

### Low and consistency

- **Time.** `DateTime.UtcNow` is used directly in `ConnectStore`, `ConnectRelayStore` and some Mycroft files, bypassing `IClock` (24 occurrences; several are legitimate, such as the clock implementation and `StageWorker` start time).
- **No response compression.** Enable Brotli and gzip for `application/json`.
- **No conditional requests.** All API responses are `no-store` with no ETags. Right for scoped business data, but near-static responses (`/winston/pages`, glossary, metric catalogue) could use `ETag` plus `private, max-age`.
- **Buffered Dapper reads.** 310 `QueryAsync` calls and 609 `.ToList()`/`.ToArray()`, none unbuffered. Fine for bounded dashboards; check any list without `TOP` or `FETCH`, especially exports.
- **Account-lock DoS.** Five wrong passwords lock a known account for 15 minutes. The per-IP limiter helps only once finding 2 is fixed. Consider a per-account-and-IP lock key.
- **Status-code literals** such as `"ACTIVE"` and `"DISABLED"` in `AuthService` and `ConfigureJwtBearer`; use constants.
- **Audit coverage.** 54 service files reference the audit log. The ones that do not (`ExportService`, `ToolService`, `KpiService`, the Winston services) are mostly reads. Confirm that data downloads are audited, not just job creation.

## Suggested order

1. Rate limiting: separate public-browse policy (1), then forwarded headers (2).
2. Request overhead: reuse the user from token validation, then a short permission cache (3).
3. Query plans for `fnAllowedProperty` on the three heaviest screens (4).
4. Deadlock and transient retry on the serializable transactions (8).
5. Consistency work: caller-scope object, store folder consolidation, one paging contract (5, 6, 7).

## Status

First easy changes made (built by the user, not yet compiled by Claude):

- Finding 1: anonymous read-only leasing routes use a new `browse` limiter (`RateLimit:PublicBrowsePerMinute`, default 120, untuned); login, refresh, writes, tour lookup and invitations stay on the tight one.
- Finding 3 (cheap part): token validation leaves the loaded user in `HttpContext.Items` and `CurrentUser` reuses it, saving one query per request.
- Low item: response compression (Brotli and gzip) for JSON, including problem details.

- Low item: user status literals replaced by `UserStatuses`.
- Finding 10 (part): `Swagger:Enabled` (default true, so nothing changes until it is set false).

Still open: findings 2, 4 to 11 and the rest.
