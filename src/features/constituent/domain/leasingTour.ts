import { z } from 'zod'
import type { TourBookingData, TourSlotData } from '../../../shared/api/types'
import { phoneOk } from './leasingBrowse'

/**
 * Campus Leasing staffed tours (LSG4): framework-free. The times, places left, reminders and every status come from the server (LeasingTourRules.cs); this only groups the offered times by day,
 * keeps a chosen time as one string, and gives the booking forms the checks the server repeats. A time is a date and a property-local start time; there is no slot id.
 */

export const PARTY_CHOICES = [1, 2, 3, 4].map((n) => ({ value: String(n), label: n === 1 ? 'Just me' : `${n} people` }))
export const ACCESS_CHOICES = [
  { value: 'STEP_FREE', label: 'Step-free route' }, { value: 'HEARING', label: 'Hearing support' }, { value: 'VISUAL', label: 'Visual support' }, { value: 'OTHER', label: 'Another need (the host will ask)' },
] as const

export interface SlotRef { date: string; startTime: string }

/** One string for a radio choice: the date, a bar and the start time. */
export const slotKey = (s: SlotRef): string => `${s.date}|${s.startTime}`

export function splitSlotKey(key: string): SlotRef | null {
  const m = /^(\d{4}-\d{2}-\d{2})\|(\d{2}:\d{2})$/.exec(key)
  return m ? { date: m[1]!, startTime: m[2]! } : null
}

export interface DaySlots { date: string; dayLabel: string; slots: TourSlotData[] }

/** The offered times grouped by day, in the order the server sent them (date, then time). */
export function groupByDay(slots: readonly TourSlotData[]): DaySlots[] {
  const days: DaySlots[] = []
  for (const s of slots) {
    const last = days[days.length - 1]
    if (last && last.date === s.date) last.slots.push(s)
    else days.push({ date: s.date, dayLabel: s.dayLabel, slots: [s] })
  }
  return days
}

export const placesText = (n: number): string => (n === 1 ? '1 place left' : `${n} places left`)

/** "3 days with times", or what to do when there are none. */
export function offerSummary(slots: readonly TourSlotData[]): string {
  if (slots.length === 0) return 'There are no open staffed tour times in the next two weeks. Ask a person about a visit.'
  const days = groupByDay(slots).length
  return `${slots.length} ${slots.length === 1 ? 'time' : 'times'} on ${days} ${days === 1 ? 'day' : 'days'}`
}

export const tourSchema = z.object({
  slot: z.string().refine((v) => splitSlotKey(v) !== null, 'Choose a tour time.'),
  givenName: z.string().trim().min(1, 'Enter your first name.').max(80, 'Use at most 80 characters.'),
  email: z.string().trim().email('Enter a valid email address.').max(254, 'Use at most 254 characters.'),
  phone: z.string().trim(),
  followUp: z.enum(['EMAIL', 'PHONE', 'NONE'], { message: 'Choose how you would like us to follow up.' }),
  consent: z.boolean().refine((v) => v, 'Tick the box to say we may use your details to reply.'),
  partySize: z.string(),
  accessNeed: z.string(),
}).superRefine((v, ctx) => {
  if (v.phone !== '' && !phoneOk(v.phone)) ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number with seven to fifteen digits, or leave it empty.' })
  else if (v.followUp === 'PHONE' && v.phone === '') ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number we can call, or choose email.' })
})

export type TourValues = z.infer<typeof tourSchema>

export const EMPTY_TOUR: TourValues = { slot: '', givenName: '', email: '', phone: '', followUp: 'EMAIL', consent: false, partySize: '1', accessNeed: '' }

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** Opening a booking again: the reference and the email it was made with. */
export const findSchema = z.object({
  reference: z.string().trim().regex(GUID, 'Enter the reference from your booking.'),
  email: z.string().trim().email('Enter the email address the tour was booked with.'),
})
export type FindValues = z.infer<typeof findSchema>
export const EMPTY_FIND: FindValues = { reference: '', email: '' }

/** The server's per-field messages for the booking form, first message per field. The server names the time "slot". */
export function serverTourErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<keyof TourValues | 'challenge' | 'propertyId', string>> {
  const out: Partial<Record<keyof TourValues | 'challenge' | 'propertyId', string>> = {}
  if (!fieldErrors) return out
  for (const key of ['slot', 'givenName', 'email', 'phone', 'followUp', 'consent', 'partySize', 'accessNeed', 'challenge', 'propertyId'] as const) {
    const m = fieldErrors[key]?.[0] ?? fieldErrors[key.toLowerCase()]?.[0]
    if (m) out[key] = m
  }
  return out
}

/** "Tue 2 Feb at 10:00 am". */
export const bookingWhen = (b: Pick<TourBookingData, 'dayLabel' | 'timeLabel'>): string => `${b.dayLabel} at ${b.timeLabel}`

export type BookingTone = 'success' | 'info' | 'warning'
/** Booked reads as confirmed, a passed time as waiting for a person, and a cancelled or missed one as a warning. Words always carry the meaning. */
export const bookingTone = (status: string): BookingTone => (status === 'BOOKED' || status === 'ATTENDED' ? 'success' : status === 'PAST' ? 'info' : 'warning')

/** What a person can still do with a booking. */
export function changeNote(b: Pick<TourBookingData, 'canChange' | 'reschedulesLeft'>): string {
  if (!b.canChange) return 'This booking can no longer be changed. Ask a person if you need to.'
  return b.reschedulesLeft === 1 ? 'You can move this tour once more.' : `You can move this tour ${b.reschedulesLeft} more times.`
}

/** The route to ask a person about a visit, with the topic and property filled in. */
export const askAboutVisit = (propertyId: string): string => `/leasing/ask/person?topic=TOURS${propertyId ? `&property=${encodeURIComponent(propertyId)}` : ''}`

/** The pages of the Tour tab that draw real data. The self-guided page stays a plan. */
export const TOUR_LIVE_PAGES: readonly string[] = ['leasing/tour/book']
