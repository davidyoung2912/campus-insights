/** Fan chart geometry: a forecast line with its range as a band that widens or narrows with the horizon. Pure. A point with no range draws as a point only (never a made-up band). */
import { linePath, niceTicks, segments, type Box } from './chart'
import { formatValue, isNumber } from './format'

export interface FanPoint { label: string; value: number | null; low: number | null; high: number | null }
export interface Fan { line: string; band: string; ticks: { y: number; text: string }[]; dots: { x: number; y: number; label: string; text: string; ranged: boolean }[]; labels: { x: number; text: string }[]; text: string }

const r2 = (n: number) => Math.round(n * 100) / 100

/** At least two points with a value. The scale covers every value and range end (not forced to zero: a percentage forecast would be flat). `anchor` is the latest actual, drawn first with no band. */
export function fan(points: readonly FanPoint[], unit: string, box: Box, anchor?: { label: string; value: number }): Fan | null {
  const all: FanPoint[] = anchor ? [{ label: anchor.label, value: anchor.value, low: null, high: null }, ...points] : [...points]
  if (all.filter((p) => isNumber(p.value)).length < 2) return null
  const nums = all.flatMap((p) => [p.value, p.low, p.high]).filter(isNumber)
  const ticks = niceTicks(Math.min(...nums), Math.max(...nums))
  const min = ticks[0], max = ticks[ticks.length - 1]
  const h = box.height - box.top - box.bottom
  const y = (v: number) => box.top + h - ((v - min) / (max - min || 1)) * h
  const w = box.width - box.left - box.right
  const xs = all.map((_, i) => box.left + (w * i) / Math.max(1, all.length - 1))
  const line = segments(all.map((p) => (isNumber(p.value) ? p.value : null)), xs, y).map(linePath).join(' ')
  const ranged = all.map((p, i) => (isNumber(p.low) && isNumber(p.high) ? { i, lo: p.low, hi: p.high } : null))
  const runs: { i: number; lo: number; hi: number }[][] = []
  ranged.forEach((rg) => { if (!rg) { runs.push([]); return } const last = runs[runs.length - 1]; if (last) last.push(rg); else runs.push([rg]) })
  const band = runs.filter((g) => g.length > 1).map((g) => `${g.map((p, k) => `${k ? 'L' : 'M'}${r2(xs[p.i])} ${r2(y(p.hi))}`).join(' ')} ${[...g].reverse().map((p) => `L${r2(xs[p.i])} ${r2(y(p.lo))}`).join(' ')} Z`).join(' ')
  const dots = all.flatMap((p, i) => (isNumber(p.value) ? [{ x: r2(xs[i]), y: r2(y(p.value)), label: p.label, ranged: ranged[i] !== null, text: `${p.label}: ${formatValue(p.value, unit)}${isNumber(p.low) && isNumber(p.high) ? `, range ${formatValue(p.low, unit)} to ${formatValue(p.high, unit)}` : ''}` }] : []))
  return {
    line, band,
    ticks: ticks.map((t) => ({ y: r2(y(t)), text: formatValue(t, unit, { compact: true }) })),
    labels: all.map((p, i) => ({ x: r2(xs[i]), text: p.label })),
    dots, text: dots.map((d) => d.text).join('. ') + '.',
  }
}
