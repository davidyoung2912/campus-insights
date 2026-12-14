/**
 * Plain-language observations about the rows a table is showing, each with the rows it is about so the table can highlight them ("Show me"). Pure.
 * Like `chartInsight` it restates and compares the drawn values (highest and lowest, a value standing apart, blanks, a status count); it never produces a new measure,
 * never sums or averages a column, and never says whether a value is good or bad. Winston reads the figures itself from the server; this only says what is on screen.
 * docs/table-experience-plan.md, P1.
 */
import { OUTLIER_MIN, OUTLIER_SIGMA } from './chartInsight'
import { isNumber } from './format'
import { cellText, type ColumnInput, type Row, type Sort, type SortDir } from './table'
import { safeRoute } from './widgetModel'

export type TableInsightKind = 'EXTREME' | 'OUTLIER' | 'MISSING' | 'STATUS'
/** `rows` are source row numbers (the row's place in the table as the server sent it), so a mark survives sorting and filtering. */
export interface TableInsight { kind: TableInsightKind; text: string; rows: number[]; column: string; columnLabel: string }
export interface TableRow { id: number; row: Row }

/** Starting values, untuned: most observations offered, and most columns read (the sorted one first). */
export const MAX_TABLE_INSIGHTS = 5
export const MAX_SCANNED_COLUMNS = 4
/** A status column is counted only when it has 2 to this many distinct values. */
export const STATUS_VALUES_MAX = 6
/** An observation needs at least this many rows to say "highest" or "lowest". */
export const EXTREME_MIN_ROWS = 3

const NUMERIC: readonly string[] = ['NUMBER', 'COUNT', 'BEDS', 'DAYS', 'HOURS', 'SCORE', 'CURRENCY', 'PERCENT', 'RATIO']
const isNumericColumn = (c: ColumnInput) => NUMERIC.includes(c.dataType)

const mean = (xs: readonly number[]) => xs.reduce((a, b) => a + b, 0) / xs.length
const sd = (xs: readonly number[]) => { const m = mean(xs); return Math.sqrt(mean(xs.map((x) => (x - m) ** 2))) }
const median = (xs: readonly number[]) => {
  const s = [...xs].sort((a, b) => a - b)
  const mid = Math.floor(s.length / 2)
  return s.length % 2 ? s[mid] : (s[mid - 1] + s[mid]) / 2
}
const fmt = (col: ColumnInput, v: number) => cellText(col, { [col.key]: v })
/** "Bay Court", or "Bay Court and 2 others". */
const naming = (names: readonly string[]) => (names.length <= 1 ? (names[0] ?? '') : `${names[0]} and ${names.length - 1} ${names.length === 2 ? 'other' : 'others'}`)

interface Known { id: number; v: number }

function numbersOf(col: ColumnInput, rows: readonly TableRow[]): { known: Known[]; missing: number[] } {
  const known: Known[] = []
  const missing: number[] = []
  for (const r of rows) {
    const v = r.row[col.key]
    if (isNumber(v)) known.push({ id: r.id, v })
    else missing.push(r.id)
  }
  return { known, missing }
}

