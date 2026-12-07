/** Treemap geometry from one series (d3-hierarchy lays the tiles out; nothing is drawn here). Each present, positive value is a tile whose area is its share of the total. See ADR-013. */
import { hierarchy, treemap, treemapSquarify } from 'd3-hierarchy'
import type { ChartSeriesInput } from './chart'
import { isNumber } from './format'

export interface Tile { label: string; value: number; share: number; x: number; y: number; width: number; height: number; index: number }

/** Tiles inside a width by height box, largest first. A missing, zero or negative value has no tile. */
export function treemapTiles(series: ChartSeriesInput | undefined, width: number, height: number): Tile[] {
  if (!series) return []
  const parts = series.points.flatMap((p, index) => (isNumber(p.y) && p.y > 0 ? [{ label: p.label ?? String(p.x), value: p.y, index }] : []))
  const total = parts.reduce((a, p) => a + p.value, 0)
  if (!parts.length || total <= 0) return []
  const root = hierarchy<{ children?: typeof parts; value?: number }>({ children: parts }).sum((d) => d.value ?? 0).sort((a, b) => (b.value ?? 0) - (a.value ?? 0))
  treemap<{ children?: typeof parts; value?: number }>().tile(treemapSquarify).size([width, height]).paddingInner(2).round(true)(root)
  return (root.leaves() as unknown as { x0: number; y0: number; x1: number; y1: number; data: (typeof parts)[number] }[]).map((l) => ({
    label: l.data.label, value: l.data.value, share: l.data.value / total, x: l.x0, y: l.y0, width: l.x1 - l.x0, height: l.y1 - l.y0, index: l.data.index,
  }))
}

/** Whether a tile is big enough to print its label inside (otherwise the legend list carries it). */
export const tileFitsLabel = (t: Tile): boolean => t.width >= 56 && t.height >= 28
