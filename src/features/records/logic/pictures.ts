/** The pictures of a record page (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { RecordData } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'

/** The most moments and linked records drawn, and the longest label before it is cut. Starting values, untuned. */
export const MOMENTS_DRAWN = 10
export const LINKS_DRAWN = 6
export const LABEL_LENGTH = 40

const short = (text: string, length = LABEL_LENGTH) => (text.length > length ? `${text.slice(0, length - 1).trimEnd()}…` : text)

export function momentRiver(data: Pick<RecordData, 'timeline'>): PictureData {
  const moments = [...data.timeline].sort((a, b) => (a.date ?? '').localeCompare(b.date ?? '')).filter((m) => m.date).slice(-MOMENTS_DRAWN)
  return {
    kind: 'river', title: `Dated moments, latest ${MOMENTS_DRAWN}`,
    marks: moments.length < 2 ? [] : moments.map((m, i) => ({ id: String(i), label: short(m.text), date: m.date!.slice(0, 10), detail: [m.text] })),
  }
}

/** The record and the records it links to. */
export function linkMap(data: Pick<RecordData, 'title' | 'kindLabel' | 'links'>): PictureData {
  const links = data.links.slice(0, LINKS_DRAWN)
  return {
    kind: 'flowmap', title: 'Linked records',
    marks: links.length === 0 ? [] : [
      { id: 'record', label: short(data.title, 18), valueText: data.kindLabel, state: 'current', stateText: 'This record', to: links.map((_, i) => `link-${i}`) },
      ...links.map((l, i) => ({ id: `link-${i}`, label: short(l.label, 18), href: safeRoute(l.route) ?? undefined, detail: [l.label] })),
    ],
  }
}