/** Observations for the rows as drawn, the sorted column first. Empty when the table is too small to say anything. */
export function tableInsights(cols: readonly ColumnInput[], rows: readonly TableRow[], labelCol: ColumnInput | undefined, focusKey?: string): TableInsight[] {
  if (rows.length === 0) return []
  const nameOf = new Map(rows.map((r) => [r.id, labelCol ? cellText(labelCol, r.row) : `Row ${r.id + 1}`]))
  const names = (ids: readonly number[]) => ids.map((id) => nameOf.get(id) ?? '')
  const numeric = cols.filter((c) => isNumericColumn(c) && c.key !== labelCol?.key)
  const ordered = [...numeric.filter((c) => c.key === focusKey), ...numeric.filter((c) => c.key !== focusKey)].slice(0, MAX_SCANNED_COLUMNS)

  const extremes: TableInsight[] = []
  const outliers: TableInsight[] = []
  const blanks: TableInsight[] = []
  for (const col of ordered) {
    const { known, missing } = numbersOf(col, rows)
    if (known.length >= EXTREME_MIN_ROWS) {
      const values = known.map((k) => k.v)
      const hi = Math.max(...values)
      const lo = Math.min(...values)
      if (hi !== lo) {
        const top = known.filter((k) => k.v === hi).map((k) => k.id)
        const bottom = known.filter((k) => k.v === lo).map((k) => k.id)
        extremes.push({
          kind: 'EXTREME', column: col.key, columnLabel: col.label, rows: [...top, ...bottom],
          text: `${naming(names(top))} ${top.length === 1 ? 'has' : 'have'} the highest ${col.label} (${fmt(col, hi)}); ${naming(names(bottom))} ${bottom.length === 1 ? 'has' : 'have'} the lowest (${fmt(col, lo)}).`,
        })
      }
    }
    if (known.length >= OUTLIER_MIN) {
      const values = known.map((k) => k.v)
      const m = mean(values)
      const s = sd(values)
      if (s > 0) {
        const far = known.filter((k) => Math.abs(k.v - m) / s >= OUTLIER_SIGMA).sort((a, b) => Math.abs(b.v - m) - Math.abs(a.v - m)).slice(0, 3)
        if (far.length > 0) {
          const med = fmt(col, median(values))
          outliers.push({
            kind: 'OUTLIER', column: col.key, columnLabel: col.label, rows: far.map((f) => f.id),
            text: far.length === 1
              ? `${nameOf.get(far[0].id)} stands apart on ${col.label}: ${fmt(col, far[0].v)} against a median of ${med}.`
              : `${far.map((f) => `${nameOf.get(f.id)} (${fmt(col, f.v)})`).join(', ')} stand apart on ${col.label}; the median is ${med}.`,
          })
        }
      }
    }
    if (missing.length > 0 && missing.length < rows.length) {
      blanks.push({ kind: 'MISSING', column: col.key, columnLabel: col.label, rows: missing, text: `${missing.length} of ${rows.length} rows have no ${col.label}. A blank is not zero.` })
    }
  }

  const statuses: TableInsight[] = []
  for (const col of cols.filter((c) => c.dataType === 'STATUS')) {
    const groups = new Map<string, number[]>()
    for (const r of rows) {
      const v = r.row[col.key]
      if (v === null || v === undefined || v === '') continue
      const key = cellText(col, r.row)
      groups.set(key, [...(groups.get(key) ?? []), r.id])
    }
    if (groups.size < 2 || groups.size > STATUS_VALUES_MAX) continue
    const byCount = [...groups.entries()].sort((a, b) => b[1].length - a[1].length)
    const rarest = byCount[byCount.length - 1]
    statuses.push({ kind: 'STATUS', column: col.key, columnLabel: col.label, rows: rarest[1], text: `${col.label}: ${byCount.map(([k, ids]) => `${ids.length} ${k}`).join(', ')}.` })
  }

  const [first, ...otherExtremes] = extremes
  return [...(first ? [first] : []), ...statuses, ...outliers, ...blanks, ...otherExtremes].slice(0, MAX_TABLE_INSIGHTS)
}

export interface TableStep { kind: 'ask' | 'sort' | 'open'; label: string; text: string; column?: string; dir?: SortDir; route?: string }

/** Up to three suggested next steps for an observation: fixed rules, labelled as suggestions in the UI. `picked` are the rows the observation is about. */
export function tableSteps(insight: TableInsight, picked: readonly { name: string; row: Row }[], sorts: readonly Sort[]): TableStep[] {
  const steps: TableStep[] = []
  if (insight.kind !== 'MISSING') steps.push({ kind: 'ask', label: 'Ask Winston', text: 'what is behind this, from the figures he can read.' })
  if ((insight.kind === 'EXTREME' || insight.kind === 'OUTLIER') && sorts[0]?.key !== insight.column) {
    steps.push({ kind: 'sort', label: `Sort by ${insight.columnLabel}`, text: 'puts the highest first so the rest can be read against it.', column: insight.column, dir: 'desc' })
  }
  const only = picked.length === 1 ? picked[0] : null
  const route = only ? safeRoute(typeof only.row.route === 'string' ? only.row.route : undefined) : undefined
  if (only && route) steps.push({ kind: 'open', label: `Open ${only.name}`, text: 'to see it in full.', route })
  return steps.slice(0, 3)
}
