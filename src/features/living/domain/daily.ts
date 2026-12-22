import type { AmenityData, AmenityBookingData, ChargeLineData } from '../../../shared/api/types'
import { longDate } from './livingNav'

/**
 * Framework-free helpers for the daily-routine pages (Campus Living CL9). The server decides what is allowed and works out every amount, window and status; these only turn its
 * answers into words, and mirror the server's text limits so a form can say what is wrong before it is sent. The server repeats every check.
 */

export const DESCRIPTION_MIN = 10
export const DESCRIPTION_MAX = 300
export const GUEST_NAME_MAX = 30

export const money = (n: number): string => new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(n)

type Tone = 'good' | 'watch' | 'neutral' | 'info' | 'bad'

export const CHARGE_TONES: Readonly<Record<string, Tone>> = { PAID: 'good', UPCOMING: 'neutral', DUE: 'watch', OVERDUE: 'bad' }
export const CHARGE_LABELS: Readonly<Record<string, string>> = { PAID: 'Paid', UPCOMING: 'Coming up', DUE: 'Due today', OVERDUE: 'Overdue' }
export const REQUEST_TONES: Readonly<Record<string, Tone>> = { RECEIVED: 'neutral', SCHEDULED: 'info', IN_PROGRESS: 'watch', DONE: 'good' }
export const BOOKING_TONES: Readonly<Record<string, Tone>> = { BOOKED: 'good', CHECKED_IN: 'good', RELEASED: 'neutral', CANCELLED: 'neutral' }
export const BOOKING_LABELS: Readonly<Record<string, string>> = { BOOKED: 'Booked', CHECKED_IN: 'Checked in', RELEASED: 'Released', CANCELLED: 'Cancelled' }
export const GUEST_LABELS: Readonly<Record<string, string>> = { ACTIVE: 'Active', EXPIRED: 'Expired', CANCELLED: 'Cancelled' }

/** The leading sentence of the balance card. Only figures the server sent. */
export function balanceLine(due: number, overdue: number, upcoming: number): string {
  if (overdue > 0) return `${money(overdue)} is overdue. ${money(due)} is due now in all.`
  if (due > 0) return `${money(due)} is due now.`
  if (upcoming > 0) return `You owe nothing now. ${money(upcoming)} comes due in the next 30 days.`
  return 'You owe nothing and nothing is due in the next 30 days.'
}

/** Open charges first, in due-date order, then paid ones newest first (the server sends newest first). */
export function orderLines(lines: readonly ChargeLineData[]): ChargeLineData[] {
  const open = lines.filter((l) => l.status !== 'PAID').sort((a, b) => (a.dueDate < b.dueDate ? -1 : a.dueDate > b.dueDate ? 1 : 0))
  return [...open, ...lines.filter((l) => l.status === 'PAID')]
}

/** A problem with a report, or null. Mirrors the server: 10 to 300 characters, no web or email address. */
export function descriptionProblem(text: string): string | null {
  const t = text.trim()
  if (t.length < DESCRIPTION_MIN) return `Say what is wrong in at least ${DESCRIPTION_MIN} characters.`
  if (t.length > DESCRIPTION_MAX) return `Keep it to ${DESCRIPTION_MAX} characters.`
  if (/[@]|http|www\./i.test(t)) return 'Use plain words, with no web or email addresses.'
  return null
}

export function windowText(from: string, to: string): string {
  return `${longDate(from)} to ${longDate(to)}`
}

/** One line about how a report was made and when it last changed. */
export function requestDetail(r: { urgencyLabel: string; locationLabel?: string | null; contactLabel: string; updatedOn?: string | null }): string {
  const parts = [r.locationLabel, r.urgencyLabel, `Reply ${r.contactLabel.toLowerCase()}`, r.updatedOn ? `Last updated ${longDate(r.updatedOn)}` : null]
  return parts.filter(Boolean).join(' · ')
}

export const STAR_LABELS: readonly string[] = ['', 'Poor', 'Fair', 'Good', 'Very good', 'Excellent']

export function ratingLine(rating: number, followUp: boolean): string {
  return `You rated this ${rating} of 5.${followUp ? ' The property team will follow up with you privately.' : ''}`
}

/** A guest's first name: letters, spaces, hyphens and apostrophes. */
export function guestNameProblem(name: string): string | null {
  const t = name.trim()
  if (t.length === 0) return 'Give your guest\'s first name.'
  if (t.length > GUEST_NAME_MAX) return `Keep the name to ${GUEST_NAME_MAX} characters.`
  if (!/^[\p{L} '-]+$/u.test(t) || !/\p{L}/u.test(t)) return 'Letters only, please.'
  return null
}

export function packageLine(daysWaiting: number): string {
  if (daysWaiting <= 0) return 'Arrived today'
  return daysWaiting === 1 ? 'Waiting since yesterday' : `Waiting ${daysWaiting} days`
}

export function nightsText(n: number): string {
  return n === 1 ? '1 night' : `${n} nights`
}

/** The days of an amenity that have at least one slot you could still take, so the page can lead with them. */
export function openDays(a: AmenityData): number {
  return a.days.filter((d) => d.slots.some((s) => !s.full && !s.past)).length
}

/** My bookings that still count against the limit: booked or checked in, not before today. */
export function upcomingBookings(bookings: readonly AmenityBookingData[], today: string): AmenityBookingData[] {
  return bookings.filter((b) => (b.status === 'BOOKED' || b.status === 'CHECKED_IN') && b.date >= today)
}

export const DAILY_LIVE_PAGES: readonly string[] = ['balance', 'report', 'track', 'rate', 'packages', 'guests', 'amenities']
