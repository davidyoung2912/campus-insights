# About site: selling the value

| Part | What | Status |
|---|---|---|
| V1 | Merge Product and Operations; group the technical pages | Built |
| V2 | Story page: one problem followed to the end | Built, not yet checked in a browser |
| V3 | Value calculator page | Built, not yet checked in a browser |
| V4 | Live previews: scorecard, Winston exchange, two-person approval | Built, not yet checked in a browser |
| V5 | Strengths: yardsticks, the 28 warning rules, forecasts scored | Built, not yet checked in a browser |
| V6 | Same content, easier to read: long pages folded into tabs, tour tracks, a next page on each | Built, not yet checked in a browser |
| V7 | "Try as this role" on roles and tour stops; a warning threshold to drag | Built, not yet checked in a browser |
| V8 | "What brings you here?", a mini turn board, beds-to-target sliders, a link to calculator figures | Built, not yet checked in a browser |

## Summary

The About site describes the product more than it shows it, and had grown to 12 pages. Show one problem solved end to end, let visitors try things and put their own numbers in, and let buyers reach that before the technical pages.

## What the code does today

- Pages are listed in `src/features/about/domain/content.ts` (`SITE_PAGES`) and routed in `ui/AboutSite.tsx`.
- `ui/ChartGallery.tsx` is the only live preview.
- The warning rules are named in `db/seed/` and typed in `server/CampusInsights.Api/Domain/ExceptionRules.cs`.

## Proposals

Front end only, made-up figures, no API calls. Previews that are scripted say so. The calculator uses only what the visitor types, never claims the app delivers the amount, and never adds unlike amounts together.

## Phases

V1 to V5 in one run, then V6. V6 changed the earlier idea of cutting: the user asked to keep the coverage, so sections fold into tabs. Only the Overview's duplicate link grid was merged away.

## Risks

- A preview can drift from the real behaviour. The scorecard and charts reuse the app's components; `src/gates/about.test.ts` checks the rule list.
- The calculator does arithmetic in the browser. It is marketing arithmetic on the visitor's own inputs, not a KPI, and sits in a framework-free module with tests.

## Open decisions

None.
