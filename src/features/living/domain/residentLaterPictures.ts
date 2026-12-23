import type {
  AnnouncementsData, BillsData, ChoresData, ClubsData, EventsData, HouseholdAgreementData, HouseholdData, LivingRenewalData, LivingRenewalGroupData, MoveOutData, PackingData,
} from '../../../shared/api/types'
import { dayText, type Mark, type MarkState, type PictureData } from '../../../shared/visual/logic/model'
import type { Point } from '../../../shared/visual/logic/showMe'
import { choreLine } from './community'
import { EVENT_STATUS_LABELS, groupPacking, membersText, transferLine } from './communityLife'
import { money } from './daily'
import { clock } from './moveIn'

/**
 * The resident's Community, Renewal and Move-out pages as pictures (docs/visual-pages-plan.md, VP3). Every date, amount, count and state is the server's;
 * nothing is added up or worked out here. The deposit pictures and the lease year are in pictures.ts (VP1).
 */

export const roommateRowId = (name: string) => `lv-rm-${name}`
export const personRowId = (name: string) => `lv-person-${name}`
export const choreRowId = (code: string) => `lv-chore-${code}`
export const eventRowId = (id: string) => `lv-event-${id}`
export const newsRowId = (id: string) => `lv-news-${id}`
export const postRowId = (id: string) => `lv-post-${id}`
export const clubRowId = (id: string) => `lv-club-${id}`
export const packRowId = (code: string) => `lv-pack-${code}`
export const optionRowId = (code: string) => `lv-option-${code}`
export const checkRowId = (code: string) => `lv-check-${code}`
export const bookingRowId = (kind: string) => `lv-booking-${kind}`

/** Show me: the first mark in the wanted state, said in one sentence. */
export function pointAt(data: PictureData, state: MarkState, say: (m: Mark) => string): Point[] {
  const m = data.marks.find((x) => x.state === state)
  return m ? [{ markId: m.id, text: say(m) }] : []
}

// ---- Community ----------------------------------------------------------------------------------------------

export function introTilesPicture(d: HouseholdData): PictureData {
  const labels = new Map(d.interests.map((i) => [i.code, i.label]))
  return {
    kind: 'tiles', title: 'Who likes what',
    marks: d.roommates.flatMap((r) => r.interests.map((code): Mark => ({ id: `${r.firstName}:${code}`, label: labels.get(code) ?? code, group: r.firstName, state: 'neutral', stateText: '', row: roommateRowId(r.firstName) }))),
  }
}

export function agreementRingPicture(a: HouseholdAgreementData): PictureData {
  return {
    kind: 'ring', title: 'Who has confirmed',
    marks: a.version == null ? [] : a.people.map((p): Mark => ({ id: p.name, label: p.isMe ? 'You' : p.name, state: p.confirmed ? 'done' : 'later', stateText: p.confirmed ? 'Confirmed' : 'Not yet', row: personRowId(p.name) })),
  }
}

function choreMarks(c: ChoresData): Mark[] {
  return c.chores.map((x): Mark => ({
    id: x.code, label: x.label, state: x.done ? 'done' : x.mine ? 'current' : 'later', stateText: x.done ? 'Done' : x.mine ? 'Yours' : 'Not yet',
    row: choreRowId(x.code), detail: [choreLine(x.assignee, x.mine, x.done)],
  }))
}
export const choreTilesPicture = (c: ChoresData): PictureData => ({ kind: 'tiles', title: 'This week’s rota', marks: choreMarks(c) })
export const choreRingPicture = (c: ChoresData): PictureData => ({ kind: 'ring', title: 'Done this week', marks: choreMarks(c) })

const EVENT_STATES: Readonly<Record<string, MarkState>> = { OPEN: 'good', FULL: 'neutral', GOING: 'current', PAST: 'later' }

export function eventCalendarPicture(d: EventsData): PictureData {
  return {
    kind: 'calendar', title: 'Events by day', today: d.today,
    marks: d.items.map((e): Mark => ({
      id: e.id, label: e.title, date: e.date, time: `${clock(e.startMinute)} to ${clock(e.endMinute)}`, state: EVENT_STATES[e.status] ?? 'neutral',
      stateText: EVENT_STATUS_LABELS[e.status] ?? e.status, row: eventRowId(e.id), detail: [e.place],
    })),
  }
}

