import type { ActionItem } from '../../../shared/api/types'

export interface TeamSummary { open: ActionItem[]; overdue: ActionItem[]; doneLately: ActionItem[] }

const closed = (a: ActionItem) => a.statusCode === 'COMPLETED' || a.statusCode === 'CANCELLED'

/** Open actions soonest due first, the overdue ones, and what was completed in the last week. */
export function teamSummary(actions: readonly ActionItem[], today: string, days = 7): TeamSummary {
  const open = actions.filter((a) => !closed(a)).sort((a, b) => (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999'))
  const from = new Date(Date.parse(`${today}T00:00:00Z`) - days * 86_400_000).toISOString()
  return {
    open,
    overdue: open.filter((a) => !!a.dueDate && a.dueDate < today),
    doneLately: actions.filter((a) => a.statusCode === 'COMPLETED' && (a.completedAtUtc ?? '') >= from),
  }
}
