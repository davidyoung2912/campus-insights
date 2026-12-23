import type {
  AmenitiesData, ArrivalData, BalanceData, ChargeLineData, FamilySharingData, GuestsData, InspectionData, NotificationPrefsData, PackagesData, ReadinessGroupData, ReadinessItemData,
  RequestData, TouchpointDetailData, TouchpointItemData, TouchpointListData,
} from '../../../shared/api/types'
import { dayNumber, addDays } from '../../../shared/visual/logic/dates'
import { dayText, type Mark, type MarkState, type PictureData } from '../../../shared/visual/logic/model'
import type { Point } from '../../../shared/visual/logic/showMe'
import { CHARGE_LABELS, money, nightsText, orderLines, packageLine } from './daily'
import { endsLine, STATUS_LABELS as SHARE_STATUS_LABELS, topicsFor, type ShareRole } from './familyAccess'
import { longDate } from './livingNav'
import { clock, FIRST_48, slotDays, slotTimes, STATUS_LABELS } from './moveIn'
import { duePhrase, EVENT_LABELS } from './touchpointView'

/**
 * The resident's frame, Pre-arrival, Move-in and Daily routine pages as pictures (docs/visual-pages-plan.md, VP2). Every date, amount, count and state is the server's;
 * nothing is added up or worked out here. Show me points are written out per picture, so a picture without something worth pointing out says nothing.
 */

/** Most ledger lines drawn as bars; the ledger below lists them all (a starting value, untuned). */
export const LEDGER_BARS = 12
/** Most events drawn on the record timeline, newest kept (a starting value, untuned). */
export const RECORD_EVENTS = 12

const DAY_MINUTES = 24 * 60
const DONE_STATUSES: readonly string[] = ['SUBMITTED', 'VERIFIED']

export const readyRowId = (code: string) => `ready-${code}`
export const areaRowId = (code: string) => `area-${code}`
export const requestRowId = (id: string) => `request-${id}`
export const parcelRowId = (id: string) => `parcel-${id}`
export const shareRowId = (id: string) => `share-${id}`
export const chargeLineRowId = (l: Pick<ChargeLineData, 'typeCode' | 'dueDate' | 'amount'>) => `line-${l.typeCode}-${l.dueDate}-${l.amount}`

// ---- Frame pages --------------------------------------------------------------------------------------------

/** The server's three counts. "Open" includes what needs you, so they are bars side by side and not parts of a whole. */
export function updatesBarsPicture(counts: TouchpointListData['counts']): PictureData {
  const bar = (id: string, label: string, value: number, state: MarkState): Mark => ({ id, label, value, valueText: String(value), state, stateText: '' })
  return {
    kind: 'bars', title: 'Your updates',
    marks: counts.all === 0 ? [] : [bar('needs', 'Needs you', counts.needsYou, 'watch'), bar('open', 'Open, including those', counts.open, 'neutral'), bar('done', 'Done', counts.done, 'done')],
  }
}

/** The due dates of what is waiting on the resident, from the list being shown. */
export function updatesRailPicture(items: readonly TouchpointItemData[], today: string): PictureData {
  return {
    kind: 'rail', title: 'When things are due', today,
    marks: items.filter((i) => i.needsYou && i.dueOn).map((i): Mark => ({
      id: i.id, label: i.title, date: i.dueOn!, state: (i.daysToDue ?? 0) < 0 ? 'bad' : 'next', stateText: duePhrase(i.daysToDue) ?? '', href: `/living/updates/${i.id}`,
    })),
  }
}

export function duePoints(data: PictureData): Point[] {
  const late = data.marks.filter((m) => m.state === 'bad')
  const first = late[0] ?? [...data.marks].sort((a, b) => (a.date ?? '').localeCompare(b.date ?? ''))[0]
  return first ? [{ markId: first.id, text: `${first.label}: ${first.stateText || `due ${dayText(first.date!)}`}.` }] : []
}

/** The day of a server time, as this device writes it in the list below. */
function localDay(utc: string): string {
  const d = new Date(utc)
  if (Number.isNaN(d.getTime())) return utc.slice(0, 10)
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
}

