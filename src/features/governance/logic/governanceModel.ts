export type Tone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'

const REVIEW: Record<string, { label: string; tone: Tone }> = {
  OK: { label: 'On schedule', tone: 'good' },
  DUE_SOON: { label: 'Due soon', tone: 'watch' },
  OVERDUE: { label: 'Overdue', tone: 'bad' },
  NEVER_REVIEWED: { label: 'Never reviewed', tone: 'watch' },
}
export const reviewView = (code: string): { label: string; tone: Tone } => REVIEW[code] ?? { label: code, tone: 'neutral' }

const COVERAGE: Record<string, { label: string; tone: Tone }> = {
  COMPLETE: { label: 'Complete', tone: 'good' },
  PARTIAL: { label: 'Partial', tone: 'watch' },
  MISSING: { label: 'Missing', tone: 'bad' },
}
export const coverageView = (code: string): { label: string; tone: Tone } => COVERAGE[code] ?? { label: code, tone: 'neutral' }

/** Hours as days and hours for ages and limits over a day: 840 is "35 days", 37.5 is "1 day 14 hours". */
export function hoursText(hours: number): string {
  const total = Math.round(hours)
  if (total < 24) return `${total} hour${total === 1 ? '' : 's'}`
  const d = Math.floor(total / 24)
  const h = total % 24
  return `${d} day${d === 1 ? '' : 's'}${h > 0 ? ` ${h} hour${h === 1 ? '' : 's'}` : ''}`
}

/** A whole number of hours from 1 to 87600, or null. Blank is not valid here: the caller decides what blank means. */
export function parseHours(text: string): number | null {
  const t = text.trim()
  if (!/^\d{1,5}$/.test(t)) return null
  const n = Number(t)
  return n >= 1 && n <= 87600 ? n : null
}

/** A pass rate for display; no results means no rate, never 0%. */
export const rateText = (pct: number | null | undefined): string => (pct === null || pct === undefined ? 'No results' : `${pct}%`)

export const ASSUMPTION_STATUSES = ['ASSUMED', 'VERIFIED', 'RETIRED'] as const
export const MAPPING_TYPES = ['PROPERTY', 'VENDOR', 'CAMPAIGN', 'STATUS'] as const
export const NOTICE_SEVERITIES = ['INFO', 'WARNING', 'INCIDENT'] as const

/** Today in `YYYY-MM-DD`, from a clock handed in so tests stay deterministic. */
export const isoDate = (d: Date): string => d.toISOString().slice(0, 10)

/** A real calendar date as `YYYY-MM-DD`. */
export function isIsoDate(text: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) return false
  const d = new Date(`${text}T00:00:00Z`)
  return !Number.isNaN(d.getTime()) && d.toISOString().startsWith(text)
}

/** A runbook code: lower case letters, digits, hyphens, as a file name without the extension. Blank is allowed. */
export const isRunbookCode = (text: string): boolean => text.trim() === '' || /^[a-z0-9][a-z0-9-]{0,79}$/.test(text.trim())
