export type Tone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'

export const LIFECYCLE_STATES = ['ACQUISITION', 'DEVELOPMENT', 'LEASE_UP', 'STABILIZED', 'REPOSITIONING', 'DISPOSITION', 'OTHER'] as const

const STATE: Record<string, string> = {
  ACQUISITION: 'Acquisition', DEVELOPMENT: 'Development', LEASE_UP: 'Lease-up', STABILIZED: 'Stabilized', REPOSITIONING: 'Repositioning', DISPOSITION: 'Disposition', OTHER: 'Other',
}
export const stateText = (code: string): string => STATE[code] ?? code

const CONFIG: Record<string, string> = {
  ON_CAMPUS: 'On campus', OFF_CAMPUS: 'Off campus', MIXED_USE: 'Mixed use', SCATTERED_SITE: 'Scattered site', UNKNOWN: 'Not recorded',
}
export const configurationText = (code: string): string => CONFIG[code] ?? code

const ROLE: Record<string, string> = { MANAGER: 'Manager', LEGAL_ENTITY: 'Legal entity', UNIVERSITY_PARTNER: 'University' }
export const partyRoleText = (code: string): string => ROLE[code] ?? code

const CONTACT: Record<string, string> = { PROPERTY_MANAGER: 'Property manager', LEASING_LEAD: 'Leasing lead', CAMPUS_LIAISON: 'Campus housing liaison' }
export const contactRoleText = (code: string): string => CONTACT[code] ?? code

const DOC: Record<string, string> = { BUDGET: 'Budget', INSURANCE: 'Insurance', AGREEMENT: 'Agreement' }
export const documentTypeText = (code: string): string => DOC[code] ?? code

export const targetStatusView = (code: string): { label: string; tone: Tone } =>
  code === 'APPROVED' ? { label: 'Approved', tone: 'good' } : code === 'PROPOSED' ? { label: 'Waiting for approval', tone: 'watch' } : { label: code, tone: 'neutral' }

/** A target value for display: percentages with a percent sign, currency as a whole amount, anything else as given. */
export function targetValueText(value: number, unit: string): string {
  if (unit === 'PERCENT') return `${Number.isInteger(value) ? value : value.toFixed(1)}%`
  if (unit === 'CURRENCY') return new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 }).format(value)
  return String(value)
}

/** A real calendar date as `YYYY-MM-DD`. */
export function isIsoDate(text: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) return false
  const d = new Date(`${text}T00:00:00Z`)
  return !Number.isNaN(d.getTime()) && d.toISOString().startsWith(text)
}

export type LifecycleForm = { state: string; date: string; note: string }

/** Field problems for a lifecycle change, by field. The server checks the same rules and the open state's start date; this catches what can be seen from the form. */
export function lifecycleProblems(f: LifecycleForm, currentState: string | null | undefined): Record<string, string> {
  const e: Record<string, string> = {}
  if (!f.state) e.state = 'Choose the new state.'
  else if (f.state === currentState) e.state = 'The property is already in that state.'
  if (!isIsoDate(f.date)) e.date = 'Use a date as YYYY-MM-DD.'
  if (f.note.length > 300) e.note = 'Keep the note to 300 characters.'
  return e
}

export type TargetForm = { year: string; metric: string; value: string }

/** Parses a target value: a plain non-negative number, with at most four decimals. Null when it is not one. */
export function parseTargetValue(text: string): number | null {
  const t = text.trim()
  if (!/^\d{1,12}(\.\d{1,4})?$/.test(t)) return null
  return Number(t)
}

export function targetProblems(f: TargetForm): Record<string, string> {
  const e: Record<string, string> = {}
  if (!/^\d{4}-\d{2}$/.test(f.year.trim())) e.year = 'Use an academic year such as 2026-27.'
  if (!f.metric) e.metric = 'Choose a measure.'
  const v = parseTargetValue(f.value)
  if (v === null) e.value = 'Enter a number.'
  else if ((f.metric === 'OCC-005' || f.metric === 'OCC-006') && v > 100) e.value = 'A percentage cannot be more than 100.'
  return e
}
