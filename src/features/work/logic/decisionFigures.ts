import type { DecisionFigureRequest } from '../../../shared/api/types'

export const DECISION_KINDS = [
  { value: 'RENT', label: 'Rent' }, { value: 'CONCESSION', label: 'Concession' }, { value: 'VENDOR', label: 'Vendor' },
  { value: 'STAFFING', label: 'Staffing' }, { value: 'CAPITAL', label: 'Capital' }, { value: 'OTHER', label: 'Other' },
] as const
export const FIGURE_UNITS = [{ value: 'CURRENCY', label: 'Dollars' }, { value: 'NUMBER', label: 'Count' }, { value: 'PERCENT', label: 'Percent' }, { value: 'DAYS', label: 'Days' }] as const

export interface FigureRow { option: string; label: string; unit: string; projected: string; basis: string }

export const emptyFigure = (): FigureRow => ({ option: '1', label: '', unit: 'CURRENCY', projected: '', basis: '' })

export const kindLabel = (kind: string): string => DECISION_KINDS.find((k) => k.value === kind)?.label ?? kind

/** A figure in its unit. A percentage is entered and shown as a percentage, not as a fraction. */
export function figureText(value: number, unit: string): string {
  const number = value.toLocaleString('en-US', { maximumFractionDigits: 2 })
  if (unit === 'CURRENCY') return value < 0 ? `-$${number.slice(1)}` : `$${number}`
  if (unit === 'PERCENT') return `${number}%`
  if (unit === 'DAYS') return `${number} ${Math.abs(value) === 1 ? 'day' : 'days'}`
  return number
}

/** Complete rows for options that exist; a half-filled row is left to the server to refuse only if something was typed. */
export const figureRequests = (rows: readonly FigureRow[], options: number): DecisionFigureRequest[] =>
  rows.filter((r) => (r.label.trim() || r.projected || r.basis.trim()) && Number(r.option) <= options)
    .map((r) => ({ option: Number(r.option), label: r.label.trim(), unit: r.unit, projected: Number(r.projected), basis: r.basis.trim() }))
