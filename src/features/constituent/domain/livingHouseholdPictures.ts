import type { HouseholdWorkspace } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { dayText } from '../../../shared/visual/logic/model'
import { taskOwner } from './livingHousehold'

/**
 * The roommate's pictures (docs/visual-pages-plan.md, VP11). Every date, state, word and figure is the server's: nothing is counted or added here.
 */

export const taskRowId = (id: string) => `lh-task-${id}`
export const requestRowId = (id: string) => `lh-request-${id}`
export const bookingRowId = (id: string) => `lh-booking-${id}`
export const areaRowId = (code: string) => `lh-area-${code}`
export const noticeRowId = (n: number) => `lh-notice-${n}`

const flow = (title: string, labels: readonly string[]): PictureData => ({ kind: 'flow', title, marks: labels.map((label, n) => ({ id: String(n), label })) })

/** Fixed words: no figures and no dates. */
export const MEMBERSHIP_FLOW = flow('How you joined the household', ['Invited', 'Verified', 'Member'])
export const EXIT_FLOW = flow('What happens when you leave', ['You leave', 'Access ends at once', 'Your shared details are no longer shown'])

/** Tasks the household shares; a private task is nobody else's and is left out. */
export function sharedRingPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'ring', title: 'Shared tasks',
    marks: d.tasks.filter((t) => !t.private).map((t): Mark => ({ id: t.id, label: t.title, state: t.done ? 'done' : 'later', stateText: t.done ? 'Done' : taskOwner(t) })),
  }
}

export function sharedDueRailPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'rail', title: 'Shared tasks by due date',
    marks: d.tasks.flatMap((t): Mark[] => (!t.private && !t.done && t.due ? [{ id: t.id, label: t.title, date: t.due, state: 'next', stateText: taskOwner(t) }] : [])),
  }
}

export function noteTimelinePicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'timeline', title: 'Task messages by date',
    marks: d.tasks.flatMap((t) => t.notes.map((n, i): Mark => ({
      id: `${t.id}-${i}`, label: n.text, date: n.atUtc.slice(0, 10), state: 'neutral', stateText: n.by, row: taskRowId(t.id), detail: [t.title],
    }))),
  }
}

export function boardTilesPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Who has which task',
    marks: d.tasks.map((t): Mark => ({
      id: t.id, label: t.title, group: taskOwner(t), state: t.done ? 'done' : t.mine ? 'current' : 'later', stateText: t.done ? 'Done' : 'Open', row: taskRowId(t.id),
    })),
  }
}

const FINISHED = /complete|closed|resolved/i

export function requestStepsPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'steps', title: 'Shared repairs',
    marks: d.requests.flatMap((r): Mark[] => {
      const group = `${r.category}, from ${r.sharedBy}`
      const row = requestRowId(r.id)
      return [
        { id: `${r.id}-reported`, group, label: 'Reported', date: r.reported, state: 'done', stateText: 'Sent', row },
        { id: `${r.id}-now`, group, label: r.status, state: FINISHED.test(r.status) ? 'done' : 'current', row },
      ]
    }),
  }
}

export function bookingCalendarPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'calendar', title: 'Bookings that name you',
    marks: d.bookings.map((b): Mark => ({
      id: b.id, label: b.amenity, date: b.date, time: b.time, row: bookingRowId(b.id),
      state: b.reply === 'COMING' ? 'done' : b.reply === 'NOT_COMING' ? 'neutral' : 'watch',
      stateText: b.reply === 'COMING' ? 'You are coming' : b.reply === 'NOT_COMING' ? 'You are not coming' : 'Not answered',
    })),
  }
}

/** One lane for each day someone has booked to arrive; only arrivals that were shared are in the response. */
export function arrivalLanesPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'lanes', title: 'Arrivals by date',
    marks: [...d.arrivals].sort((a, b) => (a.date ?? '').localeCompare(b.date ?? '')).flatMap((a, n): Mark[] => (a.date
      ? [{ id: String(n), label: a.isMe ? `${a.name} (you)` : a.name, lane: dayText(a.date), ...(a.when ? { time: a.when } : {}), state: a.isMe ? 'current' : 'neutral', stateText: '' }]
      : [])),
  }
}

export function conditionTilesPicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Your room condition notes',
    marks: d.observations.map((o): Mark => {
      const state: MarkState = o.condition === 'OK' ? 'good' : o.condition === 'DEFECT' ? 'watch' : 'later'
      return { id: o.areaCode, label: o.area, state, stateText: o.condition === 'OK' ? 'Fine' : o.condition === 'DEFECT' ? 'Something is wrong' : 'Not recorded', row: areaRowId(o.areaCode) }
    }),
  }
}

export function noticeTimelinePicture(d: HouseholdWorkspace): PictureData {
  return {
    kind: 'timeline', title: 'Building notices by date',
    marks: d.notices.map((n, i): Mark => ({ id: String(i), label: n.title, date: n.posted.slice(0, 10), state: 'neutral', stateText: n.category, row: noticeRowId(i) })),
  }
}

export function changeTimelinePicture(d: HouseholdWorkspace): PictureData {
  return { kind: 'timeline', title: 'Changes you made', marks: d.log.map((l, i): Mark => ({ id: String(i), label: l.action, date: l.atUtc.slice(0, 10), state: 'neutral', stateText: '' })) }
}
