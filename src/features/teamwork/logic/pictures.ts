/** The pictures of the team page and the decision register (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import type { ActionItem, DecisionList } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/** Starting values, untuned. */
export const OWNER_CARDS = 6
export const DECISION_MARKS = 12

/** Open work in a lane per owner, overdue first. Nobody is counted or ranked: the lanes are by name. */
export function ownerLanes(items: readonly ActionItem[]): PictureData {
  const open = items.filter((a) => a.statusCode !== 'COMPLETED' && a.statusCode !== 'CANCELLED')
  const owners = [...new Set(open.map((a) => a.assignedToName ?? 'Not assigned'))].sort((a, b) => a.localeCompare(b))
  return {
    kind: 'swimlanes', title: `Open work by owner, up to ${OWNER_CARDS} each`,
    marks: owners.flatMap((owner) => open.filter((a) => (a.assignedToName ?? 'Not assigned') === owner)
      .sort((a, b) => Number(b.isOverdue ?? false) - Number(a.isOverdue ?? false) || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')).slice(0, OWNER_CARDS)
      .map((a): Mark => ({
        id: a.actionId, label: a.title, lane: owner, ...(a.dueDate ? { date: a.dueDate.slice(0, 10) } : {}),
        state: a.isOverdue ? 'bad' : 'neutral', stateText: a.isOverdue ? 'Overdue' : 'Open', href: `/work/actions/${a.actionId}`,
      }))),
  }
}

export function decisionRiver(items: DecisionList['items']): PictureData {
  return {
    kind: 'river', title: `The latest ${DECISION_MARKS} decisions by date`,
    marks: [...items].sort((a, b) => b.decidedDate.localeCompare(a.decidedDate)).slice(0, DECISION_MARKS).reverse().map((d, i) => ({
      id: `decision-${i}`, label: d.title, date: d.decidedDate.slice(0, 10), state: d.outcomeCode === 'REJECTED' ? 'bad' : 'done',
      stateText: d.outcomeCode.charAt(0) + d.outcomeCode.slice(1).toLowerCase(), detail: [d.decidedByName, ...(d.propertyName ? [d.propertyName] : [])],
    })),
  }
}
