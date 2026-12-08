import { normaliseFilters } from '../../api/queryKeys'
import type { DashboardData } from '../../api/types'
import { toAnalyticsFilters, type ContextSelection } from '../../context/contextModel'

/**
 * The query a dashboard page sends for the context bar's selection. The comparison choice is display state: the dashboards always carry the
 * prior-year variance, so it is not sent (and does not split the cache). Empty values are dropped.
 */
export function dashboardQuery(selection: ContextSelection): Record<string, string> {
  const { comparison: _comparison, ...rest } = toAnalyticsFilters(selection)
  return normaliseFilters(rest)
}

const NO_YARDSTICK = { sourceCode: 'NONE', statusCode: 'NONE', text: 'No target set' } as const

/** The dashboard with every card's comparison removed (variance, prior value, trend, label), for the "No comparison" choice. Other fields are untouched. */
export function withoutComparison(d: DashboardData): DashboardData {
  const strip = (kpis: DashboardData['kpis']) => kpis.map((k) => ({ ...k, metric: { ...k.metric, variance: undefined, varianceUnit: undefined, priorValue: undefined, trend: 'UNKNOWN' as const, comparisonLabel: undefined, yardstick: k.metric.yardstick?.sourceCode === 'PRIOR_YEAR' ? NO_YARDSTICK : k.metric.yardstick } }))
  return { ...d, kpis: strip(d.kpis), widgets: d.widgets.map((w) => (w.kpis ? { ...w, kpis: strip(w.kpis) } : w)) }
}

/** Applies the context bar's comparison choice to a dashboard. */
export const applyComparison = (d: DashboardData, selection: ContextSelection): DashboardData => (selection.comparison === 'NONE' ? withoutComparison(d) : d)
