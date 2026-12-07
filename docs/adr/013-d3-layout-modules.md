# ADR-013: d3 layout modules for treemap, Sankey and similar charts

- Status: Accepted
- Date: 2026-12-07
- Phase: visualisation plan (`docs/visualisation-and-seed-plan.md`), amends ADR-012

## Context

ADR-012 chose hand-built SVG over Recharts because a full library cost about 121 kB gzip, over the 60 kB screen-chunk budget, and drew a missing value as zero. It said to revisit "with a lighter library" if interaction needs grow. They have: the product should sell on its visuals, and treemap, Sankey, sunburst and chord layouts are real geometry we would otherwise write ourselves.

## Decision

Adopt the layout-only d3 modules `d3-hierarchy` (treemap, partition, pack), `d3-sankey` and `d3-shape` (curves, arcs, stacks). They compute positions; they draw nothing. We keep drawing every chart as our own React SVG, so theme tokens, the contrast checks, the keyboard explorer, the text alternative and the "View as a table" disclosure still apply to every chart.

Each chart that needs a module is a lazy chunk (`import()`), so the first-load budget (250 kB gzip) and the 60 kB screen-chunk budget in `scripts/check-bundle.mjs` still hold; the check stays the gate. A full charting library (ECharts, Nivo, Visx) is still not adopted: it would bring canvas or per-element output that undoes the accessibility work. Revisit only for maps or 3D.

Rules that do not change: a missing value is a gap, never zero; series differ by more than colour; every kind has a written summary and a data table; the server computes every number (the client only lays out figures the API returned).

## Consequences

Treemap, Sankey, sunburst, chord and smooth curves become cheap to add. Three small dependencies to keep patched (`npm audit` on the CI). Each new kind is still our work to make accessible. ADR-012 is marked amended; its hand-built SVG stays the default for the plot kinds (line, area, bars).
