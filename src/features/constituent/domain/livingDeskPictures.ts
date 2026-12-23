import type { DeskDelegatePickupsData, DeskRequest, DeskWorkspace } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'
import { countMark } from './serverCounts'
import { handoffState } from './livingDesk'

/**
 * The front desk's pictures (docs/visual-pages-plan.md, VP11). The workspace sends no as-of date, so nothing has a today marker. Every date, state, word and figure is the server's: nothing is counted or added here.
 */

export const parcelRowId = (id: string) => `ld-parcel-${id}`
export const bookingRowId = (id: string) => `ld-booking-${id}`
export const callbackRowId = (id: string) => `ld-callback-${id}`
export const noticeRowId = (id: string) => `ld-notice-${id}`
export const handoffRowId = (id: string) => `ld-handoff-${id}`

export function queueLanesPicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'swimlanes', title: 'Queue by kind',
    marks: d.queue.map((q, i): Mark => ({ id: String(i), label: q.title, lane: q.kind, state: q.priority === 'High' ? 'bad' : 'next', stateText: `${q.priority} priority`, detail: [q.detail, `Owner: ${q.owner}`] })),
  }
}

export function parcelBarsPicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Days each parcel has been held',
    marks: d.packages.map((p): Mark => ({ id: p.id, label: `${p.resident}, unit ${p.unit}`, value: p.daysHeld, valueText: `${p.daysHeld} days`, state: p.issueId ? 'watch' : 'neutral', stateText: p.issueId ? 'Reported' : '', row: parcelRowId(p.id) })),
  }
}

export function delegateRailPicture(d: DeskDelegatePickupsData): PictureData {
  return {
    kind: 'rail', title: 'When delegate pickups expire',
    marks: d.waiting.map((p): Mark => ({ id: p.id, label: `${p.itemLabel} for ${p.resident}`, date: p.expiresAtUtc.slice(0, 10), state: 'watch', stateText: 'Expires' })),
  }
}

export function guestRingPicture(d: DeskWorkspace): PictureData {
  return { kind: 'ring', title: 'Guests arrived of expected today', marks: d.guests.map((g, i): Mark => ({ id: String(i), label: g.guest, state: g.arrived ? 'done' : 'later', stateText: g.arrived ? 'Arrived' : 'Not arrived' })) }
}

export function questionTilesPicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Routed questions by category',
    marks: d.questions.map((q): Mark => ({ id: q.id, label: q.summary ?? 'No details kept', group: q.category, state: q.closed ? 'done' : 'current', stateText: q.closed ? 'Closed' : 'Open', detail: [`To ${q.routeTo}`] })),
  }
}

export function bookingLanesPicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'lanes', title: 'Today by amenity',
    marks: d.bookings.map((b): Mark => ({ id: b.id, label: b.resident, lane: b.amenity, time: b.time, ...(b.startMinute !== undefined && b.endMinute !== undefined && b.endMinute > b.startMinute ? { start: b.startMinute, finish: b.endMinute } : {}), state: b.released ? 'neutral' : b.arrived ? 'done' : 'next', stateText: b.released ? 'Released' : b.arrived ? 'Arrived' : 'Expected', row: bookingRowId(b.id) })),
  }
}

export function requestStepsPicture(requests: readonly DeskRequest[]): PictureData {
  return {
    kind: 'steps', title: 'Request status',
    marks: requests.flatMap((r): Mark[] => [
      { id: `${r.id}-reported`, group: r.category, label: 'Reported', date: r.reported.slice(0, 10), state: 'done', stateText: 'Sent' },
      { id: `${r.id}-now`, group: r.category, label: r.status, state: /complete|closed|resolved/i.test(r.status) ? 'done' : 'current' },
    ]),
  }
}

export function outageTimelinePicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'timeline', title: 'Notices and flags by date',
    marks: [
      ...d.notices.map((n): Mark => ({ id: n.id, label: n.title, date: n.posted.slice(0, 10), state: n.flagged ? 'watch' : 'neutral', stateText: n.flagged ? 'Flagged' : n.category, row: noticeRowId(n.id) })),
      ...d.flags.map((f, i): Mark => ({ id: `flag-${i}`, label: f.note, date: f.atUtc.slice(0, 10), state: 'watch', stateText: f.kind })),
    ],
  }
}

export function directoryTilesPicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Who is open now',
    marks: d.directory.map((r): Mark => ({ id: r.title, label: r.title, state: r.openNow ? 'good' : 'later', stateText: r.openNow ? 'Staffed now' : 'Closed now' })),
  }
}

export function callbackLanesPicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'swimlanes', title: 'Callbacks by state',
    marks: d.callbacks.map((c): Mark => ({ id: c.id, label: `${c.resident}: ${c.topic}`, lane: c.state, date: c.atUtc.slice(0, 10), state: c.urgency === 'Urgent' ? 'bad' : 'neutral', stateText: c.urgency, row: callbackRowId(c.id) })),
  }
}

export function handoffTimelinePicture(d: DeskWorkspace): PictureData {
  return {
    kind: 'timeline', title: 'Handoffs by date',
    marks: d.handoffs.map((h): Mark => ({ id: h.id, label: h.text, date: h.atUtc.slice(0, 10), state: h.acknowledgedBy ? 'done' : h.priority === 'High' ? 'bad' : 'watch', stateText: handoffState(h), row: handoffRowId(h.id), detail: [`From ${h.from}`] })),
  }
}

export function topicBarsPicture(d: DeskWorkspace): PictureData {
  return { kind: 'bars', title: 'Questions by topic', marks: d.summary.questions.map((q): Mark => countMark(q.label, q.label, q.count)) }
}
