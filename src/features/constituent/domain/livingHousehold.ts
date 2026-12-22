import type { HouseholdTask } from '../../../shared/api/types'

/** Framework-free words and ordering for the roommate's pages (LVP3). */

/** Open tasks first, the soonest due date first, undated last. */
export const orderTasks = (tasks: readonly HouseholdTask[]): HouseholdTask[] =>
  [...tasks].sort((a, b) => Number(a.done) - Number(b.done) || (a.due ?? '9999').localeCompare(b.due ?? '9999') || a.title.localeCompare(b.title))

export const taskOwner = (t: HouseholdTask): string => (t.private ? 'Only you' : t.assignee ?? 'Anyone')

export const boardSummary = (tasks: readonly HouseholdTask[]): string => {
  const open = tasks.filter((t) => !t.done).length
  return open === 0 ? 'Nothing is open.' : `${open} ${open === 1 ? 'task is' : 'tasks are'} open.`
}
