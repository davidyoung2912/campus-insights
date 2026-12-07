/** Flow layout from chart series (d3-sankey lays out; nothing is drawn here). Each category (x) is a source, each series an outcome, each positive value a link. See ADR-013. */
import { sankey, sankeyLinkHorizontal } from 'd3-sankey'
import { categories, valueAt, type ChartSeriesInput } from './chart'
import { isNumber } from './format'

export interface FlowNode { id: string; label: string; side: 'source' | 'outcome'; value: number; x: number; y: number; width: number; height: number }
export interface FlowLink { source: string; target: string; value: number; path: string; width: number; label: string }
export interface Flow { nodes: FlowNode[]; links: FlowLink[]; total: number }

/** Null when no link has a positive value. Sources and outcomes are ordered as given; a missing or non-positive value makes no link. */
export function flowLayout(series: readonly ChartSeriesInput[], width: number, height: number): Flow | null {
  const cats = categories(series)
  const links: { source: number; target: number; value: number }[] = []
  const ids = [...cats.map((c) => `s:${c}`), ...series.map((s) => `o:${s.id}`)]
  cats.forEach((c, ci) => series.forEach((s, si) => {
    const v = valueAt(s, c)
    if (isNumber(v) && v > 0) links.push({ source: ci, target: cats.length + si, value: v })
  }))
  if (!links.length) return null
  const used = new Set(links.flatMap((l) => [l.source, l.target]))
  const index = new Map<number, number>()
  const nodes = ids.flatMap((id, i) => (used.has(i) ? [{ id, i }] : [])).map((n, k) => { index.set(n.i, k); return { name: n.id } })
  const graph = sankey<{ name: string }, object>().nodeWidth(14).nodePadding(10).extent([[0, 0], [width, height]])({
    nodes,
    links: links.map((l) => ({ source: index.get(l.source) as number, target: index.get(l.target) as number, value: l.value })),
  })
  const labelOf = (id: string) => (id.startsWith('s:') ? id.slice(2) : series.find((s) => `o:${s.id}` === id)?.name ?? id)
  const path = sankeyLinkHorizontal()
  return {
    total: links.reduce((a, l) => a + l.value, 0),
    nodes: graph.nodes.map((n) => ({ id: n.name, label: labelOf(n.name), side: n.name.startsWith('s:') ? 'source' : 'outcome', value: n.value ?? 0, x: n.x0 ?? 0, y: n.y0 ?? 0, width: (n.x1 ?? 0) - (n.x0 ?? 0), height: (n.y1 ?? 0) - (n.y0 ?? 0) })),
    links: graph.links.map((l) => {
      const s = l.source as unknown as { name: string }
      const t = l.target as unknown as { name: string }
      return { source: s.name, target: t.name, value: l.value, path: path(l) ?? '', width: Math.max(1, l.width ?? 1), label: `${labelOf(s.name)} to ${labelOf(t.name)}` }
    }),
  }
}
