import type { ScenarioLineData, ScenarioRequest } from '../../../shared/api/types'

/** The scenario form, as text, and its checks. The limits repeat the server's (UX only: the server refuses anything outside them again). */
export const LIMITS = { shiftPoints: 25, rentPercent: 20 } as const

export interface ScenarioForm {
  name: string
  paceShift: string
  rentChange: string
  offlineBeds: string
}

export const EMPTY_FORM: ScenarioForm = { name: '', paceShift: '0', rentChange: '0', offlineBeds: '0' }

/** The form as it opens: a pace change handed over from the market review (router state) is filled in; anything else is ignored. */
export function handedForm(state: unknown): ScenarioForm {
  const shift = (state as { paceShiftPoints?: unknown } | null)?.paceShiftPoints
  return typeof shift === 'number' && Math.abs(shift) <= LIMITS.shiftPoints ? { ...EMPTY_FORM, paceShift: String(shift) } : EMPTY_FORM
}

export interface FormProblems {
  paceShift?: string
  rentChange?: string
  offlineBeds?: string
  name?: string
}

const number = (text: string): number | null => (text.trim() === '' || Number.isNaN(Number(text)) ? null : Number(text))

export function formProblems(f: ScenarioForm, needName: boolean): FormProblems {
  const out: FormProblems = {}
  const shift = number(f.paceShift)
  const rent = number(f.rentChange)
  const offline = number(f.offlineBeds)
  if (shift === null || Math.abs(shift) > LIMITS.shiftPoints) out.paceShift = `Enter a number from -${LIMITS.shiftPoints} to ${LIMITS.shiftPoints}.`
  if (rent === null || Math.abs(rent) > LIMITS.rentPercent) out.rentChange = `Enter a number from -${LIMITS.rentPercent} to ${LIMITS.rentPercent}.`
  if (offline === null || !Number.isInteger(offline) || offline < 0) out.offlineBeds = 'Enter a whole number of beds, 0 or more.'
  if (needName && f.name.trim() === '') out.name = 'Give the scenario a name.'
  return out
}

export const hasProblems = (p: FormProblems): boolean => Object.keys(p).length > 0

export function toRequest(f: ScenarioForm, withName: boolean): ScenarioRequest {
  return { ...(withName ? { name: f.name.trim() } : {}), paceShiftPoints: Number(f.paceShift), rentChangePercent: Number(f.rentChange), offlineBeds: Number(f.offlineBeds) }
}

/** A line's value in its own unit. A missing value is "n/a", never 0. */
export function formatLineValue(unit: string, v: number | undefined | null, currency?: string): string {
  if (v == null) return 'n/a'
  if (unit === 'PERCENT') return `${(v * 100).toFixed(1)}%`
  if (unit === 'CURRENCY') return `${Math.round(v).toLocaleString('en-US')}${currency ? ` ${currency}` : ''}`
  return Math.round(v).toLocaleString('en-US')
}

/** The change, with a sign and a word, so it never rests on colour. Percent lines change in points. */
export function formatDelta(line: ScenarioLineData, currency?: string): string {
  const d = line.delta
  if (d == null) return 'n/a'
  if (d === 0) return 'no change'
  const sign = d > 0 ? '+' : '-'
  const abs = Math.abs(d)
  if (line.unit === 'PERCENT') return `${sign}${(abs * 100).toFixed(1)} points`
  if (line.unit === 'CURRENCY') return `${sign}${Math.round(abs).toLocaleString('en-US')}${currency ? ` ${currency}` : ''}`
  return `${sign}${Math.round(abs).toLocaleString('en-US')}`
}
