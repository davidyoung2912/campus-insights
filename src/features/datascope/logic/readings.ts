/**
 * What the DataScope page tools say about the answer on screen (docs/tool-expansion-plan.md, TE6). The server's figures are read, never recalculated, except a member's share of the
 * total for a figure that adds up. Framework-free.
 */
import type { DataScopeResult, DataScopeTie } from '../../../shared/api/types'
import { formatDate, formatValue } from '../../../shared/widgets/logic/format'
import { cellText, filterText, keepText, rowLabel } from './result'
import { describeAnalysis } from './result'
import type { Dataset } from './types'

export interface Arranged {
  rows: readonly string[]
  columns: readonly string[]
  measures: readonly string[]
  filters: readonly { dimension: string; values: readonly string[]; exclude?: boolean }[]
  keep?: readonly { measure: string; min?: number; max?: number }[]
}

const period = (r: DataScopeResult) => `${formatDate(r.fromDate)} to ${formatDate(r.toDate)}, as of ${formatDate(r.asOfDate)}`

export function methodText(d: Dataset, r: DataScopeResult): string {
  return [
    `${d.label}, ${period(r)}`,
    `Basis: ${r.basis.toLowerCase().replace(/_/g, ' ')}. ${r.propertiesInScope} ${r.propertiesInScope === 1 ? 'property' : 'properties'} in your access. Illustrative data.`,
    ...(r.compareNote ? [r.compareNote] : []),
    '',
    ...r.measures.map((m) => `${m.label}: ${m.formula}${m.metricCode ? ` (measure ${m.metricCode})` : ''}`),
  ].join('\n')
}

export function arrangementText(d: Dataset, a: Arranged, r: DataScopeResult, names: ReadonlyMap<string, string>): string {
  const filters = [...a.filters.map((f) => filterText(d, f, names)), ...(a.keep ?? []).map((k) => keepText(d, k))]
  return [`${describeAnalysis(d, a.rows, a.columns, a.measures)}.`, `Data: ${d.label}, ${period(r)}.`, filters.length > 0 ? `Filtered to ${filters.join('; ')}.` : 'No filter.'].join('\n')
}

export function tieOutText(d: Dataset, r: DataScopeResult, tie: DataScopeTie): string {
  const head = `${d.label}, ${period(r)}`
  if (tie.status === 'NOT_COMPARABLE') return [head, `Not comparable: ${tie.reason ?? 'no dashboard holds the same figure.'}`].join('\n')
  return [
    head,
    tie.status === 'MATCH' ? `The totals tie out with ${tie.source}.` : `The totals differ from ${tie.source}.`,
    ...tie.items.map((i) => `${i.label}: here ${i.here === null || i.here === undefined ? 'not available' : formatValue(i.here, i.unit)}, there ${i.there === null || i.there === undefined ? 'not available' : formatValue(i.there, i.unit)}${i.matches ? '' : ' (differs)'}`),
  ].join('\n')
}

const HIDDEN = 'SmallGroup'

/** Why cells are hidden, for a dataset about people; nothing about what is in them. */
export function smallGroupText(d: Dataset & { minimumGroup?: number | null }, r: DataScopeResult): string | null {
  if (!d.minimumGroup) return null
  const hidden = (cells: DataScopeResult['grandTotal']) => cells.filter((c) => c.reason === HIDDEN).length
  const count = r.rows.reduce((n, row) => n + hidden(row.total) + row.cells.reduce((m, c) => m + hidden(c), 0), hidden(r.grandTotal))
  const rows = r.rows.filter((row) => row.total.some((c) => c.reason === HIDDEN)).map(rowLabel)
  return [
    count === 0 ? 'No figure is hidden in this arrangement.' : `${count} ${count === 1 ? 'figure is' : 'figures are'} hidden in this arrangement.`,
    `A group of fewer than ${d.minimumGroup} has no figures. Others are hidden with it so it cannot be worked out by taking the rest from a total.`,
    ...(rows.length > 0 ? [`Rows with a hidden total: ${rows.join(', ')}.`] : []),
    ...(count > 0 ? ['A wider period, fewer fields or a broader filter gives larger groups.'] : []),
  ].join('\n')
}

/** Largest and smallest first-level rows for each figure, with their share where the figure adds up. */
export function pivotText(r: DataScopeResult): string | null {
  const top = r.rows.filter((row) => row.depth === 1 && !row.isOther)
  if (top.length === 0) return null
  return r.measures.map((m, i) => {
    const valued = top.flatMap((row) => { const v = row.total[i]?.value; return typeof v === 'number' ? [{ row, v }] : [] }).sort((x, y) => y.v - x.v)
    if (valued.length === 0) return `${m.label}: no row has a figure.`
    const total = r.grandTotal[i]?.value
    const line = (word: string, x: (typeof valued)[number]) =>
      `  ${word}: ${rowLabel(x.row)}, ${cellText(x.row.total[i], m.unit)}${m.addsUp && typeof total === 'number' && total > 0 ? ` (${formatValue(x.v / total, 'PERCENT')} of the total)` : ''}`
    return [`${m.label}, total ${cellText(r.grandTotal[i], m.unit)}`, line('Largest', valued[0]!), ...(valued.length > 1 ? [line('Smallest', valued[valued.length - 1]!)] : [])].join('\n')
  }).join('\n') + (r.rowsTruncated ? '\nOnly the rows shown are compared.' : '')
}
