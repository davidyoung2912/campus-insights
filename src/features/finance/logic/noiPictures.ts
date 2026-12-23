import type { NoiTreeData, NoiTreeNode } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { SHOW_ME_MAX, type Point } from '../../../shared/visual/logic/showMe'
import { formatValue, formatVariance } from '../../../shared/widgets/logic/format'
import type { BridgeRowInput } from '../../../shared/widgets/logic/waterfall'
import { childrenShown, noiEffect } from './noiTree'

/** Why NOI moved as a tree of blocks and a bridge (docs/visual-pages-plan.md, VP1). Impacts and the unexplained part are the server's. */

const STATE: Readonly<Record<string, MarkState>> = { FAVORABLE: 'good', UNFAVORABLE: 'bad' }
const nodeId = (path: string, n: NoiTreeNode) => `${path}/${n.level}:${n.label}`
export const UNEXPLAINED = 'Not explained'

const markOf = (id: string, n: NoiTreeNode, to: readonly string[]): Mark => ({
  id, label: n.label, state: STATE[n.favorability] ?? 'neutral', stateText: noiEffect(n.favorability),
  value: n.impact, valueText: formatVariance(n.impact, 'CURRENCY'),
  detail: [`Actual ${formatValue(n.actual, 'CURRENCY')}, budget ${formatValue(n.budget, 'CURRENCY')}`, ...(n.ownerRole ? [`Owner: ${n.ownerRole}`] : [])],
  to,
})

/** The branches that can be opened: the first-level parts with something under them. */
export const branchesOf = (root: NoiTreeNode): string[] => root.children.filter((c) => childrenShown(c).length > 0).map((c) => c.label)

/** NOI, its parts, and the parts of the opened branch. */
export function noiTreePicture(data: Pick<NoiTreeData, 'reconciles' | 'unexplained'>, root: NoiTreeNode, open: string | null): PictureData {
  const rootId = nodeId('', root)
  const marks: Mark[] = []
  const partIds: string[] = []
  for (const part of root.children) {
    const id = nodeId(rootId, part)
    const below = part.label === open ? childrenShown(part) : []
    partIds.push(id)
    marks.push(markOf(id, part, below.map((c) => nodeId(id, c))), ...below.map((c) => markOf(nodeId(id, c), c, [])))
  }
  if (!data.reconciles) {
    partIds.push('unexplained')
    marks.push({ id: 'unexplained', label: UNEXPLAINED, value: data.unexplained, valueText: formatValue(data.unexplained, 'CURRENCY'), projected: true })
  }
  return { kind: 'flowmap', title: 'What moved NOI against budget', marks: [markOf(rootId, root, partIds), ...marks] }
}

/** The rows of the bridge: the parts in order, the unexplained amount as its own step, then the total. */
export function noiBridgeRows(data: Pick<NoiTreeData, 'reconciles' | 'unexplained'>, root: NoiTreeNode): BridgeRowInput[] {
  const step = (label: string, impact: number): BridgeRowInput => ({ step: label, impact, budget: null, actual: null })
  return [
    ...root.children.map((c) => step(c.label, c.impact)),
    ...(data.reconciles ? [] : [step(UNEXPLAINED, data.unexplained)]),
    { step: root.label, impact: root.impact, budget: root.budget, actual: root.actual },
  ]
}

/** The parts that lowered NOI first, then those that raised it, in the tree's order. Measured differences, never causes. */
export function noiPoints(data: PictureData): Point[] {
  const parts = data.marks.slice(1)
  const say = (m: Mark) => ({ markId: m.id, text: `${m.label} ${m.stateText}: ${m.valueText} against budget.` })
  const rest = data.marks.find((m) => m.id === 'unexplained')
  return [
    ...(rest ? [{ markId: rest.id, text: `${rest.valueText} is not explained by the parts.` }] : []),
    ...parts.filter((m) => m.state === 'bad').map(say),
    ...parts.filter((m) => m.state === 'good').map(say),
  ].slice(0, SHOW_ME_MAX)
}