export function eventsPicture(events: TouchpointDetailData['events']): PictureData {
  const by = { RESIDENT: 'By you', STAFF: 'By the building', SYSTEM: 'Automatic' } as const
  return {
    kind: 'timeline', title: 'What has happened',
    marks: events.map((e, i): Mark => ({ id: `${e.code}-${i}`, label: EVENT_LABELS[e.code] ?? e.code, date: localDay(e.occurredAtUtc), state: 'done', stateText: '', detail: [by[e.actor]] })),
  }
}

export function recordsPicture(acks: readonly TouchpointItemData[], requests: readonly RequestData[]): PictureData {
  const marks: Mark[] = [
    ...acks.map((a): Mark => ({ id: a.id, label: a.title, date: a.issuedOn, state: a.status === 'ACKNOWLEDGED' ? 'done' : a.needsYou ? 'next' : 'neutral', stateText: '', href: `/living/updates/${a.id}` })),
    ...requests.map((r): Mark => ({ id: r.id, label: `Repair: ${r.categoryLabel}`, date: r.created, state: r.status === 'DONE' ? 'done' : 'current', stateText: r.steps.find((s) => s.code === r.status)?.label ?? r.status })),
  ]
  return { kind: 'timeline', title: 'Your records by date', marks: marks.sort((a, b) => a.date!.localeCompare(b.date!)).slice(-RECORD_EVENTS) }
}

const openShares = (d: FamilySharingData) => d.shares.filter((s) => s.status === 'ACTIVE' || s.status === 'PENDING')

/** Each open sharing window. One with no end runs to today, and says so on its card. */
export function sharingSpanPicture(d: FamilySharingData): PictureData {
  return {
    kind: 'span', title: 'Who has access, and until when', today: d.today,
    marks: openShares(d).map((s): Mark => ({
      id: s.id, label: s.person, date: s.sinceUtc.slice(0, 10), end: s.lastDay ?? (s.endsAtMoveIn ? d.moveInDate : d.today),
      state: s.status === 'ACTIVE' ? 'current' : 'next', stateText: SHARE_STATUS_LABELS[s.status] ?? s.status, row: shareRowId(s.id), detail: [endsLine(s, d.moveInDate)],
    })),
  }
}

export function sharingTilesPicture(d: FamilySharingData): PictureData {
  return {
    kind: 'tiles', title: 'Who sees what',
    marks: openShares(d).flatMap((s) => topicsFor(d.topics, s.relationshipCode as ShareRole).map((t): Mark => {
      const shared = s.topics.includes(t.code)
      return { id: `${s.id}:${t.code}`, label: t.label, group: s.person, state: shared ? 'good' : 'later', stateText: shared ? 'Shared' : 'Not shared', row: shareRowId(s.id) }
    })),
  }
}

/** The saved quiet hours on a 24-hour band. Equal times mean there are none, so nothing is drawn. */
export function quietPicture(p: Pick<NotificationPrefsData, 'quietStartMinute' | 'quietEndMinute'>): PictureData {
  const { quietStartMinute: from, quietEndMinute: to } = p
  const block = (start: number, finish: number, quiet: boolean): Mark => ({
    id: `${start}`, label: quiet ? 'Quiet' : 'Can be sent', lane: 'Messages', start, finish, time: `${clock(start)} to ${clock(finish)}`, state: quiet ? 'later' : 'good', stateText: '',
  })
  const parts = from === to ? [] : from < to
    ? [block(0, from, false), block(from, to, true), block(to, DAY_MINUTES, false)]
    : [block(0, to, true), block(to, from, false), block(from, DAY_MINUTES, true)]
  return { kind: 'lanes', title: 'Your quiet hours over a day', marks: parts.filter((m) => m.finish! > m.start!) }
}

// ---- Pre-arrival --------------------------------------------------------------------------------------------

/** One ring per checklist group, over its required items. */
export function readinessRingPicture(group: ReadinessGroupData): PictureData {
  return {
    kind: 'ring', title: group.label,
    marks: group.items.filter((i) => i.required).map((i): Mark => ({
      id: i.code, label: i.label, state: DONE_STATUSES.includes(i.status) ? 'done' : i.status === 'STARTED' ? 'current' : 'later', stateText: STATUS_LABELS[i.status] ?? i.status, row: readyRowId(i.code),
    })),
  }
}

