/**
 * The report builder's result as charts (docs/visual-pages-plan.md, VI7): one chart for each unit, so an axis means one thing. The values are the server's;
 * a measure without a value is left out, never drawn as zero. The table below stays the full answer.
 */
import type { ChartWidgetData } from '../../../shared/api/types'

interface BuiltReport {
  columns: readonly { key: string; label: string; unit: string }[]
  rows: readonly { name: string; values: Readonly<Record<string, number | null | undefined>> }[]
}

export function builderCharts(report: BuiltReport): ChartWidgetData[] {
  return [...new Set(report.columns.map((c) => c.unit))].flatMap((unit) => {
    const columns = report.columns.filter((c) => c.unit === unit)
    const series = columns.map((c) => ({
      seriesId: c.key, name: c.label, unit,
      points: report.rows.flatMap((r) => { const y = r.values[c.key]; return typeof y === 'number' ? [{ x: r.name, y }] : [] }),
    })).filter((s) => s.points.length > 0)
    return series.length === 0 ? [] : [{ widgetType: 'BAR', title: series.map((s) => s.name).join(', '), series } as ChartWidgetData]
  })
}
