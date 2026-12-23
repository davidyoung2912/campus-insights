import type { ActionItem } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/** The week's overdue and completed actions and its decisions, by the server's dates (docs/visual-pages-plan.md, VI1). The same items the lists below show. */
export function weekPicture(overdue: readonly ActionItem[], done: readonly ActionItem[], decisions: readonly { title: string; decidedDate: string }[], asOfUtc?: string): PictureData {
  return {
    kind: 'timeline', title: 'The week in order', ...(asOfUtc ? { today: asOfUtc.slice(0, 10) } : {}),
    marks: [
      ...overdue.flatMap((a): Mark[] => (a.dueDate ? [{ id: a.actionId, label: a.title, date: a.dueDate.slice(0, 10), state: 'bad', stateText: 'Overdue', href: `/work/actions/${a.actionId}` }] : [])),
      ...done.flatMap((a): Mark[] => (a.completedAtUtc ? [{ id: a.actionId, label: a.title, date: a.completedAtUtc.slice(0, 10), state: 'done', stateText: 'Completed', href: `/work/actions/${a.actionId}` }] : [])),
      ...decisions.map((d, i): Mark => ({ id: `decision-${i}`, label: d.title, date: d.decidedDate.slice(0, 10), state: 'neutral', stateText: 'Decided' })),
    ],
  }
}
