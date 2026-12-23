import { formatDate, formatValue } from '../../../shared/widgets/logic/format'
import type { RecordSection, RecordValue } from '../../../shared/api/types'

export const RECORD_KINDS = ['property', 'building', 'unit', 'lease', 'vendor', 'equipment', 'project', 'campus', 'deal'] as const
export type RecordKind = (typeof RECORD_KINDS)[number]

export const isRecordKind = (value: string | undefined): value is RecordKind => (RECORD_KINDS as readonly string[]).includes(value ?? '')

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
export const isRecordId = (value: string | undefined): value is string => !!value && GUID.test(value)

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