export function readinessPoints(data: PictureData): Point[] {
  const next = data.marks.find((m) => m.state !== 'done')
  return next ? [{ markId: next.id, text: `Next: ${next.label}.` }] : []
}

/** The stages an item goes through. Only a document is opened in the portal, so only it has that stage unless the server says an item is in it. */
function stagesOf(item: ReadinessItemData): readonly string[] {
  return item.kind === 'DOCUMENT' || item.status === 'STARTED' ? ['NOT_STARTED', 'STARTED', 'SUBMITTED', 'VERIFIED'] : ['NOT_STARTED', 'SUBMITTED', 'VERIFIED']
}

export function itemStepsPicture(title: string, items: readonly ReadinessItemData[]): PictureData {
  return {
    kind: 'steps', title,
    marks: items.flatMap((item) => {
      const stages = stagesOf(item)
      const at = stages.indexOf(item.status)
      return stages.map((code, i): Mark => {
        const state: MarkState = i < at || (i === at && at === stages.length - 1) ? 'done' : i === at ? 'current' : 'later'
        return { id: `${item.code}:${code}`, label: STATUS_LABELS[code]!, group: item.label, state, stateText: state === 'done' ? 'Reached' : state === 'current' ? 'You are here' : 'Not yet', row: readyRowId(item.code) }
      })
    }),
  }
}

export function itemStepsPoints(items: readonly ReadinessItemData[], data: PictureData): Point[] {
  const item = items.find((i) => i.required && !DONE_STATUSES.includes(i.status))
  const mark = item && data.marks.find((m) => m.id === `${item.code}:${item.status}`)
  return item && mark ? [{ markId: mark.id, text: `${item.label}: ${STATUS_LABELS[item.status] ?? item.status}.` }] : []
}

/** Each day with arrival hours: yours, open or full. The places left in each hour are the server's, on the day's card. */
export function slotCalendarPicture(d: ArrivalData): PictureData {
  return {
    kind: 'calendar', title: 'Arrival days', today: d.today,
    marks: slotDays(d.slots).map((day): Mark => {
      const mine = day.slots.some((s) => s.mine)
      const open = day.slots.some((s) => !s.full)
      return {
        id: day.date, label: dayText(day.date), date: day.date, state: mine ? 'current' : open ? 'good' : 'neutral', stateText: mine ? 'Your slot' : open ? 'Open places' : 'Full',
        row: `lv-slot-${day.date}`, detail: day.slots.map((s) => `${slotTimes(s)}: ${s.mine ? 'your slot' : s.full ? 'full' : `${s.remaining} left`}`),
      }
    }),
  }
}

export function fastPassPicture(d: ArrivalData): PictureData {
  const b = d.booking
  return {
    kind: 'calendar', title: 'Your arrival day', today: d.today,
    marks: b ? [{ id: 'arrival', label: 'Your arrival', date: b.date, time: `${clock(b.startMinute)} to ${clock(b.endMinute)}`, state: 'current', stateText: 'Booked', detail: [`Code ${b.passCode}`] }] : [],
  }
}

/** The loading window inside your slot. `open` comes from the page's own reading of the time. */
export function parkingPicture(d: ArrivalData, open: boolean): PictureData {
  const b = d.booking
  const block = (id: string, label: string, start: number, finish: number, state: MarkState, stateText: string): Mark => ({ id, label, lane: id === 'slot' ? 'Your slot' : 'Loading', start, finish, time: `${clock(start)} to ${clock(finish)}`, state, stateText })
  return {
    kind: 'lanes', title: b ? `Your loading window on ${dayText(b.date)}` : 'Your loading window',
    marks: b ? [block('slot', 'Arrival slot', b.startMinute, b.endMinute, 'neutral', ''), block('loading', 'Loading zone held', b.startMinute, b.loadingEndMinute, open ? 'current' : 'next', open ? 'Open now' : '')] : [],
  }
}

export function countdownPicture(d: ArrivalData): PictureData {
  return {
    kind: 'calendar', title: 'Your move-in day', today: d.today,
    marks: [{ id: 'move-in', label: 'Move-in day', date: d.moveInDate, state: d.daysToMoveIn === 0 ? 'current' : 'next', stateText: d.daysToMoveIn === 0 ? 'Today' : `${d.daysToMoveIn} ${d.daysToMoveIn === 1 ? 'day' : 'days'} to go` }],
  }
}

