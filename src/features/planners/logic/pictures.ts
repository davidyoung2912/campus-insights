import type { PlanData } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/** Cards drawn in each lane; the list below carries every line. A starting value, untuned. */
export const PLAN_LANE_CARDS = 8

/** A proposal in lanes (docs/visual-pages-plan.md, VI2): kept, unticked, and what could not be satisfied, with the server's reason. */
export function planPicture(proposal: PlanData['proposal'], dropped: ReadonlySet<string>): PictureData {
  const lines = (lane: string, kept: boolean): Mark[] => proposal.lines.filter((l) => dropped.has(l.key) !== kept).slice(0, PLAN_LANE_CARDS).map((l) => ({
    id: l.key, lane, label: l.cells[0] ?? l.key, detail: l.cells.map((c, i) => `${proposal.columns[i] ?? ''}: ${c}`),
    ...(kept ? { state: 'next' as const, stateText: 'Proposed' } : { state: 'neutral' as const, stateText: 'Unticked' }),
  }))
  return {
    kind: 'swimlanes', title: `The proposal, up to ${PLAN_LANE_CARDS} in each lane`,
    marks: [
      ...lines('Proposed', true),
      ...lines('Left out', false),
      ...proposal.unmet.slice(0, PLAN_LANE_CARDS).map((u, i): Mark => ({ id: `unmet-${i}`, lane: 'Not satisfied', label: u.label, state: 'bad', stateText: 'Not satisfied', detail: [u.reason] })),
    ],
  }
}
