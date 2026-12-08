# Data classification and offline policy

Status: written in Phase 6a (E18-S03). All data in Campus Insights is fictional and synthetic, but the product is built as if it were not, so the rules below are the ones a real deployment would need.

## Classes

| Class | Examples | Where it may live in the browser | Lifetime |
| --- | --- | --- | --- |
| **Public shell** | Built scripts, styles, fonts, icons, the entry page, the web manifest | Service-worker precache (versioned) | Until the next release replaces it |
| **Device settings** | Theme, contrast, motion, text size, last persona | `localStorage`, only through `shared/data/deviceStorage.ts` | Until the person clears it |
| **Session** | Access token | Memory only. The refresh token is an httpOnly cookie the script cannot read | Tab lifetime / token expiry |
| **Business data** | KPIs, dashboards, property and lease figures, scope and workspace payloads, anything from `/api/v1` | In memory only (the query cache). Never in the service worker, `localStorage`, `sessionStorage`, IndexedDB or the Cache API | Cleared on sign-out and on reload |
| **Diagnostics** | Error class, route name, build version | In memory, no business values, no internal keys | Tab lifetime |

## Row-level working lists (expansion batch 1)

The collections, turn board and maintenance pages list rows, where earlier pages only counted. The rules:

- A resident account is a code and a unit label. No name, contact detail or document is stored.
- Every list is for one property in the reader's scope and needs the page's own permission (`COLLECTIONS.WORK`, `OPERATIONS.READ`).
- These rows are business data: in memory only, never exported by these pages, never given to Winston.
- A page sent to a colleague carries its address and an optional note, never figures. It goes only to someone in the same access domain, who sees it with their own access.

## Offline behaviour

- The app shell opens offline (navigations fall back to `index.html`), shows a persistent "You are offline" note, and loads no figures. Figures load again when the connection returns.
- API calls are never answered by the service worker (`/api/` is denied in the navigation fallback and there is no runtime caching rule). A failed call shows the widget's error state; it never shows an older copy.
- "Data as of" stays visible on every widget, so a figure always says when it was computed.
- Nothing is queued for later. There are no offline writes in this product.

## Updates

The worker uses `registerType: 'prompt'`: a new version downloads in the background and the update banner offers "Update now". Nothing reloads by itself, so a half-chosen filter is never lost. Old precaches are removed on activation.

## Enforcement

- `pwa.config.ts` is the one place the worker is configured. `src/gates/pwa.test.ts` fails if a `runtimeCaching` rule or an `importScripts` file appears, if `/api/` stops being denied, or if the precache patterns could match data files.
- `deviceStorage.ts` is the only way to reach browser storage (checked by the architecture gate).
- The CSP allows only the app's own origin plus the configured API origin (`vite.config.ts`).

## Frozen snapshots

A snapshot stores the rows of one dashboard table as they were (property names and figures, never resident records or internal keys) in `app.PageSnapshot`. It is readable only by someone who may see every property it covers and holds the page's permission, and is immutable once kept.
