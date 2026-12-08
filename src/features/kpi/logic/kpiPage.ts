/** Arranges the KPI page's figures for the shared chart and picks the work that belongs to the measure. Framework-free; it calculates no metric. */
import type { ActionItem, ChartWidgetData, ExceptionSummary, KpiDetailData } from '../../../shared/api/types'

/** The history as a chart, or null with fewer than two points. A missing value stays a gap, never zero. */
export function trendChart(detail: KpiDetailData): ChartWidgetData | null {
  if (detail.trend.length < 2) return null
  const unit = detail.definition.unit
  const series = (id: string, name: string, pick: (p: KpiDetailData['trend'][number]) => number | undefined) => ({
    seriesId: id, name, unit,
    points: detail.trend.map((p) => ({ x: p.label, y: pick(p) ?? (null as unknown as number) })),
  })
  const compared = detail.compareLabel && detail.trend.some((p) => typeof p.compare === 'number')
  return {
    widgetType: 'LINE', title: 'History', metricCode: detail.definition.code,
    series: [series('value', detail.definition.name, (p) => p.value), ...(compared ? [series('compare', detail.compareLabel ?? '', (p) => p.compare)] : [])],
  }
}

/** The exceptions raised on this measure, and the actions raised on those exceptions. */
export function relatedWork(metricCode: string, exceptions: readonly ExceptionSummary[], actions: readonly ActionItem[]) {
  const raised = exceptions.filter((e) => e.metricCode === metricCode)
  const ids = new Set(raised.map((e) => e.exceptionId))
  return { exceptions: raised, actions: actions.filter((a) => a.exceptionId && ids.has(a.exceptionId)) }
}
