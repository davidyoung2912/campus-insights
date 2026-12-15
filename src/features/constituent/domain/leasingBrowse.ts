import { z } from 'zod'
import type { LeasingAvailability, LeasingPlanAvailability, PublicPropertySummary } from '../../../shared/api/types'

/**
 * Campus Leasing browse and lead form (LSG1): framework-free. Which properties exist, what a floor plan is and whether a lead is accepted are the server's decisions
 * (LeasingPublicService, LeasingLeadRules.cs); this only filters what was sent, words it plainly and gives the form the same checks so a mistake shows before a round trip.
 */

export interface BrowseFilter { text: string; amenities: readonly string[]; bedrooms: number | null; openOnly: boolean }

export const EMPTY_FILTER: BrowseFilter = { text: '', amenities: [], bedrooms: null, openOnly: false }

/** Properties that match every part of the filter. Text matches the property, campus, university or market name; every chosen amenity must be present; a bedroom count must be offered; "open" keeps only a property the server reads as having beds open or a few (unknown is not open). */
export function filterProperties(list: readonly PublicPropertySummary[], f: BrowseFilter): PublicPropertySummary[] {
  const t = f.text.trim().toLowerCase()
  return list.filter((p) =>
    (t === '' || [p.name, p.campusName, p.universityName, p.marketName].some((x) => x.toLowerCase().includes(t))) &&
    f.amenities.every((a) => p.amenities.some((x) => x.code === a)) &&
    (f.bedrooms === null || p.bedroomOptions.includes(f.bedrooms)) &&
    (!f.openOnly || p.availabilityStatus === 'OPEN' || p.availabilityStatus === 'FEW'))
}

export const isFiltered = (f: BrowseFilter): boolean => f.text.trim() !== '' || f.amenities.length > 0 || f.bedrooms !== null || f.openOnly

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
export const LEASING_LIVE_PAGES: readonly string[] = ['leasing/home/search', 'leasing/home/property']
