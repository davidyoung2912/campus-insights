import { z } from 'zod'
import type { LeasingAvailability, LeasingPlanAvailability, PublicPropertySummary } from '../../../shared/api/types'

/**
 * Campus Leasing browse and lead form (LSG1): framework-free. Which properties exist, what a floor plan is and whether a lead is accepted are the server's decisions
 * (LeasingPublicService, LeasingLeadRules.cs); this only filters what was sent, words it plainly and gives the form the same checks so a mistake shows before a round trip.
 */

/** term: the kind of term the person wants to move in ('' is any). maxRent: the highest published monthly rent per bed they would look at. features: published fact codes that must be there. */
export interface BrowseFilter { text: string; amenities: readonly string[]; bedrooms: number | null; openOnly: boolean; term: '' | 'FALL' | 'SPRING'; maxRent: number | null; roomType: '' | 'PRIVATE' | 'SHARED'; features: readonly string[] }

export const EMPTY_FILTER: BrowseFilter = { text: '', amenities: [], bedrooms: null, openOnly: false, term: '', maxRent: null, roomType: '', features: [] }

export const TERM_CHOICES = [{ value: 'FALL', label: 'Fall (10 or 12 month lease)' }, { value: 'SPRING', label: 'Spring only (5 month lease)' }] as const
export const RENT_BANDS: readonly number[] = [700, 900, 1100, 1300]
export const ROOM_TYPES = [{ value: 'PRIVATE', label: 'A private bedroom' }, { value: 'SHARED', label: 'A shared bedroom' }] as const
export const FEATURE_LABELS: Readonly<Record<string, string>> = { PETS_ALLOWED: 'Pets allowed', STEP_FREE_ENTRY: 'Step-free entry', LIFT: 'Lift', ADAPTED_UNITS: 'Adapted apartments' }

/** Whether a plan's lease lengths suit the term. */
export const leaseFitsTerm = (months: readonly number[], term: BrowseFilter['term']): boolean =>
  term === '' || (term === 'SPRING' ? months.includes(5) : months.includes(10) || months.includes(12))

/** Properties that match every part of the filter. Text matches the property, campus, university or market name; every chosen amenity must be present; a bedroom count must be offered; "open" keeps only a property the server reads as having beds open or a few (unknown is not open). */
export function filterProperties(list: readonly PublicPropertySummary[], f: BrowseFilter): PublicPropertySummary[] {
  const t = f.text.trim().toLowerCase()
  return list.filter((p) =>
    (t === '' || [p.name, p.campusName, p.universityName, p.marketName].some((x) => x.toLowerCase().includes(t))) &&
    f.amenities.every((a) => p.amenities.some((x) => x.code === a)) &&
    (f.bedrooms === null || p.bedroomOptions.includes(f.bedrooms)) &&
    (!f.openOnly || p.availabilityStatus === 'OPEN' || p.availabilityStatus === 'FEW') &&
    leaseFitsTerm(p.leaseMonths, f.term) &&
    (f.maxRent === null || (p.fromMonthlyRate !== null && p.fromMonthlyRate !== undefined && p.fromMonthlyRate <= f.maxRent)) &&
    (f.roomType === '' || p.roomTypes.includes(f.roomType)) &&
    f.features.every((x) => p.features.some((y) => y === x)))
}

/** Why a property is in the list: one plain line for each thing that was asked for and that its published information meets. Nothing is ranked or scored. */
export function matchReasons(p: PublicPropertySummary, f: BrowseFilter): string[] {
  const out: string[] = []
  if (f.text.trim() !== '') out.push(`Matches "${f.text.trim()}"`)
  if (f.bedrooms !== null) out.push(`Has ${bedroomLabel(f.bedrooms).toLowerCase()} plans`)
  if (f.term !== '') out.push(`Offers a lease for ${f.term === 'FALL' ? 'a Fall' : 'a Spring'} start`)
  if (f.maxRent !== null && p.fromMonthlyRate != null) out.push(`Published rent from $${p.fromMonthlyRate} a month per bed`)
  if (f.roomType !== '') out.push(`Has a ${f.roomType === 'PRIVATE' ? 'private' : 'shared'} bedroom option`)
  for (const code of f.features) out.push(FEATURE_LABELS[code] ?? code)
  for (const code of f.amenities) out.push(p.amenities.find((a) => a.code === code)?.label ?? code)
  if (f.openOnly) out.push('Looks to have beds open')
  return out
}

/** The filter as address parameters, so going to a property and back, or sharing the address, keeps the search. Empty parts are left out. */
export function filterToParams(f: BrowseFilter): URLSearchParams {
  const q = new URLSearchParams()
  if (f.text !== '') q.set('q', f.text)
  if (f.amenities.length) q.set('amenities', f.amenities.join(','))
  if (f.bedrooms !== null) q.set('beds', String(f.bedrooms))
  if (f.openOnly) q.set('open', '1')
  if (f.term !== '') q.set('term', f.term)
  if (f.maxRent !== null) q.set('max', String(f.maxRent))
  if (f.roomType !== '') q.set('room', f.roomType)
  if (f.features.length) q.set('has', f.features.join(','))
  return q
}

