/** Columns and rows of records as the table engine reads them: record pages, and the records behind a DataScope figure. */
import type { RecordSection, RecordValue } from '../../api/types'
import { formatDate, formatValue } from './format'

const DATA_TYPE = { TEXT: 'TEXT', NUMBER: 'NUMBER', MONEY: 'CURRENCY', PERCENT: 'PERCENT', DATE: 'DATE' } as const

/** Section columns as the table engine names them. Keys are positions, because two sections may share a heading. */
export const recordColumns = (columns: RecordSection['columns']) =>
  columns.map((c, i) => ({ key: `c${i}`, label: c.label, dataType: DATA_TYPE[c.format as keyof typeof DATA_TYPE] ?? 'TEXT' }))

/** Rows as the table engine reads them: the raw value, so it sorts and filters as what it is; codes as words. */
export const recordRows = (section: RecordSection) =>
  section.rows.map((row, index) => ({
    index,
    route: row.route,
    ...Object.fromEntries(row.cells.map((cell, i) => {
      const format = section.columns[i].format
      return [`c${i}`, format === 'DATE' ? cell.date : format === 'TEXT' ? (cell.text ? recordText(format, cell) : null) : cell.number]
    })),
  }))

const UNIT: Record<string, string> = { MONEY: 'CURRENCY', PERCENT: 'PERCENT' }

/** A cell as words. A value the server does not have is a dash, never zero. Codes are read with spaces. */
export function recordText(format: string, value: RecordValue): string {
  if (format === 'DATE') return value.date ? formatDate(value.date) : '—'
  if (format === 'NUMBER' || format in UNIT) {
    if (typeof value.number !== 'number') return '—'
    return format === 'NUMBER' ? String(value.number) : formatValue(value.number, UNIT[format])
  }
  const text = value.text
  if (!text) return '—'
  return /^[A-Z][A-Z_]+$/.test(text) ? text.charAt(0) + text.slice(1).toLowerCase().replaceAll('_', ' ') : text
}
