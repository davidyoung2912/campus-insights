/** The pictures of the Reviews pages (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { ReviewRecordDetail } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { formatDate } from '../../../shared/widgets/logic/format'
import type { ReviewItem } from './reviewAreas'

/** The most history entries the row panel's river draws. A starting value, untuned. */
export const HISTORY_DRAWN = 8

/** One tile for each review, by area. */
export function reviewTiles(groups: readonly { title: string; reviews: readonly ReviewItem[] }[]): PictureData {
  return {
    kind: 'tiles', title: 'Reviews by area',
    marks: groups.flatMap((g) => g.reviews.map((r) => ({ id: r.reviewCode, label: r.title, group: g.title, href: `/reviews/${r.reviewCode}`, detail: [r.subtitle] }))),
  }
}

/** A record's history against its dates, oldest first. One entry alone draws nothing. */
export function historyRiver(record: Pick<ReviewRecordDetail, 'history' | 'title'>): PictureData {
  const entries = [...record.history].sort((a, b) => a.date.localeCompare(b.date)).slice(-HISTORY_DRAWN)
  return {
    kind: 'river', title: `History of ${record.title}`,
    marks: entries.length < 2 ? [] : entries.map((h, i) => ({
      id: String(i), label: h.label, date: h.date.slice(0, 10), state: 'done', stateText: '',
      detail: [`${formatDate(h.date)} by ${h.byName}`, ...(h.note ? [h.note] : [])],
    })),
  }
}
