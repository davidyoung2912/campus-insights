import type { ProcessView } from '../../../shared/api/types'
import type { ColumnInput } from '../../../shared/widgets/logic/table'

export const STEP_COLUMNS: ColumnInput[] = [
  { key: 'step', label: 'Step', dataType: 'TEXT' }, { key: 'team', label: 'Team', dataType: 'TEXT' }, { key: 'median', label: 'Middle days', dataType: 'NUMBER' },
  { key: 'completed', label: 'Done', dataType: 'NUMBER' }, { key: 'waiting', label: 'Waiting now', dataType: 'NUMBER' }, { key: 'oldest', label: 'Longest wait, days', dataType: 'NUMBER' },
  { key: 'returns', label: 'Came back', dataType: 'NUMBER' },
]

const words = (code: string) => code.charAt(0) + code.slice(1).toLowerCase().replaceAll('_', ' ')

export const stepRows = (process: ProcessView) =>
  process.steps.map((s) => ({ step: words(s.step), team: words(s.team), median: s.medianDays ?? null, completed: s.completed, waiting: s.waiting, oldest: s.oldestWaitingDays ?? null, returns: s.returns }))

/** A middle number of days in words; nothing to take the middle of is said so, never zero. */
export const days = (value: number | null | undefined): string => (typeof value === 'number' ? `${value} ${value === 1 ? 'day' : 'days'}` : 'not known')
