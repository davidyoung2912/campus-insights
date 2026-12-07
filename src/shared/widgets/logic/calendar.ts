/** Calendar heat map geometry: one cell per day, weeks as columns and Monday to Sunday as rows. Pure; dates are read as calendar days (UTC), never shifted by time zone. */
import { categories, valueAt, type ChartSeriesInput } from './chart'
import { formatValue, isNumber } from './format'

const DAY = /^(\d{4})-(\d{2})-(\d{2})/
export const CALENDAR_MIN_DAYS = 14
export const CALENDAR_MAX_DAYS = 400
export const CALENDAR_LEVELS = 4
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
export const WEEKDAYS = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'] as const

const dayNumber = (iso: string): number | null => { const m = DAY.exec(iso); return m ? Math.floor(Date.UTC(+m[1], +m[2] - 1, +m[3]) / 86400000) : null }
const weekday = (n: number) => (((n + 3) % 7) + 7) % 7 // 1970-01-01 was a Thursday; Monday is 0

/** True when every category is a calendar day and there are enough of them to read as a calendar. */
export function isDailyAxis(series: readonly ChartSeriesInput[]): boolean {
  const xs = categories(series)
  return xs.length >= CALENDAR_MIN_DAYS && xs.every((x) => typeof x === 'string' && x.length >= 10 && dayNumber(x) !== null)
}

export interface CalendarCell { date: string; col: number; row: number; value: number | null; level: number | null; text: string }
export interface Calendar { cells: CalendarCell[]; weeks: number; months: { col: number; label: string }[]; min: number; max: number; unit: string; name: string }

/** The first series as a calendar. Days between the first and last date with no value are cells with `value: null` (drawn empty, never zero). */
export function calendar(series: ChartSeriesInput | undefined): Calendar | null {
  if (!series) return null
  const pts = series.points.flatMap((p) => { const n = typeof p.x === 'string' ? dayNumber(p.x) : null; return n === null ? [] : [{ n, x: p.x, v: isNumber(p.y) ? p.y : null }] })
  if (pts.length < CALENDAR_MIN_DAYS) return null
  const first = Math.min(...pts.map((p) => p.n)), last = Math.max(...pts.map((p) => p.n))
  if (last - first + 1 > CALENDAR_MAX_DAYS) return null
  const nums = pts.map((p) => p.v).filter(isNumber)
  if (nums.length === 0) return null
  const min = Math.min(...nums), max = Math.max(...nums)
  const unit = series.unit ?? 'COUNT'
  const start = first - weekday(first)
  const byDay = new Map(pts.map((p) => [p.n, p]))
  const cells: CalendarCell[] = []
  const monthCol = new Map<string, number>()
  for (let n = first; n <= last; n++) {
    const p = byDay.get(n)
    const v = p ? valueAt(series, p.x) : null
    const col = Math.floor((n - start) / 7), row = weekday(n)
    const d = new Date(n * 86400000)
    const date = d.toISOString().slice(0, 10)
    const key = date.slice(0, 7)
    if (!monthCol.has(key)) monthCol.set(key, col)
    const level = v === null ? null : max === min ? 2 : Math.min(CALENDAR_LEVELS, 1 + Math.floor(((v - min) / (max - min)) * CALENDAR_LEVELS * 0.9999))
    cells.push({ date, col, row, value: v, level, text: `${WEEKDAYS[row]} ${date}: ${v === null ? 'no value' : formatValue(v, unit)}` })
  }
  const months = [...monthCol].map(([key, col]) => ({ col, label: MONTHS[+key.slice(5, 7) - 1] }))
  return { cells, weeks: Math.floor((last - start) / 7) + 1, months, min, max, unit, name: series.name }
}