// ---- Move-in ------------------------------------------------------------------------------------------------

export function inspectionPicture(d: InspectionData): PictureData {
  return {
    kind: 'tiles', title: 'Room by room',
    marks: d.areas.map((a): Mark => ({
      id: a.code, label: a.label, state: !a.condition ? 'later' : a.condition === 'DEFECT' ? 'watch' : 'done',
      stateText: !a.condition ? 'To do' : a.condition === 'DEFECT' ? 'Has a defect' : 'Recorded', row: areaRowId(a.code), ...(a.note ? { detail: [a.note] } : {}),
    })),
  }
}

export function inspectionPoints(data: PictureData): Point[] {
  const defect = data.marks.find((m) => m.state === 'watch')
  const todo = data.marks.find((m) => m.state === 'later')
  return [...(todo ? [{ markId: todo.id, text: `Still to do: ${todo.label}.` }] : []), ...(defect ? [{ markId: defect.id, text: `${defect.label} has a defect noted.` }] : [])]
}

const flow = (title: string, steps: readonly (readonly [string, string?])[]): PictureData => ({
  kind: 'flow', title, marks: steps.map(([label, detail], i): Mark => ({ id: `step-${i + 1}`, label, ...(detail ? { detail: [detail] } : {}) })),
})

export const firstDaysPicture = (): PictureData => flow('Your first two days', FIRST_48.map((s) => [s.title, s.text] as const))

export const keysPicture = (): PictureData => flow('Your keys, start to finish', [
  ['Collect', 'At the front desk on move-in day, with your photo card.'], ['Use', 'Keys are signed for once.'],
  ['If lost', 'The front desk replaces them; a replacement may carry a fee.'], ['Return', 'Hand them back when you move out.'],
])

export const reportFlowPicture = (): PictureData => flow('What happens after you send it', [
  ['Received', 'The building has your request.'], ['Scheduled', 'The team plans a visit.'], ['In progress', 'The work is under way.'], ['Done', 'The team marks it finished.'], ['You rate it', 'You say how it went.'],
])

// ---- Daily routine ------------------------------------------------------------------------------------------

/** The three figures the server sent. "Due now" includes what is overdue, so they are bars and not parts of a whole. */
export function balanceBarsPicture(d: BalanceData): PictureData {
  const bar = (id: string, label: string, value: number, state: MarkState): Mark => ({ id, label, value, valueText: money(value), state, stateText: '' })
  return {
    kind: 'bars', title: 'What is due',
    marks: d.due === 0 && d.overdue === 0 && d.upcoming === 0 ? [] : [bar('due', 'Due now, including overdue', d.due, 'watch'), bar('overdue', 'Overdue', d.overdue, 'bad'), bar('upcoming', 'Next 30 days', d.upcoming, 'later')],
  }
}

const CHARGE_STATES: Readonly<Record<string, MarkState>> = { PAID: 'done', UPCOMING: 'later', DUE: 'watch', OVERDUE: 'bad' }

export function ledgerPicture(lines: readonly ChargeLineData[]): PictureData {
  return {
    kind: 'bars', title: 'Your charges by due date',
    marks: orderLines(lines).slice(0, LEDGER_BARS).sort((a, b) => a.dueDate.localeCompare(b.dueDate)).map((l): Mark => ({
      id: chargeLineRowId(l), label: `${l.label}, ${dayText(l.dueDate)}`, value: l.amount, valueText: money(l.amount), state: CHARGE_STATES[l.status] ?? 'neutral',
      stateText: CHARGE_LABELS[l.status] ?? l.status, row: chargeLineRowId(l),
    })),
  }
}

export function ledgerPoints(data: PictureData): Point[] {
  const late = data.marks.find((m) => m.state === 'bad') ?? data.marks.find((m) => m.state === 'watch')
  return late ? [{ markId: late.id, text: `${late.label}: ${late.stateText}.` }] : []
}