/** Events still to come that have a limit: the places left out of the places there are. Both figures are the server's. */
export function eventPlacesPicture(d: EventsData): PictureData {
  return {
    kind: 'bars', title: 'Places left',
    marks: d.items.flatMap((e): Mark[] => (e.status !== 'PAST' && e.capacity != null && e.spotsLeft != null
      ? [{ id: e.id, label: e.title, value: e.spotsLeft, target: e.capacity, valueText: `${e.spotsLeft} of ${e.capacity} left`, targetText: `${e.capacity} places`, date: e.date, row: eventRowId(e.id) }]
      : [])),
  }
}

/** The places left at each move-out time on one day, out of the bookings a time takes. */
export function moveOutTimesPicture(day: MoveOutData['days'][number]): PictureData {
  return {
    kind: 'bars', title: `Places left on ${dayText(day.date)}`,
    marks: day.times.flatMap((t): Mark[] => (t.capacity
      ? [{ id: String(t.startMinute), label: clock(t.startMinute), value: t.remaining, target: t.capacity, valueText: `${t.remaining} of ${t.capacity} left`, targetText: `${t.capacity} places` }]
      : [])),
  }
}

export function newsTimelinePicture(d: AnnouncementsData): PictureData {
  return {
    kind: 'timeline', title: 'Posts by date', today: d.today,
    marks: [...d.items].sort((a, b) => a.posted.localeCompare(b.posted)).map((a): Mark => ({
      id: a.id, label: a.title, date: a.posted, state: a.pinned ? 'current' : a.earlier ? 'done' : 'neutral', stateText: a.pinned ? 'Pinned' : '', row: newsRowId(a.id), detail: [a.categoryLabel],
    })),
  }
}

/** One tile a post, grouped by category, from the list being shown. No count is made here. */
export function boardTilesPicture(items: readonly { id: string; title: string; categoryLabel: string; mine: boolean }[]): PictureData {
  return {
    kind: 'tiles', title: 'Posts by category',
    marks: items.map((p): Mark => ({ id: p.id, label: p.title, group: p.categoryLabel, state: p.mine ? 'current' : 'neutral', stateText: p.mine ? 'Yours' : '', row: postRowId(p.id) })),
  }
}

export function clubBarsPicture(d: ClubsData): PictureData {
  return {
    kind: 'bars', title: 'Members per club',
    marks: d.items.map((c): Mark => ({ id: c.id, label: c.name, value: c.members, valueText: membersText(c.members), state: c.mine ? 'current' : 'neutral', stateText: c.mine ? 'Joined' : '', row: clubRowId(c.id) })),
  }
}

export function clubRingPicture(d: ClubsData): PictureData {
  return {
    kind: 'ring', title: 'Clubs you have joined', limit: d.maxClubs, limitText: `${d.joined} of ${d.maxClubs}`,
    marks: d.items.filter((c) => c.mine).map((c): Mark => ({ id: c.id, label: c.name, state: 'done', stateText: 'Joined', row: clubRowId(c.id) })),
  }
}

/** One ring per group of the packing list. */
export function packingRingPictures(d: PackingData): PictureData[] {
  return groupPacking(d.items).map((g): PictureData => ({
    kind: 'ring', title: g.group,
    marks: g.items.map((i): Mark => ({
      id: i.code, label: i.label, state: i.claimedBy ? 'done' : 'later', stateText: !i.claimedBy ? 'Not claimed' : i.mine ? 'You are bringing it' : `${i.claimedBy} is bringing it`, row: packRowId(i.code),
    })),
  }))
}

export function billArrowsPicture(d: BillsData): PictureData {
  return {
    kind: 'arrows', title: 'Who pays whom',
    marks: d.settle.map((t): Mark => ({
      id: `${t.from}|${t.to}`, label: transferLine(t), lane: t.fromMe ? 'You' : t.from, group: t.toMe ? 'You' : t.to, value: t.amount, valueText: money(t.amount),
      state: t.fromMe ? 'watch' : t.toMe ? 'good' : 'neutral', stateText: '',
    })),
  }
}

