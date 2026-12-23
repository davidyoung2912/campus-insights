/** Number display for metrics. Pure: the same inputs give the same text everywhere. Calculations live on the server; this only formats what it sent. */

/** Units from `MetricValue` (cards) and `MetricResult` (analytics endpoints). */
export type MetricUnit = 'COUNT' | 'BEDS' | 'PERCENT' | 'PERCENT_POINTS' | 'CURRENCY' | 'DAYS' | 'HOURS' | 'RATIO' | 'SCORE'

export type UnavailableReason = 'NoData' | 'ZeroDenominator' | 'SmallGroup'

/** What a missing value says. It is never drawn as 0. */
export const NOT_AVAILABLE = 'Not available'

const REASONS: Readonly<Record<UnavailableReason, string>> = {
  NoData: 'There is no data for this selection yet.',
  ZeroDenominator: 'There is nothing to measure against yet, so no ratio can be worked out.',
  SmallGroup: 'Hidden to protect a small group.',
}

export function unavailableText(reason?: string): string {
  return (reason && REASONS[reason as UnavailableReason]) || 'No value can be worked out for this selection.'
}

const nf = (min: number, max: number) => new Intl.NumberFormat('en-US', { minimumFractionDigits: min, maximumFractionDigits: max })
const INT = nf(0, 0)
const ONE = nf(1, 1)
const TWO = nf(2, 2)
const PLAIN = nf(0, 2)
const MONEY = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 })
const COMPACT = new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 })

/** A plain number for a table cell or a bare figure: no more than two decimals, no trailing zeros (8, 8.5, 286.33). */
export const formatPlain = (value: number): string => PLAIN.format(value)

export const isNumber = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v)

export interface FormatOptions {
  /** Compact form for tight places such as chart axes: 12.4K, $1.2M. */
  compact?: boolean
}

/** A server field already in percent (20 means 20%) as the ratio that `PERCENT` expects. Nothing stays nothing. */
export const fromPercent = (value: number | null | undefined): number | undefined => (isNumber(value) ? value / 100 : undefined)

/** The value and its unit as words and symbols. `PERCENT` is a ratio as a decimal (0.925 is 92.5%); `PERCENT_POINTS` is already in points. */
export function formatValue(value: number | null | undefined, unit: string, o: FormatOptions = {}): string {
  if (!isNumber(value)) return NOT_AVAILABLE
  switch (unit) {
    case 'PERCENT': return `${ONE.format(value * 100)}%`
    case 'PERCENT_POINTS': return `${ONE.format(value)} pp`
    case 'CURRENCY': return o.compact ? `${value < 0 ? '-' : ''}$${COMPACT.format(Math.abs(value))}` : MONEY.format(value)
    case 'DAYS': return `${ONE.format(value)} ${Math.abs(value) === 1 ? 'day' : 'days'}`
    case 'HOURS': return `${ONE.format(value)} h`
    case 'RATIO': return `${TWO.format(value)}x`
    case 'SCORE': return ONE.format(value)
    case 'BEDS':
    case 'COUNT':
    default: return o.compact ? COMPACT.format(value) : INT.format(value)
  }
}

/** A signed change: +2.1 pp, −3.0%, +120. The sign is always written so direction never depends on colour. `varianceUnit` is the server's word for it. */
export function formatVariance(variance: number | null | undefined, varianceUnit?: string, unit?: string): string {
  if (!isNumber(variance)) return NOT_AVAILABLE
  const sign = variance > 0 ? '+' : variance < 0 ? '−' : ''
  const abs = Math.abs(variance)
  const u = (varianceUnit ?? '').toUpperCase()
  if (u === 'PERCENT') return `${sign}${ONE.format(abs * 100)}%`
  if (u === 'PERCENT_POINTS' || u === 'PP') return `${sign}${ONE.format(abs)} pp`
  if (u) return `${sign}${formatValue(abs, u)}`
  if (unit === 'PERCENT') return `${sign}${ONE.format(abs * 100)} pp`
  return `${sign}${formatValue(abs, unit ?? 'COUNT')}`
}

/** Dates arrive as ISO text. Date-only values are read as calendar days, not shifted by the viewer's time zone. */
export function formatDate(iso: string | null | undefined): string {
  if (!iso) return NOT_AVAILABLE
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso)
  const d = m ? new Date(Date.UTC(+m[1], +m[2] - 1, +m[3])) : new Date(iso)
  if (Number.isNaN(d.getTime())) return NOT_AVAILABLE
  return new Intl.DateTimeFormat('en-US', { year: 'numeric', month: 'short', day: 'numeric', ...(m ? { timeZone: 'UTC' } : {}) }).format(d)
}

/** How long ago, in words a person would say. `now` is passed in so tests do not depend on the clock. */
export function formatAge(iso: string | null | undefined, now: number): string {
  if (!iso) return 'time unknown'
  const t = new Date(iso).getTime()
  if (Number.isNaN(t)) return 'time unknown'
  const mins = Math.round((now - t) / 60000)
  if (mins < 1) return 'just now'
  if (mins < 60) return `${mins} min ago`
  const hrs = Math.round(mins / 60)
  if (hrs < 48) return `${hrs} h ago`
  return `${Math.round(hrs / 24)} days ago`
}
