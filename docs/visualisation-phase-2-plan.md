# Visualisation phase 2 plan

| Part | Scope | Status |
|---|---|---|
| A | Shared interaction: linked highlighting across charts, compare-to-pinned deltas, target ghost line, end labels, peak/low flags, legend solo, chart menu (SVG/PNG, copy as table, full screen), presentation mode | built (untested in a browser) |
| B | New chart kinds as honest alternative views: Bullet, Slope, Small multiples, Radar profile, Calendar heat map | built (untested in a browser) |
| C | KPI bullet strip, portfolio tile map (grouped by region), forecast fan chart | built (untested in a browser) |
| E | Drill-down insights and suggested next steps: each Show Me observation gets its contributing points (drill table) and rule-based next steps (open, filter, compare, ask the assistant), labelled as suggestions | built (logic and panel) |
| D | Styling pass (entrance motion, skeleton shaped like a chart, hatch patterns), CLAUDE.md and design-language notes | built, minus count-up numbers |

Resume from this file: each part lists its modules. Front-end only (no `dotnet`, no SQL). Verify with `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`. Nothing here is committed until the user asks.

## Summary

Charts today (`src/shared/widgets/`): line, area, columns, stacked, funnel, bars, donut, heat map, treemap, flow, scatter, sunburst, waterfall; brush zoom, legend toggle, pinned readout, keyboard explorer, drill links, Show Me insight panel. This plan adds the cross-chart layer and five more views, keeping the rules in `docs/design-language.md`: a view is offered only when it reads honestly for the data (`compatibleKinds`), every drawing has a text equivalent, a missing value is a gap never zero, colour is never the only cue.

## What the code does today

- `ChartWidget.tsx`: `Plot` draws line, area and columns; point `target` values reach `yScale` but are not drawn.
- `chartViews.ts`: `compatibleKinds` picks views by data shape; `KIND_LABEL`.
- `chartInteraction.ts`: pointer, key and readout maths.
- `KpiCard.tsx` has `targetValue` and `priorValue` available on `MetricValue` and draws neither.
- `RankingList.tsx` is a list only; the occupancy forecast (`features/forecast/ui/BaselineSection.tsx`) has `rangeLow` and `rangeHigh` per month and shows them as a table only.

## Proposals

- A. `logic/chartLink.ts` (page-level highlighted label, pure) with `ui/ChartLinkContext.tsx`; `chartInteraction.readoutAt` gains target and compare-to rows; `logic/chartAnnotate.ts` (end labels with collision avoidance, peak and low); `logic/chartExport.ts` + `ui/chartImage.ts` + `ui/ChartMenu.tsx`; `logic/presentation.ts` + `ui/PresentationMode.tsx`.
- B. `logic/bullet.ts`, `slope.ts`, `multiples.ts`, `radar.ts`, `calendar.ts`, each with a test and a lazily loaded `ui/*Chart.tsx`.
- C. `logic/kpiBullet.ts`, `logic/portfolioMap.ts`, `ui/PortfolioMap.tsx`, `logic/fan.ts`, `ui/FanChart.tsx`.

- E. `logic/chartNextSteps.ts` (pure): from an `Insight`, the chart kind, the series and the drill targets, returns the contributing points (ranked, with share of change or of total) and up to three next steps. Steps are fixed rules over the drawn numbers (a drop leads to "open the biggest contributor", a gap to "check the data feed", an outlier to "compare with peers"), never a new measure and never a claim about cause. Each step is a link to an existing screen or a page filter; the UI says "Suggested next step". Rendered in `InsightPanel` under the active observation.

## Decisions and risks

- No geographic map: the API carries no coordinates and adding them needs a schema change. The portfolio map is a tile map grouped by region and says it is not geographic.
- No gauge (weak form), no chord diagram, no box plot (no distribution data).
- Pinch zoom is not built; drag-to-zoom and range chips remain.
- Count-up KPI numbers are not built: server-formatted display values must not be re-derived in the client.
- Chart image export draws only what is on screen; the governed data export stays on the server (`/exports/table`).
- Nothing here was checked in a browser (project rule); layout is verified by tests of the geometry and by build.
