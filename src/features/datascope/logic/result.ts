/** Reading a result: which rows show, how a figure is written, and the same numbers as a chart. Nothing is calculated here. */
import type { ChartWidgetData, DataScopeResult } from '../../../shared/api/types'
import { formatValue, unavailableText } from '../../../shared/widgets/logic/format'
import type { Dataset } from './types'

export type Row = DataScopeResult['rows'][number]
export type Cell = Row['total'][number]

export const rowId = (row: Pick<Row, 'path'>): string => row.path.map((m) => m.key).join('|')
export const rowLabel = (row: Row): string => row.path[row.path.length - 1]?.label ?? ''

export const hasChildren = (rows: readonly Row[], i: number): boolean => (rows[i + 1]?.depth ?? 0) > rows[i]!.depth

/** The rows to draw, in the server's order, without those under a closed row. */
export function visibleRows(rows: readonly Row[], closed: ReadonlySet<string>): { row: Row; index: number }[] {
  const out: { row: Row; index: number }[] = []
  let under: number | null = null
  rows.forEach((row, index) => {
    if (under !== null && row.depth > under) return
    under = closed.has(rowId(row)) ? row.depth : null
    out.push({ row, index })
  })
  return out
}

export const parentIds = (rows: readonly Row[]): string[] => rows.filter((_, i) => hasChildren(rows, i)).map(rowId)

export function cellText(cell: Cell | undefined, unit: string): string {
  if (!cell || cell.value === null || cell.value === undefined) return cell?.reason === 'MixedCurrency' ? 'Mixed currencies' : unavailableText(cell?.reason ?? 'NoData')
  return formatValue(cell.value, unit)
}

export const columnLabel = (column: DataScopeResult['columns'][number]): string => column.path.map((m) => m.label).join(' / ')

export const fieldLabel = (d: Dataset, code: string): string => d.dimensions.find((x) => x.code === code)?.label ?? code

/** The analysis in words: the figures and the breakdown. */
export function describeAnalysis(d: Dataset, rows: readonly string[], columns: readonly string[], measures: readonly string[]): string {
  const figures = measures.map((c) => d.measures.find((m) => m.code === c)?.label ?? c).join(', ')
  const by = rows.length > 0 ? ` by ${rows.map((c) => fieldLabel(d, c)).join(', then ')}` : ' in total'
  const across = columns.length > 0 ? `, across ${columns.map((c) => fieldLabel(d, c)).join(' and ')}` : ''
  return `${figures}${by}${across}`
}

const TIME_FIELDS = ['YEAR', 'QUARTER', 'MONTH']

/**
 * The first row level as a chart of one figure. With columns, each column is a series; if only the columns are time, they go along the axis and the
 * rows become the series, so a trend reads left to right. Which views are honest is left to the chart itself.
 */
export function toChart(result: DataScopeResult, d: Dataset, measure: number): ChartWidgetData | null {
  const m = result.measures[measure]
  const top = result.rows.filter((r) => r.depth === 1)
  if (!m || (top.length === 0 && result.columns.length === 0)) return null
  const rowTime = TIME_FIELDS.includes(result.rowFields[0] ?? '')
  const columnTime = TIME_FIELDS.includes(result.columnFields[0] ?? '')
  const point = (x: string, cell: Cell | undefined) => ({ x, y: (cell?.value ?? null) as number })
  const title = describeAnalysis(d, result.rowFields.slice(0, 1), result.columnFields, [m.code])
  const series = (seriesId: string, name: string, points: ReturnType<typeof point>[]) => ({ seriesId, name, unit: m.unit, points })
  let out
  if (top.length === 0) out = [series(m.code, m.label, result.columns.map((c, i) => point(columnLabel(c), result.columnTotals[i]?.[measure])))]
  else if (result.columns.length === 0) out = [series(m.code, m.label, top.map((r) => point(rowLabel(r), r.total[measure])))]
  else if (columnTime && !rowTime) out = top.map((r) => series(rowId(r), rowLabel(r), result.columns.map((c, i) => point(columnLabel(c), r.cells[i]?.[measure]))))
  else out = result.columns.map((c, i) => series(columnLabel(c), columnLabel(c), top.map((r) => point(rowLabel(r), r.cells[i]?.[measure]))))
  return { widgetType: rowTime || (columnTime && result.columns.length > 0) ? 'LINE' : 'BAR', title, series: out, metricCode: m.metricCode ?? undefined }
}
