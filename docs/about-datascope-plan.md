# About sites: DataScope pages and future design

## Status

| Phase | What | State |
| --- | --- | --- |
| A1 | DataScope page on Campus One and ten apps, right after Intelligence | built |
| A2 | What's Next design ideas for DataScope and Collaboration | built |
| A3 | DataScope introduced on the launcher, overview and welcome pages | built |
| A4 | Checks (test, lint, tsc, build, contrast) | built; all pass; not seen in a browser |

## Summary

DataScope has the same depth of About coverage as Collaboration, with worked examples drawn by the app's own charts over made-up figures. Both features' What's Next tabs carry design ideas for Campus One and for each app.

## What the code does today

- Page data: `features/about/domain/datascope/` (`insights.ts`, `teams.ts`, `proposed.ts`, `showcase.ts`), `suite/domain/datascope.ts`, ideas in `domain/future/`.
- Views: `about/ui/DataScopeViews.tsx`, `ScopeShowcase.tsx`, `FutureBands.tsx`, `suite/ui/SuiteDataScope.tsx`. Badge: `assets/logos/datascope-logo.webp`.
- Introductions: `shared/datascope/DataScopePromo.tsx`; who sees it on a welcome page: `features/constituent/domain/explorers.ts`.
- Gate: `src/gates/aboutDataScope.test.ts`.

## Proposals

Change a label when the product changes. Ideas are never labelled Built.

## Risks

- Some DataScope database scripts and .NET builds are not recorded as run (`datascope-plan.md`); the pages describe what is built in code.

## Open decisions

None. Campus Family has no DataScope page, following decision 1 of `datascope-plan.md`.
