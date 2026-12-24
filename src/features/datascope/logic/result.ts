/** Reading a result: which rows show, how a figure is written, and the same numbers as a chart. Nothing is calculated here. */
import type { ChartWidgetData, DataScopeResult } from '../../../shared/api/types'
import { formatValue, formatVariance, unavailableText } from '../../../shared/widgets/logic/format'
import { COMPARE_LABELS } from './spec'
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

/** The comparison under a figure: what it is set against and the difference, with its sign written out. */
export function compareText(cell: Cell | undefined, unit: string, label: string): string {
  if (!cell || cell.compare === null || cell.compare === undefined) return `No ${label.toLowerCase()}`
  const change = cell.change === null || cell.change === undefined ? '' : `, ${formatVariance(cell.change, undefined, unit)}`
  const share = cell.changePercent === null || cell.changePercent === undefined ? '' : ` (${formatVariance(cell.changePercent, 'PERCENT')})`
  return `${label} ${formatValue(cell.compare, unit)}${change}${share}`
}

/** Member names met so far, by field and key, so a filter or a step can be said in words and not as an id. */
export function rememberNames(names: Map<string, string>, result: DataScopeResult): void {
  for (const row of result.rows) row.path.forEach((m, i) => names.set(`${result.rowFields[i]}:${m.key}`, m.label))
  for (const column of result.columns) column.path.forEach((m, i) => names.set(`${result.columnFields[i]}:${m.key}`, m.label))
}

export const memberName = (names: ReadonlyMap<string, string>, field: string, key: string): string => names.get(`${field}:${key}`) ?? (/^[0-9a-f]{8}-/i.test(key) ? 'one chosen' : key)

export const columnLabel = (column: DataScopeResult['columns'][number]): string => `${column.path.map((m) => m.label).join(' / ')}${column.isSubtotal ? ' total' : ''}`

export const fieldLabel = (d: Dataset, code: string): string => d.dimensions.find((x) => x.code === code)?.label ?? code

/** A filter in words: its members, or "all but" them. */
export const filterText = (d: Dataset, f: { dimension: string; values: readonly string[]; exclude?: boolean }, names: ReadonlyMap<string, string>): string =>
  `${fieldLabel(d, f.dimension)}: ${f.exclude ? 'all but ' : ''}${f.values.map((v) => memberName(names, f.dimension, v)).join(', ')}`

/** A figure filter in words. A percentage is held as a ratio and said as a percentage. */
export function keepText(d: Dataset, k: { measure: string; min?: number | null; max?: number | null }): string {
  const m = d.measures.find((x) => x.code === k.measure)
  const said = (v: number) => formatValue(v, m?.unit ?? 'COUNT')
  const limits = [k.min === undefined || k.min === null ? '' : `at least ${said(k.min)}`, k.max === undefined || k.max === null ? '' : `at most ${said(k.max)}`].filter(Boolean)
  return `${m?.label ?? k.measure} ${limits.join(' and ')}`
}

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
  // A subtotal column beside its parts would count them twice in a chart.
  const columns = result.columns.map((c, i) => ({ c, i })).filter(({ c }) => !c.isSubtotal)
  if (top.length === 0) out = [series(m.code, m.label, columns.map(({ c, i }) => point(columnLabel(c), result.columnTotals[i]?.[measure])))]
  else if (result.columns.length === 0) {
    out = [series(m.code, m.label, top.map((r) => point(rowLabel(r), r.total[measure])))]
    const against = result.compare ? COMPARE_LABELS[result.compare] : undefined
    if (against) out.push(series(`${m.code}:compare`, against, top.map((r) => ({ x: rowLabel(r), y: (r.total[measure]?.compare ?? null) as number }))))
  }
  else if (columnTime && !rowTime) out = top.map((r) => series(rowId(r), rowLabel(r), columns.map(({ c, i }) => point(columnLabel(c), r.cells[i]?.[measure]))))
  else out = columns.map(({ c, i }) => series(columnLabel(c), columnLabel(c), top.map((r) => point(rowLabel(r), r.cells[i]?.[measure]))))
  return { widgetType: rowTime || (columnTime && result.columns.length > 0) ? 'LINE' : 'BAR', title, series: out, metricCode: m.metricCode ?? undefined }
}
