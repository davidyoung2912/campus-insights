# ADR-012: Charts are hand-built SVG, not a chart library

- Status: Accepted; amended by ADR-013 (layout-only d3 modules for treemap, Sankey and similar)
- Date: 2026-12-06
- Phase: 4b (spike)

## Context

Phase 4b asked for a chart library spike with a bundle-size and accessibility comparison. The screens need line, area, bar, stacked bar and funnel charts, a gap (not zero) for a missing value, a text alternative, and a first-load budget of 250 kB gzip with 60 kB per screen chunk (`scripts/check-bundle.mjs`).

## Spike

One minimal line chart (axes and tooltip) bundled with esbuild, minified, production React, gzip:

| Option | Gzip | Over the React baseline (69 kB) |
| --- | --- | --- |
| Recharts 3.11 | 190 kB | about 121 kB |
| Hand-built SVG | 69 kB | 0 kB |

Recharts alone would exceed the 60 kB screen-chunk budget twice over. Its default output is an SVG that screen readers walk element by element, so a text alternative and a data table would still have to be written by hand. It also draws a null as zero or connects across it unless configured per series.

## Decision

Draw charts as plain SVG in `shared/widgets/ui/ChartWidget.tsx`. All geometry (scales, ticks, line segments with gaps, bars, funnel steps) and the written summary live in `shared/widgets/logic/chart.ts`, which is framework-free and unit tested. Each chart is hidden from assistive technology and described by a sentence plus a "View as a table" disclosure. Series differ by dash pattern as well as colour. There is no tooltip or zoom yet.

## Consequences

No dependency and no bundle cost. We own the maths and the drawing, so new chart types (scatter, targets) are our work. If interaction needs grow (brushing, zoom), revisit with a lighter library such as uPlot or visx and re-measure against the budgets.