/** Reads the address back. A value that is not offered is ignored. */
export function filterFromParams(q: URLSearchParams): BrowseFilter {
  const list = (key: string) => (q.get(key) ?? '').split(',').filter((x) => /^[A-Z_]+$/.test(x))
  const num = (key: string) => { const v = q.get(key); return v !== null && /^\d{1,5}$/.test(v) ? Number(v) : null }
  const term = q.get('term'), room = q.get('room')
  return {
    text: (q.get('q') ?? '').slice(0, 80), amenities: list('amenities'), bedrooms: num('beds'), openOnly: q.get('open') === '1',
    term: term === 'FALL' || term === 'SPRING' ? term : '', maxRent: num('max'), roomType: room === 'PRIVATE' || room === 'SHARED' ? room : '',
    features: list('has').filter((x) => x in FEATURE_LABELS),
  }
}

export const isFiltered = (f: BrowseFilter): boolean =>
  f.text.trim() !== '' || f.amenities.length > 0 || f.bedrooms !== null || f.openOnly || f.term !== '' || f.maxRent !== null || f.roomType !== '' || f.features.length > 0

/** What the list says about a property's beds. An unknown status is said to be unknown, never "none". */
export function availabilityWords(status: string): string {
  return status === 'OPEN' ? 'Beds open' : status === 'FEW' ? 'A few beds open' : status === 'NONE' ? 'No beds open' : 'Availability unknown'
}

/** "About 12 beds open", "About 1 bed open", "No beds open" or "Ask a person": a count is shown only when the server sent one. */
export function openBedsText(p: LeasingPlanAvailability): string {
  if (p.openBeds === null || p.openBeds === undefined) return 'Ask a person'
  if (p.openBeds === 0) return 'No beds open'
  return `About ${p.openBeds} ${p.openBeds === 1 ? 'bed' : 'beds'} open`
}

/** "$850 a month per bed", or "Price on request" when no published rate is in force. Never a total. */
export function rateText(p: LeasingPlanAvailability): string {
  return p.monthlyRatePerBed === null || p.monthlyRatePerBed === undefined
    ? 'Price on request'
    : `${new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 }).format(p.monthlyRatePerBed)} a month per bed`
}

/** "Count dated 1 Dec 2026", or that there is none. The date is read as written, not shifted by the viewer's time zone. */
export function asOfText(a: Pick<LeasingAvailability, 'asOf'>): string {
  if (!a.asOf) return 'No recent property count'
  const [y, m, d] = a.asOf.split('-').map(Number)
  return `Count dated ${d} ${['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'][(m ?? 1) - 1]} ${y}`
}

/** The heading for the form: a waitlist question when nothing is known to be open. */
export const leadHeading = (name: string, action: string): string => action === 'WAITLIST' ? `Ask a person about the waitlist at ${name}` : `Ask a person about ${name}`

/** "3 properties", "1 property", "No property matches". */
export function resultCount(shown: number, total: number): string {
  if (shown === 0) return 'No property matches. Clear a filter to see more.'
  const word = `${shown} ${shown === 1 ? 'property' : 'properties'}`
  return shown === total ? word : `${word} of ${total}`
}

export function bedroomLabel(n: number): string { return n === 0 ? 'Studio' : `${n} bedroom${n === 1 ? '' : 's'}` }

/** "FALL_2027" as "Fall 2027". */
export function termLabel(code: string): string {
  if (code === 'FLEXIBLE') return 'Flexible'
  const [season, year] = code.split('_')
  return season && year ? `${season[0]}${season.slice(1).toLowerCase()} ${year}` : code
}

export const FOLLOW_UPS = [
  { value: 'EMAIL', label: 'Email me' },
  { value: 'PHONE', label: 'Call me' },
  { value: 'NONE', label: 'Do not contact me yet' },
] as const

export const phoneOk = (p: string): boolean => /^[\d\s\-()+]{7,30}$/.test(p) && p.replace(/\D/g, '').length >= 7 && p.replace(/\D/g, '').length <= 15

/** The lead form. The same rules the server enforces (LeasingLeadRules.Check); the server stays the authority. */
export const leadSchema = z.object({
  givenName: z.string().trim().min(1, 'Enter your first name.').max(80, 'Use at most 80 characters.'),
  email: z.string().trim().email('Enter a valid email address.').max(254, 'Use at most 254 characters.'),
  phone: z.string().trim(),
  followUp: z.enum(['EMAIL', 'PHONE', 'NONE'], { message: 'Choose how you would like us to follow up.' }),
  moveInTerm: z.string(),
  consent: z.boolean().refine((v) => v, 'Tick the box to say we may use your details to reply.'),
}).superRefine((v, ctx) => {
  if (v.phone !== '' && !phoneOk(v.phone)) ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number with seven to fifteen digits, or leave it empty.' })
  else if (v.followUp === 'PHONE' && v.phone === '') ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number we can call, or choose email.' })
})

export type LeadValues = z.infer<typeof leadSchema>

export const EMPTY_LEAD: LeadValues = { givenName: '', email: '', phone: '', followUp: 'EMAIL', moveInTerm: '', consent: false }

/** The server's per-field messages (a 400), first message per field, for the fields this form has. */
export function serverLeadErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<keyof LeadValues | 'challenge', string>> {
  const out: Partial<Record<keyof LeadValues | 'challenge', string>> = {}
  if (!fieldErrors) return out
  for (const key of ['givenName', 'email', 'phone', 'followUp', 'moveInTerm', 'consent', 'challenge'] as const) {
    const m = fieldErrors[key]?.[0] ?? fieldErrors[key.toLowerCase()]?.[0]
    if (m) out[key] = m
  }
  return out
}

/** The pages of Campus Leasing that draw real data. */
export const LEASING_LIVE_PAGES: readonly string[] = ['leasing/home/search', 'leasing/home/property', 'leasing/home/pricing', 'leasing/home/compare']
