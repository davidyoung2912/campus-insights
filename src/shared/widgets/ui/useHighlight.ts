import { useState, type PointerEvent } from 'react'
import { isMarked, type Mark } from '../logic/chartInsight'
import { sameLabel } from '../logic/chartLink'
import { useChartLink } from './ChartLinkContext'
import { useChartPick } from './ChartPickContext'
import { useChartNoted } from './ChartNotedContext'

/**
 * Shared highlight for charts built from separate items (rows, slices, cells): the item being pointed at or focused (`is-hot`), the one a Show Me step is about
 * (`is-spot`), and the one the same category has in another chart on the page (`is-linked`). Pointing at an item tells the other charts.
 */
export function useHighlight(marks: readonly Mark[]) {
  const { link, hover } = useChartLink()
  const [hot, setHot] = useState<string | null>(null)
  const set = (label: string | null) => { setHot(label); hover(label) }
  const pick = useChartPick()
  const noted = useChartNoted()
  return {
    hot,
    /** Class list for an item: `base`, always `spot-able`, plus the states above. */
    cls: (base: string, label: string, seriesId?: string) =>
      `${base} spot-able${marks.length > 0 && isMarked(marks, label, seriesId) ? ' is-spot' : ''}${sameLabel(hot, label) ? ' is-hot' : ''}${hot === null && sameLabel(link.label, label) ? ' is-linked' : ''}${noted.length > 0 && isMarked(noted, label, seriesId) ? ' has-note' : ''}`,
    /** Event props for an item: mouse hover and keyboard focus light it; a touch tap is left to the item's own click. */
    on: (label: string) => ({
      onPointerEnter: (e: PointerEvent) => { if (e.pointerType === 'mouse') set(label) },
      onPointerLeave: (e: PointerEvent) => { if (e.pointerType === 'mouse') set(null) },
      onFocus: () => set(label),
      onBlur: () => set(null),
      ...(pick ? { onClick: () => pick(label) } : {}),
    }),
    set,
  }
}
