# UX design review: Campus Insights front end

Date: 2026-12-15. Scope: code reading plus `npm run build`. No browser testing, no runtime profiling, and no server review beyond a grep of cookie, CORS and header settings. Counts come from grep and are approximate. The lint run printed nothing beyond its header, so a clean result is not confirmed.

## Summary

The foundation is strong. The findings are mostly where newer areas drifted from the conventions the older ones set.

### What is already solid
- **Request layer:** all HTTP goes through one `createHttp` (single-flight refresh, renewal before expiry, timeout, every failure mapped to `ApiError`) in `shared/api/http.ts`. There is one `fetch(` call in the source.
- **Tokens and storage:** the access token lives in memory only; the refresh token is an httpOnly, Secure cookie; `localStorage` holds only a session marker. All browser storage goes through `deviceStorage.ts`.
- **Injection and caching:** no `dangerouslySetInnerHTML`, `eval` or `innerHTML`. The service worker caches the app shell only. API responses are sent with no-cache, nosniff and no-referrer.
- **Cache isolation:** query keys start with `['u', userId, 'p', persona]` and the cache is cleared on sign-out.
- **Page states:** `PropertySheet`, `SectionedPage` and `PageHeader` (81 users) give consistent page states. An early heuristic flagged Pricing, Turns and Collections as lacking loading and error handling; that was a false positive because `PropertySheet` handles them.

## Data security

| # | Finding | Severity |
|---|---|---|
| S1 | 31 query keys skip `queryKeys.*` and carry no user or persona: `['winston', 'agreements' \| 'open-exceptions' \| 'reports' \| 'recipient-candidates' \| 'assignees' ...]` in `ProposalFields.tsx` and `ProposalReview.tsx`, `['leasing-public', ...]`, the `...base` keys in the constituent hooks, and `['partner-outcomes', id]`. This contradicts the promise in the `queryKeys.ts` header comment. Mitigations: some use `gcTime: 0`, and sign-out clears the cache. Remaining exposure is a persona switch in one session (not checked whether a switch clears the cache). | Medium |
| S2 | The real CSP is a `<meta>` tag injected at build time. The Vercel header CSP only has `frame-ancestors`, `base-uri` and `object-src`. A meta CSP cannot set `frame-ancestors` or report violations, and the dev server has none. `style-src 'unsafe-inline'` is on, with about 45 `style={{}}` uses. | Medium |
| S3 | `ConnectRelayView.tsx:38` renders a server-supplied `l.url` as an `href` with no client-side scheme check. The server validates https at approval; the client should check too. | Low |
| S4 | Five or more mutations call `invalidateQueries()` with no key (Access, Notes, Family invitations, Vendor directory, Demo date). Mainly a performance problem (P2); it also refetches other personas' active views. | Low |
| S5 | Sign-out calls `queryClient.clear()`, but `last-visit:<userId>`, `compare-tray:<userId>` and the table, scroll and settings keys stay in `localStorage`. Probably intended, but whether `clearDeviceData()` runs on sign-out is unconfirmed, and what the compare tray stores on a shared device should be checked. | Low, to confirm |
| S6 | CORS uses `WithOrigins(...).AllowCredentials()`. Safe only while the origins list never contains `*` or a wildcard host; the source of `origins` was not checked. A startup assertion is advisable. | Low, to confirm |

## Data usage consistency

- **D1. Two key styles.** Older code uses `queryKeys.*(owner, ...)`; Winston, Leasing public, the Constituent apps and `demo` use hand-built arrays. `queryKeys.analytics()` has become a catch-all (service notices, AI catalogue, Mycroft admin, Winston use, chart loop), so the prefix-invalidation design no longer fits. This is probably why S4 happens.
- **D2. 60 `useQuery` calls sit inside `ui/` files instead of hooks.** `ProposalFields.tsx` has 10 in one component. `'winston','meeting-packs'` is defined in two files.
- **D3. No named freshness tiers.** `staleTime` takes 0, 30s, 60s, 5m and 10m across about 21 sites. A named table (live, session, reference) would make the choices reviewable.
- **D4. Several error-wording paths:** `saveProblem` (PropertySheet), `widgetState` (dashboards) and ad hoc handling in screens. The `ApiError` code taxonomy could drive one function.

