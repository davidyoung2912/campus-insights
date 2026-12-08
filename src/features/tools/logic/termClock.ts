/** The term clock (`dates`): plain calendar arithmetic on ISO dates, read as calendar days so no time zone can move them. */
import type { AcademicTerm, FilterContextData } from '../../../shared/api/types'

const DAY = 86_400_000

function utc(iso: string): number | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso)
  if (!m) return null
  const t = Date.UTC(+m[1], +m[2] - 1, +m[3])
  return new Date(t).toISOString().startsWith(iso) ? t : null
}

export const daysBetween = (from: string, to: string): number | null => {
  const a = utc(from)
  const b = utc(to)
  return a === null || b === null ? null : Math.round((b - a) / DAY)
}

export const addDays = (from: string, days: number): string | null => {
  const a = utc(from)
  return a === null || !Number.isInteger(days) || Math.abs(days) > 36_500 ? null : new Date(a + days * DAY).toISOString().slice(0, 10)
}

/** The viewer's own calendar day. */
export const todayIso = (now: Date): string => `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`

const plural = (n: number, word: string) => `${n} ${word}${n === 1 ? '' : 's'}`

/** "23 days (3 weeks and 2 days)". */
export function spanText(days: number): string {
  const n = Math.abs(days)
  if (n < 7) return plural(n, 'day')
  const rest = n % 7
  return `${plural(n, 'day')} (${plural(Math.floor(n / 7), 'week')}${rest ? ` and ${plural(rest, 'day')}` : ''})`
}

export const untilText = (days: number): string => (days === 0 ? 'today' : days > 0 ? `in ${spanText(days)}` : `${spanText(days)} ago`)

export interface TermScope {
  propertyId?: string
  regionId?: string
  academicYearId?: string
  termType?: string
}

/** The terms for the chosen year and type, for the campuses of the properties in scope. */
export function termsInScope(filters: FilterContextData, scope: TermScope): AcademicTerm[] {
  const campuses = new Set(
    filters.properties.filter((p) => (scope.propertyId ? p.propertyId === scope.propertyId : !scope.regionId || p.regionId === scope.regionId)).map((p) => p.campusId),
  )
  return filters.academicTerms
    .filter((t) => campuses.has(t.campusId) && (!scope.academicYearId || t.academicYearId === scope.academicYearId) && (!scope.termType || t.termTypeCode === scope.termType))
    .sort((a, b) => a.startDate.localeCompare(b.startDate) || (a.campusName ?? '').localeCompare(b.campusName ?? ''))
}
