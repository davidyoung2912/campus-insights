/** What the form modules share: states, labels, scales. Pure. */
import type { ChartPointInput } from './chart'
import { formatValue, isNumber, NOT_AVAILABLE } from './format'

export const pointName = (p: ChartPointInput): string => p.label ?? String(p.x)
export const valueText = (v: number | null | undefined, unit: string): string => (isNumber(v) ? formatValue(v, unit) : NOT_AVAILABLE)

/** Where `v` sits between `lo` and `hi`, from 0 to 1. */
export const place = (v: number, lo: number, hi: number): number => (hi === lo ? 0.5 : (v - lo) / (hi - lo))
export function extent(values: readonly (number | null | undefined)[]): [number, number] {
  const nums = values.filter(isNumber)
  return nums.length ? [Math.min(...nums), Math.max(...nums)] : [0, 1]
}

const DAY = 86_400_000
/** A day on a timeline: whole days since 1 January 1970. */
export const dayText = (day: number): string => new Date(day * DAY).toISOString().slice(0, 10)

/** A status cell's value is a state, not a measure. Each state has its own mark, so colour is never the only cue. */
export const STATES = [{ key: 'bad', mark: '✕', word: 'Problem' }, { key: 'watch', mark: '!', word: 'Watch' }, { key: 'good', mark: '✓', word: 'Good' }, { key: 'none', mark: '·', word: 'Not applicable' }] as const
export const stateOf = (v: number | null | undefined) => STATES[isNumber(v) && v >= 0 && v < STATES.length ? Math.trunc(v) : 3]!

export interface FormTable { head: string[]; rows: string[][] }
