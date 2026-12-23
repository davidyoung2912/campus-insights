import type { CommMeasure } from '../../../shared/api/types'

type Measured = Pick<CommMeasure, 'unit'> & { value?: number | null }

/** A measure with no value is unavailable, never zero. */
export function measureText(m: Measured): string {
  if (m.value == null) return 'Unavailable'
  if (m.unit === 'RATIO') return `${Math.round(m.value * 100)}%`
  return `${Math.round(m.value * 10) / 10}${m.unit === 'HOURS' ? ' hours' : m.unit === 'DAYS' ? ' days' : ''}`
}

/** A group is a property name, or a kind code such as VENDOR_JOB, which reads as words. */
export const groupLabel = (label: string): string => (label === label.toUpperCase() ? label.charAt(0) + label.slice(1).toLowerCase().replaceAll('_', ' ') : label)
