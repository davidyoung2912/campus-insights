# ADR-019: depth in pictures is hand-built isometric SVG and CSS

Status: accepted (22 December 2026). Builds on ADR-012 and ADR-013.

## Context

The showcase pictures (docs/visual-pages-plan.md) use depth to draw the eye. A WebGL or 3D library would add weight and lose keyboard reading, themes, contrast checks, table views and print.

## Decision

Depth is isometric or parallel SVG and CSS, with no new library (`src/shared/visual/logic/iso.ts`).

| Element | Rule |
| --- | --- |
| Projection | Isometric or parallel only; no perspective on anything that carries a value, so equal values look equal |
| Faces | The front edge is measured from a zero baseline; top and side faces are shading from the same theme colour |
| Never | 3D pie or donut, foreshortened axes, depth meaning a number, a tall block hiding another |
| Light | One light source and soft shadow; a raised, glowing state for the chosen mark |
| Motion | Once, on first view; off with Reduce motion or the device setting |
| Flat | High contrast, forced colours and print draw flat; a switch kept per device offers it everywhere |
| Tilt | Three fixed views, by buttons; no free rotation |
| Small screens | A named cap on blocks per view (`MAX_BLOCKS`, untuned) |

## Consequences

A node test holds equal values to equal measured heights in every view. Each depth picture is its own lazy chunk. In the flat view Skyline and Stairs draw as bars and Terrain and Building as tiles, so no value depends on a face that is not there.
