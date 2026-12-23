import type { ChartWidgetData, DashboardData } from '../../../shared/api/types'

type KpiCard = DashboardData['kpis'][number]

/**
 * The pinned properties on the percentage measures of their own property pages (docs/visual-pages-plan.md, VI1): a dumbbell for two, a profile for more.
 * One unit only, so the axes mean the same; only measures every property has a value for. Nothing is worked out here.
 */
export function compareChart(properties: readonly { id: string; name: string; kpis: readonly KpiCard[] }[]): ChartWidgetData | null {
  if (properties.length < 2) return null
  const value = (p: (typeof properties)[number], key: string) => p.kpis.find((k) => k.key === key && k.metric.unit === 'PERCENT')?.metric.value
  const shared = properties[0]!.kpis.filter((k) => properties.every((p) => typeof value(p, k.key) === 'number'))
  if (shared.length < 2) return null
  return {
    widgetType: properties.length === 2 ? 'DUMBBELL' : shared.length >= 3 ? 'RADAR' : 'BAR', title: 'Percentage measures side by side',
    series: properties.map((p) => ({ seriesId: p.id, name: p.name, unit: 'PERCENT', points: shared.map((k) => ({ x: k.title, y: value(p, k.key)! })) })),
  }
}
