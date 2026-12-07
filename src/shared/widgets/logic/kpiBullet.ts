/** The little bullet under a KPI value: the value as a bar, the target as a tick and last period as a hollow tick, all from zero. Pure. */
import { formatValue, isNumber } from './format'

/** Units a bar from zero says something true about. A score or ratio has no meaningful zero-based length, and a signed change is not a length. */
const BAR_UNITS = new Set(['PERCENT', 'COUNT', 'BEDS', 'CURRENCY', 'DAYS', 'HOURS'])
export const KPI_BULLET_HEADROOM = 1.12

export interface KpiBullet { valueAt: number; targetAt: number | null; priorAt: number | null; text: string }

/** Needs a non-negative value and a non-negative target. The prior value is drawn only when present. */
export function kpiBullet(m: { value?: number | null; targetValue?: number | null; priorValue?: number | null; unit: string }): KpiBullet | null {
  if (!BAR_UNITS.has(m.unit) || !isNumber(m.value) || !isNumber(m.targetValue) || m.value < 0 || m.targetValue < 0) return null
  const prior = isNumber(m.priorValue) && m.priorValue >= 0 ? m.priorValue : null
  const top = Math.max(m.value, m.targetValue, prior ?? 0) * KPI_BULLET_HEADROOM
  if (top <= 0) return null
  const at = (v: number) => Math.min(1, v / top)
  const gap = m.value - m.targetValue
  const vs = gap === 0 ? 'on target' : `${formatValue(Math.abs(gap), m.unit)} ${gap > 0 ? 'over' : 'under'} target`
  return {
    valueAt: at(m.value), targetAt: at(m.targetValue), priorAt: prior === null ? null : at(prior),
    text: `${formatValue(m.value, m.unit)} against a target of ${formatValue(m.targetValue, m.unit)} (${vs})${prior === null ? '' : `; last period ${formatValue(prior, m.unit)}`}.`,
  }
}
