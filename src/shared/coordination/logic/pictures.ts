import type { AnnouncementCoverage, AnnouncementSummary, DayBoard, HeadsUpData, IncidentSummary, ResidentNoticeList } from '../../api/types'
import type { Mark, PictureData } from '../../visual/logic/model'
import { incidentState, noticeState } from './incidents'

/** The pictures of the day board, announcements and resident notices (docs/visual-pages-plan.md, VI4). Used by Insights and the Living team pages. */
export const NOTICE_CARDS = 8

const minutes = (time: string): number | undefined => {
  const m = /^(\d{1,2}):(\d{2})/.exec(time)
  return m ? Number(m[1]) * 60 + Number(m[2]) : undefined
}

const WINDOW_WORDS: Readonly<Record<string, string>> = { MORNING: 'Morning', AFTERNOON: 'Afternoon', ANYTIME: 'Any time that day' }

/** Tours at their times and visits across their windows. Deadlines carry no time, so they stay in the lists. */
export function tourDay(board: Pick<DayBoard, 'tours' | 'visits'>): PictureData {
  const tours = board.tours.map((t): Mark => {
    const start = minutes(t.time)
    return { id: t.time, label: t.visitors === 1 ? '1 visitor' : `${t.visitors} visitors`, lane: 'Tours', time: t.time.slice(0, 5), ...(start === undefined ? {} : { start }) }
  })
  const visits = board.visits.map((v): Mark => {
    const { startMinute: start, endMinute: finish } = v
    return {
      id: `visit-${v.workOrderCode}`, label: v.workOrderCode, lane: 'Visits', time: WINDOW_WORDS[v.window] ?? v.window,
      ...(start !== undefined && finish !== undefined && finish > start ? { start, finish } : {}),
    }
  })
  return { kind: 'daytheatre', title: 'Tours and visits through the day', marks: [...tours, ...visits] }
}

/** The server's own percent per place; drawn only where confirmation is asked for. */
export function coveragePicture(coverage: readonly AnnouncementCoverage[], needsConfirm: boolean): PictureData {
  return {
    kind: 'bars', title: 'Confirmed by property', limit: 100,
    marks: needsConfirm ? coverage.map((c): Mark => ({ id: c.placeName, label: c.placeName, value: c.percent, valueText: `${c.confirmed} of ${c.asked} (${c.percent}%)` })) : [],
  }
}

export function noticeLanes(items: ResidentNoticeList['items']): PictureData {
  return {
    kind: 'swimlanes', title: `Notices from draft to sent, up to ${NOTICE_CARDS} each`,
    marks: ['RETURNED', 'PENDING', 'PUBLISHED', 'WITHDRAWN'].flatMap((state) => items.filter((n) => n.state === state).slice(0, NOTICE_CARDS).map((n): Mark => ({
      id: n.id, label: n.title, lane: noticeState(state), date: n.createdAtUtc.slice(0, 10), detail: [n.propertyName], row: `notice-${n.id}`,
    }))),
  }
}

export function announcementDatesPicture(a: Pick<AnnouncementSummary, 'effectiveDate' | 'expiryDate'>): PictureData {
  return {
    kind: 'rail', title: 'When the announcement applies',
    marks: [{ id: 'effective', label: 'Takes effect', date: a.effectiveDate.slice(0, 10) }, { id: 'expiry', label: 'Expires', date: a.expiryDate.slice(0, 10), state: 'later' }],
  }
}

/** Expected dates of what was raised, with who has it and how it came out. */
export function headsUpRail(items: readonly HeadsUpData[]): PictureData {
  return {
    kind: 'rail', title: 'Heads-ups by expected date',
    marks: items.map((h): Mark => ({
      id: h.id, label: h.text, date: h.expectedDate.slice(0, 10), state: h.outcome ? 'done' : 'watch', stateText: h.outcome ? 'Closed' : 'Open',
      detail: [h.propertyName, h.ownerName ?? 'Nobody named'], row: `heads-up-${h.id}`,
    })),
  }
}

/** The Living team's incidents by when they were declared. Not an alarm system. */
export function teamIncidentRiver(items: readonly IncidentSummary[]): PictureData {
  return {
    kind: 'river', title: 'Incidents by when they were declared',
    marks: [...items].sort((a, b) => a.declaredAtUtc.localeCompare(b.declaredAtUtc)).map((i): Mark => ({
      id: i.id, label: i.title, date: i.declaredAtUtc.slice(0, 10), state: i.reportLate ? 'bad' : i.state === 'OPEN' ? 'current' : 'done',
      stateText: i.reportLate ? 'Report late' : incidentState(i.state), detail: [i.reference], row: `incident-${i.id}`,
    })),
  }
}
