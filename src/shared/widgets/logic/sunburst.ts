/** Sunburst geometry for a two-level breakdown (group, then part). d3-hierarchy lays out the angles and d3-shape draws the arcs; nothing is calculated here. See ADR-013. */
import { hierarchy, partition, type HierarchyRectangularNode } from 'd3-hierarchy'
import { arc } from 'd3-shape'

export interface SunburstInput { group: string; part: string; value: number }
export interface Arc { depth: 1 | 2; group: string; label: string; value: number; share: number; path: string; groupIndex: number }

interface Node { name: string; value?: number; children?: Node[] }

/** Rings: depth 1 is the group (building), depth 2 its parts (floor plans). A part with no positive value gets no arc; a group with none gets none. Null when nothing is positive. */
export function sunburst(rows: readonly SunburstInput[], radius: number): Arc[] | null {
  const live = rows.filter((r) => r.value > 0)
  const total = live.reduce((a, r) => a + r.value, 0)
  if (!live.length) return null
  const groups = [...new Set(live.map((r) => r.group))]
  const root = hierarchy<Node>({ name: 'all', children: groups.map((g) => ({ name: g, children: live.filter((r) => r.group === g).map((r) => ({ name: r.part, value: r.value })) })) })
    .sum((d) => d.value ?? 0)
  const laid = partition<Node>().size([2 * Math.PI, radius])(root)
  const hole = radius * 0.28
  const ring = (depth: number) => hole + ((radius - hole) * (depth - 1)) / 2
  const out: Arc[] = []
  for (const n of laid.descendants() as HierarchyRectangularNode<Node>[]) {
    if (n.depth === 0) continue
    const d = n.depth as 1 | 2
    const path = arc()({ innerRadius: ring(d), outerRadius: ring(d) + (radius - hole) / 2 - 1, startAngle: n.x0, endAngle: n.x1, padAngle: 0.01 })
    const group = d === 1 ? n.data.name : (n.parent?.data.name ?? '')
    out.push({ depth: d, group, label: n.data.name, value: n.value ?? 0, share: (n.value ?? 0) / total, path: path ?? '', groupIndex: groups.indexOf(group) })
  }
  return out
}
