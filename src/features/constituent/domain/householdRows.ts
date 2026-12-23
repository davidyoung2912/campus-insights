import type { HouseholdTask } from '../../../shared/api/types'
import type { ColumnInput, Row } from '../../../shared/widgets/logic/table'

/** The roommate's shared tasks as rows the tools drawer may work on. No private task and no person's name. Framework-free. */
export const HOUSEHOLD_TASK_COLUMNS: readonly ColumnInput[] = [{ key: 'task', label: 'Task', dataType: 'TEXT' }, { key: 'dueDate', label: 'Due', dataType: 'DATE' }]
export const householdTaskRows = (tasks: readonly HouseholdTask[]): Row[] => tasks.filter((t) => !t.done && !t.private).map((t) => ({ task: t.title, dueDate: t.due ?? null }))
