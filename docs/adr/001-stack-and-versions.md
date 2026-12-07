# ADR-001: Stack and pinned versions

- Status: Accepted
- Date: 2026-12-06
- Phase: 0

## Context

The architecture document states a December 2026 baseline (React 19.3, TypeScript 6.0, .NET 10 LTS, SQL Server 2025) and says to reconfirm it. The peer project `princess` uses Vite, React, TypeScript, Oxlint and Vitest with plain CSS, a .NET 9 API, Dapper and SQL Server.

## Decision

Follow `princess`, with versions reconfirmed against the npm registry on 2026-12-06 and against the user's installed tools:

| Part | Version | Note |
| --- | --- | --- |
| Node | 22 (`.nvmrc`, `engines >=22`, CI) | Local Node is 24; both work. |
| React, React DOM | 19.3.1 | Latest. |
| React Router | 8.5.x | Same family as `princess`. |
| TypeScript | ~6.0.3 | **Not 7.x**, although 7.0.2 is the registry's latest: the docs and `princess` use 6.0, and the tool chain (Oxlint, Vite, Vitest plugins) is checked against it. Revisit as a separate upgrade. |
| Vite | 8.4.x, with `@vitejs/plugin-react` 6.3.x | |
| Vitest | 5.1.x, node environment | Component tests add `jsdom` and Testing Library in Phase 4b. |
| Oxlint | 1.96.x with react, typescript, oxc and jsx-a11y plugins | |
| Figtree | `@fontsource/figtree` 5.3.x | The `princess` face. |
| .NET | 9 (SDK 9.0.308) | The docs' .NET 10 LTS is not used; moving later is a version bump. |
| SQL Server | 2022 Developer 16.0.1000.6, compatibility level 160 | The user's existing instance. |

Dependencies are pinned by `package-lock.json`; CI runs `npm ci`. `vite-plugin-pwa`, TanStack Query, `openapi-typescript` and a chart library are added in the phase that first uses them.

## Consequences

TypeScript 7 (the native compiler) was tried on the Phase 0 scaffold on 2026-12-06: `tsc -b`, the build and the tests all passed. It is not adopted yet because `princess` and the docs are on 6.0 and `openapi-typescript` 7.13 (used in Phase 4a) declares a peer dependency of `typescript ^5.x`. Revisit after Phase 4b as its own commit, with a revert if the generated client or any plugin objects.

The docs' version table is superseded by this one. Upgrades (TypeScript 7, .NET 10) are their own change with the full verification run.
