import type { ArrivalBookingData, ArrivalSlotData, ReadinessProgressData } from '../../../shared/api/types'
import { longDate, whenPhrase } from './livingNav'

/**
 * Framework-free helpers for the move-in pages (Campus Living CL8). The server decides what is allowed and works out progress; these only turn its answers into words and times.
 */

export const STATUS_LABELS: Readonly<Record<string, string>> = {
  NOT_STARTED: 'Not started',
  STARTED: 'In the portal',
  SUBMITTED: 'Done',
  VERIFIED: 'Checked by the building',
}

export const STATUS_TONES: Readonly<Record<string, 'good' | 'watch' | 'neutral' | 'info'>> = {
  NOT_STARTED: 'neutral',
  STARTED: 'watch',
  SUBMITTED: 'good',
  VERIFIED: 'good',
}

/** The label on the button for each action the server may offer. */
export const ACTION_LABELS: Readonly<Record<string, string>> = {
  START: 'Open in the portal',
  COMPLETE: 'Mark as done',
  REFERENCE: 'Save my code',
  RESET: 'Undo',
}

/** Which checklist group each page shows (a page key from the server's catalogue). */
export const PAGE_GROUPS: Readonly<Record<string, string | null>> = {
  readiness: null,
  documents: 'DOCUMENTS',
  insurance: 'INSURANCE',
}

export function progressLine(p: ReadinessProgressData): string {
  if (p.percent === null || p.percent === undefined) return 'Nothing is required yet.'
  return `${p.done} of ${p.total} required items done (${p.percent}%)`
}

/** The same limits as the server: four to twenty-four letters, digits or hyphens. */
export const REFERENCE_MIN = 4
export const REFERENCE_MAX = 24

export function referenceProblem(text: string): string | null {
  const t = text.trim()
  if (t.length === 0) return 'Enter the code.'
  if (t.length < REFERENCE_MIN || t.length > REFERENCE_MAX || !/^[A-Za-z0-9-]+$/.test(t)) return `Use ${REFERENCE_MIN} to ${REFERENCE_MAX} letters, digits or hyphens.`
  return null
}

/** 540 becomes "9:00 am". */
export function clock(minute: number): string {
  const h = Math.floor(minute / 60) % 24
  const m = minute % 60
  const suffix = h < 12 ? 'am' : 'pm'
  const h12 = h % 12 === 0 ? 12 : h % 12
  return `${h12}:${String(m).padStart(2, '0')} ${suffix}`
}

export function slotTimes(s: Pick<ArrivalSlotData, 'startMinute' | 'endMinute'>): string {
  return `${clock(s.startMinute)} to ${clock(s.endMinute)}`
}

export interface SlotDay { date: string; label: string; slots: ArrivalSlotData[] }

/** The slots grouped by day, in date then time order. */
export function slotDays(slots: readonly ArrivalSlotData[]): SlotDay[] {
  const sorted = [...slots].sort((a, b) => (a.date === b.date ? a.startMinute - b.startMinute : a.date < b.date ? -1 : 1))
  const days: SlotDay[] = []
  for (const s of sorted) {
    const last = days[days.length - 1]
    if (last && last.date === s.date) last.slots.push(s)
    else days.push({ date: s.date, label: longDate(s.date), slots: [s] })
  }
  return days
}

export type ParkingPhase = 'none' | 'later' | 'before' | 'open' | 'closed'

export interface ParkingState { phase: ParkingPhase; minutes: number; text: string }

/**
 * The loading-zone window of a booked arrival: it opens when the slot starts and is held for the loading minutes. `today` is the server's date (the demonstration may have moved it) and
 * `nowMinute` is the minute of the day on this device, used only when the booking is today.
 */
export function parkingState(booking: Pick<ArrivalBookingData, 'date' | 'startMinute' | 'loadingEndMinute'> | null | undefined, today: string, nowMinute: number): ParkingState {
  if (!booking) return { phase: 'none', minutes: 0, text: 'Book a move-in slot to get a loading-zone window.' }
  if (booking.date > today) return { phase: 'later', minutes: 0, text: `Your loading-zone window opens ${longDate(booking.date)} at ${clock(booking.startMinute)}.` }
  if (booking.date < today) return { phase: 'closed', minutes: 0, text: 'Your loading-zone window has passed.' }
  if (nowMinute < booking.startMinute) {
    const m = booking.startMinute - nowMinute
    return { phase: 'before', minutes: m, text: `Your window opens in ${m} minute${m === 1 ? '' : 's'}, at ${clock(booking.startMinute)}.` }
  }
  if (nowMinute < booking.loadingEndMinute) {
    const m = booking.loadingEndMinute - nowMinute
    return { phase: 'open', minutes: m, text: `Your loading-zone window is open for ${m} more minute${m === 1 ? '' : 's'}.` }
  }
  return { phase: 'closed', minutes: 0, text: 'Your loading-zone window has passed.' }
}

export function countdownLine(daysToMoveIn: number): string {
  return daysToMoveIn === 0 ? 'Move-in is today.' : `Move-in is ${whenPhrase(daysToMoveIn)}.`
}

export const DEFECT_NOTE_MIN = 3
export const DEFECT_NOTE_MAX = 200

export function defectNoteProblem(note: string): string | null {
  const t = note.trim()
  if (t.length < DEFECT_NOTE_MIN) return 'Say what is wrong in a few words.'
  if (t.length > DEFECT_NOTE_MAX) return `Keep it to ${DEFECT_NOTE_MAX} characters.`
  return null
}

/** What the first 48 hours guide says, in the order a resident needs it. Fictional: this is a demonstration building. */
export const FIRST_48: readonly { title: string; text: string }[] = [
  { title: 'Get online', text: 'Join the resident Wi-Fi from the sign on the back of your door. Streaming and video calls work in every room. If it will not connect, restart the router in the hallway cupboard once.' },
  { title: 'Laundry and trash', text: 'Laundry is on the ground floor and is open all day. Trash and recycling go in the chutes at each end of your floor; large boxes go flat in the loading bay.' },
  { title: 'Post and parcels', text: 'Post goes to your mailbox in the lobby. Parcels wait at the front desk; bring your photo card to collect.' },
  { title: 'Quiet hours', text: 'Quiet hours run from 10 pm to 7 am. Say hello to your neighbours early: a friendly word goes a long way.' },
  { title: 'If something is not right', text: 'Write down anything that needs fixing in your inspection first. After that, the Fix tab is where you report a problem.' },
  { title: 'In an emergency', text: 'Call your local emergency number first, then the front desk. Never wait for a reply in the app.' },
]

/** Building contacts: fictional, labelled as such on the page. */
export const CONTACTS: readonly { name: string; role: string; how: string }[] = [
  { name: 'Front desk', role: 'Keys, parcels and visitors', how: 'In the lobby, 8 am to 8 pm' },
  { name: 'Maintenance', role: 'Anything broken or leaking', how: 'Report it in the Fix tab once you have moved in' },
  { name: 'Resident life', role: 'Questions about community and events', how: 'Updates in this app' },
  { name: 'After hours', role: 'Lock-outs and urgent building problems', how: 'The number on the back of your door' },
]