/** What each person paid, with their share marked on the same scale. */
export function billBarsPicture(d: BillsData): PictureData {
  return {
    kind: 'bars', title: 'Paid against share',
    marks: d.items.length === 0 ? [] : d.people.map((p): Mark => ({
      id: p.name, label: p.isMe ? 'You' : p.name, value: p.paid, valueText: `paid ${money(p.paid)}`, target: p.share, targetText: `share ${money(p.share)}`, state: p.isMe ? 'current' : 'neutral', stateText: '',
    })),
  }
}

// ---- Renewal ------------------------------------------------------------------------------------------------

export function offerRailPicture(d: LivingRenewalData, today: string): PictureData {
  const o = d.offer
  const dates: [string, string, string][] = o ? [['offered', 'Offered', o.offeredOn], ['early', 'Early rate ends', o.earlyBy], ['closes', 'Offer closes', o.closesOn], ['term', 'New term starts', o.newTermStarts]] : []
  const next = today ? dates.find(([, , date]) => date >= today)?.[0] : undefined
  return {
    kind: 'rail', title: 'Dates on your offer', today: today || undefined,
    marks: dates.map(([id, label, date]): Mark => ({ id, label, date, state: today && date < today ? 'done' : id === next ? 'next' : 'later', stateText: '' })),
  }
}

export function syncRingPicture(g: LivingRenewalGroupData): PictureData {
  return {
    kind: 'ring', title: 'Who has answered', limit: g.total, limitText: `${g.answered} of ${g.total}`,
    marks: g.people.map((p): Mark => ({ id: p.name, label: p.isMe ? 'You' : p.name, state: p.answered ? 'done' : 'later', stateText: p.answered ? 'Answered' : 'Not yet', row: personRowId(p.name) })),
  }
}

/** Each choice that has a rent, with today's rent marked on the same scale. A choice with no new rent has no bar. */
export function optionBarsPicture(d: LivingRenewalData): PictureData {
  const now = d.offer?.currentRent
  return {
    kind: 'bars', title: 'Monthly rent by choice',
    marks: now == null ? [] : d.options.flatMap((o): Mark[] => (o.monthlyRent == null ? [] : [{
      id: o.code, label: o.label, value: o.monthlyRent, valueText: money(o.monthlyRent), target: now, targetText: `now ${money(now)}`,
      state: d.decision?.answer === o.code ? 'current' : 'neutral', stateText: d.decision?.answer === o.code ? 'Your answer' : '', row: optionRowId(o.code),
    }])),
  }
}

// ---- Move-out -----------------------------------------------------------------------------------------------

function checkMarks(items: MoveOutData['bills']): Mark[] {
  return items.map((i): Mark => ({ id: i.code, label: i.label, state: i.done ? 'done' : 'later', stateText: i.done ? 'Done' : 'To do', row: checkRowId(i.code) }))
}

export function auditRingPicture(a: MoveOutData['audit']): PictureData {
  return { kind: 'ring', title: 'Self audit checks', limit: a.total, limitText: `${a.done} of ${a.total}`, marks: checkMarks(a.items) }
}

export const finalBillsRingPicture = (bills: MoveOutData['bills']): PictureData => ({ kind: 'ring', title: 'Accounts to close', marks: checkMarks(bills) })

const BOOKING_LABELS: Readonly<Record<string, string>> = { INSPECTION: 'Move-out inspection', KEYS: 'Key return' }

/** Your bookings, and the days that can still be booked until the keys are back. */
export function bookingCalendarPicture(d: MoveOutData, today: string): PictureData {
  const booked = d.bookings.map((b): Mark => ({ id: b.kind, label: BOOKING_LABELS[b.kind] ?? b.kind, date: b.date, time: clock(b.startMinute), state: 'current', stateText: 'Booked', row: bookingRowId(b.kind) }))
  const open = d.keysReturned ? [] : d.days.map((x): Mark => {
    const free = x.times.some((t) => t.remaining > 0)
    return { id: x.date, label: dayText(x.date), date: x.date, state: free ? 'good' : 'neutral', stateText: free ? 'Open times' : 'Full' }
  })
  return { kind: 'calendar', title: 'Booking days', today: today || undefined, marks: [...booked, ...open] }
}
