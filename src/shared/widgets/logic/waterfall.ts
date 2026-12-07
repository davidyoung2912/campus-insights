/** Waterfall geometry for a variance bridge: a start bar, floating step bars, an end bar. Arranges the server's numbers; it calculates no metric. */
import { isNumber } from './format'

export interface BridgeRowInput { step: string; impact: number | null; budget: number | null; actual: number | null }
export interface WaterfallBar { label: string; kind: 'start' | 'up' | 'down' | 'end'; from: number; to: number; value: number }
export interface Waterfall { bars: WaterfallBar[]; min: number; max: number; reconciles: boolean }

/** Rows are the bridge table's: the drivers in order, then the total row last (its budget is the starting NOI, its actual the ending NOI). Null when the rows cannot form a bridge. */
export function waterfall(rows: readonly BridgeRowInput[]): Waterfall | null {
  if (rows.length < 2) return null
  const total = rows[rows.length - 1]
  const steps = rows.slice(0, -1)
  if (!isNumber(total.budget) || !isNumber(total.actual) || steps.some((s) => !isNumber(s.impact))) return null
  const bars: WaterfallBar[] = [{ label: 'Budget NOI', kind: 'start', from: 0, to: total.budget, value: total.budget }]
  let run = total.budget
  for (const s of steps) {
    const impact = s.impact as number
    bars.push({ label: s.step, kind: impact >= 0 ? 'up' : 'down', from: run, to: run + impact, value: impact })
    run += impact
  }
  bars.push({ label: 'Actual NOI', kind: 'end', from: 0, to: total.actual, value: total.actual })
  const levels = bars.flatMap((b) => [b.from, b.to])
  return { bars, min: Math.min(0, ...levels), max: Math.max(0, ...levels), reconciles: Math.abs(run - total.actual) < 0.5 }
}
