/** Bullet rows: each value against its target on one scale, with bands that show how far from the target it sits. Pure. The bands judge distance only, never good or bad (the chart does not know which way is favourable). */
import type { ChartSeriesInput } from './chart'
import { formatValue, formatVariance, isNumber } from './format'

/** Band edges as shares of the target: within NEAR of it is "close", within FAR is "near", beyond is "far". Starting values (untuned). */
export const BULLET_NEAR = 0.05
export const BULLET_FAR = 0.15
export const BULLET_HEADROOM = 1.12

export interface BulletRow {
  label: string; value: number | null; target: number | null
  /** 0 to 1 on the shared scale. */
  valueAt: number; targetAt: number | null
  /** Band boundaries as 0 to 1 positions: [far-low, near-low, near-high, far-high]; empty when there is no target. */
  bands: number[]
  /** The value as a share of its target, or null. */
  ofTarget: number | null
  /** Plain words: "92.0% against a target of 95.0% (3.0 pp under)". */
  text: string
  route?: string
}

/** One row per point of the first series. A point with no target is a bar alone; a missing value has no bar. Scale is zero to the largest value or target (plus headroom); negative values are not drawn. */
export function bulletRows(series: ChartSeriesInput | undefined): BulletRow[] {
  if (!series) return []
  const unit = series.unit ?? 'COUNT'
  const top = Math.max(0, ...series.points.flatMap((p) => [isNumber(p.y) ? p.y : 0, isNumber(p.target) ? p.target : 0])) * BULLET_HEADROOM
  const at = (v: number) => (top > 0 ? Math.min(1, Math.max(0, v / top)) : 0)
  return series.points.map((p) => {
    const value = isNumber(p.y) ? p.y : null
    const target = isNumber(p.target) ? p.target : null
    const label = p.label ?? String(p.x)
    const bands = target === null ? [] : [target * (1 - BULLET_FAR), target * (1 - BULLET_NEAR), target * (1 + BULLET_NEAR), target * (1 + BULLET_FAR)].map(at)
    const ofTarget = value !== null && target !== null && target > 0 ? value / target : null
    const text = value === null ? `${label}: no value.`
      : target === null ? `${label}: ${formatValue(value, unit)}, no target set.`
      : `${label}: ${formatValue(value, unit)} against a target of ${formatValue(target, unit)} (${value === target ? 'on target' : `${formatVariance(Math.abs(value - target), undefined, unit).replace(/^[+−]/, '')} ${value > target ? 'over' : 'under'}`}).`
    return { label, value, target, valueAt: value === null ? 0 : at(value), targetAt: target === null ? null : at(target), bands, ofTarget, text, route: p.route }
  })
}

/** Whether a series has at least one point with both a value and a target (the only data a bullet reads honestly). */
export const hasBulletData = (series: ChartSeriesInput | undefined): boolean => !!series && series.points.some((p) => isNumber(p.y) && isNumber(p.target))
