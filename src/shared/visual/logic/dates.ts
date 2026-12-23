/** Date placement and calendar grids, in whole days and in UTC so a time zone never moves a date. "Today" is always passed in from the server. */

const DAY = 86_400_000

/** Days since 1970 for `YYYY-MM-DD` (a time after the date is ignored), or null. */
export function dayNumber(iso: string | undefined): number | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso ?? '')
  if (!m) return null
  const t = Date.UTC(Number(m[1]), Number(m[2]) - 1, Number(m[3]))
  return new Date(t).getUTCDate() === Number(m[3]) ? t / DAY : null
}

export const isoOfDay = (day: number): string => new Date(day * DAY).toISOString().slice(0, 10)
export const addDays = (iso: string, n: number): string => isoOfDay((dayNumber(iso) ?? 0) + n)

export interface Axis {
  min: number
  max: number
  /** 0 to 1 along the axis, clamped. */
  at: (iso: string | undefined) => number | null
}

/** An axis over every date given (and today). One distinct date sits in the middle. */
export function dateAxis(dates: readonly (string | undefined)[]): Axis | null {
  const days = dates.map(dayNumber).filter((d): d is number => d !== null)
  if (days.length === 0) return null
  const min = Math.min(...days)
  const max = Math.max(...days)
  return {
    min, max,
    at: (iso) => { const d = dayNumber(iso); return d === null ? null : max === min ? 0.5 : Math.min(1, Math.max(0, (d - min) / (max - min))) },
  }
}

/** Monday of the date's week. */
export function weekStart(iso: string): string {
  const d = dayNumber(iso) ?? 0
  // Day 0 (1 Jan 1970) was a Thursday.
  return isoOfDay(d - (((d + 3) % 7) + 7) % 7)
}

/** `weeks` rows of seven dates, starting on the Monday of the week holding `from`. */
export function weekGrid(from: string, weeks: number): string[][] {
  const start = weekStart(from)
  return Array.from({ length: weeks }, (_, w) => Array.from({ length: 7 }, (_, i) => addDays(start, w * 7 + i)))
}

/** The whole weeks covering the month of `iso`. */
export function monthGrid(iso: string): string[][] {
  const first = `${iso.slice(0, 7)}-01`
  const next = addDays(first, 31)
  const last = addDays(`${next.slice(0, 7)}-01`, -1)
  const weeks = ((dayNumber(weekStart(last)) ?? 0) - (dayNumber(weekStart(first)) ?? 0)) / 7 + 1
  return weekGrid(first, weeks)
}

const MONTH_NAMES = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']

/** `2026-12-22` as "December 2026". */
export const monthText = (iso: string): string => `${MONTH_NAMES[Number(iso.slice(5, 7)) - 1] ?? ''} ${iso.slice(0, 4)}`.trim()

/** Weeks shown by a partial calendar: the week before today's and the one after it. */
export const PARTIAL_WEEKS = 3
export const partialGrid = (today: string): string[][] => weekGrid(addDays(today, -7), PARTIAL_WEEKS)

/** Does a mark's date or span include this day? */
export function covers(m: { date?: string; end?: string }, iso: string): boolean {
  const d = dayNumber(iso)
  const from = dayNumber(m.date)
  if (d === null || from === null) return false
  return d >= from && d <= (dayNumber(m.end) ?? from)
}
