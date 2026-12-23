/** The pictures of Snapshots (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { RAIL_ITEMS } from '../../../domain/pictures'
import type { SnapshotSummary } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'

export function snapshotRail(items: readonly SnapshotSummary[]): PictureData {
  return {
    kind: 'rail', title: `Snapshots by the day their figures are as of, the latest ${RAIL_ITEMS}`,
    marks: [...items].sort((a, b) => b.asOfDate.localeCompare(a.asOfDate)).slice(0, RAIL_ITEMS).reverse().map((s) => ({
      id: s.snapshotId, label: s.title, date: s.asOfDate.slice(0, 10), state: s.statusCode === 'APPROVED' ? 'done' : 'watch',
      stateText: s.statusCode === 'APPROVED' ? 'Approved' : 'Waiting for approval',
    })),
  }
}
