import type { AssistantEvent, AssistantWorkspace } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { dutyState } from './livingAssistant'

/**
 * The community assistant's pictures (docs/visual-pages-plan.md, VP11). The workspace sends no as-of date, so nothing has a today marker. Every date, state, word and figure is the server's: nothing is counted or added here.
 */

export const shiftRowId = (id: string) => `la-shift-${id}`
export const dutyRowId = (id: string) => `la-duty-${id}`
export const eventRowId = (id: string) => `la-event-${id}`
export const inspectionRowId = (id: string) => `la-inspection-${id}`
export const announcementRowId = (id: string) => `la-announcement-${id}`
export const handoffRowId = (id: string) => `la-handoff-${id}`
export const courseRowId = (course: string) => `la-course-${course}`

export function assignmentSpanPicture(d: AssistantWorkspace): PictureData {
  const a = d.assignment
  return {
    kind: 'span', title: 'Your assignment',
    marks: [{ id: 'assignment', label: a.role, date: a.start, end: a.end, state: 'current', stateText: a.onDuty ? 'On duty now' : 'Off duty now', valueText: `Ends in ${a.daysLeft} ${a.daysLeft === 1 ? 'day' : 'days'}` }],
  }
}

export function shiftCalendarPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'calendar', title: 'Shifts and cover',
    marks: [
      ...d.shifts.map((s): Mark => ({ id: s.id, label: `Your shift, ${s.role}`, date: s.date, time: s.time, state: s.acknowledged ? 'done' : 'watch', stateText: s.acknowledged ? 'Acknowledged' : 'Not yet acknowledged', row: shiftRowId(s.id) })),
      ...d.team.map((t, i): Mark => ({ id: `team-${i}`, label: `${t.name}, ${t.role}`, date: t.date, time: t.time, state: 'neutral', stateText: 'Cover' })),
    ],
  }
}

export function dutyRingPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'ring', title: 'Duty steps done',
    marks: d.duties.flatMap((t) => t.steps.map((s): Mark => ({ id: `${t.id}-${s.id}`, label: s.text, state: s.done ? 'done' : 'later', stateText: s.done ? 'Done' : 'Not done', row: dutyRowId(t.id), detail: [t.title] }))),
  }
}

export function dutyRailPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'rail', title: 'Open duties by due date',
    marks: d.duties.filter((t) => t.state === 'Open').map((t): Mark => ({
      id: t.id, label: t.title, date: t.due, time: t.dueTime, state: t.overdue ? 'bad' : t.blocked ? 'watch' : 'next', stateText: dutyState(t), row: dutyRowId(t.id),
    })),
  }
}

export function eventPlacesPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Places taken',
    marks: d.events.map((e): Mark => ({
      id: e.id, label: e.title, value: e.going, valueText: `${e.going} expected`, row: eventRowId(e.id),
      ...(e.capacity ? { target: e.capacity, targetText: `of ${e.capacity}` } : {}),
    })),
  }
}

export function setupRingPicture(e: AssistantEvent): PictureData {
  return {
    kind: 'ring', title: `Setup for ${e.title}`,
    marks: e.steps.map((s): Mark => ({ id: s.code, label: `${s.phase}: ${s.label}`, state: s.done ? 'done' : s.exception ? 'watch' : 'later', stateText: s.done ? 'Done' : 'Not done', ...(s.exception ? { detail: [s.exception] } : {}) })),
  }
}

/** A bar for each event, drawn against how many are expected. */
export function attendancePicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'bars', title: 'Checked in',
    marks: d.events.map((e): Mark => ({ id: e.id, label: e.title, value: e.attended, valueText: `${e.attended} checked in`, target: e.going, targetText: `of ${e.going} expected`, row: eventRowId(e.id) })),
  }
}

export function announcementStepsPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'steps', title: 'Your announcements',
    marks: d.announcements.flatMap((a): Mark[] => {
      const group = `${a.title}, ${a.audience}`
      const row = announcementRowId(a.id)
      const answer: MarkState = /approved|sent|published/i.test(a.state) ? 'done' : /return|reject|declin/i.test(a.state) ? 'bad' : 'current'
      return [
        { id: `${a.id}-sent`, group, label: 'Sent for approval', date: a.atUtc.slice(0, 10), state: 'done', stateText: 'Sent', row },
        { id: `${a.id}-answer`, group, label: 'Answer', state: answer, stateText: a.state, row },
      ]
    }),
  }
}

/** Only answers are filled: an unanswered item stays empty. */
export function answeredRingPicture(items: readonly { code: string; label: string }[], answers: Readonly<Record<string, string>>): PictureData {
  return {
    kind: 'ring', title: 'Items answered',
    marks: items.map((i): Mark => ({ id: i.code, label: i.label, state: answers[i.code] ? 'done' : 'later', stateText: answers[i.code] === 'fail' ? 'Problem' : answers[i.code] === 'pass' ? 'Fine' : 'Not answered' })),
  }
}

export function inspectionTimelinePicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'timeline', title: 'Your recent inspections',
    marks: d.inspections.map((i): Mark => ({
      id: i.id, label: i.area, date: i.atUtc.slice(0, 10), state: i.failed.length === 0 ? 'good' : 'watch', stateText: i.failed.length === 0 ? 'No problems' : 'Problems', row: inspectionRowId(i.id),
      ...(i.failed.length > 0 ? { detail: i.failed } : {}),
    })),
  }
}

/** A tile for each concern, in a row for its place. No total is worked out. */
export function concernTilesPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'tiles', title: 'Your concerns by place',
    marks: d.concerns.map((c): Mark => ({ id: c.id, label: c.category, group: c.place, state: c.danger ? 'bad' : 'neutral', stateText: c.urgency, detail: [`To ${c.routeTo}`] })),
  }
}

export function handoffTimelinePicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'timeline', title: 'Handoffs by date',
    marks: d.handoffs.map((h): Mark => ({
      id: h.id, label: h.text, date: h.atUtc.slice(0, 10), state: h.acknowledgedBy ? 'done' : h.priority === 'High' ? 'bad' : 'watch',
      stateText: h.acknowledgedBy ? `Acknowledged by ${h.acknowledgedBy}` : 'Not yet acknowledged', row: handoffRowId(h.id), detail: [`From ${h.from}`],
    })),
  }
}

export function certificateSpanPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'span', title: 'How long each course is valid',
    marks: d.training.flatMap((t): Mark[] => (t.completed && t.expires
      ? [{ id: t.course, label: t.course, date: t.completed, end: t.expires, state: /current|valid/i.test(t.state) ? 'good' : 'watch', stateText: t.state, row: courseRowId(t.course) }]
      : [])),
  }
}

export function offboardingRailPicture(d: AssistantWorkspace): PictureData {
  return {
    kind: 'rail', title: 'Your end date and open duties',
    marks: [
      { id: 'end', label: 'Appointment ends', date: d.assignment.end, state: 'later' },
      ...d.duties.filter((t) => t.state === 'Open').map((t): Mark => ({ id: t.id, label: t.title, date: t.due, state: t.overdue ? 'bad' : 'next', stateText: dutyState(t) })),
    ],
  }
}
