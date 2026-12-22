import type { ThreadMark } from '../../api/types'
import type { Mark } from './chartInsight'

/** A point's name in a conversation: the chart, the series and the period or category. It names no view, so the marker follows the point into every view. */
export const markOf = (chartKey: string, seriesId: string, x: string): string => [chartKey, seriesId, x].map((p) => p.replaceAll('|', '/')).join('|').slice(0, 200)

export interface ChartNote extends Required<Mark> { mark: string; count: number }

/** The commented points of one chart. */
export function notesFor(chartKey: string, marks: readonly ThreadMark[]): ChartNote[] {
  const prefix = `${chartKey.replaceAll('|', '/')}|`
  return marks.filter((m) => m.mark.startsWith(prefix)).flatMap((m) => {
    const [seriesId, ...rest] = m.mark.slice(prefix.length).split('|')
    return seriesId !== undefined && rest.length > 0 ? [{ mark: m.mark, count: m.count, seriesId, label: rest.join('|') }] : []
  })
}
