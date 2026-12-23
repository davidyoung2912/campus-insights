import type { LivingManagerWorkspace } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { countMark } from './serverCounts'

/**
 * The community manager's pictures (docs/visual-pages-plan.md, VP11). Every date, state, word and figure is the server's: nothing is counted or added here.
 */

export const entryRowId = (id: string) => `lm-entry-${id}`
export const eventRowId = (id: string) => `lm-event-${id}`
export const recoveryRowId = (id: string) => `lm-recovery-${id}`
export const dutyRowId = (id: string) => `lm-duty-${id}`

export function reviewDateRailPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'rail', title: 'Review dates', today: d.asOf,
    marks: d.directory.map((e): Mark => ({ id: e.id, label: e.title, date: e.review, state: e.reviewDue ? 'watch' : 'later', stateText: e.reviewDue ? 'Review due' : e.state, row: entryRowId(e.id) })),
  }
}

export function eventCalendarPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'calendar', title: 'Events', today: d.asOf,
    marks: d.events.map((e): Mark => ({ id: e.id, label: e.title, date: e.date, time: e.time, state: e.cancelled ? 'neutral' : 'next', stateText: e.cancelled ? 'Cancelled' : 'Scheduled', row: eventRowId(e.id) })),
  }
}

export function eventPlacesPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Places taken',
    marks: d.events.filter((e) => !e.cancelled).map((e): Mark => ({
      id: e.id, label: e.title, value: e.going, valueText: `${e.going} going`, row: eventRowId(e.id), ...(e.capacity ? { target: e.capacity, targetText: `of ${e.capacity}` } : {}),
    })),
  }
}

export function sendTimelinePicture(d: LivingManagerWorkspace): PictureData {
  return { kind: 'timeline', title: 'Resident messages by date', marks: d.broadcasts.map((b, i): Mark => ({ id: String(i), label: b.title, date: b.atUtc.slice(0, 10), state: 'neutral', stateText: b.state })) }
}

export function audienceBarsPicture(d: LivingManagerWorkspace): PictureData {
  return { kind: 'bars', title: 'Audience of each message', marks: d.broadcasts.map((b, i): Mark => ({ id: String(i), label: b.title, value: b.audienceSize, valueText: String(b.audienceSize) })) }
}

/** One path for each lease date a rule hangs from, the earliest rule first. */
export function lifecycleJourneyPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'journey', title: 'Rules along the lease',
    marks: [...d.lifecycle].sort((a, b) => a.anchor.localeCompare(b.anchor) || b.daysBefore - a.daysBefore).map((r): Mark => ({
      id: r.code, label: r.label, group: r.anchor, state: r.paused ? 'later' : 'next', stateText: r.paused ? 'Paused' : `${r.daysBefore} days before`,
    })),
  }
}

export function closureSpanPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'span', title: 'Amenity closures', today: d.asOf,
    marks: d.amenities.flatMap((a) => a.closures.map((c): Mark => ({ id: c.id, label: a.name, date: c.from, end: c.to, state: 'watch', stateText: c.reason }))),
  }
}

export function amenityDemandPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Bookings and waiting',
    marks: d.amenities.flatMap((a): Mark[] => [
      { id: `${a.id}-booked`, label: `${a.name}, booked`, value: a.bookingsAhead, valueText: String(a.bookingsAhead), state: 'done', stateText: '' },
      { id: `${a.id}-waiting`, label: `${a.name}, waiting`, value: a.waiting, valueText: String(a.waiting), state: 'watch', stateText: '' },
    ]),
  }
}

export function recoveryAgePicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Days each open case has waited',
    marks: d.recovery.filter((k) => k.state === 'Open').map((k): Mark => ({ id: k.id, label: `${k.category}: ${k.reason}`, value: k.daysOpen, valueText: `${k.daysOpen} days`, row: recoveryRowId(k.id) })),
  }
}

export function lowRatingDotsPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'dots', title: 'Low repair ratings', limit: 5,
    marks: [...d.lowRatings].sort((a, b) => a.reported.localeCompare(b.reported)).map((r, i): Mark => ({ id: String(i), label: r.category, date: r.reported.slice(0, 10), value: r.rating, valueText: `${r.rating} of 5` })),
  }
}

export function patternBarsPicture(d: LivingManagerWorkspace): PictureData {
  return { kind: 'bars', title: 'Counts by source', marks: d.patterns.map((p): Mark => countMark(`${p.source}:${p.label}`, `${p.source}: ${p.label}`, p.count)) }
}

export function findingTilesPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Findings handed on and not',
    marks: d.findings.map((f): Mark => ({ id: f.code, label: f.title, group: f.handedTo ? 'Handed on' : 'Not handed on', state: f.handedTo ? 'done' : 'current', stateText: f.handedTo ? `To ${f.handedTo}` : 'Waiting' })),
  }
}

export function pulseResponsePicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Response rate', limit: 100,
    marks: d.pulses.map((p): Mark => ({ id: p.id, label: p.question, value: p.responsePercent, valueText: p.responsePercent === null ? 'Not shown' : `${p.responsePercent}%`, hidden: p.responsePercent === null })),
  }
}

export function pulseRatingPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Average rating', limit: 5,
    marks: d.pulses.map((p): Mark => ({ id: p.id, label: p.question, value: p.averageRating, valueText: p.averageRating === null ? 'Not shown' : `${p.averageRating} of 5`, hidden: p.averageRating === null })),
  }
}

export function dutyTilesPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Tasks by state',
    marks: d.duties.map((t): Mark => ({ id: t.id, label: t.title, group: t.state, state: t.state === 'Open' ? (t.escalationNote ? 'watch' : 'current') : 'done', stateText: t.escalationNote ? 'Escalated' : t.state, row: dutyRowId(t.id) })),
  }
}

export function dutyRailPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'rail', title: 'Open tasks by due date', today: d.asOf,
    marks: d.duties.filter((t) => t.state === 'Open').map((t): Mark => ({ id: t.id, label: t.title, date: t.due, time: t.dueTime, state: t.escalationNote ? 'watch' : 'next', stateText: t.state, row: dutyRowId(t.id) })),
  }
}

export function updateTilesPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'You said, we did',
    marks: d.updates.map((u): Mark => {
      const state: MarkState = u.state === 'Draft' ? 'later' : 'done'
      return { id: u.id, label: `You said: ${u.youSaid}`, group: u.state, state, stateText: `We did: ${u.weDid}` }
    }),
  }
}

/** The measures that are shares, on one scale of 100. A measure the server calls unavailable has no figure and no bar. */
export function measureSharesPicture(d: LivingManagerWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Shares', limit: 100,
    marks: d.measures.flatMap((m): Mark[] => (m.percent != null
      ? [{ id: m.label, label: m.label, value: m.percent, valueText: `${m.value} (${m.numerator} of ${m.denominator})`, detail: [m.definition] }]
      : [])),
  }
}

export function measureTilesPicture(d: LivingManagerWorkspace): PictureData {
  return { kind: 'tiles', title: 'Measures', marks: d.measures.map((m): Mark => ({ id: m.label, label: m.label, state: 'neutral', stateText: '', valueText: m.value, detail: [m.definition] })) }
}
