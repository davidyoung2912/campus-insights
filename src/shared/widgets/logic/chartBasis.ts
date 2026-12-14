/**
 * The comparison basis for two series on a time axis, in words. Pure.
 * Two different numbers are easy to confuse: the GAP between the series at the latest point (this term against last term), and each series' CHANGE since the previous point.
 * This states both, naming the points they are measured at, as facts. It does not say the gap is good or bad, material or not, or what caused it: the chart does not know the target or the context.
 */
import { categories, valueAt, type ChartSeriesInput } from './chart'
import { formatValue } from './format'

export interface Basis {
  /** The latest point where both series have a value, and the one before it (null when there is no earlier common point). */
  at: string
  since: string | null
  /** First series minus second, at the latest and previous common points, in the series' unit. */
  gap: number
  previousGap: number | null
  /** Each series' change over the same interval. */
  changeFirst: number | null
  changeSecond: number | null
  text: string
}

const rounded = (n: number) => Math.round(n * 1000) / 1000

/** A size in the words people use: points for a percentage, otherwise the value in its unit. Always positive; direction is written as a word. */
function size(amount: number, unit: string): string {
  const a = Math.abs(amount)
  return unit === 'PERCENT' ? `${(Math.round(a * 1000) / 10).toFixed(1)} points` : formatValue(a, unit)
}

/** True when the amount shows as zero once written. */
function isLevel(amount: number, unit: string): boolean {
  return unit === 'PERCENT' ? Math.round(Math.abs(amount) * 1000) / 10 === 0 : formatValue(Math.abs(amount), unit) === formatValue(0, unit)
}

const labelAt = (s: ChartSeriesInput, c: string | number) => s.points.find((p) => p.x === c)?.label ?? String(c)

function moved(name: string, delta: number | null, unit: string): string | null {
  if (delta === null) return null
  if (isLevel(delta, unit)) return `${name} is unchanged`
  return `${name} is ${delta > 0 ? 'up' : 'down'} ${size(delta, unit)}`
}

/** The basis for exactly two series that share a unit, or null (any other shape has no single comparison to state). */
export function comparisonBasis(series: readonly ChartSeriesInput[]): Basis | null {
  if (series.length !== 2) return null
  const [a, b] = series
  const unit = a.unit ?? 'COUNT'
  if ((b.unit ?? 'COUNT') !== unit) return null
  const common = categories(series).filter((c) => valueAt(a, c) !== null && valueAt(b, c) !== null)
  if (common.length === 0) return null
  const last = common[common.length - 1]
  const prev = common.length > 1 ? common[common.length - 2] : null
  const va = valueAt(a, last) as number
  const vb = valueAt(b, last) as number
  const gap = rounded(va - vb)
  const at = labelAt(a, last)
  const since = prev === null ? null : labelAt(a, prev)
  const pa = prev === null ? null : (valueAt(a, prev) as number)
  const pb = prev === null ? null : (valueAt(b, prev) as number)
  const previousGap = pa === null || pb === null ? null : rounded(pa - pb)
  const changeFirst = pa === null ? null : rounded(va - pa)
  const changeSecond = pb === null ? null : rounded(vb - pb)

  const level = isLevel(gap, unit)
  const head = level
    ? `At ${at}, ${a.name} and ${b.name} are level (${formatValue(va, unit)} and ${formatValue(vb, unit)}).`
    : `At ${at}, ${a.name} is ${size(gap, unit)} ${gap < 0 ? 'behind' : 'ahead of'} ${b.name} (${formatValue(va, unit)} against ${formatValue(vb, unit)}).`
  const parts = since === null ? [] : [moved(a.name, changeFirst, unit), moved(b.name, changeSecond, unit)].filter((p): p is string => p !== null)
  let tail = ''
  if (since !== null && parts.length === 2) {
    tail = ` Since ${since}, ${parts[0]} and ${parts[1]}.`
    if (previousGap !== null && !isLevel(gap - previousGap, unit)) {
      const crossed = Math.sign(gap) !== 0 && Math.sign(previousGap) !== 0 && Math.sign(gap) !== Math.sign(previousGap)
      tail += crossed ? ` The order of the two has swapped since ${since}.` : ` The gap has ${Math.abs(gap) > Math.abs(previousGap) ? 'widened' : 'narrowed'} by ${size(Math.abs(gap) - Math.abs(previousGap), unit)}.`
    }
  }
  return { at, since, gap, previousGap, changeFirst, changeSecond, text: head + tail }
}