/** One stepper per open request. Two requests alike in kind and day are numbered apart. */
export function trackStepsPicture(open: readonly RequestData[]): PictureData {
  const seen = new Map<string, number>()
  return {
    kind: 'steps', title: 'Where each request is',
    marks: open.flatMap((r) => {
      const name = `${r.categoryLabel}, sent ${dayText(r.created)}`
      const n = (seen.get(name) ?? 0) + 1
      seen.set(name, n)
      return r.steps.map((s): Mark => {
        const state: MarkState = s.code === r.status ? 'current' : s.reached ? 'done' : 'later'
        return { id: `${r.id}:${s.code}`, label: s.label, group: n > 1 ? `${name} (${n})` : name, state, stateText: state === 'current' ? 'Now' : state === 'done' ? 'Reached' : 'Not yet', row: requestRowId(r.id) }
      })
    }),
  }
}

export function windowSpanPicture(open: readonly RequestData[], today: string): PictureData {
  return {
    kind: 'span', title: 'Expected windows (a guess, not a promise)', today,
    marks: open.map((r): Mark => ({ id: r.id, label: r.categoryLabel, date: r.windowFrom, end: r.windowTo, state: 'current', stateText: '', row: requestRowId(r.id) })),
  }
}

export function trackPoints(data: PictureData): Point[] {
  const now = data.marks.find((m) => m.state === 'current')
  return now ? [{ markId: now.id, text: `${now.group}: ${now.label}.` }] : []
}

export function ratingsPicture(rated: readonly RequestData[]): PictureData {
  return {
    kind: 'dots', title: 'The ratings you gave', limit: 5,
    marks: rated.map((r): Mark => ({ id: r.id, label: r.categoryLabel, date: r.updatedOn ?? r.created, value: r.rating ?? 0, valueText: `${r.rating} of 5`, state: 'neutral', stateText: '', row: requestRowId(r.id) })),
  }
}

export function parcelsPicture(d: PackagesData): PictureData {
  return {
    kind: 'bars', title: 'How long parcels have waited',
    marks: d.items.filter((p) => p.status === 'WAITING').map((p): Mark => ({
      id: p.id, label: p.carrier, value: p.daysWaiting, valueText: packageLine(p.daysWaiting), state: p.collectSoon ? 'watch' : 'neutral', stateText: p.collectSoon ? 'Collect soon' : '', row: parcelRowId(p.id),
    })),
  }
}

export function parcelPoints(data: PictureData): Point[] {
  const soon = data.marks.find((m) => m.state === 'watch')
  return soon ? [{ markId: soon.id, text: `Collect soon: ${soon.label}.` }] : []
}

/** Each active pass as a stay, from the arrival day to the day after the last night. */
export function guestStaysPicture(d: GuestsData): PictureData {
  return {
    kind: 'calendar', title: 'Guest stays', today: d.today,
    marks: d.items.filter((g) => g.status === 'ACTIVE' && dayNumber(g.visitDate) !== null).map((g): Mark => ({
      id: g.id, label: g.guestName, date: g.visitDate, end: addDays(g.visitDate, g.nights), state: 'current', stateText: nightsText(g.nights), detail: [`Arrives ${longDate(g.visitDate)}`],
    })),
  }
}

export function guestRingPicture(d: GuestsData): PictureData {
  return {
    kind: 'ring', title: 'Passes in use', limit: d.maxActive, limitText: `${d.active} of ${d.maxActive}`,
    marks: d.items.filter((g) => g.status === 'ACTIVE').map((g): Mark => ({ id: g.id, label: g.guestName, state: 'done', stateText: 'Active' })),
  }
}

/** The first day each amenity offers, one lane each. */
export function amenityDayPicture(d: AmenitiesData): PictureData {
  const date = d.amenities[0]?.days[0]?.date
  return {
    kind: 'lanes', title: date ? `Slots on ${dayText(date)}` : 'Slots',
    marks: d.amenities.flatMap((a) => (a.days.find((x) => x.date === date)?.slots ?? []).map((s): Mark => {
      const [label, state]: [string, MarkState] = s.mine ? ['Yours', 'current'] : s.past ? ['Passed', 'later'] : s.full ? ['Full', 'neutral'] : ['Open', 'good']
      return { id: `${a.id}:${s.startMinute}`, label, lane: a.label, start: s.startMinute, finish: s.endMinute, time: clock(s.startMinute), state, stateText: '', row: `lv-am-${a.code}` }
    })),
  }
}