## UX code structure consistency

- **U1. Three page-state patterns coexist:** `PropertySheet`, `DashboardBody` with `WidgetState`, and hand-rolled `isPending`/`isError` (about 275 mentions). The hand-rolled one is where drift lives (Mycroft, Studio and Teamwork screens).
- **U2. 111 raw `<button>` elements.** Many are legitimate chips and tabs, but the "every button with words has an icon" rule is only enforced for `Button`. A lint rule or gate test would close that.
- **U3. 40 `key={i}` or `key={index}` uses.** Risky on any sortable or filterable list (`ManagedTable` sorts).
- **U4. Large components:** `ChartWidget.tsx` (523 lines) and `ManagedTable.tsx` (462) mix state, layout and interaction. Two inline `Context.Provider value={{...}}` objects in `ConstituentApp.tsx:46,67` re-render all consumers each render.
- **U5. Content data in the UI tree.** `about/domain/next.ts` is 1,780 lines, `architecture.ts` 714, `engines.ts` 598. They drive the largest bundle (P3).
- **U6. `features/constituent` is 73 files for four products,** with per-app data in one `apps.ts`. It works now but is the next place to drift (see S1, D1).

## Performance

Build output (gzip): `index` 114 KB plus `react-vendor` 82 KB, about 196 KB before any screen, with zod in the entry chunk. Largest chunks: `AboutSite` 146 KB (447 KB raw), `ConstituentApp` 44 KB, `LivingTabPage` 19 KB (80 KB raw), `ChartWidget` 18 KB, `WinstonSheet` 15 KB.

- **P1. The service worker precaches 427 entries (7.8 MiB),** including the About, Living About and Mycroft admin chunks, so first install downloads everything. Precache the shell and common routes and use `CacheFirst` runtime caching for other `/assets`; this keeps the "no API in any cache" rule but needs `gates/pwa.test.ts` updated.
- **P2. Unscoped `invalidateQueries()`** (S4) refetches every active query after a write. With global `refetchOnWindowFocus: true` and 30s `staleTime`, a dashboard with many widgets refetches a lot.
- **P3. The About chunk is 447 KB raw.** Split marketing content per page or load on demand.
- **P4. Polling:** notifications, unread count and briefing each refetch every 5 minutes with `refetchOnWindowFocus: 'always'`, plus service notices at 5 minutes. Three requests could be one.
- **P5. Not measured:** `useMemo`/`memo` appear about 14 times and there is no list virtualization. Table sizes and widget re-renders on filter changes need React Profiler on Home and Finance.

## Suggested order of work

1. **Query keys (S1, D1, D2):** move the Winston, Leasing-public and Constituent keys into `queryKeys` with `owner`; add a gate test that fails on a raw `queryKey: [` outside `queryKeys.ts`.
2. **Scoped invalidation (S4, P2):** replace unscoped `invalidateQueries()` with `queryKeys.<area>(owner)` prefixes.
3. **Headers (S2, S3):** serve the full CSP as a response header on Vercel and the API's Swagger route; add a client-side https check on server-supplied hrefs.
4. **Precache and bundle (P1, P3):** trim the precache and split the About content; measure first-install bytes before and after.
5. **Cleanup (U1, U2, U3, D3, D4):** a shared query-state component, named stale tiers, one error-text function, and gate tests for icon-less buttons and index keys on sortable lists.

## Not reviewed

The working tree had uncommitted changes to `AuthService`, `ConfigureJwtBearer`, `CurrentUser`, the auth endpoints, `Program.cs` and `ExportJobRunner`, plus an untracked `docs/api-design-review.md`. None were reviewed; they overlap the cookie and session areas above.
