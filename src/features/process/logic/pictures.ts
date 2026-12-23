/** The pictures of Where Time Goes (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { ProcessView } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { days, stepRows } from './processTime'

/** The steps of one path in the server's order. Teams sharing a step stand side by side; each step leads to the next. */
export function processMap(process: ProcessView): PictureData {
  const rows = stepRows(process)
  const order = [...new Set(rows.map((r) => r.step))]
  const id = (i: number) => `step-${i}`
  return {
    kind: 'flowmap', title: `${process.title}: the steps`,
    marks: rows.map((r, i) => {
      const next = order[order.indexOf(r.step) + 1]
      return {
        id: id(i), label: r.step, valueText: `${days(r.median)}, ${r.waiting} waiting`,
        to: rows.flatMap((n, j) => (n.step === next ? [id(j)] : [])),
        detail: [`Team: ${r.team}`, `Middle days: ${days(r.median)}`, ...(r.oldest == null ? [] : [`Longest wait: ${days(r.oldest)}`]), `Came back: ${r.returns}`],
      }
    }),
  }
}
