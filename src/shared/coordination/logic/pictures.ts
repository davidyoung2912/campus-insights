import type { AnnouncementCoverage, DayBoard, ResidentNoticeList } from '../../api/types'
import type { Mark, PictureData } from '../../visual/logic/model'
import { noticeState } from './incidents'

/** The pictures of the day board, announcements and resident notices (docs/visual-pages-plan.md, VI4). Used by Insights and the Living team pages. */
export const NOTICE_CARDS = 8

const minutes = (time: string): number | undefined => {
  const m = /^(\d{1,2}):(\d{2})/.exec(time)
  return m ? Number(m[1]) * 60 + Number(m[2]) : undefined
}

/** Tours at their times. Visits and deadlines carry no time, so they stay in the lists. */
export function tourDay(board: Pick<DayBoard, 'tours'>): PictureData {
  return {
    kind: 'daytheatre', title: 'Tours through the day',
    marks: board.tours.map((t): Mark => {
      const start = minutes(t.time)
      return { id: t.time, label: t.visitors === 1 ? '1 visitor' : `${t.visitors} visitors`, lane: 'Tours', time: t.time.slice(0, 5), ...(start === undefined ? {} : { start }) }
    }),
  }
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
