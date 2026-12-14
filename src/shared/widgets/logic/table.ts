/** Table model: sorting, cell text and the phone card layout. Pure. */
import { formatDate, formatPlain, formatValue, isNumber, NOT_AVAILABLE } from './format'

export type ColumnType = 'TEXT' | 'NUMBER' | 'CURRENCY' | 'PERCENT' | 'RATIO' | 'DATE' | 'STATUS' | 'LINK'
/** `metricCode`, when the server names one, gives the column header a link to that measure's page. */
export interface ColumnInput { key: string; label: string; dataType: ColumnType; align?: 'LEFT' | 'CENTER' | 'RIGHT'; sortable?: boolean; metricCode?: string }
export type Row = Readonly<Record<string, unknown>>

export type SortDir = 'asc' | 'desc'
export interface Sort { key: string; dir: SortDir }

/** Units the server also sends as a column's type (a count, days, hours, a score); they read as plain numbers. */
const PLAIN_TYPES: readonly string[] = ['NUMBER', 'COUNT', 'BEDS', 'DAYS', 'HOURS', 'SCORE']
const numeric = (t: ColumnType) => PLAIN_TYPES.includes(t) || t === 'CURRENCY' || t === 'PERCENT' || t === 'RATIO'

/** Text for one cell. A missing value reads "Not available", never 0 or blank. */
export function cellText(col: ColumnInput, row: Row): string {
  const v = row[col.key]
  if (v === null || v === undefined || v === '') return NOT_AVAILABLE
  switch (col.dataType) {
    case 'CURRENCY': return isNumber(v) ? formatValue(v, 'CURRENCY') : NOT_AVAILABLE
    case 'PERCENT': return isNumber(v) ? formatValue(v, 'PERCENT') : NOT_AVAILABLE
    case 'RATIO': return isNumber(v) ? formatValue(v, 'RATIO') : NOT_AVAILABLE
    case 'DATE': return formatDate(String(v))
    default:
      // A number never shows its raw digits (286.3333333333333): up to two decimals, whatever the column's type says.
      if (isNumber(v)) return formatPlain(v)
      return String(v)
  }
}

export const alignOf = (c: ColumnInput): 'left' | 'center' | 'right' => (c.align ? (c.align.toLowerCase() as 'left' | 'center' | 'right') : numeric(c.dataType) ? 'right' : 'left')

/** Sorted copy. Missing values go last in either direction; ties keep their original order. */
export function sortRows(rows: readonly Row[], cols: readonly ColumnInput[], sort: Sort | null): Row[] {
  if (!sort) return [...rows]
  const col = cols.find((c) => c.key === sort.key)
  if (!col) return [...rows]
  const sign = sort.dir === 'asc' ? 1 : -1
  const val = (r: Row): number | string | null => {
    const v = r[col.key]
    if (v === null || v === undefined || v === '') return null
    if (numeric(col.dataType)) return isNumber(v) ? v : null
    if (col.dataType === 'DATE') { const t = new Date(String(v)).getTime(); return Number.isNaN(t) ? null : t }
    return String(v).toLowerCase()
  }
  return rows
    .map((r, i) => ({ r, i, v: val(r) }))
    .sort((a, b) => {
      if (a.v === null || b.v === null) return a.v === b.v ? a.i - b.i : a.v === null ? 1 : -1
      const c = a.v < b.v ? -1 : a.v > b.v ? 1 : 0
      return c ? c * sign : a.i - b.i
    })
    .map((x) => x.r)
}

/** Click on a header: none → ascending → descending → none. */
export function nextSort(current: Sort | null, key: string): Sort | null {
  if (!current || current.key !== key) return { key, dir: 'asc' }
  return current.dir === 'asc' ? { key, dir: 'desc' } : null
}

/** The value for `aria-sort` on a header. */
export const ariaSort = (current: Sort | null, key: string): 'ascending' | 'descending' | 'none' => (current?.key === key ? (current.dir === 'asc' ? 'ascending' : 'descending') : 'none')

export interface Card { title: string; lines: { label: string; text: string }[] }

/** A phone row as a card: the first column is the title, the rest are labelled lines. */
export function toCards(rows: readonly Row[], cols: readonly ColumnInput[]): Card[] {
  const [first, ...rest] = cols
  if (!first) return []
  return rows.map((r) => ({ title: cellText(first, r), lines: rest.map((c) => ({ label: c.label, text: cellText(c, r) })) }))
}
