import type { CommMeasure } from '../../../shared/api/types'

/** A measure with no value is unavailable, never zero. */
export function measureText(m: CommMeasure): string {
  if (m.value == null) return 'Unavailable'
  if (m.unit === 'RATIO') return `${Math.round(m.value * 100)}%`
  return `${Math.round(m.value * 10) / 10}${m.unit === 'HOURS' ? ' hours' : ''}`
}
