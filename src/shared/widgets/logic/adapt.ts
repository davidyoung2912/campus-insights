/** Adapters from API payload shapes to the widgets' own input types. Pure. */
import type { ChartWidgetData } from '../../api/types'
import type { ChartSeriesInput } from './chart'
import { isNumber } from './format'

export function toSeries(chart: ChartWidgetData): ChartSeriesInput[] {
  return chart.series.map((s) => ({ id: s.seriesId, name: s.name, unit: s.unit, xUnit: s.xUnit, points: s.points.map((p) => ({ x: p.x, y: isNumber(p.y) ? p.y : null, label: p.label, target: p.target, route: p.route, low: p.low, high: p.high, size: p.size, group: p.group ?? undefined, q1: p.q1, q3: p.q3, outliers: p.outliers ?? undefined, px: p.px, py: p.py, links: p.links?.map((l) => ({ to: l.to ?? '', value: l.value, related: l.related })) })) }))
}

export interface RankingItem { label: string; value: number | null; unit: string; note?: string; route?: string }

/** Items read from a RANKING widget's free-form `items`; anything without a label is skipped. */
export function toRankingItems(items: readonly Record<string, unknown>[]): RankingItem[] {
  return items.flatMap((i) => {
    const label = typeof i.label === 'string' ? i.label : typeof i.name === 'string' ? i.name : null
    if (!label) return []
    return [{ label, value: isNumber(i.value) ? i.value : null, unit: typeof i.unit === 'string' ? i.unit : 'COUNT', note: typeof i.note === 'string' ? i.note : undefined, route: typeof i.route === 'string' ? i.route : undefined }]
  })
}

