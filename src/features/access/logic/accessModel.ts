export type Tone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'

/** The longest temporary access lasts, in days (a starting value; the server enforces it). */
export const MAX_DELEGATION_DAYS = 30
export const MIN_REASON_LENGTH = 10

const STATUS: Record<string, { label: string; tone: Tone }> = {
  REQUESTED: { label: 'Waiting for approval', tone: 'watch' },
  APPROVED: { label: 'Approved', tone: 'good' },
  REJECTED: { label: 'Declined', tone: 'bad' },
  REVOKED: { label: 'Ended early', tone: 'neutral' },
  CANCELLED: { label: 'Cancelled', tone: 'neutral' },
  EXPIRED: { label: 'Expired', tone: 'neutral' },
}
export const statusView = (code: string): { label: string; tone: Tone } => STATUS[code] ?? { label: code, tone: 'neutral' }

const FLAGS: Record<string, string> = {
  NEVER_SIGNED_IN: 'Never signed in',
  USER_INACTIVE: 'Not signed in for over 90 days',
  REVIEW_OVERDUE: 'Not reviewed for over 180 days',
  EXPIRING_SOON: 'Ends within 14 days',
}
export const flagText = (code: string): string => FLAGS[code] ?? code

const DOMAINS: Record<string, string> = {
  EMPLOYEE: 'Employees',
  INVESTOR: 'Investors',
  UNIVERSITY_PARTNER: 'University partners',
  PLATFORM_ADMIN: 'Platform administrators',
}
export const domainText = (code: string): string => DOMAINS[code] ?? code

/** A real calendar date as `YYYY-MM-DD`. */
export function isIsoDate(text: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) return false
  const d = new Date(`${text}T00:00:00Z`)
  return !Number.isNaN(d.getTime()) && d.toISOString().startsWith(text)
}

/** The end of the chosen day, UTC, as an instant for the API; null when the text is not a date. */
export function expiryInstant(text: string): string | null {
  return isIsoDate(text) ? `${text}T23:59:59.000Z` : null
}

export type DelegationForm = { delegate: string; scope: string; reason: string; expires: string }

/** Field problems for the request form, by field name, or an empty object. `today` is a `YYYY-MM-DD` date passed in so the check stays pure. */
export function delegationProblems(f: DelegationForm, today: string): Record<string, string> {
  const e: Record<string, string> = {}
  if (!f.delegate) e.delegate = 'Choose who receives the access.'
  if (!f.scope) e.scope = 'Choose a region or property.'
  if (f.reason.trim().length < MIN_REASON_LENGTH) e.reason = `Give a reason of at least ${MIN_REASON_LENGTH} characters.`
  if (!isIsoDate(f.expires)) e.expires = 'Use a date as YYYY-MM-DD.'
  else if (f.expires <= today) e.expires = 'The last day must be after today.'
  else {
    const days = (Date.parse(`${f.expires}T00:00:00Z`) - Date.parse(`${today}T00:00:00Z`)) / 86_400_000
    if (days > MAX_DELEGATION_DAYS) e.expires = `Temporary access lasts at most ${MAX_DELEGATION_DAYS} days.`
  }
  return e
}
