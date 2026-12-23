import type { ActionItem } from '../../../shared/api/types'
import { dayText, type Mark, type PictureData } from '../../../shared/visual/logic/model'

/** My open actions that carry a due date, on a calendar (docs/visual-pages-plan.md, VI1). Overdue is the server's own flag. */
export function myWeekPicture(actions: readonly ActionItem[], asOfUtc: string): PictureData {
  const marks = actions.flatMap((a): Mark[] => (!a.dueDate || a.statusCode === 'COMPLETED' || a.statusCode === 'CANCELLED' ? [] : [{
    id: a.actionId, label: a.title, date: a.dueDate.slice(0, 10), href: `/work/actions/${a.actionId}`,
    state: a.isOverdue ? 'bad' : 'next', stateText: a.isOverdue ? 'Overdue' : `Due ${dayText(a.dueDate)}`,
  }]))
  return { kind: 'calendar', title: 'My deadlines', today: asOfUtc.slice(0, 10), marks }
}
